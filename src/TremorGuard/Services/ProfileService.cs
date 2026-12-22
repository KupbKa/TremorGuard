using System;
using System.Collections.Generic;
using TremorGuard.Models;

namespace TremorGuard.Services
{
    public sealed class InputProfile
    {
        public string Id { get; }
        public string LocalizationKey { get; }
        public Action<AppSettings> Apply { get; }
        public Func<AppSettings, bool> Matches { get; }

        public InputProfile(
            string id,
            string localizationKey,
            Action<AppSettings> apply,
            Func<AppSettings, bool> matches)
        {
            Id = id;
            LocalizationKey = localizationKey;
            Apply = apply;
            Matches = matches;
        }
    }

    public static class ProfileService
    {
        public const string CustomProfileId = "Custom";
        public const string MildId = "Mild";
        public const string BalancedId = "Balanced";
        public const string StrongId = "Strong";
        public const string LowLatencyId = "LowLatency";

        public static IReadOnlyList<InputProfile> Presets { get; } = new List<InputProfile>
        {
            new InputProfile(
                MildId,
                "ProfileMild",
                s => ApplyValues(s, true, 0.30, 1, true, 3400, true, 0.80, true, 120, true, 100, true, true, true, 70),
                s => MatchesValues(s, true, 0.30, 1, true, 3400, true, 0.80, true, 120, true, 100, true, true, true, 70)),
            new InputProfile(
                BalancedId,
                "ProfileBalanced",
                s => ApplyValues(s, true, 0.50, 3, true, 2600, true, 0.65, true, 200, true, 150, true, true, true, 100),
                s => MatchesValues(s, true, 0.50, 3, true, 2600, true, 0.65, true, 200, true, 150, true, true, true, 100)),
            new InputProfile(
                StrongId,
                "ProfileStrong",
                s => ApplyValues(s, true, 0.80, 6, true, 1700, true, 0.45, true, 300, true, 240, true, true, true, 160),
                s => MatchesValues(s, true, 0.80, 6, true, 1700, true, 0.45, true, 300, true, 240, true, true, true, 160)),
            new InputProfile(
                LowLatencyId,
                "ProfileLowLatency",
                s => ApplyValues(s, true, 0.15, 0, false, 4000, false, 1.00, false, 0, true, 80, false, false, true, 50),
                s => MatchesValues(s, true, 0.15, 0, false, 4000, false, 1.00, false, 0, true, 80, false, false, true, 50))
        };

        public static bool ApplyProfile(AppSettings settings, string profileId)
        {
            if (settings == null) return false;
            foreach (var preset in Presets)
            {
                if (string.Equals(preset.Id, profileId, StringComparison.OrdinalIgnoreCase))
                {
                    preset.Apply(settings);
                    return true;
                }
            }
            return false;
        }

        public static string DetectProfile(AppSettings settings)
        {
            if (settings == null) return CustomProfileId;
            foreach (var preset in Presets)
            {
                if (preset.Matches(settings))
                {
                    return preset.Id;
                }
            }
            return CustomProfileId;
        }

        private static void ApplyValues(
            AppSettings s,
            bool smoothEnabled,
            double smoothStrength,
            int deadzone,
            bool jerkEnabled,
            int maxSpeed,
            bool uiAssistEnabled,
            double slowdownFactor,
            bool clickFreezeEnabled,
            int clickFreezeMs,
            bool clickFilterEnabled,
            int clickDebounceMs,
            bool blockClickDuringSpike,
            bool scrollFilterEnabled,
            bool keyFilterEnabled,
            int keyDebounceMs)
        {
            s.MouseSmoothingEnabled = smoothEnabled;
            s.SmoothingStrength = smoothStrength;
            s.DeadzoneRadius = deadzone;
            s.JerkFilterEnabled = jerkEnabled;
            s.MaxSpeedPxPerSec = maxSpeed;
            s.UiAssistEnabled = uiAssistEnabled;
            s.TargetSlowdownFactor = slowdownFactor;
            s.ClickFreezeEnabled = clickFreezeEnabled;
            s.ClickFreezeMs = clickFreezeMs;
            s.ClickFilterEnabled = clickFilterEnabled;
            s.ClickDebounceMs = clickDebounceMs;
            s.BlockClickDuringSpike = blockClickDuringSpike;
            s.ScrollFilterEnabled = scrollFilterEnabled;
            s.KeyFilterEnabled = keyFilterEnabled;
            s.KeyDebounceMs = keyDebounceMs;
        }

        private static bool MatchesValues(
            AppSettings s,
            bool smoothEnabled,
            double smoothStrength,
            int deadzone,
            bool jerkEnabled,
            int maxSpeed,
            bool uiAssistEnabled,
            double slowdownFactor,
            bool clickFreezeEnabled,
            int clickFreezeMs,
            bool clickFilterEnabled,
            int clickDebounceMs,
            bool blockClickDuringSpike,
            bool scrollFilterEnabled,
            bool keyFilterEnabled,
            int keyDebounceMs)
        {
            return s.MouseSmoothingEnabled == smoothEnabled
                && Math.Abs(s.SmoothingStrength - smoothStrength) < 0.005
                && s.DeadzoneRadius == deadzone
                && s.JerkFilterEnabled == jerkEnabled
                && s.MaxSpeedPxPerSec == maxSpeed
                && s.UiAssistEnabled == uiAssistEnabled
                && Math.Abs(s.TargetSlowdownFactor - slowdownFactor) < 0.005
                && s.ClickFreezeEnabled == clickFreezeEnabled
                && s.ClickFreezeMs == clickFreezeMs
                && s.ClickFilterEnabled == clickFilterEnabled
                && s.ClickDebounceMs == clickDebounceMs
                && s.BlockClickDuringSpike == blockClickDuringSpike
                && s.ScrollFilterEnabled == scrollFilterEnabled
                && s.KeyFilterEnabled == keyFilterEnabled
                && s.KeyDebounceMs == keyDebounceMs;
        }
    }
}
