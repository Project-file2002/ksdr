using System.Windows;
using System.Windows.Input;
using KSDR.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace KSDR;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        InitializeComponent();

        _vm = App.Services.GetRequiredService<MainViewModel>();
        DataContext = _vm;

        _vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.HasResult):
                PreviewPanel.Visibility = _vm.HasResult ? Visibility.Visible : Visibility.Collapsed;
                break;
            case nameof(MainViewModel.IsProcessing):
                ProcessingOverlay.Visibility = _vm.IsProcessing ? Visibility.Visible : Visibility.Hidden;
                break;
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0)
            {
                _vm.OnImageDropped(files[0]);
            }
        }
    }

    private void Window_PreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }
}
