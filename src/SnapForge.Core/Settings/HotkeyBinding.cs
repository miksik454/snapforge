using SnapForge.Core.Capture;

namespace SnapForge.Core.Settings;

/// <summary>
/// A user-configurable keyboard shortcut bound to a capture mode.
/// </summary>
/// <param name="Mode">Which capture this hotkey triggers.</param>
/// <param name="Modifiers">Modifier key flags (matches WinAPI MOD_* values).</param>
/// <param name="VirtualKey">Virtual-key code of the main key (matches WinAPI VK_* values).</param>
/// <param name="Display">Friendly display string, e.g. <c>"Ctrl+PrintScreen"</c>.</param>
public sealed record HotkeyBinding(
    CaptureMode Mode,
    HotkeyModifiers Modifiers,
    uint VirtualKey,
    string Display);

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
    NoRepeat = 0x4000,
}
