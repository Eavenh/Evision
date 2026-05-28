using OpenCvSharp;

namespace Evision.Models;

public sealed class TemplateMatchResult : IDisposable
{
    public required IReadOnlyList<MatchItem> Matches { get; init; }

    public required int TemplateWidth { get; init; }

    public required int TemplateHeight { get; init; }

    public required Mat AnnotatedImage { get; init; }

    public MatchItem? BestMatch => Matches.Count > 0 ? Matches[0] : null;

    public void Dispose() => AnnotatedImage.Dispose();
}
