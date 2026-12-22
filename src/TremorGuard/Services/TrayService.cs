using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TremorGuard.Services
{
    public sealed class TrayService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _toggleItem;
        private Icon _activeIcon;
        private Icon _pausedIcon;

        public event Action OpenRequested;
        public event Action ToggleRequested;
        public event Action ExitRequested;

        public TrayService()
        {
            _activeIcon = CreateStatusIcon(Color.FromArgb(46, 160, 67));
            _pausedIcon = CreateStatusIcon(Color.FromArgb(140, 148, 158));

            var menu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("Открыть настройки");
            openItem.Click += (_, _) => OpenRequested?.Invoke();

            _toggleItem = new ToolStripMenuItem("Пауза фильтров (Ctrl+Alt+P)");
            _toggleItem.Click += (_, _) => ToggleRequested?.Invoke();

            var exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += (_, _) => ExitRequested?.Invoke();

            menu.Items.Add(openItem);
            menu.Items.Add(_toggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon = new NotifyIcon
            {
                Icon = _activeIcon,
                Text = "TremorGuard — фильтры активны",
                ContextMenuStrip = menu,
                Visible = true
            };
            _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
        }

        public void UpdateState(bool isActive)
        {
            _notifyIcon.Icon = isActive ? _activeIcon : _pausedIcon;
            _notifyIcon.Text = isActive
                ? "TremorGuard — фильтры активны"
                : "TremorGuard — на паузе";
            _toggleItem.Text = isActive
                ? "Пауза фильтров (Ctrl+Alt+P)"
                : "Включить фильтры (Ctrl+Alt+P)";
        }

        private static Icon CreateStatusIcon(Color fillColor)
        {
            using var bmp = new Bitmap(32, 32);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bgBrush = new SolidBrush(fillColor);
            using var pen = new Pen(Color.White, 2.5f);
            g.FillEllipse(bgBrush, 2, 2, 28, 28);
            g.DrawEllipse(pen, 2, 2, 28, 28);

            // Простой прицел-стабилизатор внутри круга
            g.DrawLine(pen, 16, 8, 16, 24);
            g.DrawLine(pen, 8, 16, 24, 16);

            return Icon.FromHandle(bmp.GetHicon());
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _activeIcon?.Dispose();
            _pausedIcon?.Dispose();
        }
    }
}
