using System;
using System.Collections.Generic;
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
        private readonly ToolStripMenuItem _profilesMenu;
        private readonly Dictionary<string, ToolStripMenuItem> _profileItems = new Dictionary<string, ToolStripMenuItem>(StringComparer.OrdinalIgnoreCase);
        private readonly ToolStripMenuItem _exitItem;
        private Icon _activeIcon;
        private Icon _pausedIcon;
        private bool _lastActive = true;
        private string _activeProfileId = ProfileService.BalancedId;

        public event Action OpenRequested;
        public event Action ToggleRequested;
        public event Action<string> ProfileSelected;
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

            _profilesMenu = new ToolStripMenuItem(LocalizationService.T("TrayProfiles"));
            foreach (var preset in ProfileService.Presets)
            {
                string id = preset.Id;
                var item = new ToolStripMenuItem(LocalizationService.T(preset.LocalizationKey));
                item.Click += (_, _) => ProfileSelected?.Invoke(id);
                _profileItems[id] = item;
                _profilesMenu.DropDownItems.Add(item);
            }

            _exitItem = new ToolStripMenuItem(LocalizationService.T("TrayExit"));
            _exitItem.Click += (_, _) => ExitRequested?.Invoke();

            menu.Items.Add(_openItem);
            menu.Items.Add(_toggleItem);
            menu.Items.Add(_profilesMenu);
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
            _profilesMenu.Text = LocalizationService.T("TrayProfiles");
            foreach (var preset in ProfileService.Presets)
            {
                if (_profileItems.TryGetValue(preset.Id, out var item))
                {
                    item.Text = LocalizationService.T(preset.LocalizationKey);
                    item.Checked = string.Equals(_activeProfileId, preset.Id, StringComparison.OrdinalIgnoreCase);
                }
            }
            _exitItem.Text = LocalizationService.T("TrayExit");
        }

        public void UpdateProfile(string activeProfileId)
        {
            _activeProfileId = activeProfileId ?? ProfileService.CustomProfileId;
            foreach (var pair in _profileItems)
            {
                pair.Value.Checked = string.Equals(_activeProfileId, pair.Key, StringComparison.OrdinalIgnoreCase);
            }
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
