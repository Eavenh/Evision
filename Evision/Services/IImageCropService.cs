using OpenCvSharp;

namespace Evision.Services;

public interface IImageCropService
{
    string CropToTempFile(string sourceImagePath, Rect region);
}
