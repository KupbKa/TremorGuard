using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TremorGuard.Models;

namespace TremorGuard.Services
{
    public sealed class HandCalibrationService
    {
        private readonly object _lock = new object();
        private readonly List<(int x, int y, long ticks)> _moves = new List<(int, int, long)>();
        private readonly Dictionary<uint, long> _lastKeyUpTicks = new Dictionary<uint, long>();

        private long _lastClickDownTicks;
        private double _minClickIntervalMs = double.MaxValue;
        private double _minKeyIntervalMs = double.MaxValue;

        public volatile bool IsRecording;
        public int ClickCount { get; private set; }
        public int KeyRepeatCount { get; private set; }
        public double CurrentMaxDeviationPx { get; private set; }

        public void StartRecording()
        {
            lock (_lock)
            {
                _moves.Clear();
                _lastKeyUpTicks.Clear();
                _lastClickDownTicks = 0;
                _minClickIntervalMs = double.MaxValue;
                _minKeyIntervalMs = double.MaxValue;
                ClickCount = 0;
                KeyRepeatCount = 0;
                CurrentMaxDeviationPx = 0;
                IsRecording = true;
            }
        }

        public void StopRecording()
        {
            IsRecording = false;
        }

        public void RecordMouseMove(int x, int y)
        {
            if (!IsRecording) return;

            lock (_lock)
            {
                if (!IsRecording) return;
                long now = Stopwatch.GetTimestamp();
                _moves.Add((x, y, now));

                if (_moves.Count > 1)
                {
                    var first = _moves[0];
                    double dx = x - first.x;
                    double dy = y - first.y;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist > CurrentMaxDeviationPx)
                    {
                        CurrentMaxDeviationPx = dist;
                    }
                }
            }
        }

        public void RecordMouseClick(bool isDown)
        {
            if (!IsRecording || !isDown) return;

            lock (_lock)
            {
                if (!IsRecording) return;
                long now = Stopwatch.GetTimestamp();
                ClickCount++;

                if (_lastClickDownTicks > 0)
                {
                    double intervalMs = (double)(now - _lastClickDownTicks) * 1000.0 / Stopwatch.Frequency;
                    if (intervalMs < _minClickIntervalMs)
                    {
                        _minClickIntervalMs = intervalMs;
                    }
                }
                _lastClickDownTicks = now;
            }
        }

        public void RecordKeyEvent(uint vkCode, bool isDown)
        {
            if (!IsRecording) return;

            lock (_lock)
            {
                if (!IsRecording) return;
                long now = Stopwatch.GetTimestamp();

                if (isDown)
                {
                    if (_lastKeyUpTicks.TryGetValue(vkCode, out long lastUp))
                    {
                        double intervalMs = (double)(now - lastUp) * 1000.0 / Stopwatch.Frequency;
                        if (intervalMs < 400)
                        {
                            KeyRepeatCount++;
                            if (intervalMs < _minKeyIntervalMs)
                            {
                                _minKeyIntervalMs = intervalMs;
                            }
                        }
                    }
                }
                else
                {
                    _lastKeyUpTicks[vkCode] = now;
                }
            }
        }

        public (AppSettings settings, string summary) BuildRecommendedSettings(AppSettings baseline)
        {
            lock (_lock)
            {
                var result = new AppSettings
                {
                    MasterEnabled = true,
                    MouseSmoothingEnabled = true,
                    JerkFilterEnabled = true,
                    UiAssistEnabled = true,
                    ClickFilterEnabled = true,
                    BlockClickDuringSpike = true,
                    ClickFreezeEnabled = true,
                    KeyFilterEnabled = true,
                    StartWithWindows = baseline.StartWithWindows,
                    StartMinimized = baseline.StartMinimized,
                    ThemeMode = baseline.ThemeMode
                };

                double p90Radius = 0;
                double p95Speed = 0;

                if (_moves.Count >= 5)
                {
                    var xs = _moves.Select(m => m.x).OrderBy(v => v).ToList();
                    var ys = _moves.Select(m => m.y).OrderBy(v => v).ToList();
                    int centerX = xs[xs.Count / 2];
                    int centerY = ys[ys.Count / 2];

                    var radii = _moves
                        .Select(m =>
                        {
                            double dx = m.x - centerX;
                            double dy = m.y - centerY;
                            return Math.Sqrt(dx * dx + dy * dy);
                        })
                        .OrderBy(r => r)
                        .ToList();

                    p90Radius = radii[(int)Math.Floor((radii.Count - 1) * 0.90)];

                    var speeds = new List<double>();
                    for (int i = 1; i < _moves.Count; i++)
                    {
                        double dt = (double)(_moves[i].ticks - _moves[i - 1].ticks) / Stopwatch.Frequency;
                        if (dt < 0.002 || dt > 0.25) continue;

                        double dx = _moves[i].x - _moves[i - 1].x;
                        double dy = _moves[i].y - _moves[i - 1].y;
                        speeds.Add(Math.Sqrt(dx * dx + dy * dy) / dt);
                    }

                    if (speeds.Count > 0)
                    {
                        speeds.Sort();
                        p95Speed = speeds[(int)Math.Floor((speeds.Count - 1) * 0.95)];
                    }
                }

                // Подбор зоны нечувствительности и силы сглаживания по амплитуде дрожи
                int deadzone = ClampInt((int)Math.Round(p90Radius * 0.55), 1, 12);
                double strength = Math.Round(ClampDouble(0.25 + (p90Radius / 20.0) * 0.65, 0.25, 0.90), 2);
                // Округляем до шага слайдера 0.05
                strength = Math.Round(strength * 20.0) / 20.0;

                // Подбор порога подавления рывков
                int maxSpeed = p95Speed > 600
                    ? ClampInt((int)(Math.Round((3200 - Math.Min(p95Speed, 5000) * 0.35) / 200.0) * 200), 1200, 3200)
                    : 2800;

                // Подбор параметров клика
                int clickDebounce = 140;
                int clickFreeze = 200;
                if (ClickCount > 0)
                {
                    if (_minClickIntervalMs < 400)
                    {
                        clickDebounce = ClampInt((int)(Math.Round((_minClickIntervalMs * 1.35) / 10.0) * 10), 150, 380);
                    }
                    else
                    {
                        clickDebounce = ClickCount >= 2 ? 220 : 170;
                    }
                    clickFreeze = ClickCount >= 2 ? 275 : 225;
                }

                // Подбор замедления над кнопками
                double slowdown = p90Radius > 8 ? 0.50 : 0.65;

                // Подбор фильтра клавиш
                int keyDebounce = baseline.KeyDebounceMs;
                if (KeyRepeatCount > 0 && _minKeyIntervalMs < 400)
                {
                    keyDebounce = ClampInt((int)(Math.Round((_minKeyIntervalMs * 1.35) / 10.0) * 10), 100, 350);
                }

                result.DeadzoneRadius = deadzone;
                result.SmoothingStrength = strength;
                result.MaxSpeedPxPerSec = maxSpeed;
                result.TargetSlowdownFactor = slowdown;
                result.ClickDebounceMs = clickDebounce;
                result.ClickFreezeMs = clickFreeze;
                result.KeyDebounceMs = keyDebounce;
                result.Language = baseline.Language;
                result.UiScale = baseline.UiScale;
                result.StatusNotificationsEnabled = baseline.StatusNotificationsEnabled;
                result.ClickLockEnabled = baseline.ClickLockEnabled;
                result.ClickLockHoldMs = baseline.ClickLockHoldMs;
                result.DwellClickEnabled = baseline.DwellClickEnabled;
                result.DwellClickMs = baseline.DwellClickMs;
                result.SlowKeysEnabled = baseline.SlowKeysEnabled;
                result.SlowKeysMs = baseline.SlowKeysMs;
                result.BlockExtraMouseButtons = baseline.BlockExtraMouseButtons;

                string summary = LocalizationService.F(
                    "CalSummary",
                    p90Radius,
                    p95Speed,
                    ClickCount,
                    (int)Math.Round(strength * 100),
                    deadzone,
                    maxSpeed,
                    (int)Math.Round(slowdown * 100),
                    clickDebounce,
                    clickFreeze);

                return (result, summary);
            }
        }

        private static int ClampInt(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        private static double ClampDouble(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
    }
}
