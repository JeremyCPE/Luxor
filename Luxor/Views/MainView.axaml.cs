using System;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Luxor.Views;

public partial class MainView : UserControl
{
    private readonly DispatcherTimer _clock;

    public MainView()
    {
        InitializeComponent();

        _clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clock.Tick += (_, _) => ShowTime();
        _clock.Start();
        ShowTime();
    }

    private void ShowTime() => TimeTextBlock.Text = DateTime.Now.ToString("HH:mm:ss");
}
