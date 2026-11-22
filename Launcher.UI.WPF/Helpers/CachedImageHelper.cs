using System.Collections.Concurrent;
using System.IO;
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
/// </summary>
public static class CachedImageHelper
{
    private static readonly ConcurrentDictionary<(string Path, int DecodeWidth), BitmapImage> Cache = new();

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

    private static void OnSourceOrDecodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Image image)
            return;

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
            image.Source = null;
            return;
        }

        if (path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
        {
            if (Uri.TryCreate(path, UriKind.Absolute, out var gifUri))
            {
                try
                {
                    var gifBitmap = new BitmapImage(gifUri);
                    ImageBehavior.SetAnimatedSource(image, gifBitmap);
                }
                catch
                {
                    ImageBehavior.SetAnimatedSource(image, null);
                    image.Source = null;
                }
            }
            return;
        }

        ImageBehavior.SetAnimatedSource(image, null);

        int decodeWidth = Math.Max(0, GetDecodePixelWidth(image));
        var cacheKey = (path, decodeWidth);

        if (Cache.TryGetValue(cacheKey, out var cached))
        {
            image.Source = cached;
            return;
        }

        image.Source = null;

        _ = Task.Run(() => DecodeFrozenThumbnail(path, decodeWidth)).ContinueWith(t =>
        {
            var decoded = t.IsCompletedSuccessfully ? t.Result : null;
            if (decoded == null)
                return;

            Cache.TryAdd(cacheKey, decoded);

            image.Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
            {
                if (GetSourcePath(image) is string currentPath &&
                    string.Equals(currentPath, path, StringComparison.Ordinal) &&
                    Math.Max(0, GetDecodePixelWidth(image)) == decodeWidth)
                {
                    image.Source = decoded;
                }
            });
        }, TaskScheduler.Default);
    }

    private static BitmapImage? DecodeFrozenThumbnail(string path, int decodeWidth)
    {
        try
        {
            if (!File.Exists(path) || !Uri.TryCreate(path, UriKind.Absolute, out var uri))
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
}
