using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.Logging;
using SnapForge.Core.Capture;
using SnapForge.Core.Settings;
using SnapForge.Interop;

namespace SnapForge.Hotkeys;

/// <summary>
/// Owns global hotkey registration via <c>RegisterHotKey</c>. Raises
/// <see cref="HotkeyPressed"/> on the WPF dispatcher thread when a hotkey fires.
/// </summary>
public sealed class HotkeyManager : IDisposable
{
    private readonly ILogger<HotkeyManager> _logger;
    private readonly List<Registration> _registrations = new();
    private HwndSource? _source;
    private IntPtr _windowHandle = IntPtr.Zero;
    private bool _disposed;

    public HotkeyManager(ILogger<HotkeyManager> logger)
    {
        _logger = logger;
    }

    /// <summary>Raised when a registered hotkey fires. The argument is the bound capture mode.</summary>
    public event EventHandler<CaptureMode>? HotkeyPressed;

    /// <summary>
    /// Creates a hidden message-only window to host the hotkey registration
    /// and updates the active set of bindings. Subsequent calls atomically
    /// re-register: existing hotkeys are unregistered first.
    /// </summary>
    public void Update(IEnumerable<HotkeyBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        EnsureWindow();
        UnregisterAll();

        int id = 1;
        foreach (var binding in bindings)
        {
            if (binding.VirtualKey == 0)
            {
                continue;
            }

            uint modifiers = (uint)binding.Modifiers | (uint)HotkeyModifiers.NoRepeat;
            if (NativeMethods.RegisterHotKey(_windowHandle, id, modifiers, binding.VirtualKey))
            {
                _registrations.Add(new Registration(id, binding));
                id++;
            }
            else
            {
                _logger.LogWarning(
                    "Failed to register hotkey {Display} ({Mode}); it may already be in use.",
                    binding.Display, binding.Mode);
            }
        }
    }

    private void EnsureWindow()
    {
        if (_source is not null)
        {
            return;
        }

        // A message-only window is the canonical host for global hotkeys.
        var parameters = new HwndSourceParameters("SnapForge.HotkeyHost")
        {
            Width = 0,
            Height = 0,
            ParentWindow = new IntPtr(-3), // HWND_MESSAGE
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
        _windowHandle = _source.Handle;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            var registration = _registrations.FirstOrDefault(r => r.Id == id);
            if (registration is not null)
            {
                handled = true;
                Application.Current?.Dispatcher.BeginInvoke(() =>
                    HotkeyPressed?.Invoke(this, registration.Binding.Mode));
            }
        }

        return IntPtr.Zero;
    }

    private void UnregisterAll()
    {
        foreach (var registration in _registrations)
        {
            NativeMethods.UnregisterHotKey(_windowHandle, registration.Id);
        }

        _registrations.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnregisterAll();

        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
    }

    private sealed record Registration(int Id, HotkeyBinding Binding);
}
