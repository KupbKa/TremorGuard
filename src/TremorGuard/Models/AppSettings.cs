using System.Runtime.Serialization;

namespace TremorGuard.Models
{
    [DataContract]
    public sealed class AppSettings
    {
        [DataMember] public bool MasterEnabled { get; set; } = true;

        [DataMember] public bool MouseSmoothingEnabled { get; set; } = true;
        [DataMember] public double SmoothingStrength { get; set; } = 0.45;
        [DataMember] public int DeadzoneRadius { get; set; } = 2;

        [DataMember] public bool JerkFilterEnabled { get; set; } = true;
        [DataMember] public int MaxSpeedPxPerSec { get; set; } = 2800;

        [DataMember] public bool UiAssistEnabled { get; set; } = true;
        [DataMember] public double TargetSlowdownFactor { get; set; } = 0.65;

        [DataMember] public bool ClickFilterEnabled { get; set; } = true;
        [DataMember] public int ClickDebounceMs { get; set; } = 140;
        [DataMember] public bool BlockClickDuringSpike { get; set; } = true;

        [DataMember] public bool KeyFilterEnabled { get; set; } = true;
        [DataMember] public int KeyDebounceMs { get; set; } = 100;

        [DataMember] public bool StartWithWindows { get; set; } = false;
        [DataMember] public bool StartMinimized { get; set; } = false;
    }
}
