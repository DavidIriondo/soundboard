using System.Windows.Input;
using Soundboard.App.Localization;
using Soundboard.App.Services;

namespace Soundboard.App.ViewModels;

/// <summary>One of the suggested shortcuts. If another sound uses it, it is shown but cannot be chosen.</summary>
internal sealed record SuggestedShortcut(string Label, string? UsedBy, ICommand Choose)
{
    public bool IsFree => UsedBy == null;
}

/// <summary>Choice of a sound's shortcut: one of the suggested ones or any other combination.</summary>
internal sealed class ShortcutViewModel : Observable
{
    private static Localizer L => Localizer.Instance;

    private readonly Func<Shortcut, string?> _usedBy;
    private readonly Func<Shortcut, bool> _isFree;
    private Shortcut? _shortcut;
    private string? _error;

    /// <param name="usedBy">Name of the other sound that has a shortcut, or null.</param>
    /// <param name="isFree">Says whether no other program has that shortcut.</param>
    public ShortcutViewModel(string soundName, Shortcut? current, Func<Shortcut, string?> usedBy, Func<Shortcut, bool> isFree)
    {
        SoundName = soundName;
        HasCurrent = current != null;
        (_shortcut, _usedBy, _isFree) = (current, usedBy, isFree);
        Suggested = [.. Shortcut.Suggested.Select(s => new SuggestedShortcut(s.ToText(L),
            usedBy(s) is { } other ? L.Format("ShortcutTakenBySound", s.ToText(L), other) : null, new Command(() => Try(s))))];
    }

    public string SoundName { get; }
    public bool HasCurrent { get; }
    public IReadOnlyList<SuggestedShortcut> Suggested { get; }

    /// <summary>The last valid one chosen.</summary>
    public Shortcut? Shortcut => _shortcut;

    public string Text => _shortcut?.ToText(L) ?? "";
    public bool CanSave => _shortcut != null && _error == null;

    public string? Error => _error;

    public void Try(Shortcut shortcut)
    {
        var problem = shortcut.Check();
        string? other = null;
        if (problem == ShortcutProblem.None && (other = _usedBy(shortcut)) != null) problem = ShortcutProblem.TakenBySound;
        if (problem == ShortcutProblem.None && !_isFree(shortcut)) problem = ShortcutProblem.TakenByProgram;

        string text = shortcut.ToText(L);
        _error = problem switch
        {
            ShortcutProblem.None => null,
            ShortcutProblem.NeedsModifier => L["ShortcutNeedsModifier"],
            ShortcutProblem.Typing => L.Format("ShortcutTyping", text),
            ShortcutProblem.Reserved => L.Format("ShortcutReserved", text),
            ShortcutProblem.TakenBySound => L.Format("ShortcutTakenBySound", text, other!),
            _ => L.Format("ShortcutTakenByProgram", text)
        };
        // What was pressed is shown even if it is not valid, so that the reason makes sense.
        _shortcut = shortcut;
        Notify(null);
    }
}
