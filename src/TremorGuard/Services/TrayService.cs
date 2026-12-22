using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TremorGuard.Services
{
    public sealed class TrayService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _openItem;
        private readonly ToolStripMenuItem _toggleItem;
        private readonly ToolStripMenuItem _exitItem;
        private Icon _activeIcon;
        private Icon _pausedIcon;
        private bool _lastActive = true;

        public event Action OpenRequested;
        public event Action ToggleRequested;
        public event Action ExitRequested;

        public TrayService()
        {
            _activeIcon = CreateStatusIcon(Color.FromArgb(46, 160, 67));
            _pausedIcon = CreateStatusIcon(Color.FromArgb(140, 148, 158));

            var menu = new ContextMenuStrip();
            _openItem = new ToolStripMenuItem(LocalizationService.T("TrayOpen"));
            _openItem.Click += (_, _) => OpenRequested?.Invoke();

            _toggleItem = new ToolStripMenuItem(LocalizationService.T("TrayPause"));
            _toggleItem.Click += (_, _) => ToggleRequested?.Invoke();

            _exitItem = new ToolStripMenuItem(LocalizationService.T("TrayExit"));
            _exitItem.Click += (_, _) => ExitRequested?.Invoke();

            menu.Items.Add(_openItem);
            menu.Items.Add(_toggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_exitItem);

            _notifyIcon = new NotifyIcon
            {
                Icon = _activeIcon,
                Text = LocalizationService.T("TrayTooltipActive"),
                ContextMenuStrip = menu,
                Visible = true
            };
            _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
        }

        public void UpdateState(bool isActive)
        {
            _lastActive = isActive;
            _notifyIcon.Icon = isActive ? _activeIcon : _pausedIcon;
            _notifyIcon.Text = LocalizationService.T(isActive ? "TrayTooltipActive" : "TrayTooltipPaused");
            _openItem.Text = LocalizationService.T("TrayOpen");
            _toggleItem.Text = LocalizationService.T(isActive ? "TrayPause" : "TrayResume");
            _exitItem.Text = LocalizationService.T("TrayExit");
        }

        public void RefreshLocalization() => UpdateState(_lastActive);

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
