using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace TremorGuard.Services
{
    internal sealed class DwellIndicatorWindow : Window
    {
        private const double IndicatorSize = 48.0;
        private const double Radius = 18.0;
        private const double Center = IndicatorSize / 2.0;

        private readonly Path _arcPath;
        private readonly PathFigure _arcFigure;
        private readonly ArcSegment _arcSegment;

        public DwellIndicatorWindow()
        {
            ShowActivated = false;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;
            Width = IndicatorSize;
            Height = IndicatorSize;

            var bgRing = new Ellipse
            {
                Width = Radius * 2,
                Height = Radius * 2,
                Stroke = new SolidColorBrush(Color.FromArgb(110, 148, 163, 184)),
                StrokeThickness = 4
            };
            Canvas.SetLeft(bgRing, Center - Radius);
            Canvas.SetTop(bgRing, Center - Radius);

            _arcSegment = new ArcSegment
            {
                Size = new Size(Radius, Radius),
                SweepDirection = SweepDirection.Clockwise,
                IsLargeArc = false,
                Point = new Point(Center, Center - Radius)
            };

            _arcFigure = new PathFigure
            {
                StartPoint = new Point(Center, Center - Radius),
                IsClosed = false
            };
            _arcFigure.Segments.Add(_arcSegment);

            var geometry = new PathGeometry();
            geometry.Figures.Add(_arcFigure);

            _arcPath = new Path
            {
                Stroke = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                StrokeThickness = 4.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = geometry
            };

            var canvas = new Canvas
            {
                Width = IndicatorSize,
                Height = IndicatorSize
            };
            canvas.Children.Add(bgRing);
            canvas.Children.Add(_arcPath);

            Content = canvas;
        }

        public void UpdateProgress(int screenX, int screenY, double progress)
        {
            double clamped = Math.Max(0.02, Math.Min(0.999, progress));
            double angleRad = clamped * 2.0 * Math.PI - Math.PI / 2.0;
            double endX = Center + Radius * Math.Cos(angleRad);
            double endY = Center + Radius * Math.Sin(angleRad);

            _arcSegment.IsLargeArc = clamped > 0.5;
            _arcSegment.Point = new Point(endX, endY);

            if (!IsVisible)
            {
                Show();
            }

            double dipX = screenX;
            double dipY = screenY;
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                var pt = source.CompositionTarget.TransformFromDevice.Transform(new Point(screenX, screenY));
                dipX = pt.X;
                dipY = pt.Y;
            }

            Left = dipX - Center;
            Top = dipY - Center;
        }

        public void HideIndicator()
        {
            if (IsVisible)
            {
                Hide();
            }
        }
    }
}
