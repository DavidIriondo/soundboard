using Soundboard.App.Services;
using Soundboard.Core;

namespace Soundboard.App.ViewModels;

/// <summary>Ventanas que el modelo necesita abrir. Las implementa la ventana principal.</summary>
internal interface IDialogs
{
    string? PickFolder(string? current);
    IReadOnlyList<string> PickSounds();
    bool ConfirmDelete(string name, bool permanently);

    /// <summary>Devuelve la ruta del recorte guardado, o null si se ha cancelado.</summary>
    string? Trim(SoundItem item, AudioClip clip);

    /// <summary>Devuelve false si se ha cancelado. Un atajo null quita el que había.</summary>
    bool PickShortcut(ShortcutViewModel model, out Shortcut? shortcut);

    void ShowSettings();
    void ShowGuide();

    /// <summary>Desplaza la lista hasta un sonido y le da el foco.</summary>
    void Reveal(SoundItem item);
}
