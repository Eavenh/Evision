using Evision.Models;
using OpenCvSharp;

namespace Evision.Services;

public interface ITemplateMatchingService
{
    TemplateMatchResult Match(
        string sourceImagePath,
        string templateImagePath,
        TemplateMatchModes method,
        double threshold,
        int maxMatches = 32);
}
