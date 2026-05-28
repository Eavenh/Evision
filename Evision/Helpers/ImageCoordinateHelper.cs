using System.Windows;
using System.Windows.Media;

namespace Evision.Helpers;

public static class ImageCoordinateHelper
{
    public static double GetUniformFitScale(Size containerSize, Size imagePixelSize)
    {
        if (imagePixelSize.Width <= 0 || imagePixelSize.Height <= 0
            || containerSize.Width <= 0 || containerSize.Height <= 0)
            return 1;

        return Math.Min(
            containerSize.Width / imagePixelSize.Width,
            containerSize.Height / imagePixelSize.Height);
    }

    public static Rect GetDisplayRect(Size containerSize, Size imagePixelSize, Stretch stretch = Stretch.Uniform)
    {
        if (imagePixelSize.Width <= 0 || imagePixelSize.Height <= 0
            || containerSize.Width <= 0 || containerSize.Height <= 0)
            return Rect.Empty;

        var scale = stretch switch
        {
            Stretch.Uniform => Math.Min(containerSize.Width / imagePixelSize.Width,
                containerSize.Height / imagePixelSize.Height),
            Stretch.UniformToFill => Math.Max(containerSize.Width / imagePixelSize.Width,
                containerSize.Height / imagePixelSize.Height),
            Stretch.Fill => double.NaN,
            _ => 1
        };

        if (double.IsNaN(scale))
        {
            return new Rect(0, 0, containerSize.Width, containerSize.Height);
        }

        var displayWidth = imagePixelSize.Width * scale;
        var displayHeight = imagePixelSize.Height * scale;
        var offsetX = (containerSize.Width - displayWidth) / 2;
        var offsetY = (containerSize.Height - displayHeight) / 2;
        return new Rect(offsetX, offsetY, displayWidth, displayHeight);
    }

    public static Point ClampToRect(Point point, Rect rect)
    {
        return new Point(
            Math.Clamp(point.X, rect.Left, rect.Right),
            Math.Clamp(point.Y, rect.Top, rect.Bottom));
    }

    public static bool TryCanvasToImage(Point canvasPoint, Rect displayRect, Size imagePixelSize, out Point imagePoint)
    {
        imagePoint = default;
        if (displayRect.Width <= 0 || displayRect.Height <= 0)
            return false;

        var clamped = ClampToRect(canvasPoint, displayRect);
        var x = (clamped.X - displayRect.X) / displayRect.Width * imagePixelSize.Width;
        var y = (clamped.Y - displayRect.Y) / displayRect.Height * imagePixelSize.Height;
        imagePoint = new Point(x, y);
        return true;
    }

    public static bool TryCanvasRectToImageRect(Rect canvasRect, Rect displayRect, Size imagePixelSize, out Rect imageRect)
    {
        imageRect = Rect.Empty;
        if (displayRect.Width <= 0 || displayRect.Height <= 0)
            return false;

        var intersection = Rect.Intersect(canvasRect, displayRect);
        if (intersection.Width < 1 || intersection.Height < 1)
            return false;

        if (!TryCanvasToImage(intersection.TopLeft, displayRect, imagePixelSize, out var topLeft)
            || !TryCanvasToImage(intersection.BottomRight, displayRect, imagePixelSize, out var bottomRight))
            return false;

        imageRect = NormalizeRect(topLeft, bottomRight);
        return imageRect.Width >= 1 && imageRect.Height >= 1;
    }

    public static Rect ImageToCanvas(Rect imageRect, Rect displayRect, Size imagePixelSize)
    {
        if (imagePixelSize.Width <= 0 || imagePixelSize.Height <= 0)
            return Rect.Empty;

        var x = displayRect.X + imageRect.X / imagePixelSize.Width * displayRect.Width;
        var y = displayRect.Y + imageRect.Y / imagePixelSize.Height * displayRect.Height;
        var w = imageRect.Width / imagePixelSize.Width * displayRect.Width;
        var h = imageRect.Height / imagePixelSize.Height * displayRect.Height;
        return new Rect(x, y, w, h);
    }

    public static Rect NormalizeRect(Point start, Point end)
    {
        var x = Math.Min(start.X, end.X);
        var y = Math.Min(start.Y, end.Y);
        var w = Math.Abs(end.X - start.X);
        var h = Math.Abs(end.Y - start.Y);
        return new Rect(x, y, w, h);
    }

    public static Rect ClampToImage(Rect imageRect, Size imagePixelSize)
    {
        var x = (int)Math.Clamp(Math.Floor(imageRect.X), 0, (int)imagePixelSize.Width - 1);
        var y = (int)Math.Clamp(Math.Floor(imageRect.Y), 0, (int)imagePixelSize.Height - 1);
        var maxW = (int)imagePixelSize.Width - x;
        var maxH = (int)imagePixelSize.Height - y;
        var w = (int)Math.Clamp(Math.Ceiling(imageRect.Width), 1, maxW);
        var h = (int)Math.Clamp(Math.Ceiling(imageRect.Height), 1, maxH);
        return new Rect(x, y, w, h);
    }
}
