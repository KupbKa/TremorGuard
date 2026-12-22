using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TremorGuard.Hooks;

namespace TremorGuard.Services
{
    public sealed class ClickAssistService
    {
        private readonly object _lock = new object();

        public bool ClickLockEnabled { get; set; }
        public int ClickLockHoldMs { get; set; } = 600;

        public bool DwellClickEnabled { get; set; }
        public int DwellClickMs { get; set; } = 1000;
        public int DwellRadiusPx { get; set; } = 12;

        private bool _isPhysicalDown;
        private long _leftDownTicks;
        private bool _isLocked;

        private bool _hasDwellAnchor;
        private int _anchorX;
        private int _anchorY;
        private long _anchorTicks;
        private bool _dwellClickedAtSpot;

        public void ProcessMouseMove(int x, int y)
        {
            lock (_lock)
            {
                if (!DwellClickEnabled)
                {
                    _hasDwellAnchor = false;
                    return;
                }

                long now = Stopwatch.GetTimestamp();
                if (!_hasDwellAnchor)
                {
                    _anchorX = x;
                    _anchorY = y;
                    _anchorTicks = now;
                    _hasDwellAnchor = true;
                    _dwellClickedAtSpot = false;
                    return;
                }

                double dx = x - _anchorX;
                double dy = y - _anchorY;
                if (dx * dx + dy * dy > DwellRadiusPx * DwellRadiusPx)
                {
                    _anchorX = x;
                    _anchorY = y;
                    _anchorTicks = now;
                    _dwellClickedAtSpot = false;
                }
            }
        }

        public bool ShouldSuppressMouseButton(MouseButtonType button, bool isDown)
        {
            if (button != MouseButtonType.Left) return false;

            lock (_lock)
            {
                if (!ClickLockEnabled)
                {
                    if (_isLocked && !isDown)
                    {
                        _isLocked = false;
                    }
                    _isPhysicalDown = false;
                    return false;
                }

                long now = Stopwatch.GetTimestamp();

                if (_isLocked)
                {
                    if (isDown)
                    {
                        return true;
                    }

                    _isLocked = false;
                    _isPhysicalDown = false;
                    return false;
                }

                if (isDown)
                {
                    _isPhysicalDown = true;
                    _leftDownTicks = now;
                    return false;
                }

                if (_isPhysicalDown)
                {
                    double heldMs = (double)(now - _leftDownTicks) * 1000.0 / Stopwatch.Frequency;
                    _isPhysicalDown = false;
                    if (heldMs >= ClickLockHoldMs)
                    {
                        _isLocked = true;
                        return true;
                    }
                }

                return false;
            }
        }

        public bool TryGetDwellProgress(out int x, out int y, out double progress)
        {
            lock (_lock)
            {
                if (!DwellClickEnabled || !_hasDwellAnchor || _dwellClickedAtSpot || _isPhysicalDown || _isLocked || DwellClickMs <= 0)
                {
                    x = 0;
                    y = 0;
                    progress = 0;
                    return false;
                }

                double elapsedMs = (double)(Stopwatch.GetTimestamp() - _anchorTicks) * 1000.0 / Stopwatch.Frequency;
                if (elapsedMs < 80)
                {
                    x = 0;
                    y = 0;
                    progress = 0;
                    return false;
                }

                x = _anchorX;
                y = _anchorY;
                progress = Math.Max(0.0, Math.Min(1.0, elapsedMs / DwellClickMs));
                return true;
            }
        }

        public void Tick()
        {
            bool shouldClick = false;
            lock (_lock)
            {
                if (!DwellClickEnabled || !_hasDwellAnchor || _dwellClickedAtSpot || _isPhysicalDown || _isLocked)
                {
                    return;
                }

                double elapsedMs = (double)(Stopwatch.GetTimestamp() - _anchorTicks) * 1000.0 / Stopwatch.Frequency;
                if (elapsedMs >= DwellClickMs)
                {
                    _dwellClickedAtSpot = true;
                    shouldClick = true;
                }
            }

            if (shouldClick)
            {
                SendLeftClick();
            }
        }

        public void Reset()
        {
            bool releaseNeeded;
            lock (_lock)
            {
                releaseNeeded = _isLocked;
                _isLocked = false;
                _isPhysicalDown = false;
                _hasDwellAnchor = false;
                _dwellClickedAtSpot = false;
            }

            if (releaseNeeded)
            {
                SendLeftUp();
            }
        }

        private static void SendLeftClick()
        {
            var inputs = new NativeMethods.INPUT[2];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].u.mi.dwFlags = NativeMethods.MOUSEEVENTF_LEFTDOWN;
            inputs[1].type = NativeMethods.INPUT_MOUSE;
            inputs[1].u.mi.dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP;
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void SendLeftUp()
        {
            var inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].u.mi.dwFlags = NativeMethods.MOUSEEVENTF_LEFTUP;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }
    }
}
