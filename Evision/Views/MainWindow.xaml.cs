using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Evision.ViewModels;

namespace Evision.Views;

public partial class MainWindow : Window
{
    private bool _scrollScheduled;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.LogEntries.CollectionChanged += OnLogEntriesChanged;
    }

    private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Add || e.NewItems is null || e.NewItems.Count == 0)
            return;

        if (_scrollScheduled)
            return;

        _scrollScheduled = true;
        Dispatcher.BeginInvoke(ScrollLogToEnd, DispatcherPriority.ContextIdle);
    }

    private void ScrollLogToEnd()
    {
        _scrollScheduled = false;

        if (LogListBox.Items.Count == 0)
            return;

        LogListBox.ScrollIntoView(LogListBox.Items[^1]);
    }
}
