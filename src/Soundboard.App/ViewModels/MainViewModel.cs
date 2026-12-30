using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using System.Windows.Threading;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.App.Themes;
using Soundboard.Core;
using Soundboard.Windows;

namespace Soundboard.App.ViewModels;

/// <summary>A notice with a button to solve it.</summary>
internal sealed record Notice(string Text, string ActionText, ICommand Action);

/// <summary>Why no sound is shown.</summary>
internal enum EmptyReason { FirstRun, FolderMissing, NoSounds, NoMatch }

internal sealed class MainViewModel : Observable, IDisposable
{
    private const string CableDownloadPage = "https://vb-audio.com/Cable/";
    private const float AudibleLevel = 0.01f;

    private static Localizer L => Localizer.Instance;

    private readonly SettingsStore _store;
    private readonly AudioSession _session;
    private readonly IHotkeys _hotkeys;
    private IReadOnlyList<Shortcut> _blockedShortcuts = [];
    private readonly Updates _updates = new();
    private string? _newVersion;
    private bool _isUpdating;
    private readonly ClipCache _cache = new();
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _tick, _save, _rescan, _status, _folderCheck;
    private readonly List<SoundItem> _all = [];
    private FileSystemWatcher? _watcher;
    private SoundLibrary? _library;
    private IDialogs? _dialogs;
    private SoundItem? _current;
    private TimeSpan _currentDuration;
    private int _playRequest, _scanRequest;
    private long _lastVoice;
    private string _search = "";
    private bool _folderMissing;
    private EngineStatus? _engine;
    private double _level;
    private string? _message;

    public MainViewModel(AppPaths paths, AppSettings settings, SettingsStore store, IHotkeys hotkeys)
    {
        Settings = settings;
        _store = store;
        _hotkeys = hotkeys;
        hotkeys.Pressed += OnShortcut;
        settings.LibraryFolder ??= paths.CreateDefaultLibrary();
        _session = new AudioSession(settings);
        ApplyVolumes();

        _tick = Timer(50, OnTick);
        _save = Timer(500, Save, once: true);
        _rescan = Timer(300, () => _ = RefreshAsync(), once: true);
        _status = Timer(6000, () => Message = null, once: true);
        _folderCheck = Timer(2000, () =>
        {
            if (_library?.Exists == _folderMissing) OpenLibrary();
        });

        StopCommand = new Command(Stop);
        AddCommand = new Command(() => _ = AddAsync());
        MuteCommand = new Command(() => IsMicMuted = !IsMicMuted);
        SettingsCommand = new Command(() => _dialogs?.ShowSettings());
        GuideCommand = new Command(() => _dialogs?.ShowGuide());
        EmptyCommand = new Command(OnEmptyAction);
        DismissCommand = new Command(() => Message = null);

        _session.Changed += () => _dispatcher.BeginInvoke(() =>
        {
            _save.Start();
            UpdateDevices();
        });
        L.PropertyChanged += OnLanguageChanged;
    }

    public AppSettings Settings { get; }
    public SoundboardEngine Engine => _session.Engine;
    public SoundLibrary? Library => _library;

    public ObservableCollection<SoundItem> Favorites { get; } = [];
    public ObservableCollection<SoundItem> Sounds { get; } = [];
    public ObservableCollection<Notice> Notices { get; } = [];

    public ICommand StopCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand MuteCommand { get; }
    public ICommand SettingsCommand { get; }
    public ICommand GuideCommand { get; }
    public ICommand EmptyCommand { get; }
    public ICommand DismissCommand { get; }

    public void Start(IDialogs dialogs)
    {
        _dialogs = dialogs;
        OpenLibrary();
        _tick.Start();
        _folderCheck.Start();
        _ = _session.ApplyAsync();
        _ = CheckForUpdatesAsync();
    }

    private async Task CheckForUpdatesAsync()
    {
        _newVersion = await _updates.CheckAsync();
        if (_newVersion != null) UpdateNotices();
    }

    private async Task UpdateAsync()
    {
        if (_isUpdating) return;
        _isUpdating = true;
        Announce(L["Updating"]);
        // Closing normally saves the settings; then the update is installed and the app opens again.
        if (await _updates.PrepareAsync()) System.Windows.Application.Current.Shutdown();
        else Announce(L["UpdateFailed"]);
        _isUpdating = false;
    }

    public void Dispose()
    {
        L.PropertyChanged -= OnLanguageChanged;
        foreach (var timer in new[] { _tick, _save, _rescan, _status, _folderCheck }) timer.Stop();
        _hotkeys.Dispose();
        _watcher?.Dispose();
        _session.Dispose();
        Save();
    }

    // ---- Library ----

    public string Search
    {
        get => _search;
        set
        {
            if (Set(ref _search, value)) ShowSounds();
        }
    }

    public bool HasLibrary => _all.Count > 0;
    public bool HasMatches => Sounds.Count > 0;
    public bool ShowFavorites => Favorites.Count > 0 || Search.Trim() == "";
    public bool ShowFavoritesHint => Favorites.Count == 0;
    public bool CanAdd => _library != null && !_folderMissing;

    public string EmptyTitle => L[Empty switch
    {
        EmptyReason.FirstRun => "FirstRunTitle",
        EmptyReason.FolderMissing => "FolderMissingTitle",
        EmptyReason.NoSounds => "EmptyTitle",
        _ => "NoMatchTitle"
    }];

    public string EmptyText => Empty switch
    {
        EmptyReason.FirstRun => L["FirstRunText"],
        EmptyReason.FolderMissing => L.Format("FolderMissingText", Settings.LibraryFolder!),
        EmptyReason.NoSounds => L["EmptyText"],
        _ => L["NoMatchText"]
    };

    public string EmptyAction => L[Empty switch
    {
        EmptyReason.NoSounds => "AddSounds",
        EmptyReason.NoMatch => "ClearSearch",
        _ => "ChooseFolder"
    }];

    private EmptyReason Empty => _library == null ? EmptyReason.FirstRun
        : _folderMissing ? EmptyReason.FolderMissing
        : _all.Count == 0 ? EmptyReason.NoSounds
        : EmptyReason.NoMatch;

    private void OnEmptyAction()
    {
        switch (Empty)
        {
            case EmptyReason.NoSounds: _ = AddAsync(); break;
            case EmptyReason.NoMatch: Search = ""; break;
            default: ChooseFolder(); break;
        }
    }

    public void ChooseFolder()
    {
        if (_dialogs?.PickFolder(Settings.LibraryFolder) is not { } folder) return;
        Settings.LibraryFolder = folder;
        _save.Start();
        Stop();
        OpenLibrary();
    }

    private void OpenLibrary()
    {
        _watcher?.Dispose();
        _watcher = null;
        _library = Settings.LibraryFolder is { } folder ? new SoundLibrary(folder) : null;
        _folderMissing = _library is { Exists: false };
        if (_library != null && !_folderMissing)
        {
            _watcher = new FileSystemWatcher(_library.Folder) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite };
            void Later() => _dispatcher.BeginInvoke(() =>
            {
                _rescan.Stop();
                _rescan.Start();
            });
            _watcher.Created += (_, _) => Later();
            _watcher.Deleted += (_, _) => Later();
            _watcher.Renamed += (_, _) => Later();
            _watcher.Error += (_, _) => Later();
            _watcher.EnableRaisingEvents = true;
        }
        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        int request = ++_scanRequest;
        var library = _library;
        IReadOnlyList<string> paths;
        try
        {
            paths = library == null ? [] : await Task.Run(library.List);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            paths = [];
        }
        if (request != _scanRequest) return;

        var known = _all.ToDictionary(i => i.Path, StringComparer.OrdinalIgnoreCase);
        _all.Clear();
        _all.AddRange(paths.Select(p => known.GetValueOrDefault(p) ?? new SoundItem(p, Settings.Favorites.Contains(p), Settings.Shortcuts.GetValueOrDefault(p), this)));
        _all.Sort((a, b) => string.Compare(a.Name, b.Name, L.Culture, System.Globalization.CompareOptions.IgnoreCase));
        if (_current != null && !_all.Contains(_current)) Stop();
        ShowSounds();
        ActivateShortcuts();

        foreach (var item in _all.Where(i => i.Duration == null).ToList())
        {
            try
            {
                item.Duration = await Task.Run(() => SoundFile.ReadDuration(item.Path));
            }
            catch (SoundFileException)
            {
                // It stays without a duration; if the user tries to play it, the reason is explained.
            }
            if (request != _scanRequest) return;
        }
    }

    private void ShowSounds()
    {
        string query = Search.Trim();
        var compare = L.Culture.CompareInfo;
        const System.Globalization.CompareOptions loose =
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;
        var found = _all.Where(i => query == "" || compare.IndexOf(i.Name, query, loose) >= 0).ToList();
        Sync(Sounds, found);
        Sync(Favorites, found.Where(i => i.IsFavorite).ToList());
        foreach (string name in new[] { nameof(HasLibrary), nameof(HasMatches), nameof(ShowFavorites), nameof(ShowFavoritesHint),
                     nameof(CanAdd), nameof(EmptyTitle), nameof(EmptyText), nameof(EmptyAction) }) Notify(name);
    }

    /// <summary>Changes only what is needed, so that the list keeps its focus and position.</summary>
    private static void Sync(ObservableCollection<SoundItem> shown, List<SoundItem> wanted)
    {
        var keep = wanted.ToHashSet();
        for (int i = shown.Count - 1; i >= 0; i--)
            if (!keep.Contains(shown[i])) shown.RemoveAt(i);
        for (int i = 0; i < wanted.Count; i++)
        {
            if (i < shown.Count && shown[i] == wanted[i]) continue;
            int from = shown.IndexOf(wanted[i]);
            if (from >= 0) shown.Move(from, i);
            else shown.Insert(i, wanted[i]);
        }
    }

    public void ToggleFavorite(SoundItem item)
    {
        item.IsFavorite = !item.IsFavorite;
        if (item.IsFavorite) Settings.Favorites.Add(item.Path);
        else Settings.Favorites.Remove(item.Path);
        _save.Start();
        ShowSounds();
    }

    // ---- Keyboard shortcuts ----

    public void EditShortcut(SoundItem item)
    {
        if (_dialogs == null) return;
        // None can be active while choosing: pressing it would play the sound instead of reaching the window.
        _hotkeys.Use([]);
        var model = new ShortcutViewModel(item.Name, item.Shortcut,
            s => s == Shortcut.Stop ? L["Stop"] : _all.FirstOrDefault(i => i != item && i.Shortcut == s)?.Name, _hotkeys.IsFree);
        if (_dialogs.PickShortcut(model, out var shortcut))
        {
            // It may still belong to a sound that is no longer in the folder.
            foreach (string path in Settings.Shortcuts.Where(p => p.Value == shortcut).Select(p => p.Key).ToList())
                Settings.Shortcuts.Remove(path);
            item.Shortcut = shortcut;
            if (shortcut == null) Settings.Shortcuts.Remove(item.Path);
            else Settings.Shortcuts[item.Path] = shortcut;
            _save.Start();
        }
        ActivateShortcuts();
    }

    private void ActivateShortcuts()
    {
        _blockedShortcuts = _hotkeys.Use(_all.Select(i => i.Shortcut).OfType<Shortcut>().Prepend(Shortcut.Stop).Distinct());
        UpdateNotices();
    }

    private void OnShortcut(Shortcut shortcut)
    {
        if (shortcut == Shortcut.Stop) Stop();
        else if (_all.FirstOrDefault(i => i.Shortcut == shortcut) is { } item) Toggle(item);
    }

    // ---- Add, delete and trim ----

    private async Task AddAsync()
    {
        if (_library is not { } library || _dialogs == null) return;
        var files = _dialogs.PickSounds();
        if (files.Count == 0) return;

        var added = new List<string>();
        var failed = new List<string>();
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            try
            {
                added.Add(await Task.Run(() => library.Import(file)));
            }
            catch (SoundFileException e)
            {
                failed.Add(Explain(e, name));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                failed.Add(L.Format("ReasonCopy", name));
            }
        }

        if (added.Count > 0)
        {
            Search = "";
            await RevealAsync(added[0]);
        }
        var parts = new List<string>();
        if (added.Count > 0) parts.Add(L.Count("Added", added.Count, Path.GetFileNameWithoutExtension(added[0])));
        if (failed.Count > 0) parts.Add(L.Format("AddFailed", string.Join(", ", failed)));
        Announce(string.Join(" ", parts));
    }

    public async void Delete(SoundItem item)
    {
        if (_library is not { } library || _dialogs?.ConfirmDelete(item.Name, !library.HasRecycleBin) != true) return;
        if (item == _current) Stop();
        int index = Sounds.IndexOf(item);
        try
        {
            bool recycled = library.HasRecycleBin;
            await Task.Run(() => library.Delete(item.Path));
            Settings.Favorites.Remove(item.Path);
            Settings.Shortcuts.Remove(item.Path);
            _save.Start();
            _all.Remove(item);
            ShowSounds();
            ActivateShortcuts();
            if (Sounds.Count > 0) _dialogs.Reveal(Sounds[Math.Clamp(index, 0, Sounds.Count - 1)]);
            Announce(L.Format(recycled ? "Deleted" : "DeletedForever", item.Name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            Announce(L.Format("DeleteFailed", item.Name));
        }
    }

    public async void Trim(SoundItem item)
    {
        Stop();
        try
        {
            var clip = await Task.Run(() => _cache.Load(item.Path));
            // A shortcut would cut off private listening to send another sound to the others.
            _hotkeys.Use([]);
            string? result = _dialogs?.Trim(item, clip);
            ActivateShortcuts();
            if (result is not { } saved) return;
            Search = "";
            await RevealAsync(saved);
            Announce(L.Format("ClipSaved", Path.GetFileNameWithoutExtension(saved)));
        }
        catch (Exception e) when (e is SoundFileException or IOException or UnauthorizedAccessException)
        {
            Announce(L.Format("TrimFailed", Explain(e, item.Name)));
        }
    }

    private async Task RevealAsync(string path)
    {
        // Without waiting for the durations, which are read later.
        _ = RefreshAsync();
        for (int i = 0; i < 40; i++)
        {
            if (Sounds.FirstOrDefault(s => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase)) is { } item)
            {
                _dialogs?.Reveal(item);
                return;
            }
            await Task.Delay(50);
        }
    }

    private static string Explain(Exception error, string name) => L.Format((error as SoundFileException)?.Error switch
    {
        SoundFileError.UnsupportedFormat => "ReasonUnsupported",
        SoundFileError.NotFound => "ReasonNotFound",
        SoundFileError.Empty => "ReasonEmpty",
        SoundFileError.TooLong => "ReasonTooLong",
        _ => error is FileNotFoundException or DirectoryNotFoundException ? "ReasonNotFound" : "ReasonUnreadable"
    }, name);

    // ---- Playback ----

    public bool IsPlaying => _current != null;
    public string NowPlaying => _current?.Name ?? L["NothingPlaying"];
    public double Progress => _current != null && _currentDuration > TimeSpan.Zero && _engine is { } e ? Math.Min(1, e.Position / _currentDuration) : 0;
    public string PositionText => TimeText.Short(_current?.State == SoundState.Playing && _engine is { } e ? e.Position : TimeSpan.Zero);
    public string DurationText => TimeText.Short(_current != null ? _currentDuration : TimeSpan.Zero);

    public async void Toggle(SoundItem item)
    {
        if (item == _current)
        {
            Stop();
            return;
        }

        int request = ++_playRequest;
        if (_current != null) _current.State = SoundState.Idle;
        _current = item;
        _currentDuration = item.Duration ?? TimeSpan.Zero;
        item.State = SoundState.Loading;
        NotifyPlayer();
        try
        {
            var clip = await Task.Run(() => _cache.Load(item.Path));
            // It may have been stopped or replaced by another while loading.
            if (request != _playRequest) return;
            _currentDuration = clip.Duration;
            Engine.Play(clip);
            _engine = Engine.GetStatus();
            item.State = SoundState.Playing;
        }
        catch (Exception e) when (e is SoundFileException or IOException or UnauthorizedAccessException)
        {
            if (request != _playRequest) return;
            Stop();
            Announce(L.Format("PlayFailed", Explain(e, item.Name)));
        }
        NotifyPlayer();
    }

    public void Stop()
    {
        _playRequest++;
        Engine.StopSound();
        if (_current == null) return;
        _current.State = SoundState.Idle;
        _current = null;
        NotifyPlayer();
    }

    private void NotifyPlayer()
    {
        Notify(nameof(IsPlaying));
        Notify(nameof(NowPlaying));
        Notify(nameof(DurationText));
        Notify(nameof(PositionText));
        Notify(nameof(Progress));
    }

    private void OnTick()
    {
        var status = _engine = Engine.GetStatus();
        if (_current is { State: SoundState.Playing } && !status.IsPlaying) Stop();
        if (_current != null)
        {
            Notify(nameof(PositionText));
            Notify(nameof(Progress));
        }

        // Rises instantly and falls slowly, so that it can be read.
        Level = Math.Max(Math.Sqrt(status.CablePeak), Level * 0.8);
        if (status.MicPeak > AudibleLevel) _lastVoice = Environment.TickCount64;
        Notify(nameof(SignalText));
    }

    // ---- Volumes ----

    public double MicVolume
    {
        get => Settings.MicVolume;
        set => SetVolume(value, Settings.MicVolume, v => Settings.MicVolume = v, nameof(MicVolume), nameof(MicVolumeText));
    }

    public double CableVolume
    {
        get => Settings.CableVolume;
        set => SetVolume(value, Settings.CableVolume, v => Settings.CableVolume = v, nameof(CableVolume), nameof(CableVolumeText));
    }

    public double HeadphonesVolume
    {
        get => Settings.HeadphonesVolume;
        set => SetVolume(value, Settings.HeadphonesVolume, v => Settings.HeadphonesVolume = v, nameof(HeadphonesVolume), nameof(HeadphonesVolumeText));
    }

    public bool IsMicMuted
    {
        get => Settings.MicMuted;
        set
        {
            Settings.MicMuted = value;
            ApplyVolumes();
            _save.Start();
            Notify(nameof(IsMicMuted));
            Notify(nameof(MicVolumeText));
            Notify(nameof(MuteLabel));
        }
    }

    public string MicVolumeText => IsMicMuted ? L["Muted"] : L.Format("Percent", Settings.MicVolume);
    public string CableVolumeText => L.Format("Percent", Settings.CableVolume);
    public string HeadphonesVolumeText => L.Format("Percent", Settings.HeadphonesVolume);
    public string MuteLabel => L[IsMicMuted ? "UnmuteVoice" : "MuteVoice"];

    public double Level
    {
        get => _level;
        private set => Set(ref _level, value);
    }

    public string SignalText =>
        _session[DeviceRole.Cable].Problem != DeviceProblem.None ? L["SignalNone"]
        : _current?.State == SoundState.Playing && Settings.CableVolume > 0 ? L["SignalSound"]
        : Environment.TickCount64 - _lastVoice < 1000 ? L["SignalVoice"]
        : L["SignalNone"];

    private void SetVolume(double value, int old, Action<int> store, string property, string text)
    {
        int percent = (int)Math.Round(Math.Clamp(value, 0, 200));
        if (percent == old) return;
        store(percent);
        ApplyVolumes();
        _save.Stop();
        _save.Start();
        Notify(property);
        Notify(text);
    }

    private void ApplyVolumes()
    {
        Engine.MicVolume = Settings.MicMuted ? 0 : Settings.MicVolume / 100f;
        Engine.CableVolume = Settings.CableVolume / 100f;
        Engine.HeadphonesVolume = Settings.HeadphonesVolume / 100f;
    }

    // ---- Devices ----

    public string CableText => DeviceText(DeviceRole.Cable);
    public string HeadphonesText => DeviceText(DeviceRole.Headphones);
    public bool HasHeadphones => _session[DeviceRole.Headphones].Problem == DeviceProblem.None;

    public Task ApplyDevicesAsync()
    {
        _save.Start();
        return _session.ApplyAsync();
    }

    private string DeviceText(DeviceRole role) => _session[role] switch
    {
        { Problem: DeviceProblem.None, Name: { } name } => L.Format("Through", name),
        { Problem: DeviceProblem.None } => "",
        _ => L["NoDevice"]
    };

    /// <summary>What is wrong with a device and what stops working, or null if it is fine.</summary>
    public string? ProblemText(DeviceRole role)
    {
        var (name, problem) = _session[role];
        return problem switch
        {
            DeviceProblem.NotFound => L[role switch { DeviceRole.Mic => "MicNone", DeviceRole.Cable => "CableNone", _ => "HeadphonesNone" }],
            DeviceProblem.Disconnected => L.Format(role switch { DeviceRole.Mic => "MicLost", DeviceRole.Cable => "CableLost", _ => "HeadphonesLost" }, name!),
            DeviceProblem.Blocked => L.Format(role == DeviceRole.Mic ? "MicBlocked" : "OutputBlocked", name!),
            _ => null
        };
    }

    private void UpdateNotices()
    {
        Notices.Clear();
        foreach (var role in new[] { DeviceRole.Cable, DeviceRole.Mic, DeviceRole.Headphones })
        {
            if (ProblemText(role) is not { } text) continue;
            Notices.Add(role == DeviceRole.Cable && _session[role].Problem == DeviceProblem.NotFound
                ? new Notice(text, L["GetCable"], new Command(() =>
                    Process.Start(new ProcessStartInfo(CableDownloadPage) { UseShellExecute = true })?.Dispose()))
                : new Notice(text, L["ChooseAnother"], SettingsCommand));
        }
        if (_newVersion != null)
            Notices.Add(new Notice(L.Format("UpdateAvailable", _newVersion), L["Update"], new Command(() => _ = UpdateAsync())));
        if (_blockedShortcuts.Contains(Shortcut.Stop))
            Notices.Add(new Notice(L.Format("StopShortcutBlocked", Shortcut.Stop.ToText(L)), L["Retry"], new Command(ActivateShortcuts)));
        foreach (var item in _all.Where(i => i.Shortcut != null && _blockedShortcuts.Contains(i.Shortcut)))
            Notices.Add(new Notice(L.Format("ShortcutBlocked", item.ShortcutText, item.Name), L["ChooseAnother"], item.ShortcutCommand));
    }

    private void UpdateDevices()
    {
        UpdateNotices();
        Notify(nameof(CableText));
        Notify(nameof(HeadphonesText));
        Notify(nameof(HasHeadphones));
    }

    // ---- Messages, language and saving ----

    /// <summary>Result of the last action; it disappears by itself.</summary>
    public string? Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    private void Announce(string text)
    {
        Message = null;
        Message = text;
        _status.Stop();
        _status.Start();
    }

    public void SetTheme(AppTheme theme)
    {
        Settings.Theme = theme;
        ThemeManager.Set(System.Windows.Application.Current, theme);
        _save.Start();
    }

    public void SetLanguage(AppLanguage language)
    {
        Settings.Language = language;
        L.SetLanguage(language);
        _save.Start();
    }

    private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Localizer.Culture)) return;
        Message = null;
        foreach (var item in _all) item.RefreshTexts();
        UpdateDevices();
        Notify(null);
    }

    private void Save()
    {
        try
        {
            _store.Save(Settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // No space or no permission: it is tried again on the next change and on closing.
        }
    }

    private static DispatcherTimer Timer(int milliseconds, Action action, bool once = false)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            if (once) timer.Stop();
            action();
        };
        return timer;
    }
}
