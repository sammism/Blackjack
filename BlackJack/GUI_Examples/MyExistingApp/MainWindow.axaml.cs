using System.Xml;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace CounterDemo;

public partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;
    }

    public void AddLine(string line)
    {
        Output.Items.Add(line);
        Output.ScrollIntoView(Output.Items.Count-1);
    }
}