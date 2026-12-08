using System.Windows.Input;
using System.Windows.Interop;
using Solstice.Core.Services;
using Solstice.Platform.Native;

namespace Solstice.Platform;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x5015;
    private HwndSource? _source;
    private bool _registered;

    public event Action? HotkeyPressed;

    public bool Register(string hotkeyString)
    {
        Unregister();

        try
        {
            if (_source is null)
            {
                var p = new HwndSourceParameters("SolsticeHotkeyHost")
                {
                    Width = 0,
                    Height = 0,
                    WindowStyle = 0
                };
                _source = new HwndSource(p);
                _source.AddHook(WndProc);
            }

            if (!TryParseHotkey(hotkeyString, out uint modifiers, out uint vk))
                return false;

            _registered = Win32Native.RegisterHotKey(_source.Handle, HotkeyId, modifiers | Win32Native.MOD_NOREPEAT, vk);
            if (!_registered)
                AppLogger.Warn($"Could not register global hotkey '{hotkeyString}' (may be in use by another app).");
            return _registered;
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to register hotkey '{hotkeyString}'", ex);
            return false;
        }
    }

    public void Unregister()
    {
        if (_registered && _source is not null)
        {
            Win32Native.UnregisterHotKey(_source.Handle, HotkeyId);
            _registered = false;
        }
    }

    private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == Win32Native.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke();
            handled = true;
        }
        return nint.Zero;
    }

    public static bool TryParseHotkey(string input, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var parts = input.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    modifiers |= Win32Native.MOD_CONTROL;
                    break;
                case "SHIFT":
                    modifiers |= Win32Native.MOD_SHIFT;
                    break;
                case "ALT":
                    modifiers |= Win32Native.MOD_ALT;
                    break;
                case "WIN":
                case "WINDOWS":
                    modifiers |= Win32Native.MOD_WIN;
                    break;
                default:
                    if (Enum.TryParse<Key>(part, ignoreCase: true, out var key))
                    {
                        vk = (uint)KeyInterop.VirtualKeyFromKey(key);
                    }
                    break;
            }
        }
        return vk != 0;
    }

    public void Dispose()
    {
        Unregister();
        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
    }
}
