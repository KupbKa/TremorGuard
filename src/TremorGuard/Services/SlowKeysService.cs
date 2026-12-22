using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TremorGuard.Hooks;

namespace TremorGuard.Services
{
    public sealed class SlowKeysService
    {
        private readonly object _lock = new object();
        private readonly Dictionary<uint, long> _pendingKeys = new Dictionary<uint, long>();
        private readonly HashSet<uint> _acceptedDown = new HashSet<uint>();

        public bool Enabled { get; set; }
        public int HoldThresholdMs { get; set; } = 80;
        public long SuppressedCount { get; private set; }

        public void Reset()
        {
            lock (_lock)
            {
                _pendingKeys.Clear();
                _acceptedDown.Clear();
            }
        }

        public bool ShouldSuppressKey(uint vkCode, bool isDown)
        {
            if (!Enabled || HoldThresholdMs <= 0 || IsBypassKey(vkCode))
            {
                return false;
            }

            lock (_lock)
            {
                long now = Stopwatch.GetTimestamp();

                if (isDown)
                {
                    if (_acceptedDown.Contains(vkCode))
                    {
                        return false;
                    }

                    if (!_pendingKeys.ContainsKey(vkCode))
                    {
                        _pendingKeys[vkCode] = now;
                    }
                    return true;
                }
                else
                {
                    if (_acceptedDown.Remove(vkCode))
                    {
                        return false;
                    }

                    if (_pendingKeys.Remove(vkCode))
                    {
                        SuppressedCount++;
                        return true;
                    }

                    return false;
                }
            }
        }

        public void Tick()
        {
            List<uint> toEmit = null;
            lock (_lock)
            {
                if (!Enabled || _pendingKeys.Count == 0)
                {
                    return;
                }

                long now = Stopwatch.GetTimestamp();
                foreach (var pair in _pendingKeys)
                {
                    double elapsedMs = (double)(now - pair.Value) * 1000.0 / Stopwatch.Frequency;
                    if (elapsedMs >= HoldThresholdMs)
                    {
                        toEmit ??= new List<uint>();
                        toEmit.Add(pair.Key);
                    }
                }

                if (toEmit != null)
                {
                    foreach (uint vk in toEmit)
                    {
                        _pendingKeys.Remove(vk);
                        _acceptedDown.Add(vk);
                    }
                }
            }

            if (toEmit != null)
            {
                foreach (uint vk in toEmit)
                {
                    SendKeyDown(vk);
                }
            }
        }

        private static bool IsBypassKey(uint vkCode)
        {
            // Модификаторы и Esc проходят без задержки, чтобы горячие клавиши (Ctrl+Alt+P и др.) срабатывали сразу
            return vkCode == 0x1B // Esc
                || vkCode == 0x10 || vkCode == 0xA0 || vkCode == 0xA1 // Shift
                || vkCode == 0x11 || vkCode == 0xA2 || vkCode == 0xA3 // Ctrl
                || vkCode == 0x12 || vkCode == 0xA4 || vkCode == 0xA5 // Alt
                || vkCode == 0x5B || vkCode == 0x5C; // Win
        }

        private static bool IsExtendedKey(uint vkCode)
        {
            return (vkCode >= 0x21 && vkCode <= 0x2E) // PageUp..Delete, Home, End, Arrows
                || vkCode == 0x6F // Divide
                || vkCode == 0x90 // NumLock
                || vkCode == 0xA3 || vkCode == 0xA5;
        }

        private static void SendKeyDown(uint vkCode)
        {
            var inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = (ushort)vkCode;
            inputs[0].u.ki.wScan = (ushort)NativeMethods.MapVirtualKey(vkCode, 0);
            inputs[0].u.ki.dwFlags = IsExtendedKey(vkCode) ? NativeMethods.KEYEVENTF_EXTENDEDKEY : 0;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }
    }
}
