using System.Runtime.Serialization;

namespace TremorGuard.Models
{
    [DataContract]
    public sealed class AppSettings
    {
        [DataMember] public bool MasterEnabled { get; set; } = true;

        [DataMember] public bool MouseSmoothingEnabled { get; set; } = true;
        [DataMember] public double SmoothingStrength { get; set; } = 0.60;
        [DataMember] public int DeadzoneRadius { get; set; } = 3;

        [DataMember] public bool UiAssistEnabled { get; set; } = true;
        [DataMember] public double TargetSlowdownFactor { get; set; } = 0.45;

        [DataMember] public bool ClickFilterEnabled { get; set; } = true;
        [DataMember] public int ClickDebounceMs { get; set; } = 120;

        [DataMember] public bool KeyFilterEnabled { get; set; } = true;
        [DataMember] public int KeyDebounceMs { get; set; } = 100;

        [DataMember] public bool StartWithWindows { get; set; } = false;
        [DataMember] public bool StartMinimized { get; set; } = false;
    }
}
