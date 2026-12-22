using System.Runtime.Serialization;

namespace TremorGuard.Models
{
    [DataContract]
    public sealed class AppSettings
    {
        [DataMember] public bool MasterEnabled { get; set; } = true;

        [DataMember] public bool MouseSmoothingEnabled { get; set; } = true;
        [DataMember] public double SmoothingStrength { get; set; } = 0.50;
        [DataMember] public int DeadzoneRadius { get; set; } = 3;

        [DataMember] public bool JerkFilterEnabled { get; set; } = true;
        [DataMember] public int MaxSpeedPxPerSec { get; set; } = 2600;

        [DataMember] public bool UiAssistEnabled { get; set; } = true;
        [DataMember] public double TargetSlowdownFactor { get; set; } = 0.65;

        [DataMember] public bool ClickFreezeEnabled { get; set; } = true;
        [DataMember] public int ClickFreezeMs { get; set; } = 200;

        [DataMember] public bool ClickFilterEnabled { get; set; } = true;
        [DataMember] public int ClickDebounceMs { get; set; } = 150;
        [DataMember] public bool BlockClickDuringSpike { get; set; } = true;
        [DataMember] public bool ScrollFilterEnabled { get; set; } = true;
        [DataMember] public bool ClickLockEnabled { get; set; } = false;
        [DataMember] public int ClickLockHoldMs { get; set; } = 600;
        [DataMember] public bool DwellClickEnabled { get; set; } = false;
        [DataMember] public int DwellClickMs { get; set; } = 1000;

        [DataMember] public bool KeyFilterEnabled { get; set; } = true;
        [DataMember] public int KeyDebounceMs { get; set; } = 100;

        [DataMember] public bool StatusNotificationsEnabled { get; set; } = true;
        [DataMember] public bool StartWithWindows { get; set; } = false;
        [DataMember] public bool StartMinimized { get; set; } = false;
        [DataMember] public string ThemeMode { get; set; } = "Dark";
        [DataMember] public string Language { get; set; } = "en";
        [DataMember] public double UiScale { get; set; } = 0;
    }
}
