using System.IO;
using OpenCvSharp;

namespace Evision.Services;

public sealed class ImageCropService : IImageCropService
{
    private static readonly string TemplateFolder =
        Path.Combine(Path.GetTempPath(), "Evision", "templates");

    public string CropToTempFile(string sourceImagePath, Rect region)
    {
        using var source = Cv2.ImRead(sourceImagePath, ImreadModes.Color);
        if (source.Empty())
            throw new InvalidOperationException($"无法读取图像: {sourceImagePath}");

        var roi = region.Intersect(new Rect(0, 0, source.Width, source.Height));
        if (roi.Width <= 0 || roi.Height <= 0)
            throw new InvalidOperationException("选区无效。");

        using var cropped = new Mat(source, roi);
        Directory.CreateDirectory(TemplateFolder);
        var path = Path.Combine(TemplateFolder, $"template_{Guid.NewGuid():N}.png");
        if (!Cv2.ImWrite(path, cropped))
            throw new InvalidOperationException("保存模板图像失败。");

        return path;
    }
}
