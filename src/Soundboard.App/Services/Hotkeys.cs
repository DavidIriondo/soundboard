using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace Soundboard.App.Services;

/// <summary>Atajos que funcionan aunque la aplicación no esté delante.</summary>
internal interface IHotkeys : IDisposable
{
    event Action<Shortcut>? Pressed;

    /// <summary>Sustituye los atajos activos y devuelve los que ya tiene otro programa.</summary>
    IReadOnlyList<Shortcut> Use(IEnumerable<Shortcut> shortcuts);

    /// <summary>Dice si ningún otro programa lo tiene.</summary>
    bool IsFree(Shortcut shortcut);
}

/// <summary>
/// Usa el registro de atajos de Windows, que no lee el teclado ni toca el juego. A cambio,
/// la combinación deja de llegar a los demás programas mientras esté registrada.
/// </summary>
internal sealed class WindowsHotkeys : IHotkeys
{
    private const int WmHotkey = 0x0312;
    private const uint NoRepeat = 0x4000;
    private const int ProbeId = 0xBFFF;
    private static readonly nint MessageOnly = -3;

    private readonly HwndSource _window = new(new HwndSourceParameters("Soundboard.Hotkeys") { ParentWindow = MessageOnly });
    private readonly List<Shortcut> _active = [];

    public WindowsHotkeys() => _window.AddHook(OnMessage);

    public event Action<Shortcut>? Pressed;

    public IReadOnlyList<Shortcut> Use(IEnumerable<Shortcut> shortcuts)
    {
        for (int i = 0; i < _active.Count; i++) UnregisterHotKey(_window.Handle, i);
        _active.Clear();
        var taken = new List<Shortcut>();
        foreach (var shortcut in shortcuts)
        {
            if (Register(_active.Count, shortcut)) _active.Add(shortcut);
            else taken.Add(shortcut);
        }
        return taken;
    }

    public bool IsFree(Shortcut shortcut)
    {
        if (_active.Contains(shortcut)) return true;
        if (!Register(ProbeId, shortcut)) return false;
        UnregisterHotKey(_window.Handle, ProbeId);
        return true;
    }

    public void Dispose()
    {
        Use([]);
        _window.Dispose();
    }

    private bool Register(int id, Shortcut shortcut) =>
        RegisterHotKey(_window.Handle, id, (uint)shortcut.Modifiers | NoRepeat, (uint)KeyInterop.VirtualKeyFromKey(shortcut.Key));

    private nint OnMessage(nint window, int message, nint id, nint data, ref bool handled)
    {
        if (message != WmHotkey) return 0;
        handled = true;
        if (id >= 0 && id < _active.Count) Pressed?.Invoke(_active[(int)id]);
        return 0;
    }

    // Los valores de ModifierKeys coinciden con los MOD_ de Windows.
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, int id);
}
