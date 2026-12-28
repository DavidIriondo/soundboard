using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;
using Soundboard.App.Localization;

namespace Soundboard.App.Services;

/// <summary>Por qué no se puede usar una combinación.</summary>
internal enum ShortcutProblem { None, NeedsModifier, Typing, Reserved, TakenBySound, TakenByProgram }

/// <summary>Una combinación de teclas.</summary>
internal sealed record Shortcut(ModifierKeys Modifiers, Key Key)
{
    /// <summary>
    /// Las que se proponen: se pulsan con la mano izquierda sin soltar WASD. No llevan Ctrl+Alt
    /// porque en muchos teclados, como el español, equivale a AltGr y dejaría sin escribir «@» o «#».
    /// </summary>
    public static IReadOnlyList<Shortcut> Suggested { get; } =
        [.. new[] { Key.D1, Key.D2, Key.D3, Key.D4, Key.D5 }.Select(k => new Shortcut(ModifierKeys.Alt, k))];

    /// <summary>Para el sonido, sea cual sea. Es fijo y ningún sonido lo puede usar.</summary>
    public static Shortcut Stop { get; } = new(ModifierKeys.Alt, Key.D0);

    // Un atajo global deja de llegar a los demás programas: quitarles estos sería un estropicio.
    private static readonly HashSet<Shortcut> Protected =
    [
        .. new[] { Key.A, Key.C, Key.S, Key.V, Key.X, Key.Y, Key.Z }.Select(k => new Shortcut(ModifierKeys.Control, k)),
        new(ModifierKeys.Alt, Key.F4), new(ModifierKeys.Alt, Key.Tab), new(ModifierKeys.Alt, Key.Escape),
        new(ModifierKeys.Alt, Key.Space), new(ModifierKeys.Control, Key.Escape),
        new(ModifierKeys.Control | ModifierKeys.Shift, Key.Escape), new(ModifierKeys.Control | ModifierKeys.Alt, Key.Delete)
    ];

    public static bool IsModifier(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
        or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None;

    /// <summary>Comprueba la combinación en sí, sin mirar quién la usa.</summary>
    public ShortcutProblem Check()
    {
        // F12 la reserva Windows para los depuradores.
        if (Modifiers.HasFlag(ModifierKeys.Windows) || Key == Key.F12 || Protected.Contains(this)) return ShortcutProblem.Reserved;
        bool alone = Key is >= Key.F1 and <= Key.F24 or >= Key.NumPad0 and <= Key.Divide;
        if ((Modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == 0 && !alone) return ShortcutProblem.NeedsModifier;
        if (Modifiers.HasFlag(ModifierKeys.Control | ModifierKeys.Alt) && Typed(control: true, Modifiers.HasFlag(ModifierKeys.Shift)) != null)
            return ShortcutProblem.Typing;
        return ShortcutProblem.None;
    }

    public string ToText(Localizer texts)
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add(texts["KeyShift"]);
        parts.Add(Key switch
        {
            >= Key.D0 and <= Key.D9 => ((int)(Key - Key.D0)).ToString(),
            >= Key.NumPad0 and <= Key.NumPad9 => texts.Format("KeyNumpad", (int)(Key - Key.NumPad0)),
            Key.Add => texts.Format("KeyNumpad", "+"),
            Key.Subtract => texts.Format("KeyNumpad", "-"),
            Key.Multiply => texts.Format("KeyNumpad", "*"),
            Key.Divide => texts.Format("KeyNumpad", "/"),
            Key.Decimal => texts.Format("KeyNumpad", "."),
            >= Key.A and <= Key.Z or >= Key.F1 and <= Key.F24 => Key.ToString(),
            // Las demás dependen del teclado: Ñ, º, +...
            _ => Typed(control: false, shift: false)?.ToUpper(texts.Culture) is { } t && !string.IsNullOrWhiteSpace(t) ? t : Key.ToString()
        });
        return string.Join("+", parts);
    }

    /// <summary>Lo que escribe la tecla en el teclado actual, o null si nada. Con Ctrl equivale a AltGr.</summary>
    private string? Typed(bool control, bool shift)
    {
        const int VkShift = 0x10, VkControl = 0x11, VkAlt = 0x12;
        var state = new byte[256];
        if (control) state[VkControl] = state[VkAlt] = 0x80;
        if (shift) state[VkShift] = 0x80;
        var text = new StringBuilder(8);
        uint key = (uint)KeyInterop.VirtualKeyFromKey(Key);
        const uint keepKeyboardState = 4;
        int length = ToUnicodeEx(key, MapVirtualKey(key, 0), state, text, text.Capacity, keepKeyboardState, GetKeyboardLayout(0));
        // Negativo: es una tecla muerta, como «´» o «~».
        return length == 0 || length > 0 && char.IsControl(text[0]) ? null : text.ToString(0, Math.Max(1, length));
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint key, uint scanCode, byte[] state, [Out] StringBuilder text, int size, uint flags, nint layout);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint code, uint type);

    [DllImport("user32.dll")]
    private static extern nint GetKeyboardLayout(uint thread);
}
