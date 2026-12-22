using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace TremorGuard.Filters
{
    public sealed class MouseSmoother
    {
        private readonly OneEuroFilter _filterX = new OneEuroFilter();
        private readonly OneEuroFilter _filterY = new OneEuroFilter();
        private readonly object _lock = new object();

        private long _lastTimestamp;
        private long _lastSpikeTimestamp;
        private long _clickFreezeUntilTimestamp;
        private double _freezeX;
        private double _freezeY;
        private bool _isClickFrozen;
        private double _virtualX;
        private double _virtualY;
        private int _lastOutputX;
        private int _lastOutputY;
        private bool _hasPosition;

        public bool Enabled { get; set; } = true;
        public int DeadzoneRadius { get; set; } = 3;
        public double SmoothingStrength { get; set; } = 0.50;
        public bool JerkFilterEnabled { get; set; } = true;
        public int MaxSpeedPxPerSec { get; set; } = 2600;
        public double TargetSlowdownFactor { get; set; } = 0.65;
        public bool ClickFreezeEnabled { get; set; } = true;
        public int ClickFreezeMs { get; set; } = 200;
        public int DragBreakoutRadius { get; set; } = 24;

        public double MsSinceLastSpike
        {
            get
            {
                long spike = VolatileReadTimestamp(ref _lastSpikeTimestamp);
                if (spike == 0) return double.MaxValue;
                return (double)(Stopwatch.GetTimestamp() - spike) * 1000.0 / Stopwatch.Frequency;
            }
        }

        private static long VolatileReadTimestamp(ref long field) => System.Threading.Interlocked.Read(ref field);

        public void Reset()
        {
            lock (_lock)
            {
                _filterX.Reset();
                _filterY.Reset();
                _hasPosition = false;
                _lastTimestamp = 0;
                _isClickFrozen = false;
            }
        }

        public void NotifyClick(bool isDown)
        {
            if (!ClickFreezeEnabled || ClickFreezeMs <= 0) return;

            lock (_lock)
            {
                if (isDown)
                {
                    if (!_hasPosition) return;
                    _freezeX = _lastOutputX;
                    _freezeY = _lastOutputY;
                    _isClickFrozen = true;
                    _clickFreezeUntilTimestamp = Stopwatch.GetTimestamp()
                        + (long)(ClickFreezeMs * Stopwatch.Frequency / 1000.0);
                }
                else if (_isClickFrozen)
                {
                    // После отпускания кнопки снимаем заморозку и привязываем виртуальную точку к месту клика
                    _isClickFrozen = false;
                    _virtualX = _lastOutputX;
                    _virtualY = _lastOutputY;
                    _filterX.Reset();
                    _filterY.Reset();
                    _filterX.Filter(_virtualX, 0.016);
                    _filterY.Filter(_virtualY, 0.016);
                }
            }
        }

        public void ConfigureFromStrength(double strength)
        {
            lock (_lock)
            {
                SmoothingStrength = Math.Max(0.0, Math.Min(1.0, strength));
                // При высокой скорости OneEuroFilter быстро отзывается; MinCutoff задаёт сглаживание мелкой дрожи
                double minCutoff = 5.5 - SmoothingStrength * 4.5; // от 5.5 Гц (слабо) до 1.0 Гц (сильно)
                double beta = 0.08 - SmoothingStrength * 0.06;      // высокая отзывчивость на обычное движение
                _filterX.MinCutoff = minCutoff;
                _filterY.MinCutoff = minCutoff;
                _filterX.Beta = beta;
                _filterY.Beta = beta;
            }
        }

        public (int x, int y, bool suppressOriginal) Process(int rawX, int rawY, bool overSmallTarget)
        {
            if (!Enabled && !JerkFilterEnabled && !overSmallTarget)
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

                // Сброс после паузы (> 250 мс), чтобы не тянуть курсор из старой точки
                if (!_hasPosition || dt > 0.25)
                {
                    _filterX.Reset();
                    _filterY.Reset();
                    _filterX.Filter(rawX, 0.016);
                    _filterY.Filter(rawY, 0.016);
                    _virtualX = rawX;
                    _virtualY = rawY;
                    _lastOutputX = rawX;
                    _lastOutputY = rawY;
                    _hasPosition = true;
                    return (rawX, rawY, false);
                }

                // Реальное физическое смещение руки за этот тик (Windows считает raw от _lastOutput)
                double dx = rawX - _lastOutputX;
                double dy = rawY - _lastOutputY;

                // Фиксация курсора в момент клика, чтобы кнопка не "уехала" из-под пальца
                if (ClickFreezeEnabled && _isClickFrozen)
                {
                    if (now <= _clickFreezeUntilTimestamp)
                    {
                        double dragDistSq = dx * dx + dy * dy;
                        if (dragDistSq < DragBreakoutRadius * DragBreakoutRadius)
                        {
                            int fx = (int)Math.Round(_freezeX);
                            int fy = (int)Math.Round(_freezeY);
                            _lastOutputX = fx;
                            _lastOutputY = fy;
                            return (fx, fy, fx != rawX || fy != rawY);
                        }
                    }

                    _isClickFrozen = false;
                }

                double dist = Math.Sqrt(dx * dx + dy * dy);
                double safeDt = Math.Max(dt, 0.002);

                // Подавление резкого спастического рывка
                if (JerkFilterEnabled && dist > 0)
                {
                    double speed = dist / safeDt;
                    if (speed > MaxSpeedPxPerSec)
                    {
                        System.Threading.Interlocked.Exchange(ref _lastSpikeTimestamp, now);
                        double maxDist = MaxSpeedPxPerSec * safeDt;
                        double scale = maxDist / dist;
                        dx *= scale;
                        dy *= scale;
                    }
                }

                // Замедление только над мелкими кликабельными элементами
                if (overSmallTarget && TargetSlowdownFactor > 0.05 && TargetSlowdownFactor < 1.0)
                {
                    dx *= TargetSlowdownFactor;
                    dy *= TargetSlowdownFactor;
                }

                _virtualX += dx;
                _virtualY += dy;

                // Удерживаем виртуальную позицию в границах экрана, чтобы не накапливался "долг" у краёв
                var bounds = SystemInformation.VirtualScreen;
                _virtualX = Math.Max(bounds.Left, Math.Min(bounds.Right - 1, _virtualX));
                _virtualY = Math.Max(bounds.Top, Math.Min(bounds.Bottom - 1, _virtualY));

                double sx = Enabled ? _filterX.Filter(_virtualX, safeDt) : _virtualX;
                double sy = Enabled ? _filterY.Filter(_virtualY, safeDt) : _virtualY;

                int outX = (int)Math.Round(sx);
                int outY = (int)Math.Round(sy);

                if (Enabled && DeadzoneRadius > 0)
                {
                    double outDx = sx - _lastOutputX;
                    double outDy = sy - _lastOutputY;
                    if (outDx * outDx + outDy * outDy < DeadzoneRadius * DeadzoneRadius)
                    {
                        outX = _lastOutputX;
                        outY = _lastOutputY;
                    }
                }

                _lastOutputX = outX;
                _lastOutputY = outY;

                bool suppress = outX != rawX || outY != rawY;
                return (outX, outY, suppress);
            }
        }
    }
}
