using System.Xml;

namespace Launcher.Desktop.Customization.Security;

public sealed record XamlValidationResult(bool IsValid, string? Error = null)
{
    public static XamlValidationResult Success { get; } = new(true);
    public static XamlValidationResult Fail(string reason) => new(false, reason);
}

public interface IXamlSecurityValidator
{
    XamlValidationResult Validate(string xamlContent);
    XamlValidationResult ValidateIconPack(string xamlContent);
}

/// <summary>
/// Validates untrusted theme and icon pack XAML using XmlReader without instantiating .NET types.
/// </summary>
public sealed class XamlSecurityValidator(XamlSecurityOptions? options = null) : IXamlSecurityValidator
{
    private const string ClrNamespacePrefix = "clr-namespace:";
    private const string AssemblyDirectivePrefix = "assembly=";

    private readonly XamlSecurityOptions _options = options ?? new XamlSecurityOptions();

    private static readonly HashSet<string> AllowedStandardNamespaces = new(StringComparer.Ordinal)
    {
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation",
        "http://schemas.microsoft.com/winfx/2006/xaml",
        "http://schemas.openxmlformats.org/markup-compatibility/2006"
    };

    private static readonly HashSet<string> BlacklistedTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "ObjectDataProvider",
        "XmlDataProvider",
        "Code",
        "EventSetter",
        "FactoryMethod",
        "Arguments",
        "Frame",
        "WebBrowser",
        "WebView2",
        "MediaElement",
        "SoundPlayerAction"
    };

    private static readonly HashSet<string> AllowedIconPackElements = new(StringComparer.Ordinal)
    {
        "ResourceDictionary",
        "Geometry",
        "GeometryGroup",
        "PathGeometry",
        "PathFigure",
        "LineSegment",
        "BezierSegment",
        "QuadraticBezierSegment",
        "ArcSegment",
        "PolyLineSegment",
        "PolyBezierSegment",
        "PolyQuadraticBezierSegment",
        "RectangleGeometry",
        "EllipseGeometry",
        "LineGeometry",
        "CombinedGeometry",
        "DrawingGroup",
        "DrawingImage",
        "GeometryDrawing",
        "ImageDrawing",
        "BitmapImage",
        "CroppedBitmap",
        "GlyphRunDrawing",
        "GlyphRun",
        "GlyphTypeface",
        "DrawingCollection",
        "GeometryCollection",
        "SolidColorBrush",
        "Color",
        "Pen",
        "TranslateTransform",
        "ScaleTransform",
        "RotateTransform",
        "SkewTransform",
        "MatrixTransform",
        "TransformGroup"
    };

    private static readonly HashSet<string> AllowedIconPackPropertyNames = new(StringComparer.Ordinal)
    {
        "Pen",
        "Brush",
        "Geometry",
        "Children",
        "Figures",
        "Segments",
        "Transform",
        "ClipGeometry",
        "Opacity",
        "Geometry1",
        "Geometry2",
        "Drawing",
        "ImageSource",
        "UriSource",
        "Source",
        "SourceRect",
        "Rect",
        "CacheOption",
        "DecodePixelWidth",
        "DecodePixelHeight",
        "ForegroundBrush",
        "GlyphRun",
        "GlyphTypeface",
        "FontUri"
    };

    public static XmlReaderSettings CreateSecureXmlReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = true
    };

    public XamlValidationResult Validate(string xamlContent) =>
        ValidateCore(xamlContent, isIconPack: false);

    public XamlValidationResult ValidateIconPack(string xamlContent) =>
        ValidateCore(xamlContent, isIconPack: true);

    private XamlValidationResult ValidateCore(string xamlContent, bool isIconPack)
    {
        if (string.IsNullOrWhiteSpace(xamlContent))
            return XamlValidationResult.Fail("XAML content is empty.");

        var settings = CreateSecureXmlReaderSettings();

        try
        {
            using var stringReader = new StringReader(xamlContent);
            using var reader = XmlReader.Create(stringReader, settings);

            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    if (BlacklistedTags.Contains(reader.LocalName))
                        return XamlValidationResult.Fail($"Forbidden XAML element: '{reader.LocalName}'.");

                    if (isIconPack && !IsAllowedIconPackElement(reader.LocalName))
                    {
                        return XamlValidationResult.Fail(
                            $"Forbidden element '{reader.LocalName}' in icon pack. Only geometry/drawing primitives and SolidColorBrush are allowed.");
                    }

                    var nsCheck = ValidateNamespaceUri(reader.NamespaceURI, allowConfiguredClr: !isIconPack);
                    if (!nsCheck.IsValid)
                        return nsCheck;

                    if (reader.HasAttributes)
                    {
                        while (reader.MoveToNextAttribute())
                        {
                            if (reader.Name.Equals("xmlns", StringComparison.Ordinal) ||
                                reader.Name.StartsWith("xmlns:", StringComparison.Ordinal))
                            {
                                var attrNsCheck = ValidateNamespaceUri(reader.Value, allowConfiguredClr: !isIconPack);
                                if (!attrNsCheck.IsValid)
                                    return attrNsCheck;
                            }
                            else
                            {
                                if (ContainsPathTraversal(reader.Value))
                                    return XamlValidationResult.Fail($"Forbidden path traversal ('..') in attribute '{reader.Name}'.");

                                if (ContainsDisallowedNetworkScheme(reader.Value))
                                    return XamlValidationResult.Fail($"Forbidden external network URI in attribute '{reader.Name}'. Only local relative paths or file:/// URIs are allowed.");
                            }
                        }

                        reader.MoveToElement();
                    }
                }
                else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA)
                {
                    if (ContainsPathTraversal(reader.Value))
                        return XamlValidationResult.Fail("Forbidden path traversal ('..') in resource path.");

                    if (ContainsDisallowedNetworkScheme(reader.Value))
                        return XamlValidationResult.Fail("Forbidden external network URI in XAML value. Only local relative paths or file:/// URIs are allowed.");
                }
            }

            return XamlValidationResult.Success;
        }
        catch (XmlException ex)
        {
            return XamlValidationResult.Fail($"Invalid XML structure: {ex.Message}");
        }
    }

    private static bool IsAllowedIconPackElement(string localName)
    {
        if (AllowedIconPackElements.Contains(localName))
            return true;

        int dotIndex = localName.IndexOf('.');
        if (dotIndex <= 0 || dotIndex >= localName.Length - 1 || localName.IndexOf('.', dotIndex + 1) >= 0)
            return false;

        string ownerType = localName[..dotIndex];
        string propertyName = localName[(dotIndex + 1)..];

        return AllowedIconPackElements.Contains(ownerType) &&
               AllowedIconPackPropertyNames.Contains(propertyName);
    }

    private XamlValidationResult ValidateNamespaceUri(string? namespaceUri, bool allowConfiguredClr)
    {
        if (string.IsNullOrEmpty(namespaceUri))
            return XamlValidationResult.Success;

        if (AllowedStandardNamespaces.Contains(namespaceUri))
            return XamlValidationResult.Success;

        if (namespaceUri.StartsWith(ClrNamespacePrefix, StringComparison.OrdinalIgnoreCase))
        {
            if (!allowConfiguredClr)
                return XamlValidationResult.Fail($"Forbidden CLR namespace in icon pack: '{namespaceUri}'.");

            string[] parts = namespaceUri.Split(';');
            string rawClrPart = parts[0].Trim();
            if (rawClrPart.Length <= ClrNamespacePrefix.Length)
                return XamlValidationResult.Fail($"Forbidden CLR namespace: '{namespaceUri}'.");

            string clrNamespace = rawClrPart[ClrNamespacePrefix.Length..];
            if (!_options.AllowedClrNamespaces.Contains(clrNamespace))
                return XamlValidationResult.Fail($"Forbidden CLR namespace: '{namespaceUri}'.");

            if (parts.Length == 1)
                return XamlValidationResult.Success;

            if (parts.Length == 2)
            {
                string directive = parts[1].Trim();
                if (directive.StartsWith(AssemblyDirectivePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string assemblyName = directive[AssemblyDirectivePrefix.Length..].Trim();
                    if (_options.AllowedClrAssemblies.Contains(assemblyName))
                        return XamlValidationResult.Success;
                }
            }

            return XamlValidationResult.Fail($"Forbidden 'assembly=' or directive in XML namespace: '{namespaceUri}'.");
        }

        if (namespaceUri.Contains(AssemblyDirectivePrefix, StringComparison.OrdinalIgnoreCase))
            return XamlValidationResult.Fail($"Forbidden 'assembly=' in XML namespace: '{namespaceUri}'.");

        return XamlValidationResult.Fail($"Disallowed XML namespace: '{namespaceUri}'.");
    }

    private static bool ContainsPathTraversal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string decoded;
        try
        {
            decoded = Uri.UnescapeDataString(value);
        }
        catch (UriFormatException)
        {
            decoded = value;
        }

        return decoded.Contains("../", StringComparison.Ordinal) ||
               decoded.Contains("..\\", StringComparison.Ordinal) ||
               decoded.Contains("/..", StringComparison.Ordinal) ||
               decoded.Contains("\\..", StringComparison.Ordinal) ||
               decoded.Equals("..", StringComparison.Ordinal);
    }

    private static bool ContainsDisallowedNetworkScheme(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (HasDisallowedNetworkScheme(value))
            return true;

        try
        {
            string decoded = Uri.UnescapeDataString(value);
            return !string.Equals(decoded, value, StringComparison.Ordinal) && HasDisallowedNetworkScheme(decoded);
        }
        catch (UriFormatException)
        {
            return false;
        }
    }

    private static bool HasDisallowedNetworkScheme(string value) =>
        value.Contains("http://", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("https://", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("ftp://", StringComparison.OrdinalIgnoreCase);
}
