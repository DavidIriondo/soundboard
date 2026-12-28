using System.IO;
using System.Windows.Threading;
using Soundboard.App.Localization;
using Soundboard.App.Services;
using Soundboard.Core;

namespace Soundboard.App.ViewModels;

/// <summary>Recorte de un sonido por tiempos. Lo que se escucha aquí nunca llega a los demás.</summary>
internal sealed class TrimViewModel : Observable, IDisposable
{
    /// <summary>El clip más corto que se puede marcar, en segundos. Los tiempos van de décima en décima.</summary>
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
        // Hacia abajo, para no pasarse del final del sonido.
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

    /// <summary>Un tiempo que no se entiende se descarta y vuelve a verse el anterior.</summary>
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

    /// <summary>Segundo del sonido original por el que va la escucha; negativo si está parada.</summary>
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

    /// <summary>Devuelve la ruta del clip, o null si no se ha guardado y <see cref="Error"/> dice por qué.</summary>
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

    // Con el final sin tocar se conserva el sonido entero, no solo hasta la última décima.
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
