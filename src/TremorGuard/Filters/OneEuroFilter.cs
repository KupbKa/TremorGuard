using System;

namespace TremorGuard.Filters
{
    public sealed class OneEuroFilter
    {
        private bool _initialized;
        private double _prevRaw;
        private double _prevFiltered;
        private double _prevDerivative;

        public double MinCutoff { get; set; } = 1.2;
        public double Beta { get; set; } = 0.015;
        public double DerivativeCutoff { get; set; } = 1.0;

        public void Reset()
        {
            _initialized = false;
            _prevRaw = 0;
            _prevFiltered = 0;
            _prevDerivative = 0;
        }

        public double Filter(double value, double dtSeconds)
        {
            if (!_initialized || dtSeconds <= 0)
            {
                _initialized = true;
                _prevRaw = value;
                _prevFiltered = value;
                _prevDerivative = 0;
                return value;
            }

            double dt = Math.Max(dtSeconds, 1e-4);
            double rawDerivative = (value - _prevRaw) / dt;
            double alphaD = ComputeAlpha(dt, DerivativeCutoff);
            double filteredDerivative = Lerp(_prevDerivative, rawDerivative, alphaD);

            double cutoff = MinCutoff + Beta * Math.Abs(filteredDerivative);
            double alpha = ComputeAlpha(dt, cutoff);
            double filtered = Lerp(_prevFiltered, value, alpha);

            _prevRaw = value;
            _prevFiltered = filtered;
            _prevDerivative = filteredDerivative;

            return filtered;
        }

        private static double ComputeAlpha(double dt, double cutoff)
        {
            double tau = 1.0 / (2.0 * Math.PI * Math.Max(cutoff, 0.01));
            return 1.0 / (1.0 + tau / dt);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
