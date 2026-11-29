using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WpfAnimatedGif;

namespace Launcher.UI.WPF.Helpers;

/// <summary>
/// Offloads static image decoding off the UI thread and caches frozen BitmapImage thumbnails
/// by (path, DecodePixelWidth), while delegating .gif files to WpfAnimatedGif.
/// Falls back to a frozen default logo.png BitmapImage whenever decoding fails.
/// </summary>
public static class CachedImageHelper
{
    private static readonly ConcurrentDictionary<(string Path, int DecodeWidth), BitmapImage> Cache = new();
    private static readonly ConcurrentDictionary<int, BitmapImage?> FallbackCache = new();
    private static readonly string DefaultFallbackIconPath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Icons", "logo.png");

    public static readonly DependencyProperty SourcePathProperty =
        DependencyProperty.RegisterAttached(
            "SourcePath",
            typeof(object),
            typeof(CachedImageHelper),
            new PropertyMetadata(null, OnSourceOrDecodeChanged));

    public static object? GetSourcePath(DependencyObject obj) =>
        obj.GetValue(SourcePathProperty);

    public static void SetSourcePath(DependencyObject obj, object? value) =>
        obj.SetValue(SourcePathProperty, value);

    public static readonly DependencyProperty DecodePixelWidthProperty =
        DependencyProperty.RegisterAttached(
            "DecodePixelWidth",
            typeof(int),
            typeof(CachedImageHelper),
            new PropertyMetadata(64, OnSourceOrDecodeChanged));

    public static int GetDecodePixelWidth(DependencyObject obj) =>
        (int)obj.GetValue(DecodePixelWidthProperty);

    public static void SetDecodePixelWidth(DependencyObject obj, int value) =>
        obj.SetValue(DecodePixelWidthProperty, value);

    /// <summary>
    /// Removes all cached thumbnails for the specified file path (e.g. after overwriting an icon).
    /// </summary>
    public static void Invalidate(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        foreach (var key in Cache.Keys)
        {
            if (string.Equals(key.Path, path, StringComparison.OrdinalIgnoreCase))
            {
                Cache.TryRemove(key, out _);
            }
        }
    }

    /// <summary>
    /// Returns a frozen BitmapImage for the default fallback icon (logo.png),
    /// loading from disk first and falling back to the embedded assembly resource.
    /// </summary>
    public static BitmapImage? GetFallbackIcon(int decodeWidth = 0)
    {
        int normalizedWidth = Math.Max(0, decodeWidth);
        return FallbackCache.GetOrAdd(normalizedWidth, static width =>
        {
            var fromDisk = TryDecodeFile(DefaultFallbackIconPath, width);
            if (fromDisk != null)
                return fromDisk;

            return TryDecodeEmbeddedFallback(width);
        });
    }

    /// <summary>
    /// Decodes a frozen thumbnail for the given file path, returning the fallback logo.png
    /// BitmapImage if the file is missing, empty, or corrupted.
    /// </summary>
    public static BitmapImage? DecodeFrozenThumbnail(string? path, int decodeWidth = 0)
    {
        int normalizedWidth = Math.Max(0, decodeWidth);
        if (!string.IsNullOrWhiteSpace(path))
        {
            var decoded = TryDecodeFile(path, normalizedWidth);
            if (decoded != null)
                return decoded;
        }

        return GetFallbackIcon(normalizedWidth);
    }

    private static void OnSourceOrDecodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Image image)
            return;

        int decodeWidth = Math.Max(0, GetDecodePixelWidth(image));
        object? rawSource = GetSourcePath(image);
        if (rawSource is ImageSource directImage)
        {
            ImageBehavior.SetAnimatedSource(image, null);
            image.Source = directImage;
            return;
        }

        if (rawSource is not string path || string.IsNullOrWhiteSpace(path))
        {
            ImageBehavior.SetAnimatedSource(image, null);
            image.Source = GetFallbackIcon(decodeWidth);
            return;
        }

        if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
        {
            if (IsNonEmptyFile(path) && Uri.TryCreate(path, UriKind.Absolute, out var gifUri))
            {
                try
                {
                    var gifBitmap = new BitmapImage();
                    gifBitmap.BeginInit();
                    gifBitmap.CacheOption = BitmapCacheOption.OnLoad;
                    gifBitmap.UriSource = gifUri;
                    gifBitmap.EndInit();
                    ImageBehavior.SetAnimatedSource(image, gifBitmap);
                    return;
                }
                catch
                {
                    // Fall through to fallback icon below
                }
            }

            ImageBehavior.SetAnimatedSource(image, null);
            image.Source = GetFallbackIcon(decodeWidth);
            return;
        }

        ImageBehavior.SetAnimatedSource(image, null);

        var cacheKey = (path, decodeWidth);

        if (Cache.TryGetValue(cacheKey, out var cached))
        {
            image.Source = cached;
            return;
        }

        image.Source = null;

        _ = Task.Run(() =>
        {
            var decoded = TryDecodeFile(path, decodeWidth);
            return (Decoded: decoded, IsFallback: decoded == null);
        }).ContinueWith(t =>
        {
            BitmapImage? resultImage = null;
            bool isFallback = true;

            if (t.IsCompletedSuccessfully)
            {
                resultImage = t.Result.Decoded;
                isFallback = t.Result.IsFallback;
            }

            if (resultImage != null && !isFallback)
            {
                Cache.TryAdd(cacheKey, resultImage);
            }
            else
            {
                resultImage = GetFallbackIcon(decodeWidth);
            }

            if (resultImage == null)
                return;

            image.Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
            {
                if (GetSourcePath(image) is string currentPath &&
                    string.Equals(currentPath, path, StringComparison.Ordinal) &&
                    Math.Max(0, GetDecodePixelWidth(image)) == decodeWidth)
                {
                    image.Source = resultImage;
                }
            });
        }, TaskScheduler.Default);
    }

    private static bool IsNonEmptyFile(string path)
    {
        try
        {
            if (!File.Exists(path))
                return false;

            return new FileInfo(path).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private static BitmapImage? TryDecodeFile(string path, int decodeWidth)
    {
        try
        {
            if (!IsNonEmptyFile(path) || !Uri.TryCreate(path, UriKind.Absolute, out var uri))
                return null;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (decodeWidth > 0)
                bmp.DecodePixelWidth = decodeWidth;
            bmp.UriSource = uri;
            bmp.EndInit();
            if (bmp.CanFreeze)
                bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static BitmapImage? TryDecodeEmbeddedFallback(int decodeWidth)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("logo.png", StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(resourceName))
                return null;

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
                return null;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (decodeWidth > 0)
                bmp.DecodePixelWidth = decodeWidth;
            bmp.StreamSource = stream;
            bmp.EndInit();
            if (bmp.CanFreeze)
                bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
