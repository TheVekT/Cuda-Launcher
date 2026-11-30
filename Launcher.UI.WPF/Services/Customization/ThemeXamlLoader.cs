using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Markup;
using FluentResults;
using Launcher.Desktop.Customization.Security;

namespace Launcher.UI.WPF.Services.Customization;

/// <summary>
/// Validates and loads untrusted theme / icon pack ResourceDictionaries in memory,
/// mapping the logical 'Launcher.UI.WPF' assembly alias to the actual runtime UI assembly
/// without registering global AppDomain.AssemblyResolve hooks.
/// </summary>
public sealed partial class ThemeXamlLoader(IXamlSecurityValidator xamlValidator)
{
    private const string LogicalAssemblyAlias = "Launcher.UI.WPF";
    private static readonly string RuntimeAssemblyName = typeof(App).Assembly.GetName().Name ?? LogicalAssemblyAlias;

    [GeneratedRegex(@"(clr-namespace:Launcher\.UI\.WPF\.[A-Za-z0-9_.]+)(?:\s*;\s*assembly\s*=\s*Launcher\.UI\.WPF)?(?=[""'])", RegexOptions.IgnoreCase)]
    private static partial Regex InternalClrNamespaceRegex();

    public Result<ResourceDictionary> LoadDictionaryFromFile(string xamlPath, bool isIconPack = false)
    {
        if (string.IsNullOrWhiteSpace(xamlPath) || !File.Exists(xamlPath))
            return Result.Fail<ResourceDictionary>($"XAML file not found: '{xamlPath}'.");

        try
        {
            string xamlContent = File.ReadAllText(xamlPath, Encoding.UTF8);
            string? baseDirectory = Path.GetDirectoryName(Path.GetFullPath(xamlPath));
            return LoadDictionaryFromContent(xamlContent, isIconPack, baseDirectory);
        }
        catch (Exception ex)
        {
            return Result.Fail<ResourceDictionary>(ex.Message);
        }
    }

    public Result<ResourceDictionary> LoadDictionaryFromContent(
        string xamlContent,
        bool isIconPack = false,
        string? baseDirectory = null)
    {
        var validation = isIconPack
            ? xamlValidator.ValidateIconPack(xamlContent)
            : xamlValidator.Validate(xamlContent);

        if (!validation.IsValid)
            return Result.Fail<ResourceDictionary>(validation.Error ?? "XAML failed security validation.");

        try
        {
            string loadableXaml = isIconPack
                ? xamlContent
                : RewriteAssemblyAliasForRuntime(xamlContent);

            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(loadableXaml));
            var parserContext = CreateWpfParserContext(baseDirectory);

            if (XamlReader.Load(stream, parserContext) is not ResourceDictionary dictionary)
                return Result.Fail<ResourceDictionary>("Root XAML element must be a ResourceDictionary.");

            return Result.Ok(dictionary);
        }
        catch (Exception ex)
        {
            return Result.Fail<ResourceDictionary>(ex.Message);
        }
    }

    public Result<object> LoadValidatedIconFragment(string xamlFragment)
    {
        var validation = xamlValidator.ValidateIconPack(xamlFragment);
        if (!validation.IsValid)
            return Result.Fail<object>(validation.Error ?? "Icon preview XAML failed security validation.");

        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xamlFragment));
            var parserContext = CreateWpfParserContext();
            var loaded = XamlReader.Load(stream, parserContext);
            if (loaded is Freezable freezable && freezable.CanFreeze)
                freezable.Freeze();

            return Result.Ok(loaded);
        }
        catch (Exception ex)
        {
            return Result.Fail<object>(ex.Message);
        }
    }

    private static string RewriteAssemblyAliasForRuntime(string xamlContent)
    {
        return InternalClrNamespaceRegex().Replace(xamlContent, $"$1;assembly={RuntimeAssemblyName}");
    }

    private static ParserContext CreateWpfParserContext(string? baseDirectory = null)
    {
        var parserContext = new ParserContext();
        parserContext.XmlnsDictionary.Add("", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
        parserContext.XmlnsDictionary.Add("x", "http://schemas.microsoft.com/winfx/2006/xaml");

        if (!string.IsNullOrWhiteSpace(baseDirectory))
        {
            string normalizedDir = Path.GetFullPath(baseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            parserContext.BaseUri = new Uri(normalizedDir, UriKind.Absolute);
        }

        return parserContext;
    }
}
