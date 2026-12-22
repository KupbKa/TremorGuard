using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using TremorGuard.Filters;
using TremorGuard.Hooks;
using TremorGuard.Models;
using TremorGuard.Services;

namespace TremorGuard
{
    public partial class MainWindow : Window
    {
        private readonly SettingsService _settingsService = new SettingsService();
        private readonly MouseSmoother _mouseSmoother = new MouseSmoother();
        private readonly InputDebouncer _debouncer = new InputDebouncer();
        private readonly UiTargetAssist _uiAssist = new UiTargetAssist();
        private readonly MouseHook _mouseHook = new MouseHook();
        private readonly KeyboardHook _keyboardHook = new KeyboardHook();
        private readonly HotkeyManager _hotkeyManager = new HotkeyManager();
        private readonly TrayService _trayService = new TrayService();
        private readonly ClickAssistService _clickAssist = new ClickAssistService();
        private readonly SlowKeysService _slowKeys = new SlowKeysService();
        private readonly DwellIndicatorWindow _dwellIndicator = new DwellIndicatorWindow();
        private readonly HandCalibrationService _calibrationService = new HandCalibrationService();
        private readonly DispatcherTimer _statsTimer = new DispatcherTimer();
        private readonly DispatcherTimer _dwellTimer = new DispatcherTimer();

        private AppSettings _settings;
        private bool _isLoadingUi;
        private bool _isCalibrating;
        private bool _isExiting;
        private bool _showAdvanced;
        private double _currentScale = 1.0;

        private const double BaseWindowWidth = 760;
        private const double BaseWindowHeight = 800;
        private const double BaseMinWidth = 660;
        private const double BaseMinHeight = 640;

        public MainWindow(bool startMinimized)
        {
            InitializeComponent();

            _settings = _settingsService.Load();
            _settings.StartWithWindows = StartupService.IsEnabled();
            LocalizationService.CurrentLanguage = _settings.Language ?? "en";

            InitializeEngine();
            LoadSettingsToUi();
            ApplySettingsToFilters();

            if (startMinimized)
            {
                // Создаём дескриптор окна без показа, чтобы глобальный хоткей Ctrl+Alt+P работал сразу
                _hotkeyManager.Register(this);
            }
            else
            {
                SourceInitialized += (_, _) =>
                {
                    _hotkeyManager.Register(this);
                    if (_settings.UiScale <= 0)
                    {
                        ApplyUiScale(UiScaleHelper.ComputeAutoScale(this));
                    }
                };
            }

            StateChanged += (_, _) => UpdateWindowStateChrome();

            _statsTimer.Interval = TimeSpan.FromMilliseconds(500);
            _statsTimer.Tick += (_, _) => UpdateStatsText();
            _statsTimer.Start();

            _dwellTimer.Interval = TimeSpan.FromMilliseconds(20);
            _dwellTimer.Tick += (_, _) =>
            {
                if (_settings.MasterEnabled && !_isCalibrating)
                {
                    _slowKeys.Tick();
                    _clickAssist.Tick();
                    if (_clickAssist.TryGetDwellProgress(out int dx, out int dy, out double progress))
                    {
                        _dwellIndicator.UpdateProgress(dx, dy, progress);
                    }
                    else
                    {
                        _dwellIndicator.HideIndicator();
                    }
                }
                else
                {
                    _dwellIndicator.HideIndicator();
                }
            };
            _dwellTimer.Start();
        }

        private void InitializeEngine()
        {
            _mouseHook.OnMouseMove = (x, y) =>
            {
                if (_calibrationService.IsRecording)
                {
                    _calibrationService.RecordMouseMove(x, y);
                    return (x, y, false);
                }

                if (_isCalibrating || !_settings.MasterEnabled) return (x, y, false);

                _uiAssist.UpdateCursorPosition(x, y);
                bool overSmallTarget = _uiAssist.IsOverSmallTarget;
                var res = _mouseSmoother.Process(x, y, overSmallTarget);
                _clickAssist.ProcessMouseMove(res.x, res.y);
                return res;
            };

            _mouseHook.OnMouseButton = (button, isDown) =>
            {
                if (_calibrationService.IsRecording)
                {
                    _calibrationService.RecordMouseClick(isDown);
                    return false;
                }

                if (_isCalibrating || !_settings.MasterEnabled) return false;
                bool suppress = _debouncer.ShouldSuppressMouseButton(button, isDown, _mouseSmoother.MsSinceLastSpike);
                if (!suppress)
                {
                    suppress = _clickAssist.ShouldSuppressMouseButton(button, isDown);
                }
                if (!suppress)
                {
                    _mouseSmoother.NotifyClick(isDown);
                }
                return suppress;
            };

            _mouseHook.OnMouseWheel = delta =>
            {
                if (_calibrationService.IsRecording || _isCalibrating || !_settings.MasterEnabled) return false;
                return _debouncer.ShouldSuppressMouseWheel(delta);
            };

            _keyboardHook.OnKeyEvent = (vk, isDown) =>
            {
                if (_calibrationService.IsRecording)
                {
                    _calibrationService.RecordKeyEvent(vk, isDown);
                    return false;
                }

                if (_isCalibrating || !_settings.MasterEnabled) return false;
                if (_debouncer.ShouldSuppressKey(vk, isDown)) return true;
                return _slowKeys.ShouldSuppressKey(vk, isDown);
            };

            _hotkeyManager.ToggleRequested += ToggleMasterState;

            _trayService.OpenRequested += RestoreFromTray;
            _trayService.ToggleRequested += ToggleMasterState;
            _trayService.ProfileSelected += SelectProfile;
            _trayService.ExitRequested += ExitApplication;

            _uiAssist.Start();
            _mouseHook.Install();
            _keyboardHook.Install();
        }

        private void LoadSettingsToUi()
        {
            _isLoadingUi = true;

            MouseSmoothingCheck.IsChecked = _settings.MouseSmoothingEnabled;
            SmoothingSlider.Value = _settings.SmoothingStrength;
            DeadzoneSlider.Value = _settings.DeadzoneRadius;
            JerkFilterCheck.IsChecked = _settings.JerkFilterEnabled;
            MaxSpeedSlider.Value = _settings.MaxSpeedPxPerSec;

            UiAssistCheck.IsChecked = _settings.UiAssistEnabled;
            SlowdownSlider.Value = _settings.TargetSlowdownFactor;

            ClickFilterCheck.IsChecked = _settings.ClickFilterEnabled;
            ClickDebounceSlider.Value = _settings.ClickDebounceMs;
            BlockClickDuringSpikeCheck.IsChecked = _settings.BlockClickDuringSpike;
            ScrollFilterCheck.IsChecked = _settings.ScrollFilterEnabled;
            BlockExtraButtonsCheck.IsChecked = _settings.BlockExtraMouseButtons;
            ClickFreezeCheck.IsChecked = _settings.ClickFreezeEnabled;
            ClickFreezeSlider.Value = _settings.ClickFreezeMs;
            ClickLockCheck.IsChecked = _settings.ClickLockEnabled;
            ClickLockHoldSlider.Value = _settings.ClickLockHoldMs;
            DwellClickCheck.IsChecked = _settings.DwellClickEnabled;
            DwellClickSlider.Value = _settings.DwellClickMs;

            KeyFilterCheck.IsChecked = _settings.KeyFilterEnabled;
            KeyDebounceSlider.Value = _settings.KeyDebounceMs;
            SlowKeysCheck.IsChecked = _settings.SlowKeysEnabled;
            SlowKeysSlider.Value = _settings.SlowKeysMs;

            StatusNotifyCheck.IsChecked = _settings.StatusNotificationsEnabled;
            StartupCheck.IsChecked = _settings.StartWithWindows;

            _isLoadingUi = false;
            ApplyTheme(_settings.ThemeMode);
            ApplyLocalization();
            ApplyUiScale(_settings.UiScale > 0 ? _settings.UiScale : UiScaleHelper.ComputeAutoScale(this));
            UpdateValueLabels();
            UpdateMasterStatusUi();
            UpdateProfileUi();
            UpdateStatsText();
        }

        private void ApplySettingsToFilters()
        {
            _mouseSmoother.Enabled = _settings.MouseSmoothingEnabled;
            _mouseSmoother.ConfigureFromStrength(_settings.SmoothingStrength);
            _mouseSmoother.DeadzoneRadius = _settings.DeadzoneRadius;
            _mouseSmoother.JerkFilterEnabled = _settings.JerkFilterEnabled;
            _mouseSmoother.MaxSpeedPxPerSec = _settings.MaxSpeedPxPerSec;
            _mouseSmoother.TargetSlowdownFactor = _settings.TargetSlowdownFactor;
            _mouseSmoother.ClickFreezeEnabled = _settings.ClickFreezeEnabled;
            _mouseSmoother.ClickFreezeMs = _settings.ClickFreezeMs;

            _uiAssist.Enabled = _settings.MasterEnabled && _settings.UiAssistEnabled;

            _debouncer.ClickFilterEnabled = _settings.ClickFilterEnabled;
            _debouncer.ClickDebounceMs = _settings.ClickDebounceMs;
            _debouncer.BlockClickDuringSpike = _settings.BlockClickDuringSpike;
            _debouncer.ScrollFilterEnabled = _settings.ScrollFilterEnabled;
            _debouncer.BlockExtraMouseButtons = _settings.BlockExtraMouseButtons;
            _debouncer.KeyFilterEnabled = _settings.KeyFilterEnabled;
            _debouncer.KeyDebounceMs = _settings.KeyDebounceMs;

            _clickAssist.ClickLockEnabled = _settings.MasterEnabled && _settings.ClickLockEnabled;
            _clickAssist.ClickLockHoldMs = _settings.ClickLockHoldMs;
            _clickAssist.DwellClickEnabled = _settings.MasterEnabled && _settings.DwellClickEnabled;
            _clickAssist.DwellClickMs = _settings.DwellClickMs;
            if (!_clickAssist.ClickLockEnabled && !_clickAssist.DwellClickEnabled)
            {
                _clickAssist.Reset();
                _dwellIndicator.HideIndicator();
            }

            _slowKeys.Enabled = _settings.MasterEnabled && _settings.SlowKeysEnabled;
            _slowKeys.HoldThresholdMs = _settings.SlowKeysMs;
            if (!_slowKeys.Enabled)
            {
                _slowKeys.Reset();
            }
        }

        private void SettingChanged(object sender, RoutedEventArgs e)
        {
            if (_isLoadingUi || _settings == null) return;

            _settings.MouseSmoothingEnabled = MouseSmoothingCheck.IsChecked == true;
            _settings.SmoothingStrength = Math.Round(SmoothingSlider.Value, 2);
            _settings.DeadzoneRadius = (int)Math.Round(DeadzoneSlider.Value);
            _settings.JerkFilterEnabled = JerkFilterCheck.IsChecked == true;
            _settings.MaxSpeedPxPerSec = (int)Math.Round(MaxSpeedSlider.Value);

            _settings.UiAssistEnabled = UiAssistCheck.IsChecked == true;
            _settings.TargetSlowdownFactor = Math.Round(SlowdownSlider.Value, 2);

            _settings.ClickFilterEnabled = ClickFilterCheck.IsChecked == true;
            _settings.ClickDebounceMs = (int)Math.Round(ClickDebounceSlider.Value);
            _settings.BlockClickDuringSpike = BlockClickDuringSpikeCheck.IsChecked == true;
            _settings.ScrollFilterEnabled = ScrollFilterCheck.IsChecked == true;
            _settings.BlockExtraMouseButtons = BlockExtraButtonsCheck.IsChecked == true;
            _settings.ClickFreezeEnabled = ClickFreezeCheck.IsChecked == true;
            _settings.ClickFreezeMs = (int)Math.Round(ClickFreezeSlider.Value);
            _settings.ClickLockEnabled = ClickLockCheck.IsChecked == true;
            _settings.ClickLockHoldMs = (int)Math.Round(ClickLockHoldSlider.Value);
            _settings.DwellClickEnabled = DwellClickCheck.IsChecked == true;
            _settings.DwellClickMs = (int)Math.Round(DwellClickSlider.Value);

            _settings.KeyFilterEnabled = KeyFilterCheck.IsChecked == true;
            _settings.KeyDebounceMs = (int)Math.Round(KeyDebounceSlider.Value);
            _settings.SlowKeysEnabled = SlowKeysCheck.IsChecked == true;
            _settings.SlowKeysMs = (int)Math.Round(SlowKeysSlider.Value);
            _settings.StatusNotificationsEnabled = StatusNotifyCheck.IsChecked == true;

            UpdateValueLabels();
            UpdateProfileUi();
            ApplySettingsToFilters();
            _settingsService.Save(_settings);
        }

        private void StartupCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_isLoadingUi || _settings == null) return;

            bool enable = StartupCheck.IsChecked == true;
            _settings.StartWithWindows = enable;
            StartupService.SetEnabled(enable);
            _settingsService.Save(_settings);
        }

        private void ToggleMasterState()
        {
            _settings.MasterEnabled = !_settings.MasterEnabled;
            _mouseSmoother.Reset();
            _debouncer.Reset();
            _clickAssist.Reset();
            _slowKeys.Reset();
            _dwellIndicator.HideIndicator();
            ApplySettingsToFilters();
            UpdateMasterStatusUi();
            _settingsService.Save(_settings);

            if (_settings.StatusNotificationsEnabled)
            {
                System.Media.SystemSounds.Beep.Play();
                StatusToastWindow.ShowStatus(_settings.MasterEnabled, _settings.ThemeMode);
            }
        }

        private void UpdateMasterStatusUi()
        {
            bool active = _settings.MasterEnabled;
            bool isLight = string.Equals(_settings.ThemeMode, "Light", StringComparison.OrdinalIgnoreCase);

            StatusTitleText.Text = LocalizationService.T(active ? "StatusActive" : "StatusPaused");
            StatusTitleText.Foreground = new SolidColorBrush(active
                ? (isLight ? Color.FromRgb(29, 78, 216) : Color.FromRgb(96, 165, 250))
                : (isLight ? Color.FromRgb(161, 98, 7) : Color.FromRgb(250, 204, 21)));

            if (active)
            {
                MasterToggleButton.Content = LocalizationService.T("BtnPause");
                MasterToggleButton.Background = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                MasterToggleButton.Foreground = Brushes.White;
                MasterToggleButton.BorderBrush = new SolidColorBrush(Color.FromRgb(147, 197, 253));
            }
            else
            {
                MasterToggleButton.Content = LocalizationService.T("BtnResume");
                MasterToggleButton.Background = new SolidColorBrush(Color.FromRgb(250, 204, 21));
                MasterToggleButton.Foreground = new SolidColorBrush(Color.FromRgb(17, 24, 39));
                MasterToggleButton.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 240, 138));
            }

            _trayService.UpdateState(active);
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = new System.Windows.Controls.ContextMenu
            {
                PlacementTarget = LanguageButton,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
                FontSize = 15
            };

            foreach (var (code, name) in LocalizationService.SupportedLanguages)
            {
                bool isCurrent = string.Equals(code, LocalizationService.CurrentLanguage, StringComparison.OrdinalIgnoreCase);
                var item = new System.Windows.Controls.MenuItem
                {
                    Header = isCurrent ? $"✓ {name}" : $"   {name}",
                    Padding = new Thickness(10, 6, 14, 6),
                    Tag = code
                };
                item.Click += (_, _) => SelectLanguage(code);
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        private void SelectLanguage(string languageCode)
        {
            _settings.Language = languageCode;
            LocalizationService.CurrentLanguage = languageCode;
            ApplyLocalization();
            ApplyTheme(_settings.ThemeMode);
            UpdateMasterStatusUi();
            UpdateValueLabels();
            UpdateStatsText();
            _settingsService.Save(_settings);
        }

        private void ApplyLocalization()
        {
            Title = LocalizationService.T("AppTitle");
            WindowTitleText.Text = Title;
            LanguageButton.Content = $"🌐 {LocalizationService.GetLanguageDisplayName(LocalizationService.CurrentLanguage)}";

            CalCardTitleText.Text = LocalizationService.T("CalCardTitle");
            CalCardDescText.Text = LocalizationService.T("CalCardDesc");
            CalibrateButton.Content = LocalizationService.T("BtnCalibrate");

            ProfilesTitleText.Text = LocalizationService.T("ProfilesTitle");
            CustomProfileText.Text = LocalizationService.T("ProfileCustom");
            ProfileMildButton.Content = LocalizationService.T("ProfileMild");
            ProfileBalancedButton.Content = LocalizationService.T("ProfileBalanced");
            ProfileStrongButton.Content = LocalizationService.T("ProfileStrong");
            ProfileLowLatencyButton.Content = LocalizationService.T("ProfileLowLatency");

            MouseSmoothingCheck.Content = LocalizationService.T("ChkMouseSmooth");
            SmoothStrengthLabel.Text = LocalizationService.T("LblSmoothStrength");
            DeadzoneLabel.Text = LocalizationService.T("LblDeadzone");
            JerkFilterCheck.Content = LocalizationService.T("ChkJerkFilter");
            JerkSpeedLabel.Text = LocalizationService.T("LblJerkSpeed");

            UiAssistCheck.Content = LocalizationService.T("ChkUiAssist");
            ButtonSpeedLabel.Text = LocalizationService.T("LblButtonSpeed");

            ClickFilterCheck.Content = LocalizationService.T("ChkClickFilter");
            ClickRepeatLabel.Text = LocalizationService.T("LblBlockRepeat");
            BlockClickDuringSpikeCheck.Content = LocalizationService.T("ChkClickOnSpike");
            ScrollFilterCheck.Content = LocalizationService.T("ChkScrollFilter");
            BlockExtraButtonsCheck.Content = LocalizationService.T("ChkBlockExtraButtons");
            ClickFreezeCheck.Content = LocalizationService.T("ChkClickFreeze");
            ClickHoldLabel.Text = LocalizationService.T("LblClickHold");
            ClickLockCheck.Content = LocalizationService.T("ChkClickLock");
            ClickLockHoldLabel.Text = LocalizationService.T("LblClickLockHold");
            DwellClickCheck.Content = LocalizationService.T("ChkDwellClick");
            DwellDelayLabel.Text = LocalizationService.T("LblDwellDelay");

            KeyFilterCheck.Content = LocalizationService.T("ChkKeyFilter");
            KeyRepeatLabel.Text = LocalizationService.T("LblBlockRepeat");
            SlowKeysCheck.Content = LocalizationService.T("ChkSlowKeys");
            SlowKeysHoldLabel.Text = LocalizationService.T("LblSlowKeysHold");
            StatusNotifyCheck.Content = LocalizationService.T("ChkStatusNotify");
            StartupCheck.Content = LocalizationService.T("ChkStartup");

            ResetButton.Content = LocalizationService.T("BtnReset");
            HideToTrayButton.Content = LocalizationService.T("BtnHideTray");
            ExitButton.Content = LocalizationService.T("BtnExit");
            AdvancedOptionsButton.Content = LocalizationService.T(_showAdvanced ? "BtnAdvancedHide" : "BtnAdvancedShow");

            _trayService.RefreshLocalization();
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            string next = _settings.ThemeMode switch
            {
                "Dark" => "Light",
                "Light" => "HighContrast",
                _ => "Dark"
            };
            _settings.ThemeMode = next;
            ApplyTheme(next);
            UpdateMasterStatusUi();
            UpdateProfileUi();
            _settingsService.Save(_settings);
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string profileId)
            {
                SelectProfile(profileId);
            }
        }

        private void SelectProfile(string profileId)
        {
            if (!ProfileService.ApplyProfile(_settings, profileId)) return;

            _mouseSmoother.Reset();
            _debouncer.Reset();
            _clickAssist.Reset();
            _slowKeys.Reset();
            _dwellIndicator.HideIndicator();
            LoadSettingsToUi();
            ApplySettingsToFilters();
            _settingsService.Save(_settings);
        }

        private void UpdateProfileUi()
        {
            string activeId = ProfileService.DetectProfile(_settings);
            CustomProfileBadge.Visibility = activeId == ProfileService.CustomProfileId
                ? Visibility.Visible
                : Visibility.Collapsed;

            var buttons = new[]
            {
                ProfileMildButton,
                ProfileBalancedButton,
                ProfileStrongButton,
                ProfileLowLatencyButton
            };

            var activeBg = (Brush)Application.Current.Resources["AccentBlue"];
            var activeBorder = new SolidColorBrush(Color.FromRgb(147, 197, 253));
            var defaultBg = (Brush)Application.Current.Resources["BtnSecondaryBg"];
            var defaultFg = (Brush)Application.Current.Resources["TextPrimary"];
            var defaultBorder = (Brush)Application.Current.Resources["BorderCard"];

            foreach (var btn in buttons)
            {
                bool isSelected = string.Equals(btn.Tag as string, activeId, StringComparison.OrdinalIgnoreCase);
                btn.Background = isSelected ? activeBg : defaultBg;
                btn.Foreground = isSelected ? Brushes.White : defaultFg;
                btn.BorderBrush = isSelected ? activeBorder : defaultBorder;
            }

            _trayService.UpdateProfile(activeId);
        }

        private void ApplyTheme(string mode)
        {
            var res = Application.Current.Resources;
            switch (mode)
            {
                case "Light":
                    res["BgWindow"] = new SolidColorBrush(Color.FromRgb(243, 244, 246));
                    res["BgCard"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                    res["BorderCard"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                    res["TextPrimary"] = new SolidColorBrush(Color.FromRgb(17, 24, 39));
                    res["TextSecondary"] = new SolidColorBrush(Color.FromRgb(55, 65, 81));
                    res["BtnSecondaryBg"] = new SolidColorBrush(Color.FromRgb(226, 232, 240));
                    res["BtnExitBg"] = new SolidColorBrush(Color.FromRgb(229, 231, 235));
                    ThemeButton.Content = LocalizationService.T("ThemeLight");
                    break;

                case "HighContrast":
                    res["BgWindow"] = new SolidColorBrush(Color.FromRgb(0, 0, 0));
                    res["BgCard"] = new SolidColorBrush(Color.FromRgb(12, 12, 12));
                    res["BorderCard"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                    res["TextPrimary"] = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                    res["TextSecondary"] = new SolidColorBrush(Color.FromRgb(250, 204, 21));
                    res["BtnSecondaryBg"] = new SolidColorBrush(Color.FromRgb(24, 24, 27));
                    res["BtnExitBg"] = new SolidColorBrush(Color.FromRgb(30, 30, 30));
                    ThemeButton.Content = LocalizationService.T("ThemeContrast");
                    break;

                default:
                    res["BgWindow"] = new SolidColorBrush(Color.FromRgb(24, 26, 31));
                    res["BgCard"] = new SolidColorBrush(Color.FromRgb(34, 38, 46));
                    res["BorderCard"] = new SolidColorBrush(Color.FromRgb(59, 66, 82));
                    res["TextPrimary"] = new SolidColorBrush(Color.FromRgb(243, 244, 246));
                    res["TextSecondary"] = new SolidColorBrush(Color.FromRgb(203, 213, 225));
                    res["BtnSecondaryBg"] = new SolidColorBrush(Color.FromRgb(51, 65, 85));
                    res["BtnExitBg"] = new SolidColorBrush(Color.FromRgb(55, 65, 81));
                    ThemeButton.Content = LocalizationService.T("ThemeDark");
                    break;
            }
        }

        private void UpdateValueLabels()
        {
            SmoothingValueText.Text = $"{(int)Math.Round(SmoothingSlider.Value * 100)}%";
            DeadzoneValueText.Text = $"{(int)Math.Round(DeadzoneSlider.Value)} px";
            MaxSpeedValueText.Text = LocalizationService.F("UnitPxPerSec", (int)Math.Round(MaxSpeedSlider.Value));
            SlowdownValueText.Text = $"{(int)Math.Round(SlowdownSlider.Value * 100)}%";
            ClickDebounceValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(ClickDebounceSlider.Value));
            ClickFreezeValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(ClickFreezeSlider.Value));
            ClickLockHoldValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(ClickLockHoldSlider.Value));
            DwellClickValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(DwellClickSlider.Value));
            KeyDebounceValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(KeyDebounceSlider.Value));
            SlowKeysValueText.Text = LocalizationService.F("UnitMs", (int)Math.Round(SlowKeysSlider.Value));
        }

        private void UpdateStatsText()
        {
            StatsText.Text = LocalizationService.F(
                "StatsFormat",
                _debouncer.SuppressedClicksCount,
                _debouncer.SuppressedKeysCount + _slowKeys.SuppressedCount);
        }

        private void MasterToggleButton_Click(object sender, RoutedEventArgs e) => ToggleMasterState();

        private void CalibrateButton_Click(object sender, RoutedEventArgs e)
        {
            var previousSettings = _settings;
            _isCalibrating = true;
            try
            {
                var dlg = new CalibrationWindow(_calibrationService, _settings, _currentScale)
                {
                    Owner = this
                };
                dlg.RecordingStarted += () => _isCalibrating = true;
                dlg.SettingsAutoApplied += applied =>
                {
                    _settings = applied;
                    _isCalibrating = false;
                    _mouseSmoother.Reset();
                    _debouncer.Reset();
                    _clickAssist.Reset();
                    LoadSettingsToUi();
                    ApplySettingsToFilters();
                    _settingsService.Save(_settings);
                };

                if (dlg.ShowDialog() == true && dlg.RecommendedSettings != null)
                {
                    _settings = dlg.RecommendedSettings;
                    _mouseSmoother.Reset();
                    _debouncer.Reset();
                    _clickAssist.Reset();
                    LoadSettingsToUi();
                    ApplySettingsToFilters();
                    _settingsService.Save(_settings);
                }
                else
                {
                    _settings = previousSettings;
                    _mouseSmoother.Reset();
                    _debouncer.Reset();
                    _clickAssist.Reset();
                    LoadSettingsToUi();
                    ApplySettingsToFilters();
                    _settingsService.Save(_settings);
                }
            }
            finally
            {
                _calibrationService.StopRecording();
                _isCalibrating = false;
                _mouseSmoother.Reset();
                _debouncer.Reset();
                _clickAssist.Reset();
            }
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            bool startup = _settings.StartWithWindows;
            string theme = _settings.ThemeMode;
            string lang = _settings.Language;
            _settings = new AppSettings
            {
                StartWithWindows = startup,
                ThemeMode = theme,
                Language = lang
            };
            _mouseSmoother.Reset();
            _debouncer.Reset();
            _clickAssist.Reset();
            _slowKeys.Reset();
            _dwellIndicator.HideIndicator();
            LoadSettingsToUi();
            ApplySettingsToFilters();
            _settingsService.Save(_settings);
        }

        private void HideToTrayButton_Click(object sender, RoutedEventArgs e) => Hide();

        private void RestoreFromTray()
        {
            Show();
            if (_settings.UiScale <= 0)
            {
                ApplyUiScale(UiScaleHelper.ComputeAutoScale(this));
            }
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
        }

        private void AdvancedOptionsButton_Click(object sender, RoutedEventArgs e)
        {
            _showAdvanced = !_showAdvanced;
            AdvancedOptionsPanel.Visibility = _showAdvanced ? Visibility.Visible : Visibility.Collapsed;
            AdvancedOptionsButton.Content = LocalizationService.T(_showAdvanced ? "BtnAdvancedHide" : "BtnAdvancedShow");
        }

        private void ZoomOutButton_Click(object sender, RoutedEventArgs e)
            => ChangeManualScale(-UiScaleHelper.ScaleStep);

        private void ZoomInButton_Click(object sender, RoutedEventArgs e)
            => ChangeManualScale(UiScaleHelper.ScaleStep);

        private void ChangeManualScale(double delta)
        {
            double next = UiScaleHelper.ClampScale(_currentScale + delta);
            _settings.UiScale = next;
            ApplyUiScale(next);
            _settingsService.Save(_settings);
        }

        private void ResetScaleToAuto()
        {
            _settings.UiScale = 0;
            ApplyUiScale(UiScaleHelper.ComputeAutoScale(this));
            _settingsService.Save(_settings);
        }

        private void ApplyUiScale(double scale)
        {
            _currentScale = UiScaleHelper.ClampScale(scale);
            UiScaleTransform.ScaleX = _currentScale;
            UiScaleTransform.ScaleY = _currentScale;
            MainWindowChrome.CaptionHeight = 42 * _currentScale;
            ZoomPercentText.Text = $"{(int)Math.Round(_currentScale * 100)}%";
            ZoomOutButton.IsEnabled = _currentScale > UiScaleHelper.MinScale + 0.001;
            ZoomInButton.IsEnabled = _currentScale < UiScaleHelper.MaxScale - 0.001;

            UiScaleHelper.ApplyWindowBounds(
                this,
                BaseWindowWidth,
                BaseWindowHeight,
                BaseMinWidth,
                BaseMinHeight,
                _currentScale);
        }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if ((System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) ==
                System.Windows.Input.ModifierKeys.Control)
            {
                if (e.Key == System.Windows.Input.Key.OemPlus || e.Key == System.Windows.Input.Key.Add)
                {
                    ChangeManualScale(UiScaleHelper.ScaleStep);
                    e.Handled = true;
                    return;
                }
                if (e.Key == System.Windows.Input.Key.OemMinus || e.Key == System.Windows.Input.Key.Subtract)
                {
                    ChangeManualScale(-UiScaleHelper.ScaleStep);
                    e.Handled = true;
                    return;
                }
                if (e.Key == System.Windows.Input.Key.D0 || e.Key == System.Windows.Input.Key.NumPad0)
                {
                    ResetScaleToAuto();
                    e.Handled = true;
                    return;
                }
            }

            base.OnPreviewKeyDown(e);
        }

        private void SliderStep_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is System.Windows.Controls.Slider slider)
            {
                double dir = string.Equals(btn.Content?.ToString(), "+", StringComparison.Ordinal) ? 1.0 : -1.0;
                double step = slider.TickFrequency > 0 ? slider.TickFrequency : 1.0;
                double next = Math.Max(slider.Minimum, Math.Min(slider.Maximum, slider.Value + dir * step));
                slider.Value = Math.Round(next, 4);
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        private void CloseWindowButton_Click(object sender, RoutedEventArgs e) => Close();

        private void UpdateWindowStateChrome()
        {
            bool isMax = WindowState == WindowState.Maximized;
            WindowRootBorder.Padding = isMax ? new Thickness(7) : new Thickness(0);
            MaximizeButton.Content = isMax ? "❐" : "□";
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e) => ExitApplication();

        private void ExitApplication()
        {
            _isExiting = true;
            _statsTimer.Stop();
            _dwellTimer.Stop();
            _clickAssist.Reset();
            _slowKeys.Reset();
            _dwellIndicator.Close();
            _hotkeyManager.Dispose();
            _mouseHook.Dispose();
            _keyboardHook.Dispose();
            _uiAssist.Dispose();
            _trayService.Dispose();
            Application.Current.Shutdown();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }
    }
}
