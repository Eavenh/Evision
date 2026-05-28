using System.Windows;
using Evision.Models;
using Evision.ViewModels;
using Evision.Views;
using Prism.Ioc;

namespace Evision.Services;

public sealed class TemplateEditorService : ITemplateEditorService
{
    private readonly IContainerProvider _containerProvider;

    public TemplateEditorService(IContainerProvider containerProvider)
    {
        _containerProvider = containerProvider;
    }

    public TemplateEditorResult? ShowDialog(string? initialImagePath = null)
    {
        var viewModel = _containerProvider.Resolve<TemplateEditorViewModel>();
        viewModel.Prepare(initialImagePath);

        var window = new TemplateEditorWindow(viewModel)
        {
            Owner = Application.Current.MainWindow
        };

        return window.ShowDialog() == true ? viewModel.Result : null;
    }
}
