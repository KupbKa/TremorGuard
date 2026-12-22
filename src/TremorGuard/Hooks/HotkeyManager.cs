using System;
using System.Windows;
using System.Windows.Interop;

namespace TremorGuard.Hooks
{
    public sealed class HotkeyManager : IDisposable
    {
        private const int ToggleHotkeyId = 0x1001;
        private const uint VkP = 0x50;

        private HwndSource _source;
        private IntPtr _hwnd;
        private bool _registered;

        public event Action ToggleRequested;

        public void Register(Window window)
        {
            if (_registered) return;

            var helper = new WindowInteropHelper(window);
            _hwnd = helper.EnsureHandle();
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(WndProc);

            _registered = NativeMethods.RegisterHotKey(
                _hwnd,
                ToggleHotkeyId,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                VkP);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == ToggleHotkeyId)
            {
                ToggleRequested?.Invoke();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            if (_registered && _hwnd != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(_hwnd, ToggleHotkeyId);
                _registered = false;
            }

            _source?.RemoveHook(WndProc);
            _source = null;
        }
    }
}
