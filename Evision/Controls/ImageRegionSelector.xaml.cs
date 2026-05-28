using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Evision.Helpers;

namespace Evision.Controls;

public partial class ImageRegionSelector : UserControl
{
    public const double MinSelectionSize = 8;

    private const double ZoomFactor = 1.15;
    private const double MinScale = 0.05;
    private const double MaxScale = 32;

    private Point _startCanvasPoint;
    private bool _isSelecting;
    private Rectangle? _rubberBand;
    private double _scale = 1;

    public static readonly DependencyProperty ImageSourceProperty =
        DependencyProperty.Register(
            nameof(ImageSource),
            typeof(ImageSource),
            typeof(ImageRegionSelector),
            new PropertyMetadata(null, OnImageSourceChanged));

    public static readonly DependencyProperty SelectionRectProperty =
        DependencyProperty.Register(
            nameof(SelectionRect),
            typeof(Rect),
            typeof(ImageRegionSelector),
            new FrameworkPropertyMetadata(
                Rect.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectionRectChanged));

    public ImageRegionSelector()
    {
        InitializeComponent();
    }

    public ImageSource? ImageSource
    {
        get => (ImageSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>选区，坐标为图像像素空间。</summary>
    public Rect SelectionRect
    {
        get => (Rect)GetValue(SelectionRectProperty);
        set => SetValue(SelectionRectProperty, value);
    }

    private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ImageRegionSelector selector)
            return;

        selector._scale = 1; // 1 = 适配视口，与 ZoomableImageViewer 默认行为一致
        selector.SelectionRect = Rect.Empty;
        selector.ClearRubberBand();

        if (e.NewValue is BitmapSource { IsDownloading: true } downloading)
            downloading.DownloadCompleted += selector.OnImageDownloadCompleted;

        selector.ScheduleUpdateLayoutSize();
    }

    private static void OnSelectionRectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ImageRegionSelector selector)
            selector.RedrawSelection();
    }

    private void OnImageDownloadCompleted(object? sender, EventArgs e)
    {
        if (sender is BitmapSource bitmap)
            bitmap.DownloadCompleted -= OnImageDownloadCompleted;

        ScheduleUpdateLayoutSize();
    }

    private Size ImagePixelSize =>
        (ImageSource ?? DisplayImage.Source) is BitmapSource bmp
            ? new Size(bmp.PixelWidth, bmp.PixelHeight)
            : Size.Empty;

    private Rect GetImageDisplayRectOnOverlay()
    {
        if (ImagePixelSize.IsEmpty || ImageContainer.ActualWidth <= 0 || ImageContainer.ActualHeight <= 0)
            return Rect.Empty;

        try
        {
            var topLeft = ImageContainer.TransformToVisual(OverlayCanvas).Transform(new Point(0, 0));
            return new Rect(topLeft.X, topLeft.Y, ImageContainer.ActualWidth, ImageContainer.ActualHeight);
        }
        catch (InvalidOperationException)
        {
            return Rect.Empty;
        }
    }

    private void Root_OnLoaded(object sender, RoutedEventArgs e) => ScheduleUpdateLayoutSize();

    private void Root_OnSizeChanged(object sender, SizeChangedEventArgs e) => UpdateLayoutSize();

    private void ScrollHost_OnSizeChanged(object sender, SizeChangedEventArgs e) => UpdateLayoutSize();

    private void DisplayImage_OnLoaded(object sender, RoutedEventArgs e) => ScheduleUpdateLayoutSize();

    private void FitImage_OnClick(object sender, RoutedEventArgs e) => ResetToFit();

    private void ActualSize_OnClick(object sender, RoutedEventArgs e) => ZoomToActualSize();

    private void ZoomIn_OnClick(object sender, RoutedEventArgs e) => ApplyZoom(ZoomFactor);

    private void ZoomOut_OnClick(object sender, RoutedEventArgs e) => ApplyZoom(1 / ZoomFactor);

    private double GetBaseFitScale()
    {
        var imageSize = ImagePixelSize;
        var viewport = GetViewportSize();
        if (imageSize.IsEmpty || viewport.Width <= 0 || viewport.Height <= 0)
            return 1;

        return ImageCoordinateHelper.GetUniformFitScale(viewport, imageSize);
    }

    private void ResetToFit()
    {
        _scale = 1;
        ScrollHost.ScrollToHorizontalOffset(0);
        ScrollHost.ScrollToVerticalOffset(0);
        UpdateLayoutSize();
    }

    private void ZoomToActualSize()
    {
        if (ImagePixelSize.IsEmpty)
            return;

        var fitScale = GetBaseFitScale();
        if (fitScale <= 0)
            return;

        _scale = Math.Clamp(1.0 / fitScale, MinScale, MaxScale);
        UpdateLayoutSize();
        ScrollHost.ScrollToHorizontalOffset(0);
        ScrollHost.ScrollToVerticalOffset(0);
    }

    private void ApplyZoom(double factor)
    {
        if (ImagePixelSize.IsEmpty)
            return;

        var display = GetImageDisplayRectOnOverlay();
        if (display.IsEmpty)
            return;

        var pivot = new Point(display.X + display.Width / 2, display.Y + display.Height / 2);
        var pivotInImage = new Point(pivot.X - display.X, pivot.Y - display.Y);

        var oldScale = _scale;
        var newScale = Math.Clamp(_scale * factor, MinScale, MaxScale);
        if (Math.Abs(newScale - oldScale) < 1e-6)
            return;

        var scrollX = ScrollHost.HorizontalOffset;
        var scrollY = ScrollHost.VerticalOffset;
        var offsetX = pivotInImage.X * (newScale / oldScale - 1);
        var offsetY = pivotInImage.Y * (newScale / oldScale - 1);

        _scale = newScale;
        UpdateLayoutSize();

        ScrollHost.ScrollToHorizontalOffset(scrollX + offsetX);
        ScrollHost.ScrollToVerticalOffset(scrollY + offsetY);
    }

    private void ScheduleUpdateLayoutSize()
    {
        Dispatcher.BeginInvoke(UpdateLayoutSize, DispatcherPriority.Loaded);
    }

    private Size GetViewportSize()
    {
        var width = ScrollHost.ViewportWidth;
        var height = ScrollHost.ViewportHeight;

        if (width <= 0 || height <= 0)
        {
            width = ScrollHost.ActualWidth;
            height = ScrollHost.ActualHeight;
        }

        if (width <= 0 || height <= 0)
        {
            width = ActualWidth;
            height = ActualHeight;
        }

        return new Size(Math.Max(0, width), Math.Max(0, height));
    }

    private void UpdateLayoutSize()
    {
        var imageSize = ImagePixelSize;
        if (imageSize.IsEmpty)
            return;

        var viewport = GetViewportSize();
        var fitScale = ImageCoordinateHelper.GetUniformFitScale(viewport, imageSize);
        if (fitScale <= 0)
        {
            ScheduleUpdateLayoutSize();
            return;
        }

        ImageContainer.Width = imageSize.Width * fitScale * _scale;
        ImageContainer.Height = imageSize.Height * fitScale * _scale;
        RedrawSelection();
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ImageSource is null || ImagePixelSize.IsEmpty)
            return;

        e.Handled = true;

        var display = GetImageDisplayRectOnOverlay();
        if (display.IsEmpty)
            return;

        var pivot = e.GetPosition(OverlayCanvas);
        var pivotInImage = new Point(pivot.X - display.X, pivot.Y - display.Y);

        var factor = e.Delta > 0 ? ZoomFactor : 1 / ZoomFactor;
        var newScale = Math.Clamp(_scale * factor, MinScale, MaxScale);
        if (Math.Abs(newScale - _scale) < 1e-6)
            return;

        var scrollX = ScrollHost.HorizontalOffset;
        var scrollY = ScrollHost.VerticalOffset;
        var offsetX = pivotInImage.X * (newScale / _scale - 1);
        var offsetY = pivotInImage.Y * (newScale / _scale - 1);

        _scale = newScale;
        UpdateLayoutSize();

        ScrollHost.ScrollToHorizontalOffset(scrollX + offsetX);
        ScrollHost.ScrollToVerticalOffset(scrollY + offsetY);
    }

    private void OverlayCanvas_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ImageSource is null || GetImageDisplayRectOnOverlay().IsEmpty)
            return;

        _isSelecting = true;
        _startCanvasPoint = e.GetPosition(OverlayCanvas);
        OverlayCanvas.CaptureMouse();
        SelectionRect = Rect.Empty;
        UpdateRubberBand(_startCanvasPoint, _startCanvasPoint);
        e.Handled = true;
    }

    private void OverlayCanvas_OnMouseMove(object sender, MouseEventArgs e) =>
        UpdateRubberBandWhileSelecting(e);

    private void Root_OnPreviewMouseMove(object sender, MouseEventArgs e) =>
        UpdateRubberBandWhileSelecting(e);

    private void UpdateRubberBandWhileSelecting(MouseEventArgs e)
    {
        if (!_isSelecting)
            return;

        UpdateRubberBand(_startCanvasPoint, e.GetPosition(OverlayCanvas));
    }

    private void Root_OnPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isSelecting)
            return;

        _isSelecting = false;
        if (OverlayCanvas.IsMouseCaptured)
            OverlayCanvas.ReleaseMouseCapture();

        ApplySelection(_startCanvasPoint, e.GetPosition(OverlayCanvas));
        e.Handled = true;
    }

    private void ApplySelection(Point startCanvas, Point endCanvas)
    {
        var canvasRect = ImageCoordinateHelper.NormalizeRect(startCanvas, endCanvas);
        if (canvasRect.Width < MinSelectionSize || canvasRect.Height < MinSelectionSize)
        {
            SelectionRect = Rect.Empty;
            ClearRubberBand();
            return;
        }

        var display = GetImageDisplayRectOnOverlay();
        var imageSize = ImagePixelSize;
        if (imageSize.IsEmpty || display.IsEmpty)
        {
            SelectionRect = Rect.Empty;
            ClearRubberBand();
            return;
        }

        if (!ImageCoordinateHelper.TryCanvasRectToImageRect(canvasRect, display, imageSize, out var imageRect))
        {
            SelectionRect = Rect.Empty;
            ClearRubberBand();
            return;
        }

        if (imageRect.Width < MinSelectionSize || imageRect.Height < MinSelectionSize)
        {
            SelectionRect = Rect.Empty;
            ClearRubberBand();
            return;
        }

        SelectionRect = ImageCoordinateHelper.ClampToImage(imageRect, imageSize);
        RedrawSelection();
    }

    private void UpdateRubberBand(Point start, Point end)
    {
        var rect = ImageCoordinateHelper.NormalizeRect(start, end);
        EnsureRubberBand();
        Canvas.SetLeft(_rubberBand!, rect.X);
        Canvas.SetTop(_rubberBand!, rect.Y);
        _rubberBand!.Width = rect.Width;
        _rubberBand.Height = rect.Height;
        _rubberBand.Visibility = Visibility.Visible;
    }

    private void RedrawSelection()
    {
        if (SelectionRect.IsEmpty || SelectionRect.Width <= 0 || ImageSource is null)
        {
            ClearRubberBand();
            return;
        }

        var display = GetImageDisplayRectOnOverlay();
        if (display.IsEmpty)
        {
            ClearRubberBand();
            return;
        }

        var canvasRect = ImageCoordinateHelper.ImageToCanvas(SelectionRect, display, ImagePixelSize);
        EnsureRubberBand();
        Canvas.SetLeft(_rubberBand!, canvasRect.X);
        Canvas.SetTop(_rubberBand!, canvasRect.Y);
        _rubberBand!.Width = canvasRect.Width;
        _rubberBand.Height = canvasRect.Height;
        _rubberBand.Visibility = Visibility.Visible;
    }

    private void EnsureRubberBand()
    {
        if (_rubberBand is not null)
            return;

        _rubberBand = new Rectangle
        {
            Stroke = Brushes.Lime,
            StrokeThickness = 2,
            Fill = new SolidColorBrush(Color.FromArgb(48, 0, 255, 0)),
            IsHitTestVisible = false
        };
        OverlayCanvas.Children.Add(_rubberBand);
    }

    private void ClearRubberBand()
    {
        if (_rubberBand is null)
            return;

        _rubberBand.Visibility = Visibility.Collapsed;
    }
}
