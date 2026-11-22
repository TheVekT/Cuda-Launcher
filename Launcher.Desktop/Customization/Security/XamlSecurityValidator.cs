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
/// Validates untrusted theme XAML using XmlReader without instantiating .NET types.
/// </summary>
public sealed class XamlSecurityValidator : IXamlSecurityValidator
{
    private const string InternalUiNamespacePrefix = "clr-namespace:Launcher.UI.WPF.";

    private static readonly HashSet<string> AllowedNamespaces = new(StringComparer.Ordinal)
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
        "MediaElement"
    };

    private static readonly HashSet<string> PathAttributeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Source",
        "UriSource",
        "ImageSource",
        "FontFamily",
        "BasedOn"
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
        "GlyphRunDrawing",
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

    public XamlValidationResult ValidateIconPack(string xamlContent)
    {
        var baseResult = Validate(xamlContent);
        if (!baseResult.IsValid)
            return baseResult;

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true
        };

        try
        {
            using var stringReader = new StringReader(xamlContent);
            using var reader = XmlReader.Create(stringReader, settings);

            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element &&
                    !AllowedIconPackElements.Contains(reader.LocalName))
                {
                    return XamlValidationResult.Fail(
                        $"Forbidden element '{reader.LocalName}' in icon pack. Only geometry/drawing primitives and SolidColorBrush are allowed.");
                }
            }

            return XamlValidationResult.Success;
        }
        catch (XmlException ex)
        {
            return XamlValidationResult.Fail($"Invalid XML structure: {ex.Message}");
        }
    }

    public XamlValidationResult Validate(string xamlContent)
    {
        if (string.IsNullOrWhiteSpace(xamlContent))
            return XamlValidationResult.Fail("XAML content is empty.");

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true
        };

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

                    var nsCheck = ValidateNamespaceUri(reader.NamespaceURI);
                    if (!nsCheck.IsValid)
                        return nsCheck;

                    if (reader.HasAttributes)
                    {
                        while (reader.MoveToNextAttribute())
                        {
                            if (reader.Name.Equals("xmlns", StringComparison.Ordinal) ||
                                reader.Name.StartsWith("xmlns:", StringComparison.Ordinal))
                            {
                                var attrNsCheck = ValidateNamespaceUri(reader.Value);
                                if (!attrNsCheck.IsValid)
                                    return attrNsCheck;
                            }
                            else if (PathAttributeNames.Contains(reader.LocalName) ||
                                     ContainsPathTraversal(reader.Value))
                            {
                                if (ContainsPathTraversal(reader.Value))
                                    return XamlValidationResult.Fail($"Forbidden path traversal ('..') in attribute '{reader.Name}'.");
                            }
                        }

                        reader.MoveToElement();
                    }
                }
                else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA)
                {
                    if (ContainsPathTraversal(reader.Value))
                        return XamlValidationResult.Fail("Forbidden path traversal ('..') in resource path.");
                }
            }

            return XamlValidationResult.Success;
        }
        catch (XmlException ex)
        {
            return XamlValidationResult.Fail($"Invalid XML structure: {ex.Message}");
        }
    }

    private static XamlValidationResult ValidateNamespaceUri(string? namespaceUri)
    {
        if (string.IsNullOrEmpty(namespaceUri))
            return XamlValidationResult.Success;

        if (AllowedNamespaces.Contains(namespaceUri))
            return XamlValidationResult.Success;

        if (namespaceUri.Contains("assembly=", StringComparison.OrdinalIgnoreCase))
            return XamlValidationResult.Fail($"Forbidden 'assembly=' in XML namespace: '{namespaceUri}'.");

        if (namespaceUri.StartsWith("clr-namespace:", StringComparison.OrdinalIgnoreCase))
        {
            if (namespaceUri.StartsWith(InternalUiNamespacePrefix, StringComparison.Ordinal) &&
                !namespaceUri.Contains(';'))
            {
                return XamlValidationResult.Success;
            }

            return XamlValidationResult.Fail($"Forbidden CLR namespace: '{namespaceUri}'.");
        }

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
}
