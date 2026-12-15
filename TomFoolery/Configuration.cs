using Dalamud.Configuration;
using Dalamud.Plugin;

namespace TomFoolery;

public class Configuration : IPluginConfiguration
{
    public const int DefaultHoldMs = 300, MinHoldMs = 16, MaxHoldMs = 2000;
    public const int DefaultJitterPercent = 40;
    public const float DefaultRange = 30f, MinRange = 5f, MaxRange = 50f;
    public const int DefaultForgetMinutes = 10, MinForgetMinutes = 1, MaxForgetMinutes = 30;

    public int Version { get; set; } = 1;

    public bool DebugTrace { get; set; }

    public string? LastSeenVersion { get; set; }

    public bool DiscordNoticeDismissed { get; set; }

    public bool ShowHeaderLinks { get; set; } = true;

    public int HoldMs { get; set; } = DefaultHoldMs;

    public bool HumanTiming { get; set; } = true;

    public int JitterPercent { get; set; } = DefaultJitterPercent;

    public float Range { get; set; } = DefaultRange;

    public int ForgetMinutes { get; set; } = DefaultForgetMinutes;

    public bool Loop { get; set; }

    public static Configuration Load(IDalamudPluginInterface pluginInterface) =>
        pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

    public void Save() => Services.PluginInterface.SavePluginConfig(this);
}
