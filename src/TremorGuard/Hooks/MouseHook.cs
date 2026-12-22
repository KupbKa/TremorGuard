using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TremorGuard.Hooks
{
    public enum MouseButtonType
    {
        Left,
        Right,
        Middle,
        XButton
    }

    public sealed class MouseHook : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private readonly NativeMethods.LowLevelProc _proc;

        public Func<int, int, (int x, int y, bool suppressOriginal)> OnMouseMove;
        public Func<MouseButtonType, bool, bool> OnMouseButton;
        public Func<int, bool> OnMouseWheel;

        public MouseHook()
        {
            _proc = HookCallback;
        }

        public void Install()
        {
            if (_hookId != IntPtr.Zero) return;

            using var curProcess = Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule;
            var hModule = NativeMethods.GetModuleHandle(curModule?.ModuleName);
            _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _proc, hModule, 0);
        }

        public void Uninstall()
        {
            if (_hookId == IntPtr.Zero) return;
            NativeMethods.UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var info = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

                // Пропускаем синтетические события (включая наш SetCursorPos), чтобы не зациклиться
                if ((info.flags & NativeMethods.LLMHF_INJECTED) != 0)
                {
                    return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_MOUSEMOVE)
                {
                    var handler = OnMouseMove;
                    if (handler != null)
                    {
                        var (newX, newY, suppress) = handler(info.pt.x, info.pt.y);
                        if (suppress)
                        {
                            NativeMethods.SetCursorPos(newX, newY);
                            return (IntPtr)1;
                        }
                    }
                }
                else if (msg == NativeMethods.WM_MOUSEWHEEL)
                {
                    var handler = OnMouseWheel;
                    int delta = (short)(info.mouseData >> 16);
                    if (handler != null && handler(delta))
                    {
                        return (IntPtr)1;
                    }
                }
                else if (TryParseButton(msg, out var button, out bool isDown))
                {
                    var handler = OnMouseButton;
                    if (handler != null && handler(button, isDown))
                    {
                        return (IntPtr)1;
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private static bool TryParseButton(int msg, out MouseButtonType button, out bool isDown)
        {
            switch (msg)
            {
                case NativeMethods.WM_LBUTTONDOWN:
                    button = MouseButtonType.Left; isDown = true; return true;
                case NativeMethods.WM_LBUTTONUP:
                    button = MouseButtonType.Left; isDown = false; return true;
                case NativeMethods.WM_RBUTTONDOWN:
                    button = MouseButtonType.Right; isDown = true; return true;
                case NativeMethods.WM_RBUTTONUP:
                    button = MouseButtonType.Right; isDown = false; return true;
                case NativeMethods.WM_MBUTTONDOWN:
                    button = MouseButtonType.Middle; isDown = true; return true;
                case NativeMethods.WM_MBUTTONUP:
                    button = MouseButtonType.Middle; isDown = false; return true;
                case NativeMethods.WM_XBUTTONDOWN:
                    button = MouseButtonType.XButton; isDown = true; return true;
                case NativeMethods.WM_XBUTTONUP:
                    button = MouseButtonType.XButton; isDown = false; return true;
                default:
                    button = default; isDown = false; return false;
            }
        }

        public void Dispose()
        {
            Uninstall();
        }
    }
}
