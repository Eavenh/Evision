# Evision

基于 **WPF**、**Prism (DryIoc)** 与 **OpenCvSharp** 的模板匹配示例应用。

## 功能

- 加载源图像与模板图像
- 使用 OpenCV `cv::matchTemplate` 进行模板匹配
- 在结果图上标注最佳匹配位置与得分
- 支持多种匹配方法及阈值判定

## 运行

```bash
cd Evision
dotnet run
```

或在 Visual Studio 中打开 `Evision.sln` 后 F5 运行。

## 项目结构

```
Evision/
├── App.xaml                 # Prism 应用入口
├── Views/MainWindow.xaml    # 主界面
├── ViewModels/              # MVVM 视图模型
├── Services/                # 模板匹配服务 (OpenCV)
├── Models/                  # 匹配结果模型
└── Helpers/                 # 图像转换工具
```

## 匹配方法说明

| 方法 | 最佳匹配 | 阈值含义 |
|------|----------|----------|
| CCorrNormed / CCoeffNormed 等 | 得分越高越好 | 得分 ≥ 阈值 |
| SqDiff / SqDiffNormed | 得分越低越好 | 得分 ≤ 阈值 |

推荐默认使用 **CCoeffNormed**，阈值约 **0.8**。

## 依赖

- .NET 8 (Windows)
- Prism.DryIoc
- OpenCvSharp4 + runtime.win
