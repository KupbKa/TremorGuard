using System.Collections.Generic;
using System.Diagnostics;
using TremorGuard.Hooks;

namespace TremorGuard.Filters
{
    public sealed class InputDebouncer
    {
        private readonly object _lock = new object();

        private readonly Dictionary<MouseButtonType, long> _lastMouseUpTicks = new Dictionary<MouseButtonType, long>();
        private readonly Dictionary<MouseButtonType, bool> _suppressedMouseDown = new Dictionary<MouseButtonType, bool>();

        private readonly Dictionary<uint, long> _lastKeyUpTicks = new Dictionary<uint, long>();
        private readonly Dictionary<uint, bool> _isKeyPhysicallyDown = new Dictionary<uint, bool>();
        private readonly Dictionary<uint, bool> _suppressedKeyDown = new Dictionary<uint, bool>();

        private long _lastScrollAttemptTicks;
        private long _lastPassedScrollTicks;
        private int _lastScrollDir;

        public bool ClickFilterEnabled { get; set; } = true;
        public int ClickDebounceMs { get; set; } = 140;
        public bool BlockClickDuringSpike { get; set; } = true;
        public int SpikeClickGuardMs { get; set; } = 90;

        public bool ScrollFilterEnabled { get; set; } = true;
        public bool BlockExtraMouseButtons { get; set; } = false;

        public bool KeyFilterEnabled { get; set; } = true;
        public int KeyDebounceMs { get; set; } = 100;

        public long SuppressedClicksCount { get; private set; }
        public long SuppressedKeysCount { get; private set; }

        public void Reset()
        {
            lock (_lock)
            {
                _lastMouseUpTicks.Clear();
                _suppressedMouseDown.Clear();
                _lastKeyUpTicks.Clear();
                _isKeyPhysicallyDown.Clear();
                _suppressedKeyDown.Clear();
                _lastScrollAttemptTicks = 0;
                _lastPassedScrollTicks = 0;
                _lastScrollDir = 0;
            }
        }

        public bool ShouldSuppressMouseWheel(int delta)
        {
            if (!ScrollFilterEnabled || delta == 0)
            {
                return false;
            }

            lock (_lock)
            {
                int dir = delta > 0 ? 1 : -1;
                long now = Stopwatch.GetTimestamp();

                // Если серия прокрутки в ту же сторону уже активна (< 450 мс с прошлого пропущенного шага), пропускаем сразу
                if (_lastPassedScrollTicks > 0 && dir == _lastScrollDir)
                {
                    double sincePassed = (double)(now - _lastPassedScrollTicks) * 1000.0 / Stopwatch.Frequency;
                    if (sincePassed < 450)
                    {
                        _lastPassedScrollTicks = now;
                        _lastScrollAttemptTicks = now;
                        return false;
                    }
                }

                // Второй щелчок в ту же сторону за 350 мс подтверждает намерение и открывает серию
                if (_lastScrollAttemptTicks > 0 && dir == _lastScrollDir)
                {
                    double sinceAttempt = (double)(now - _lastScrollAttemptTicks) * 1000.0 / Stopwatch.Frequency;
                    if (sinceAttempt < 350)
                    {
                        _lastPassedScrollTicks = now;
                        _lastScrollAttemptTicks = now;
                        return false;
                    }
                }

                _lastScrollDir = dir;
                _lastScrollAttemptTicks = now;
                SuppressedClicksCount++;
                return true;
            }
        }

        public bool ShouldSuppressMouseButton(MouseButtonType button, bool isDown, double msSinceLastSpike = double.MaxValue)
        {
            if (BlockExtraMouseButtons && (button == MouseButtonType.Middle || button == MouseButtonType.XButton))
            {
                if (isDown)
                {
                    SuppressedClicksCount++;
                }
                return true;
            }

            if (!ClickFilterEnabled && !BlockClickDuringSpike)
            {
                return false;
            }

            lock (_lock)
            {
                long now = Stopwatch.GetTimestamp();

                if (isDown)
                {
                    if (BlockClickDuringSpike && msSinceLastSpike < SpikeClickGuardMs)
                    {
                        _suppressedMouseDown[button] = true;
                        SuppressedClicksCount++;
                        return true;
                    }

                    if (ClickFilterEnabled && ClickDebounceMs > 0 && _lastMouseUpTicks.TryGetValue(button, out long lastUp))
                    {
                        double elapsedMs = (double)(now - lastUp) * 1000.0 / Stopwatch.Frequency;
                        if (elapsedMs < ClickDebounceMs)
                        {
                            _suppressedMouseDown[button] = true;
                            SuppressedClicksCount++;
                            return true;
                        }
                    }

                    _suppressedMouseDown[button] = false;
                    return false;
                }
                else
                {
                    if (_suppressedMouseDown.TryGetValue(button, out bool wasSuppressed) && wasSuppressed)
                    {
                        _suppressedMouseDown[button] = false;
                        return true;
                    }

                    _lastMouseUpTicks[button] = now;
                    return false;
                }
            }
        }

        public bool ShouldSuppressKey(uint vkCode, bool isDown)
        {
            if (!KeyFilterEnabled || KeyDebounceMs <= 0)
            {
                return false;
            }

            lock (_lock)
            {
                long now = Stopwatch.GetTimestamp();

                if (isDown)
                {
                    // Если клавиша уже физически нажата (автоповтор при удержании), не блокируем и не считаем новым нажатием
                    if (_isKeyPhysicallyDown.TryGetValue(vkCode, out bool alreadyDown) && alreadyDown)
                    {
                        return _suppressedKeyDown.TryGetValue(vkCode, out bool wasSuppressed) && wasSuppressed;
                    }

                    if (_lastKeyUpTicks.TryGetValue(vkCode, out long lastUp))
                    {
                        double elapsedMs = (double)(now - lastUp) * 1000.0 / Stopwatch.Frequency;
                        if (elapsedMs < KeyDebounceMs)
                        {
                            _isKeyPhysicallyDown[vkCode] = true;
                            _suppressedKeyDown[vkCode] = true;
                            SuppressedKeysCount++;
                            return true;
                        }
                    }

                    _isKeyPhysicallyDown[vkCode] = true;
                    _suppressedKeyDown[vkCode] = false;
                    return false;
                }
                else
                {
                    _isKeyPhysicallyDown[vkCode] = false;

                    if (_suppressedKeyDown.TryGetValue(vkCode, out bool wasSuppressed) && wasSuppressed)
                    {
                        _suppressedKeyDown[vkCode] = false;
                        return true;
                    }

                    _lastKeyUpTicks[vkCode] = now;
                    return false;
                }
            }
        }
    }
}
