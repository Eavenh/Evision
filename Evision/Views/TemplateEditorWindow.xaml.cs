using System.Windows;
using Evision.ViewModels;

namespace Evision.Views;

public partial class TemplateEditorWindow : Window
{
    public TemplateEditorWindow(TemplateEditorViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.RequestClose = OnRequestClose;
    }

    private void OnRequestClose(bool confirmed)
    {
        DialogResult = confirmed;
        Close();
    }
}
