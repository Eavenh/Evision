using System.Windows;
using System.Windows.Media.Imaging;

namespace Evision.Models;

public sealed class TemplateEditorResult
{
    public required string TemplateImagePath { get; init; }

    public required BitmapSource TemplatePreview { get; init; }

    public required Rect SourceRegion { get; init; }
    public required string SourceImagePath { get; init; }
}
