using System.IO;
using System.Windows.Input;
using Soundboard.App.Localization;

namespace Soundboard.App.ViewModels;

internal enum SoundState { Idle, Loading, Playing }

/// <summary>Un sonido de la biblioteca. Si es favorito, el mismo objeto aparece en las dos secciones.</summary>
internal sealed class SoundItem : Observable
{
    private static Localizer L => Localizer.Instance;
    private TimeSpan? _duration;
    private bool _isFavorite;
    private SoundState _state;

    public SoundItem(string path, bool isFavorite, MainViewModel owner)
    {
        Path = path;
        Name = System.IO.Path.GetFileNameWithoutExtension(path);
        _isFavorite = isFavorite;
        ToggleCommand = new Command(() => owner.Toggle(this));
        FavoriteCommand = new Command(() => owner.ToggleFavorite(this));
        TrimCommand = new Command(() => owner.Trim(this));
        DeleteCommand = new Command(() => owner.Delete(this));
    }

    public string Path { get; }
    public string Name { get; }
    public ICommand ToggleCommand { get; }
    public ICommand FavoriteCommand { get; }
    public ICommand TrimCommand { get; }
    public ICommand DeleteCommand { get; }

    /// <summary>Null hasta que se ha podido leer.</summary>
    public TimeSpan? Duration
    {
        get => _duration;
        set
        {
            if (Set(ref _duration, value)) Notify(nameof(Detail));
        }
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (Set(ref _isFavorite, value)) Notify(null);
        }
    }

    public SoundState State
    {
        get => _state;
        set
        {
            if (Set(ref _state, value)) Notify(null);
        }
    }

    public bool IsActive => State != SoundState.Idle;

    public string Detail => State switch
    {
        SoundState.Loading => L["Loading"],
        SoundState.Playing => L["Playing"],
        _ => Duration is { } d ? TimeText.Short(d) : ""
    };

    public string ToggleLabel => L.Format(IsActive ? "StopSound" : "PlaySound", Name);
    public string FavoriteLabel => L[IsFavorite ? "RemoveFavorite" : "AddFavorite"];
    public string MoreLabel => L.Format("MoreOptionsFor", Name);

    public void RefreshTexts() => Notify(null);
}
