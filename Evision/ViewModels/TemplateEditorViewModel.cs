using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Evision.Helpers;
using Evision.Models;
using Evision.Services;
using Microsoft.Win32;
using Prism.Commands;
using Prism.Mvvm;

namespace Evision.ViewModels;

public sealed class TemplateEditorViewModel : BindableBase
{
    private const double MinSelectionSize = 8;

    private readonly IImageCropService _cropService;

    private string? _imagePath;
    private BitmapSource? _imageSource;
    private Rect _selectionRect = Rect.Empty;
    private string _hintText = "请加载图像，在图上按住左键拖动以框选模板区域。";

    public TemplateEditorViewModel(IImageCropService cropService)
    {
        _cropService = cropService;
        LoadImageCommand = new DelegateCommand(LoadImage);
        ConfirmCommand = new DelegateCommand(Confirm, CanConfirm)
            .ObservesProperty(() => SelectionRect)
            .ObservesProperty(() => ImageSource);
        CancelCommand = new DelegateCommand(Cancel);
    }

    public TemplateEditorResult? Result { get; private set; }

    public Action<bool>? RequestClose { get; set; }

    public string? ImagePath
    {
        get => _imagePath;
        private set => SetProperty(ref _imagePath, value);
    }

    public BitmapSource? ImageSource
    {
        get => _imageSource;
        private set => SetProperty(ref _imageSource, value);
    }

    public Rect SelectionRect
    {
        get => _selectionRect;
        set
        {
            if (SetProperty(ref _selectionRect, value))
                UpdateHint();
        }
    }

    public string HintText
    {
        get => _hintText;
        private set => SetProperty(ref _hintText, value);
    }

    public DelegateCommand LoadImageCommand { get; }

    public DelegateCommand ConfirmCommand { get; }

    public DelegateCommand CancelCommand { get; }

    public void Prepare(string? initialImagePath)
    {
        Result = null;
        SelectionRect = Rect.Empty;

        if (!string.IsNullOrWhiteSpace(initialImagePath) && File.Exists(initialImagePath))
            SetImage(initialImagePath);
        else
        {
            ImagePath = null;
            ImageSource = null;
            UpdateHint();
        }
    }

    private void LoadImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择要框选的图像",
            Filter = "图像文件|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|所有文件|*.*"
        };

        if (dialog.ShowDialog(Application.Current.MainWindow) != true)
            return;

        SetImage(dialog.FileName);
    }

    private void SetImage(string path)
    {
        ImagePath = path;
        ImageSource = ImageHelper.LoadFromFile(path);
        SelectionRect = Rect.Empty;
        UpdateHint();
    }

    private bool CanConfirm() =>
        ImageSource is not null
        && !string.IsNullOrWhiteSpace(ImagePath)
        && SelectionRect.Width >= MinSelectionSize
        && SelectionRect.Height >= MinSelectionSize;

    private void Confirm()
    {
        if (!CanConfirm())
            return;

        try
        {
            var pixelRect = new OpenCvSharp.Rect(
                (int)SelectionRect.X,
                (int)SelectionRect.Y,
                (int)SelectionRect.Width,
                (int)SelectionRect.Height);

            var templatePath = _cropService.CropToTempFile(ImagePath!, pixelRect);
            var preview = ImageHelper.LoadFromFile(templatePath);

            Result = new TemplateEditorResult
            {
                TemplateImagePath = templatePath,
                TemplatePreview = preview!,
                SourceRegion = SelectionRect,
                SourceImagePath = ImagePath!
            };

            RequestClose?.Invoke(true);
        }
        catch (Exception ex)
        {
            HintText = $"保存模板失败: {ex.Message}";
        }
    }

    private void Cancel() => RequestClose?.Invoke(false);

    private void UpdateHint()
    {
        if (ImageSource is null)
        {
            HintText = "请加载图像，在图上按住左键拖动以框选模板区域。";
            return;
        }

        if (SelectionRect.Width < MinSelectionSize || SelectionRect.Height < MinSelectionSize)
        {
            HintText = "在图像上拖动鼠标框选模板区域（绿色矩形）。";
            return;
        }

        HintText =
            $"已选区域: X={(int)SelectionRect.X}, Y={(int)SelectionRect.Y}, " +
            $"宽={(int)SelectionRect.Width}, 高={(int)SelectionRect.Height}";
    }
}
