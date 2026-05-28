using OpenCvSharp;

namespace Evision.Models;

public sealed class MatchItem
{
    public required int Index { get; init; }

    public required Point Location { get; init; }

    public required double Score { get; init; }
}
