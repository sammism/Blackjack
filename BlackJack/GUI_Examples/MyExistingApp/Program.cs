using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using CounterDemo;
using System;

namespace MyExistingProject;

class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Run original main, but give GUI the original thread.
        new Thread(ActualMain) { IsBackground = true }.Start();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static void ActualMain()
    {
        string? input = Console.ReadLine();
        while(input != "quit" && input != null)
        {
            Console.WriteLine($"Hello {input}!");
            // Grab the UI thread and post the action to it.
            Dispatcher.UIThread.Post(() => MainWindow.Instance?.AddLine($"Hello {input}!"));
            input = Console.ReadLine();
        }
        // Grab UI thread and cleanly close it too.
        Dispatcher.UIThread.Post(() => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown());
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}