using System.IO;
using System.Windows.Threading;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.Core;

namespace Soundboard.App.ViewModels;

/// <summary>Trims a sound by time. What is heard here never reaches the others.</summary>
internal sealed class TrimViewModel : Observable, IDisposable
{
    /// <summary>The shortest clip that can be marked, in seconds. Times go in steps of a tenth.</summary>
    public const double MinLength = 0.1;

    private static Localizer L => Localizer.Instance;

    private readonly SoundboardEngine _engine;
    private readonly SoundLibrary _library;
    private readonly AudioClip _clip;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private double _start, _end, _position = -1;
    private string _name;
    private string? _error;
    private bool _isListening, _isSaving;

    public TrimViewModel(SoundboardEngine engine, SoundLibrary library, AudioClip clip, string name, bool canListen)
    {
        _engine = engine;
        _library = library;
        _clip = clip;
        SoundName = name;
        CanListen = canListen;
        // Rounded down, so as not to go past the end of the sound.
        Duration = Math.Max(MinLength, Math.Floor(clip.Duration.TotalSeconds * 10 + 1e-6) / 10);
        _end = Duration;
        _name = library.FreeName(L.Format("DefaultClipName", name));
        _timer.Tick += (_, _) => FollowSound();
    }

    public string SoundName { get; }
    public bool CanListen { get; }
    public double Duration { get; }

    public double Start
    {
        get => _start;
        set => Change(ref _start, value, 0, _end - MinLength, nameof(Start), nameof(StartText));
    }

    public double End
    {
        get => _end;
        set => Change(ref _end, value, _start + MinLength, Duration, nameof(End), nameof(EndText));
    }

    /// <summary>A time that cannot be understood is discarded and the previous one is shown again.</summary>
    public string StartText
    {
        get => Text(_start);
        set
        {
            if (TimeText.Parse(value) is { } time) Start = time.TotalSeconds;
            Notify(nameof(StartText));
        }
    }

    public string EndText
    {
        get => Text(_end);
        set
        {
            if (TimeText.Parse(value) is { } time) End = time.TotalSeconds;
            Notify(nameof(EndText));
        }
    }

    public string LengthText => L.Format("ClipLength", _end - _start < 60
        ? L.Format("SecondsUnit", (_end - _start).ToString("0.0", L.Culture))
        : Text(_end - _start));

    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, value)) Error = null;
        }
    }

    public string? Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    public bool IsListening
    {
        get => _isListening;
        private set
        {
            if (Set(ref _isListening, value)) Notify(nameof(ListenText));
        }
    }

    public string ListenText => L[IsListening ? "Stop" : "Listen"];

    /// <summary>Second of the original sound being listened to; negative when stopped.</summary>
    public double Position
    {
        get => _position;
        private set => Set(ref _position, value);
    }

    public void ToggleListening()
    {
        if (IsListening)
        {
            StopListening();
            return;
        }
        _engine.PlayPrivately(Selected());
        IsListening = true;
        _timer.Start();
    }

    public void StopListening()
    {
        _timer.Stop();
        if (!IsListening) return;
        _engine.StopSound();
        IsListening = false;
        Position = -1;
    }

    /// <summary>Returns the path of the clip, or null if it was not saved and <see cref="Error"/> says why.</summary>
    public async Task<string?> SaveAsync()
    {
        if (_isSaving) return null;
        _isSaving = true;
        StopListening();
        try
        {
            string name = Name;
            var problem = _library.Check(name);
            if (problem != NameProblem.None)
            {
                Error = L[problem switch
                {
                    NameProblem.Empty => "NameEmpty",
                    NameProblem.InvalidCharacters => "NameInvalid",
                    NameProblem.Reserved => "NameReserved",
                    _ => "NameTaken"
                }];
                return null;
            }
            return await Task.Run(() => _library.SaveClip(Selected(), name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Error = L["SaveFailed"];
            return null;
        }
        finally
        {
            _isSaving = false;
        }
    }

    public void Dispose() => StopListening();

    // With the end untouched, the whole sound is kept, not just up to the last tenth.
    private AudioClip Selected() =>
        _clip.Slice(TimeSpan.FromSeconds(_start), _end >= Duration ? _clip.Duration : TimeSpan.FromSeconds(_end));

    private void FollowSound()
    {
        var status = _engine.GetStatus();
        if (status.IsPlaying) Position = _start + status.Position.TotalSeconds;
        else StopListening();
    }

    private void Change(ref double field, double value, double min, double max, string property, string text)
    {
        value = Math.Round(Math.Clamp(value, min, Math.Max(min, max)), 1);
        if (Set(ref field, value, property))
        {
            StopListening();
            Notify(nameof(LengthText));
        }
        Notify(text);
    }

    private static string Text(double seconds) => TimeText.Precise(TimeSpan.FromSeconds(seconds), L.Culture);
}
