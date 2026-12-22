using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using TremorGuard.Models;
using TremorGuard.Services;

namespace TremorGuard
{
    public partial class CalibrationWindow : Window
    {
        private enum Stage { Ready, Preparing, Recording, Finished }

        private const double PrepareSeconds = 1.5;
        private const double RecordSeconds = 8.0;

        private readonly HandCalibrationService _calibration;
        private readonly AppSettings _baseline;
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private readonly Stopwatch _stopwatch = new Stopwatch();

        private Stage _stage = Stage.Ready;
        public AppSettings RecommendedSettings { get; private set; }
        public event Action<AppSettings> SettingsAutoApplied;
        public event Action RecordingStarted;

        public CalibrationWindow(HandCalibrationService calibration, AppSettings baseline, double uiScale = 1.0)
        {
            InitializeComponent();
            _calibration = calibration;
            _baseline = baseline;

            double clampedScale = UiScaleHelper.ClampScale(uiScale);
            UiScaleTransform.ScaleX = clampedScale;
            UiScaleTransform.ScaleY = clampedScale;
            CalWindowChrome.CaptionHeight = 42 * clampedScale;
            UiScaleHelper.ApplyWindowBounds(this, 640, 520, 480, 400, clampedScale);

            _timer.Interval = TimeSpan.FromMilliseconds(50);
            _timer.Tick += Timer_Tick;
            ApplyLocalization();
            Loaded += (_, _) => BeginPreparation();
        }

        private void ApplyLocalization()
        {
            Title = LocalizationService.T("CalTitle");
            WindowTitleText.Text = Title;
            TitleText.Text = LocalizationService.T("CalHeader");
            InstructionText.Text = LocalizationService.T("CalIntro");
            CancelButton.Content = LocalizationService.T("CalBtnCancel");
            RetryButton.Content = LocalizationService.T("CalBtnRetry");
            PrimaryButton.Content = LocalizationService.T("CalBtnStart");
        }

        private void PrimaryButton_Click(object sender, RoutedEventArgs e)
        {
            if (_stage == Stage.Ready)
            {
                BeginPreparation();
            }
            else if (_stage == Stage.Finished && RecommendedSettings != null)
            {
                DialogResult = true;
                Close();
            }
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            BeginPreparation();
        }

        private void BeginPreparation()
        {
            _calibration.StopRecording();
            RecordingStarted?.Invoke();
            _stage = Stage.Preparing;
            _stopwatch.Restart();

            PrimaryButton.Visibility = Visibility.Collapsed;
            RetryButton.Visibility = Visibility.Collapsed;
            TimerText.Visibility = Visibility.Visible;
            ProgressBar.Visibility = Visibility.Visible;
            ProgressBar.Value = 0;

            InstructionText.Text = LocalizationService.T("CalPrepare");
            LiveStatsText.Text = "";
            _timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            double elapsed = _stopwatch.Elapsed.TotalSeconds;

            if (_stage == Stage.Preparing)
            {
                double left = Math.Max(0, PrepareSeconds - elapsed);
                TimerText.Text = LocalizationService.F("CalStartIn", left);
                if (elapsed >= PrepareSeconds)
                {
                    _stage = Stage.Recording;
                    _stopwatch.Restart();
                    _calibration.StartRecording();
                    InstructionText.Text = LocalizationService.T("CalRecording");
                }
                return;
            }

            if (_stage == Stage.Recording)
            {
                double left = Math.Max(0, RecordSeconds - elapsed);
                TimerText.Text = LocalizationService.F("CalSecLeft", left);
                ProgressBar.Value = Math.Min(RecordSeconds, elapsed);
                LiveStatsText.Text = LocalizationService.F(
                    "CalLiveStats",
                    _calibration.CurrentMaxDeviationPx,
                    _calibration.ClickCount);

                if (elapsed >= RecordSeconds)
                {
                    FinishRecording();
                }
            }
        }

        private void FinishRecording()
        {
            _timer.Stop();
            _calibration.StopRecording();
            _stage = Stage.Finished;

            var (recommended, summary) = _calibration.BuildRecommendedSettings(_baseline);
            RecommendedSettings = recommended;

            TimerText.Visibility = Visibility.Collapsed;
            ProgressBar.Visibility = Visibility.Collapsed;
            InstructionText.Text = LocalizationService.T("CalFinished");
            LiveStatsText.Text = summary;

            RetryButton.Visibility = Visibility.Visible;
            PrimaryButton.Content = LocalizationService.T("CalBtnApply");
            PrimaryButton.Visibility = Visibility.Visible;

            SettingsAutoApplied?.Invoke(recommended);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            _timer.Stop();
            _calibration.StopRecording();
            DialogResult = false;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _timer.Stop();
            _calibration.StopRecording();
            base.OnClosing(e);
        }
    }
}
