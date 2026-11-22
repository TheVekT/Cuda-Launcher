using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Launcher.UI.WPF.Controls;

/// <summary>
/// Controls how a vector <see cref="Geometry"/> icon is rendered by <see cref="IconPresenter"/>.
/// </summary>
public enum IconRenderMode
{
    Auto,
    Stroke,
    Fill
}

/// <summary>
/// Adaptive icon presenter supporting Stroke geometries, Fill geometries, and multi-color
/// <see cref="Drawing"/> / <see cref="DrawingGroup"/> / <see cref="ImageSource"/> resources
/// while preserving optical proportions against a calibrated base grid.
/// </summary>
public class IconPresenter : Control
{
    private static readonly ConditionalWeakTable<Geometry, StrongBox<bool>> HeuristicCache = new();

    private readonly Viewbox _viewbox;
    private readonly Grid _canvasGrid;
    private Path? _activePath;
    private bool _activeUseFill;

    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            nameof(Source),
            typeof(object),
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnStructurePropertyChanged));

    public object? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(
            nameof(StrokeThickness),
            typeof(double),
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(1.33, FrameworkPropertyMetadataOptions.AffectsRender, OnAppearancePropertyChanged));

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public static readonly DependencyProperty RenderModeProperty =
        DependencyProperty.RegisterAttached(
            "RenderMode",
            typeof(IconRenderMode),
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(IconRenderMode.Auto, FrameworkPropertyMetadataOptions.AffectsRender, OnStructurePropertyChanged));

    public static IconRenderMode GetRenderMode(DependencyObject obj) =>
        (IconRenderMode)obj.GetValue(RenderModeProperty);

    public static void SetRenderMode(DependencyObject obj, IconRenderMode value) =>
        obj.SetValue(RenderModeProperty, value);

    public IconRenderMode RenderMode
    {
        get => (IconRenderMode)GetValue(RenderModeProperty);
        set => SetValue(RenderModeProperty, value);
    }

    static IconPresenter()
    {
        FocusableProperty.OverrideMetadata(typeof(IconPresenter), new FrameworkPropertyMetadata(false));
        IsHitTestVisibleProperty.OverrideMetadata(typeof(IconPresenter), new FrameworkPropertyMetadata(false));
        ForegroundProperty.OverrideMetadata(
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.AffectsRender, OnAppearancePropertyChanged));
    }

    public IconPresenter()
    {
        _canvasGrid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _viewbox = new Viewbox
        {
            Stretch = Stretch.Uniform,
            Child = _canvasGrid
        };

        AddVisualChild(_viewbox);
    }

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return _viewbox;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Source == null)
            return new Size(0, 0);

        _viewbox.Measure(constraint);
        return _viewbox.DesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        _viewbox.Arrange(new Rect(arrangeBounds));
        return arrangeBounds;
    }

    private static void OnStructurePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconPresenter presenter)
            presenter.RebuildVisual();
    }

    private static void OnAppearancePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconPresenter presenter)
            presenter.UpdatePathAppearance();
    }

    private void UpdatePathAppearance()
    {
        if (_activePath == null)
            return;

        if (_activeUseFill)
        {
            _activePath.Fill = Foreground;
            _activePath.Stroke = null;
        }
        else
        {
            _activePath.Fill = Brushes.Transparent;
            _activePath.Stroke = Foreground;
            _activePath.StrokeThickness = StrokeThickness;
        }
    }

    private void RebuildVisual()
    {
        _canvasGrid.Children.Clear();
        _canvasGrid.ClearValue(WidthProperty);
        _canvasGrid.ClearValue(HeightProperty);
        _activePath = null;
        _activeUseFill = false;

        switch (Source)
        {
            case null:
                return;

            case ImageSource imageSource:
                _canvasGrid.Children.Add(new Image
                {
                    Source = imageSource,
                    Stretch = Stretch.Uniform
                });
                return;

            case Drawing drawing:
                var drawingImage = new DrawingImage(drawing);
                if (drawingImage.CanFreeze)
                    drawingImage.Freeze();

                _canvasGrid.Children.Add(new Image
                {
                    Source = drawingImage,
                    Stretch = Stretch.Uniform
                });
                return;

            case Geometry geometry:
                RenderGeometry(geometry);
                return;
        }
    }

    private void RenderGeometry(Geometry geometry)
    {
        Rect bounds = geometry.Bounds;
        _activeUseFill = ResolveUseFill(geometry);

        var path = new Path
        {
            Data = geometry,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round
        };

        _activePath = path;
        UpdatePathAppearance();

        if (!bounds.IsEmpty && bounds.Left >= -0.5 && bounds.Top >= -0.5 && bounds.Right <= 24.5 && bounds.Bottom <= 24.5)
        {
            double gridSize = ResolveCalibratedGridSize(bounds);
            _canvasGrid.Width = gridSize;
            _canvasGrid.Height = gridSize;
            path.Stretch = Stretch.None;
        }
        else
        {
            _canvasGrid.Width = 24;
            _canvasGrid.Height = 24;
            path.Stretch = Stretch.Uniform;
        }

        _canvasGrid.Children.Add(path);
    }

    private static double ResolveCalibratedGridSize(Rect bounds)
    {
        double maxExtent = Math.Max(bounds.Right, bounds.Bottom);
        if (maxExtent <= 16.5)
            return 16;
        if (maxExtent <= 20.5)
            return 20;
        return 24;
    }

    private bool ResolveUseFill(Geometry geometry)
    {
        if (RenderMode == IconRenderMode.Fill)
            return true;
        if (RenderMode == IconRenderMode.Stroke)
            return false;

        IconRenderMode geometryMode = GetRenderMode(geometry);
        if (geometryMode == IconRenderMode.Fill)
            return true;
        if (geometryMode == IconRenderMode.Stroke)
            return false;

        return IsFilledGeometryHeuristic(geometry);
    }

    private static bool IsFilledGeometryHeuristic(Geometry geometry)
    {
        if (HeuristicCache.TryGetValue(geometry, out var cached))
            return cached.Value;

        bool result = ComputeIsFilledGeometry(geometry);
        HeuristicCache.AddOrUpdate(geometry, new StrongBox<bool>(result));
        return result;
    }

    private static bool ComputeIsFilledGeometry(Geometry geometry)
    {
        if (geometry is GeometryGroup group)
        {
            if (group.Children.Count != 1)
                return false;

            return IsClosedFilledPath(group.Children[0]);
        }

        return IsClosedFilledPath(geometry);
    }

    private static bool IsClosedFilledPath(Geometry geometry)
    {
        if (geometry is GeometryGroup nestedGroup)
            return nestedGroup.Children.Count == 1 && IsClosedFilledPath(nestedGroup.Children[0]);

        PathGeometry pathGeo = geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);
        if (pathGeo.Figures.Count == 0)
            return false;

        foreach (PathFigure figure in pathGeo.Figures)
        {
            if (!figure.IsClosed)
                return false;
        }

        if (pathGeo.Figures.Count >= 2)
            return true;

        return pathGeo.Figures[0].Segments.Count > 22;
    }
}
