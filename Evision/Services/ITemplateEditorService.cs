using Evision.Models;

namespace Evision.Services;

public interface ITemplateEditorService
{
    TemplateEditorResult? ShowDialog(string? initialImagePath = null);
}
