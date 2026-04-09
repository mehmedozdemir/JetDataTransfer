using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace JetDataTransfer.UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private int _defaultBatchSize = 10_000;
    [ObservableProperty] private int _logRetentionDays = 30;
    [ObservableProperty] private string _theme = "Dark";
    [ObservableProperty] private string _statusMessage = string.Empty;

    public IEnumerable<string> Themes { get; } = new[] { "Dark", "Light" };

    [RelayCommand]
    public void Save()
    {
        // In a full implementation, persist to user settings file
        StatusMessage = "Settings saved.";
    }

    partial void OnThemeChanged(string value)
    {
        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(
            value == "Dark" ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light);
    }
}
