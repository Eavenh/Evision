using Evision.Models;
using OpenCvSharp;

namespace Evision.Services;

public sealed class TemplateMatchingService : ITemplateMatchingService
{
    private static readonly Scalar[] AnnotationColors =
    [
        Scalar.FromRgb(0, 255, 0),
        Scalar.FromRgb(255, 128, 0),
        Scalar.FromRgb(0, 200, 255),
        Scalar.FromRgb(255, 0, 255),
        Scalar.FromRgb(255, 255, 0),
        Scalar.FromRgb(128, 255, 128)
    ];

    public TemplateMatchResult Match(
        string sourceImagePath,
        string templateImagePath,
        TemplateMatchModes method,
        double threshold,
        int maxMatches = 32)
    {
        if (maxMatches < 1)
            throw new ArgumentOutOfRangeException(nameof(maxMatches), "至少查找 1 个匹配。");

        using var source = Cv2.ImRead(sourceImagePath, ImreadModes.Color);
        using var template = Cv2.ImRead(templateImagePath, ImreadModes.Color);

        if (source.Empty())
            throw new InvalidOperationException($"无法读取源图像: {sourceImagePath}");

        if (template.Empty())
            throw new InvalidOperationException($"无法读取模板图像: {templateImagePath}");

        if (template.Width > source.Width || template.Height > source.Height)
            throw new InvalidOperationException("模板尺寸不能大于源图像。");

        using var result = new Mat();
        Cv2.MatchTemplate(source, template, result, method);

        var matches = FindMatches(result, template.Size(), method, threshold, maxMatches);

        var annotated = source.Clone();
        DrawMatches(annotated, matches, template.Width, template.Height);

        return new TemplateMatchResult
        {
            Matches = matches,
            TemplateWidth = template.Width,
            TemplateHeight = template.Height,
            AnnotatedImage = annotated
        };
    }

    private static List<MatchItem> FindMatches(
        Mat result,
        Size templateSize,
        TemplateMatchModes method,
        double threshold,
        int maxMatches)
    {
        var isMinBetter = method is TemplateMatchModes.SqDiff or TemplateMatchModes.SqDiffNormed;
        using var mask = new Mat(result.Rows, result.Cols, MatType.CV_8UC1, Scalar.All(255));
        var matches = new List<MatchItem>();

        for (var i = 0; i < maxMatches; i++)
        {
            Cv2.MinMaxLoc(result, out var minVal, out var maxVal, out var minLoc, out var maxLoc, mask);
            var score = isMinBetter ? minVal : maxVal;
            var location = isMinBetter ? minLoc : maxLoc;

            if (!PassesThreshold(score, method, threshold))
                break;

            matches.Add(new MatchItem
            {
                Index = i + 1,
                Location = location,
                Score = score
            });

            var suppress = new Rect(location, templateSize)
                .Intersect(new Rect(0, 0, result.Cols, result.Rows));
            if (suppress.Width > 0 && suppress.Height > 0)
                Cv2.Rectangle(mask, suppress, Scalar.All(0), -1);
        }

        return matches;
    }

    private static void DrawMatches(Mat image, IReadOnlyList<MatchItem> matches, int templateWidth, int templateHeight)
    {
        foreach (var match in matches)
        {
            var color = AnnotationColors[(match.Index - 1) % AnnotationColors.Length];
            var rect = new Rect(match.Location, new Size(templateWidth, templateHeight));
            Cv2.Rectangle(image, rect, color, 2);
            Cv2.PutText(
                image,
                $"#{match.Index} {match.Score:F3}",
                new Point(match.Location.X, Math.Max(0, match.Location.Y - 6)),
                HersheyFonts.HersheySimplex,
                0.55,
                color,
                2);
        }
    }

    private static bool PassesThreshold(double score, TemplateMatchModes method, double threshold)
    {
        return method is TemplateMatchModes.SqDiff or TemplateMatchModes.SqDiffNormed
            ? score <= threshold
            : score >= threshold;
    }
}
