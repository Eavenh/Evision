using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Evision.Helpers;

namespace Evision.Controls;

public partial class ZoomableImageViewer : UserControl
{
    private const double ZoomFactor = 1.15;
    private const double MinUserScale = 0.05;
    private const double MaxUserScale = 32;

    private double _userScale = 1;

    public static readonly DependencyProperty ImageSourceProperty =
        DependencyProperty.Register(
            nameof(ImageSource),
            typeof(ImageSource),
            typeof(ZoomableImageViewer),
            new PropertyMetadata(null, OnImageSourceChanged));

    public ZoomableImageViewer()
    {
        InitializeComponent();
    }

    public ImageSource? ImageSource
    {
        get => (ImageSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZoomableImageViewer viewer)
            return;

        if (e.NewValue is BitmapSource { IsDownloading: true } downloading)
            downloading.DownloadCompleted += viewer.OnImageDownloadCompleted;

        viewer.ResetToFit();
    }

    private void OnImageDownloadCompleted(object? sender, EventArgs e)
    {
        if (sender is BitmapSource bitmap)
            bitmap.DownloadCompleted -= OnImageDownloadCompleted;

        ScheduleFitToViewport();
    }

    private void Root_OnLoaded(object sender, RoutedEventArgs e) => ScheduleFitToViewport();

    private void Root_OnSizeChanged(object sender, SizeChangedEventArgs e) => FitToViewport();

    private void ScrollHost_OnSizeChanged(object sender, SizeChangedEventArgs e) => FitToViewport();

    private void FitImage_OnClick(object sender, RoutedEventArgs e) => ResetToFit();

    private void ActualSize_OnClick(object sender, RoutedEventArgs e) => ZoomToActualSize();

    private void ZoomIn_OnClick(object sender, RoutedEventArgs e) => ApplyZoom(ZoomFactor);

    private void ZoomOut_OnClick(object sender, RoutedEventArgs e) => ApplyZoom(1 / ZoomFactor);

    private void ScheduleFitToViewport()
    {
        Dispatcher.BeginInvoke(FitToViewport, DispatcherPriority.Loaded);
    }

    private Size GetImagePixelSize() =>
        ImageSource is BitmapSource bmp
            ? new Size(bmp.PixelWidth, bmp.PixelHeight)
            : Size.Empty;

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

    private double GetBaseFitScale()
    {
        var imageSize = GetImagePixelSize();
        var viewport = GetViewportSize();
        if (imageSize.IsEmpty || viewport.Width <= 0 || viewport.Height <= 0)
            return 1;

        return ImageCoordinateHelper.GetUniformFitScale(viewport, imageSize);
    }

    public void ResetToFit()
    {
        _userScale = 1;
        ScheduleFitToViewport();
    }

    public void ZoomToActualSize()
    {
        if (ImageSource is null)
            return;

        var fitScale = GetBaseFitScale();
        if (fitScale <= 0)
            return;

        _userScale = Math.Clamp(1.0 / fitScale, MinUserScale, MaxUserScale);
        FitToViewport();
        ScrollHost.ScrollToHorizontalOffset(0);
        ScrollHost.ScrollToVerticalOffset(0);
    }

    private void ApplyZoom(double factor)
    {
        if (ImageSource is null)
            return;

        var center = new Point(ImageHost.ActualWidth / 2, ImageHost.ActualHeight / 2);
        var oldScale = _userScale;
        var newScale = Math.Clamp(_userScale * factor, MinUserScale, MaxUserScale);
        if (Math.Abs(newScale - oldScale) < 1e-6)
            return;

        var scrollX = ScrollHost.HorizontalOffset;
        var scrollY = ScrollHost.VerticalOffset;
        var offsetX = center.X * (newScale / oldScale - 1);
        var offsetY = center.Y * (newScale / oldScale - 1);

        _userScale = newScale;
        ZoomTransform.ScaleX = _userScale;
        ZoomTransform.ScaleY = _userScale;

        ScrollHost.ScrollToHorizontalOffset(scrollX + offsetX);
        ScrollHost.ScrollToVerticalOffset(scrollY + offsetY);
    }

    private void FitToViewport()
    {
        if (ImageSource is null)
            return;

        var viewport = GetViewportSize();
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            ScheduleFitToViewport();
            return;
        }

        ImageHost.Width = viewport.Width;
        ImageHost.Height = viewport.Height;
        ZoomTransform.ScaleX = _userScale;
        ZoomTransform.ScaleY = _userScale;
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ImageSource is null)
            return;

        e.Handled = true;

        var pivot = e.GetPosition(ImageHost);
        var factor = e.Delta > 0 ? ZoomFactor : 1 / ZoomFactor;
        var oldScale = _userScale;
        var newScale = Math.Clamp(_userScale * factor, MinUserScale, MaxUserScale);
        if (Math.Abs(newScale - oldScale) < 1e-6)
            return;

        var scrollX = ScrollHost.HorizontalOffset;
        var scrollY = ScrollHost.VerticalOffset;
        var offsetX = pivot.X * (newScale / oldScale - 1);
        var offsetY = pivot.Y * (newScale / oldScale - 1);

        _userScale = newScale;
        ZoomTransform.ScaleX = _userScale;
        ZoomTransform.ScaleY = _userScale;

        ScrollHost.ScrollToHorizontalOffset(scrollX + offsetX);
        ScrollHost.ScrollToVerticalOffset(scrollY + offsetY);
    }
}
