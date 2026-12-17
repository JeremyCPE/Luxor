using System.Threading.Tasks;
using Avalonia.ReactiveUI;
using Luxor.ViewModels;
using ReactiveUI;

namespace Luxor.Views;

public partial class MainWindow : ReactiveWindow<MainViewModel>
{
    public MainWindow()
    {
        InitializeComponent();
        this.WhenActivated(action => action(ViewModel!.ShowDialog.RegisterHandler(ShowSettingsAsync)));
    }

    private async Task ShowSettingsAsync(IInteractionContext<SettingsViewModel, SettingsViewModel?> interaction)
    {
        var dialog = new Settings { DataContext = interaction.Input };
        interaction.SetOutput(await dialog.ShowDialog<SettingsViewModel?>(this));
    }
}
