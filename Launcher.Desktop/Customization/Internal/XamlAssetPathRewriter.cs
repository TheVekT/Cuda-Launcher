using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Launcher.Desktop.Customization.Internal;

/// <summary>
/// XML-safe, idempotent rewriter that converts relative package asset paths
/// (Fonts/, Images/, Icons/, Textures/, Assets/ and nested subdirectories)
/// inside extracted Theme.xaml and Icons.xaml files into absolute file:/// URIs.
/// </summary>
public static partial class XamlAssetPathRewriter
{
    internal const string PatchMarkerFileName = ".asset-paths-v2.marker";

    // Matches relative asset paths at the start of a value or after whitespace/comma/quotes,
    // supporting optional ./ or / prefix, both '/' and '\' separators, and nested subfolders.
    [GeneratedRegex(
        @"(?<lead>^|[\s,'""])(?:\.[\\/]|[\\/])?(?<folder>Fonts|Images|Icons|Textures|Assets)[\\/](?<rest>[^,'""\r\n}]*?)(?<trail>\s*(?=[,'""\r\n}]|$))",
        RegexOptions.IgnoreCase)]
    private static partial Regex RelativeAssetPathRegex();

    public static async Task EnsurePackagePatchedAsync(
        string packageCacheDir,
        IReadOnlyList<string> xamlFileNames,
        string logPrefix,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(packageCacheDir) || !Directory.Exists(packageCacheDir))
            return;

        string markerPath = Path.Combine(packageCacheDir, PatchMarkerFileName);
        if (File.Exists(markerPath))
            return;

        string baseUri = BuildDirectoryFileUri(packageCacheDir);
        bool allSucceeded = true;

        foreach (string fileName in xamlFileNames)
        {
            ct.ThrowIfCancellationRequested();

            string xamlPath = Path.Combine(packageCacheDir, fileName);
            if (!File.Exists(xamlPath))
                continue;

            try
            {
                string rawXaml = await File.ReadAllTextAsync(xamlPath, Encoding.UTF8, ct).ConfigureAwait(false);
                string rewritten = RewriteRelativeAssetPaths(rawXaml, baseUri);
                if (!string.Equals(rawXaml, rewritten, StringComparison.Ordinal))
                {
                    await File.WriteAllTextAsync(xamlPath, rewritten, Encoding.UTF8, ct).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                allSucceeded = false;
                Debug.WriteLine($"[{logPrefix}] Failed to rewrite relative asset paths in '{fileName}': {ex.Message}");
            }
        }

        if (allSucceeded)
        {
            try
            {
                await File.WriteAllTextAsync(markerPath, "v2", Encoding.UTF8, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Debug.WriteLine($"[{logPrefix}] Failed to write asset patch marker in '{packageCacheDir}': {ex.Message}");
            }
        }
    }

    public static string BuildDirectoryFileUri(string directoryPath)
    {
        string normalizedDir = Path.GetFullPath(directoryPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return new Uri(normalizedDir, UriKind.Absolute).AbsoluteUri;
    }

    public static string RewriteRelativeAssetPaths(string xamlContent, string baseUri)
    {
        if (string.IsNullOrWhiteSpace(xamlContent))
            return xamlContent;

        string normalizedBaseUri = baseUri.EndsWith('/') ? baseUri : baseUri + "/";

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        using var sr = new StringReader(xamlContent);
        using var xr = XmlReader.Create(sr, settings);
        var doc = XDocument.Load(xr, LoadOptions.PreserveWhitespace);

        foreach (var element in doc.Descendants())
        {
            foreach (var attr in element.Attributes())
            {
                if (attr.IsNamespaceDeclaration)
                    continue;

                string updated = RewriteRelativeValue(attr.Value, normalizedBaseUri);
                if (!string.Equals(updated, attr.Value, StringComparison.Ordinal))
                    attr.Value = updated;
            }

            foreach (var textNode in element.Nodes().OfType<XText>())
            {
                string updated = RewriteRelativeValue(textNode.Value, normalizedBaseUri);
                if (!string.Equals(updated, textNode.Value, StringComparison.Ordinal))
                    textNode.Value = updated;
            }
        }

        return doc.ToString(SaveOptions.DisableFormatting);
    }

    public static string RewriteRelativeValue(string value, string baseUri)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        string normalizedBaseUri = baseUri.EndsWith('/') ? baseUri : baseUri + "/";

        return RelativeAssetPathRegex().Replace(value, match =>
        {
            string lead = match.Groups["lead"].Value;
            string folder = match.Groups["folder"].Value;
            string rest = match.Groups["rest"].Value;
            string trail = match.Groups["trail"].Value;

            if (string.IsNullOrEmpty(rest))
                return match.Value;

            // Do not rewrite inside WPF pack:// URIs (e.g. pack://application:,,,/Images/icon.png)
            if (IsInsidePackUri(value, match.Index))
                return match.Value;

            if (!TryNormalizeAndEscapeRelativeTail(rest, out string normalizedTail))
                return match.Value;

            return $"{lead}{normalizedBaseUri}{folder}/{normalizedTail}{trail}";
        });
    }

    private static bool IsInsidePackUri(string value, int matchIndex)
    {
        int tokenStart = matchIndex;
        while (tokenStart > 0 && !char.IsWhiteSpace(value[tokenStart - 1]) &&
               value[tokenStart - 1] is not '\'' and not '"')
        {
            tokenStart--;
        }

        var tokenPrefix = value.AsSpan(tokenStart, matchIndex - tokenStart);
        return tokenPrefix.StartsWith("pack://", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryNormalizeAndEscapeRelativeTail(string rawRest, out string normalizedTail)
    {
        normalizedTail = string.Empty;

        // Preserve optional WPF FontFamily fragment (e.g. "#Minecraft Ten") verbatim
        // because WPF matches the literal font family name after '#'.
        int hashIndex = rawRest.IndexOf('#');
        string pathPart = hashIndex >= 0 ? rawRest[..hashIndex] : rawRest;
        string fragmentPart = hashIndex >= 0 ? rawRest[hashIndex..] : string.Empty;

        if (string.IsNullOrEmpty(pathPart))
        {
            normalizedTail = fragmentPart;
            return true;
        }

        string[] rawSegments = pathPart.Split(['/', '\\'], StringSplitOptions.None);
        var encodedSegments = new List<string>(rawSegments.Length);

        for (int i = 0; i < rawSegments.Length; i++)
        {
            string segment = rawSegments[i];
            if (segment.Length == 0)
            {
                // Keep a single trailing slash before '#FontName' (e.g. Fonts/Sub/#MyFont -> Fonts/Sub/#MyFont)
                if (i == rawSegments.Length - 1 && fragmentPart.Length > 0)
                {
                    encodedSegments.Add(string.Empty);
                }
                continue;
            }

            string decoded;
            try
            {
                decoded = Uri.UnescapeDataString(segment);
            }
            catch (UriFormatException)
            {
                decoded = segment;
            }

            // Refuse to rewrite path traversal so XamlSecurityValidator rejects it cleanly.
            if (decoded == ".." || decoded.Contains("../", StringComparison.Ordinal) || decoded.Contains("..\\", StringComparison.Ordinal))
                return false;

            if (decoded == ".")
                continue;

            encodedSegments.Add(Uri.EscapeDataString(decoded));
        }

        normalizedTail = string.Join("/", encodedSegments) + fragmentPart;
        return true;
    }
}
