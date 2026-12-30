using Soundboard.App.Services;
using Soundboard.Core;

namespace Soundboard.App.ViewModels;

/// <summary>Windows the model needs to open. The main window implements them.</summary>
internal interface IDialogs
{
    string? PickFolder(string? current);
    IReadOnlyList<string> PickSounds();
    bool ConfirmDelete(string name, bool permanently);

    /// <summary>Returns the path of the saved clip, or null if cancelled.</summary>
    string? Trim(SoundItem item, AudioClip clip);

    /// <summary>Returns false if cancelled. A null shortcut removes the existing one.</summary>
    bool PickShortcut(ShortcutViewModel model, out Shortcut? shortcut);

    void ShowSettings();
    void ShowGuide();

    /// <summary>Scrolls the list to a sound and gives it the focus.</summary>
    void Reveal(SoundItem item);
}
