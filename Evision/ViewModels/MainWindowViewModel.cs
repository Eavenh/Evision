using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Evision.Helpers;
using Evision.Models;
using Evision.Services;
using Microsoft.Win32;
using NLog;
using OpenCvSharp;
using Prism.Commands;
using Prism.Mvvm;

namespace Evision.ViewModels;

public sealed class MainWindowViewModel : BindableBase
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

    private readonly ITemplateMatchingService _matchingService;
    private readonly ITemplateEditorService _templateEditorService;
    private readonly ILogService _logService;

    private string? _sourceImagePath;
    private string? _templateImagePath;
    private BitmapSource? _sourcePreview;
    private BitmapSource? _templatePreview;
    private BitmapSource? _resultPreview;
    private TemplateMatchModes _selectedMethod = TemplateMatchModes.CCoeffNormed;
    private double _threshold = 0.8;
    private int _maxMatchCount = 32;

    public MainWindowViewModel(
        ITemplateMatchingService matchingService,
        ITemplateEditorService templateEditorService,
        ILogService logService)
    {
        _matchingService = matchingService;
        _templateEditorService = templateEditorService;
        _logService = logService;

        LoadSourceCommand = new DelegateCommand(LoadSource);
        LoadTemplateCommand = new DelegateCommand(LoadTemplate);
        DrawTemplateCommand = new DelegateCommand(DrawTemplate);
        ClearLogCommand = new DelegateCommand(ClearLog);
        MatchCommand = new DelegateCommand(ExecuteMatch, CanExecuteMatch)
            .ObservesProperty(() => SourceImagePath)
            .ObservesProperty(() => TemplateImagePath);

        Logger.Info("请加载源图像与模板图像。");
    }

    public ObservableCollection<LogEntry> LogEntries => _logService.Entries;

    public string? SourceImagePath
    {
        get => _sourceImagePath;
        set => SetProperty(ref _sourceImagePath, value);
    }

    public string? TemplateImagePath
    {
        get => _templateImagePath;
        set => SetProperty(ref _templateImagePath, value);
    }

    public BitmapSource? SourcePreview
    {
        get => _sourcePreview;
        set => SetProperty(ref _sourcePreview, value);
    }

    public BitmapSource? TemplatePreview
    {
        get => _templatePreview;
        set => SetProperty(ref _templatePreview, value);
    }

    public BitmapSource? ResultPreview
    {
        get => _resultPreview;
        set => SetProperty(ref _resultPreview, value);
    }

    public TemplateMatchModes SelectedMethod
    {
        get => _selectedMethod;
        set => SetProperty(ref _selectedMethod, value);
    }

    public double Threshold
    {
        get => _threshold;
        set => SetProperty(ref _threshold, value);
    }

    public int MaxMatchCount
    {
        get => _maxMatchCount;
        set => SetProperty(ref _maxMatchCount, Math.Clamp(value, 1, 200));
    }

    public Array MatchMethods => Enum.GetValues(typeof(TemplateMatchModes));

    public DelegateCommand LoadSourceCommand { get; }

    public DelegateCommand LoadTemplateCommand { get; }

    public DelegateCommand DrawTemplateCommand { get; }

    public DelegateCommand ClearLogCommand { get; }

    public DelegateCommand MatchCommand { get; }

    private bool CanExecuteMatch() =>
        !string.IsNullOrWhiteSpace(SourceImagePath)
        && !string.IsNullOrWhiteSpace(TemplateImagePath)
        && File.Exists(SourceImagePath)
        && File.Exists(TemplateImagePath);

    private void LoadSource()
    {
        var path = PickImageFile("选择源图像");
        if (path is null)
            return;

        SourceImagePath = path;
        SourcePreview = ImageHelper.LoadFromFile(path);
        ResultPreview = null;
        Logger.Info($"已加载源图像: {Path.GetFileName(path)}");
    }

    private void LoadTemplate()
    {
        var path = PickImageFile("选择模板图像");
        if (path is null)
            return;

        ApplyTemplate(path, ImageHelper.LoadFromFile(path));
        Logger.Info($"已加载模板: {Path.GetFileName(path)}");
    }

    private void DrawTemplate()
    {
        var result = _templateEditorService.ShowDialog(SourceImagePath);
        if (result is null)
            return;

        ApplyTemplate(result.TemplateImagePath, result.TemplatePreview);
        Logger.Info(
            $"已从图像框选模板 {(int)result.SourceRegion.Width}×{(int)result.SourceRegion.Height}，" +
            $"区域 ({(int)result.SourceRegion.X}, {(int)result.SourceRegion.Y})");
    }

    private void ApplyTemplate(string path, BitmapSource? preview)
    {
        TemplateImagePath = path;
        TemplatePreview = preview;
        ResultPreview = null;
    }

    private void ExecuteMatch()
    {
        if (!CanExecuteMatch())
            return;

        try
        {
            Logger.Info($"开始匹配，方法={SelectedMethod}，阈值={Threshold:F2}，最多 {MaxMatchCount} 个");

            using var result = _matchingService.Match(
                SourceImagePath!,
                TemplateImagePath!,
                SelectedMethod,
                Threshold,
                MaxMatchCount);

            ResultPreview = ImageHelper.MatToBitmapSource(result.AnnotatedImage);

            if (result.Matches.Count == 0)
            {
                Logger.Warn($"未找到得分满足阈值 {Threshold:F2} 的匹配，可降低阈值后重试。");
                return;
            }

            Logger.Info(
                $"匹配完成：共 {result.Matches.Count} 个，模板 {result.TemplateWidth}×{result.TemplateHeight}");

            foreach (var match in result.Matches)
            {
                Logger.Info(
                    $"  #{match.Index}  位置 ({match.Location.X}, {match.Location.Y})  得分 {match.Score:F4}");
            }
        }
        catch (Exception ex)
        {
            ResultPreview = null;
            Logger.Error(ex, "模板匹配失败");
        }
    }

    private void ClearLog()
    {
        _logService.Clear();
        Logger.Info("日志已清空");
    }

    private static string? PickImageFile(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = "图像文件|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|所有文件|*.*"
        };

        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }
}
