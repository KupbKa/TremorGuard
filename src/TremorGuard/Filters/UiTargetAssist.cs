using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Automation;

namespace TremorGuard.Filters
{
    public sealed class UiTargetAssist : IDisposable
    {
        private readonly AutoResetEvent _signal = new AutoResetEvent(false);
        private Thread _worker;
        private volatile bool _running;
        private volatile bool _enabled = true;
        private volatile bool _isOverSmallTarget;

        private int _cursorX;
        private int _cursorY;
        private long _lastProbeTicks;

        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                if (!value) _isOverSmallTarget = false;
            }
        }

        public bool IsOverSmallTarget => _enabled && _isOverSmallTarget;

        public void Start()
        {
            if (_running) return;
            _running = true;
            _worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "UiTargetAssistWorker"
            };
            _worker.SetApartmentState(ApartmentState.MTA);
            _worker.Start();
        }

        public void UpdateCursorPosition(int x, int y)
        {
            if (!_enabled || !_running) return;

            Volatile.Write(ref _cursorX, x);
            Volatile.Write(ref _cursorY, y);

            long now = Stopwatch.GetTimestamp();
            double elapsedMs = (double)(now - Interlocked.Read(ref _lastProbeTicks)) * 1000.0 / Stopwatch.Frequency;
            if (elapsedMs >= 65)
            {
                Interlocked.Exchange(ref _lastProbeTicks, now);
                _signal.Set();
            }
        }

        private void WorkerLoop()
        {
            while (_running)
            {
                _signal.WaitOne(200);
                if (!_running) break;
                if (!_enabled)
                {
                    _isOverSmallTarget = false;
                    continue;
                }

                try
                {
                    int x = Volatile.Read(ref _cursorX);
                    int y = Volatile.Read(ref _cursorY);
                    var element = AutomationElement.FromPoint(new Point(x, y));
                    _isOverSmallTarget = IsSmallInteractiveElement(element);
                }
                catch
                {
                    // UIA может выбросить исключение при закрытии окна или отсутствии прав доступа
                    _isOverSmallTarget = false;
                }
            }
        }

        private static bool IsSmallInteractiveElement(AutomationElement element)
        {
            if (element == null) return false;

            var current = element.Current;
            var ct = current.ControlType;

            bool isInteractive =
                ct == ControlType.Button ||
                ct == ControlType.Hyperlink ||
                ct == ControlType.CheckBox ||
                ct == ControlType.RadioButton ||
                ct == ControlType.MenuItem ||
                ct == ControlType.TabItem ||
                ct == ControlType.ComboBox ||
                ct == ControlType.TreeItem ||
                ct == ControlType.ListItem;

            if (!isInteractive) return false;

            var rect = current.BoundingRectangle;
            if (rect.IsEmpty || double.IsInfinity(rect.Width) || double.IsInfinity(rect.Height))
            {
                return false;
            }

            return rect.Width <= 160 && rect.Height <= 70;
        }

        public void Dispose()
        {
            _running = false;
            _signal.Set();
            _worker?.Join(300);
            _signal.Dispose();
        }
    }
}
