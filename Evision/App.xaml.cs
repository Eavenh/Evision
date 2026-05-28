using System.IO;
using System.Windows;
using Evision.Logging;
using Evision.Services;
using Evision.ViewModels;
using Evision.Views;
using NLog;
using Prism.DryIoc;
using Prism.Ioc;

namespace Evision;

public partial class App : PrismApplication
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "nlog.config");
        LogManager.Setup().LoadConfigurationFromFile(configPath);
        base.OnStartup(e);
    }

    protected override Window CreateShell() => Container.Resolve<MainWindow>();

    protected override void OnInitialized()
    {
        LogServiceLocator.Current = Container.Resolve<ILogService>();
        base.OnInitialized();
        LogManager.GetCurrentClassLogger().Info("Evision 已启动");
    }

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterSingleton<ILogService, LogService>();
        containerRegistry.RegisterSingleton<ITemplateMatchingService, TemplateMatchingService>();
        containerRegistry.RegisterSingleton<IImageCropService, ImageCropService>();
        containerRegistry.RegisterSingleton<ITemplateEditorService, TemplateEditorService>();
        containerRegistry.Register<MainWindowViewModel>();
        containerRegistry.Register<TemplateEditorViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogManager.Shutdown();
        base.OnExit(e);
    }
}
