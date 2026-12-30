using System.ComponentModel;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.ViewModels;

internal sealed record DeviceChoice(string Id, string Name, string Label)
{
    public override string ToString() => Label;
}

internal sealed record LanguageChoice(AppLanguage Language, string Label)
{
    public override string ToString() => Label;
}

internal sealed record ThemeChoice(AppTheme Theme, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Los cambios se aplican y se guardan al momento.</summary>
internal sealed class SettingsViewModel : Observable, IDisposable
{
    private static Localizer L => Localizer.Instance;

    private readonly MainViewModel _main;
    private IReadOnlyList<AudioDevice> _inputs = [], _outputs = [];

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        ReadDevices();
        main.PropertyChanged += OnMainChanged;
    }

    private AppSettings Settings => _main.Settings;

    // El lado de grabación del cable no se ofrece como micrófono: se realimentaría.
    public IReadOnlyList<DeviceChoice> Mics => Choices(_inputs.Where(d => !d.IsVirtualCable), Settings.Mic);
    public IReadOnlyList<DeviceChoice> Cables => Choices(_outputs.Where(d => d.Id != Settings.Headphones?.Id), Settings.Cable);
    public IReadOnlyList<DeviceChoice> HeadphonesList => Choices(_outputs.Where(d => d.Id != Settings.Cable?.Id), Settings.Headphones);

    public DeviceChoice? Mic
    {
        get => Selected(Mics, Settings.Mic);
        set => Choose(value, Settings.Mic, d => Settings.Mic = d);
    }

    public DeviceChoice? Cable
    {
        get => Selected(Cables, Settings.Cable);
        set => Choose(value, Settings.Cable, d => Settings.Cable = d);
    }

    public DeviceChoice? Headphones
    {
        get => Selected(HeadphonesList, Settings.Headphones);
        set => Choose(value, Settings.Headphones, d => Settings.Headphones = d);
    }

    public string? MicProblem => _main.ProblemText(DeviceRole.Mic);
    public string? CableProblem => _main.ProblemText(DeviceRole.Cable);
    public string? HeadphonesProblem => _main.ProblemText(DeviceRole.Headphones);

    public string Folder => Settings.LibraryFolder ?? L["NoFolder"];

    public void ChangeFolder()
    {
        _main.ChooseFolder();
        Notify(nameof(Folder));
    }

    public bool IsNormalProtection
    {
        get => !Settings.HighProtection;
        set => SetProtection(!value);
    }

    public bool IsHighProtection
    {
        get => Settings.HighProtection;
        set => SetProtection(value);
    }

    public string NormalLabel => L.Format("ProtectionNormal", AppSettings.NormalBufferMs);
    public string HighLabel => L.Format("ProtectionHigh", AppSettings.HighBufferMs);

    // Cada idioma se muestra con su propio nombre, para reconocerlo aunque no se entienda el actual.
    public IReadOnlyList<LanguageChoice> Languages =>
        [new(AppLanguage.System, L["LanguageSystem"]), new(AppLanguage.Spanish, "Español"), new(AppLanguage.English, "English")];

    public LanguageChoice? Language
    {
        get => Languages.First(l => l.Language == Settings.Language);
        set
        {
            if (value != null && value.Language != Settings.Language) _main.SetLanguage(value.Language);
        }
    }

    public IReadOnlyList<ThemeChoice> Themes =>
        [new(AppTheme.System, L["LanguageSystem"]), new(AppTheme.Light, L["ThemeLight"]), new(AppTheme.Dark, L["ThemeDark"])];

    public ThemeChoice? Theme
    {
        get => Themes.First(t => t.Theme == Settings.Theme);
        set
        {
            if (value != null && value.Theme != Settings.Theme) _main.SetTheme(value.Theme);
        }
    }

    public string VersionText => L.Format("Version", Updates.CurrentVersion);

    public void ReadDevices()
    {
        _inputs = AudioDevices.Inputs();
        _outputs = AudioDevices.Outputs();
        Notify(null);
    }

    public void Dispose() => _main.PropertyChanged -= OnMainChanged;

    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        // CableText cambia cuando lo hace cualquier dispositivo; sin nombre, cuando cambia el idioma.
        if (e.PropertyName is nameof(MainViewModel.CableText) or null) ReadDevices();
    }

    private void SetProtection(bool high)
    {
        if (high == Settings.HighProtection) return;
        Settings.HighProtection = high;
        Notify(nameof(IsNormalProtection));
        Notify(nameof(IsHighProtection));
        _ = _main.ApplyDevicesAsync();
    }

    private void Choose(DeviceChoice? choice, SavedDevice? current, Action<SavedDevice> store)
    {
        // WPF pone null un instante al renovar la lista; no es una elección.
        if (choice == null || choice.Id == current?.Id) return;
        store(new SavedDevice(choice.Id, choice.Name));
        Notify(null);
        _ = _main.ApplyDevicesAsync();
    }

    private static IReadOnlyList<DeviceChoice> Choices(IEnumerable<AudioDevice> devices, SavedDevice? saved)
    {
        var list = devices.Select(d => new DeviceChoice(d.Id, d.Name, d.Name)).ToList();
        if (saved != null && list.All(d => d.Id != saved.Id))
            list.Insert(0, new DeviceChoice(saved.Id, saved.Name, L.Format("Disconnected", saved.Name)));
        return list;
    }

    private static DeviceChoice? Selected(IReadOnlyList<DeviceChoice> list, SavedDevice? saved) => list.FirstOrDefault(d => d.Id == saved?.Id);
}
