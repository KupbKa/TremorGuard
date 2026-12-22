using System;
using System.Diagnostics;

namespace TremorGuard.Filters
{
    public sealed class MouseSmoother
    {
        private readonly OneEuroFilter _filterX = new OneEuroFilter();
        private readonly OneEuroFilter _filterY = new OneEuroFilter();
        private readonly object _lock = new object();

        private long _lastTimestamp;
        private double _anchorX;
        private double _anchorY;
        private double _lastRawX;
        private double _lastRawY;
        private bool _hasPosition;

        public bool Enabled { get; set; } = true;
        public int DeadzoneRadius { get; set; } = 3;
        public double SmoothingStrength { get; set; } = 0.6;
        public double TargetSlowdownFactor { get; set; } = 0.45;

        public void Reset()
        {
            lock (_lock)
            {
                _filterX.Reset();
                _filterY.Reset();
                _hasPosition = false;
                _lastTimestamp = 0;
            }
        }

        public void ConfigureFromStrength(double strength)
        {
            lock (_lock)
            {
                SmoothingStrength = Math.Max(0.0, Math.Min(1.0, strength));
                // Чем выше сила сглаживания, тем ниже MinCutoff и Beta
                double minCutoff = 4.0 - SmoothingStrength * 3.4; // от 4.0 Гц (слабо) до 0.6 Гц (сильно)
                double beta = 0.05 - SmoothingStrength * 0.044;     // от 0.05 до 0.006
                _filterX.MinCutoff = minCutoff;
                _filterY.MinCutoff = minCutoff;
                _filterX.Beta = beta;
                _filterY.Beta = beta;
            }
        }

        public (int x, int y, bool suppressOriginal) Process(int rawX, int rawY, bool overSmallTarget)
        {
            if (!Enabled)
            {
                return (rawX, rawY, false);
            }

            lock (_lock)
            {
                long now = Stopwatch.GetTimestamp();
                double dt = _lastTimestamp > 0
                    ? (double)(now - _lastTimestamp) / Stopwatch.Frequency
                    : 0.016;
                _lastTimestamp = now;

                // Сброс при длительной паузе, чтобы не тянуть курсор из старой точки
                if (!_hasPosition || dt > 0.35)
                {
                    _filterX.Reset();
                    _filterY.Reset();
                    _filterX.Filter(rawX, 0.016);
                    _filterY.Filter(rawY, 0.016);
                    _anchorX = rawX;
                    _anchorY = rawY;
                    _lastRawX = rawX;
                    _lastRawY = rawY;
                    _hasPosition = true;
                    return (rawX, rawY, false);
                }

                // Замедление движения при наведении на мелкий элемент UI
                double effectiveX = rawX;
                double effectiveY = rawY;
                if (overSmallTarget && TargetSlowdownFactor > 0.05 && TargetSlowdownFactor < 1.0)
                {
                    effectiveX = _lastRawX + (rawX - _lastRawX) * TargetSlowdownFactor;
                    effectiveY = _lastRawY + (rawY - _lastRawY) * TargetSlowdownFactor;
                }

                _lastRawX = rawX;
                _lastRawY = rawY;

                double sx = _filterX.Filter(effectiveX, dt);
                double sy = _filterY.Filter(effectiveY, dt);

                double dx = sx - _anchorX;
                double dy = sy - _anchorY;
                double distSq = dx * dx + dy * dy;

                if (DeadzoneRadius > 0 && distSq < DeadzoneRadius * DeadzoneRadius)
                {
                    int holdX = (int)Math.Round(_anchorX);
                    int holdY = (int)Math.Round(_anchorY);
                    return (holdX, holdY, holdX != rawX || holdY != rawY);
                }

                _anchorX = sx;
                _anchorY = sy;

                int outX = (int)Math.Round(sx);
                int outY = (int)Math.Round(sy);
                return (outX, outY, outX != rawX || outY != rawY);
            }
        }
    }
}
