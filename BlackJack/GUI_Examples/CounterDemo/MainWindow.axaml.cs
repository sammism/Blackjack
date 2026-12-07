using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CounterDemo;

public partial class MainWindow : Window
{
    private const int MaxCount = 10;
    private int _count;

    public MainWindow()
    {
        InitializeComponent();
        UpdateUI();
    }

    private void IncrementClick(object? sender, RoutedEventArgs e)
    {
        _count++;
        UpdateUI();
    }

    private void ResetClick(object? sender, RoutedEventArgs e)
    {
        _count = 0;
        UpdateUI();
    }

    private void UpdateUI()
    {
        CountText.Text = $"Count: {_count}";
        IncrementButton.IsEnabled = _count < MaxCount;
        ResetButton.IsEnabled = _count > 0;
    }
}