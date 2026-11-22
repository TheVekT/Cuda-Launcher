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
    private readonly Viewbox _viewbox;
    private readonly Grid _canvasGrid;

    public static readonly DependencyProperty SourceProperty =
        DependencyProperty.Register(
            nameof(Source),
            typeof(object),
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));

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
            new FrameworkPropertyMetadata(1.33, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public static readonly DependencyProperty RenderModeProperty =
        DependencyProperty.Register(
            nameof(RenderMode),
            typeof(IconRenderMode),
            typeof(IconPresenter),
            new FrameworkPropertyMetadata(IconRenderMode.Auto, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));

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
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.AffectsRender, OnVisualPropertyChanged));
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

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconPresenter presenter)
            presenter.RebuildVisual();
    }

    private void RebuildVisual()
    {
        _canvasGrid.Children.Clear();
        _canvasGrid.ClearValue(WidthProperty);
        _canvasGrid.ClearValue(HeightProperty);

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
        bool useFill = ResolveUseFill(geometry);

        var path = new Path
        {
            Data = geometry,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round
        };

        if (useFill)
        {
            path.Fill = Foreground;
        }
        else
        {
            path.Fill = Brushes.Transparent;
            path.Stroke = Foreground;
            path.StrokeThickness = StrokeThickness;
        }

        // Standard icon grids (16x16, 20x20, 24x24) keep Stretch=None inside a calibrated
        // container so narrow glyphs (arrows, crosses, dots) preserve their optical size.
        if (!bounds.IsEmpty && bounds.Left >= -0.5 && bounds.Top >= -0.5 && bounds.Right <= 24.5 && bounds.Bottom <= 24.5)
        {
            double gridSize = ResolveCalibratedGridSize(bounds);
            _canvasGrid.Width = gridSize;
            _canvasGrid.Height = gridSize;
            path.Stretch = Stretch.None;
        }
        else
        {
            // External icon packs with arbitrary viewboxes (e.g., 0..512) are scaled cleanly
            // into a 24x24 base box without clipping.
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

        return IsFilledGeometryHeuristic(geometry);
    }

    private static bool IsFilledGeometryHeuristic(Geometry geometry)
    {
        // GeometryGroup with multiple sub-geometries (e.g., Settings, Dots, Alert, Trash)
        // represents multi-stroke line icons unless every sub-geometry is a compound filled path.
        if (geometry is GeometryGroup group)
        {
            foreach (Geometry child in group.Children)
            {
                if (HasOpenFigure(child))
                    return false;
            }

            // Single-child groups follow single-geometry logic; multi-child closed groups
            // like Icon.Settings or Icon.Dots are stroked icons in this icon set.
            return group.Children.Count == 1 && IsSinglePathFilled(group.Children[0]);
        }

        if (HasOpenFigure(geometry))
            return false;

        return IsSinglePathFilled(geometry);
    }

    private static bool IsSinglePathFilled(Geometry geometry)
    {
        PathGeometry pathGeo = geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);

        // Compound closed paths (e.g., Icon.Info, Icon.EditBanner) have >= 2 closed sub-figures.
        if (pathGeo.Figures.Count >= 2)
            return true;

        if (pathGeo.Figures.Count == 1)
        {
            // Simple closed shapes (e.g., Icon.Play triangle, Icon.Skin shirt) are stroked;
            // complex silhouettes with many segments (e.g., Icon.GitHub) are filled.
            return pathGeo.Figures[0].Segments.Count > 22;
        }

        return false;
    }

    private static bool HasOpenFigure(Geometry geometry)
    {
        if (geometry is GeometryGroup group)
        {
            foreach (Geometry child in group.Children)
            {
                if (HasOpenFigure(child))
                    return true;
            }

            return false;
        }

        PathGeometry pathGeo = geometry as PathGeometry ?? PathGeometry.CreateFromGeometry(geometry);
        foreach (PathFigure figure in pathGeo.Figures)
        {
            if (!figure.IsClosed)
                return true;
        }

        return false;
    }
}
