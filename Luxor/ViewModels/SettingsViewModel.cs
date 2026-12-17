using System.Windows.Input;
using Luxor.Settings;
using ReactiveUI;

namespace Luxor.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    private bool _runAtStart;
    private bool _isSaved;

    public SettingsViewModel(IStartupServices startupServices)
    {
        _runAtStart = startupServices.IsEnabled;
        SaveChangesCommand = ReactiveCommand.Create(() =>
        {
            startupServices.SetEnabled(RunAtStart);
            IsSaved = true;
        });
    }

    public ICommand SaveChangesCommand { get; }

    public bool RunAtStart
    {
        get => _runAtStart;
        set
        {
            this.RaiseAndSetIfChanged(ref _runAtStart, value);
            IsSaved = false;
        }
    }

    public bool IsSaved
    {
        get => _isSaved;
        private set => this.RaiseAndSetIfChanged(ref _isSaved, value);
    }
}
