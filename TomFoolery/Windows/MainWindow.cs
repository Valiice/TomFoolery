using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace TomFoolery.Windows;

public class MainWindow : Window
{
    private const float MinWidth = 260;
    private const float NoticeWidth = 300;

    private static readonly string Title = "TomFoolery".ToUpperInvariant();

    private readonly Configuration config;
    private readonly Prankster prankster;
    private bool showSettings;
    private int shownTargeted = -1;
    private int shownFresh = -1;
    private string targetedText = string.Empty;
    private string freshText = string.Empty;

    public MainWindow(Configuration config, Prankster prankster)
        : base("TomFoolery###TomFooleryMain", Theme.CardFlags)
    {
        this.config = config;
        this.prankster = prankster;
        this.SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(MinWidth, 0), MaximumSize = new Vector2(float.MaxValue) };
    }

    public override void PreDraw() => Theme.PushWindow();

    public override void PostDraw() => Theme.PopWindow();

    public override void Draw()
    {
        var open = this.IsOpen;
        if (Theme.Header(Title, ref open, "Hide. /tomfoolery brings it back.", this.config.ShowHeaderLinks))
            this.showSettings = !this.showSettings;
        this.IsOpen = open;

        if (this.showSettings)
            this.DrawSettings();

        if (!this.config.DiscordNoticeDismissed)
        {
            DiscordNotice.Draw(
                this.config,
                "We now have a Discord!",
                "Help, ideas and release news for all of Vali's plugins.",
                "Join",
                NoticeWidth * ImGuiHelpers.GlobalScale,
                markNew: false);
        }

        this.DrawControls();
    }

    private void DrawControls()
    {
        var width = new Vector2(ImGui.GetContentRegionAvail().X, 0);
        if (this.prankster.Active)
        {
            if (ImGui.Button("Stop", width))
                this.prankster.Stop("switched off");
        }
        else if (ImGui.Button("Start", width))
        {
            this.prankster.Start();
        }

        if (this.prankster.Active)
            Theme.Pill("on", Theme.Green);
        else
            Theme.Pill("off", Theme.Muted, this.prankster.StopReason);

        ImGui.SameLine();
        if (this.shownTargeted != this.prankster.Targeted)
        {
            this.shownTargeted = this.prankster.Targeted;
            this.targetedText = $"{this.shownTargeted} targeted";
        }

        Theme.Pill(this.targetedText, Theme.Blue);
        if (!this.prankster.Active)
            return;

        ImGui.SameLine();
        if (this.shownFresh != this.prankster.Fresh)
        {
            this.shownFresh = this.prankster.Fresh;
            this.freshText = $"{this.shownFresh} new nearby";
        }

        Theme.Pill(this.freshText, Theme.Amber);
    }

    private void DrawSettings()
    {
        using var colors = Theme.ControlColors();
        using var style = Theme.ControlStyle();
        this.DrawTargetingSettings();

        var trace = this.config.DebugTrace;
        if (ImGui.Checkbox("Debug trace", ref trace))
        {
            this.config.DebugTrace = Diagnostics.Enabled = trace;
            this.config.Save();
            Diagnostics.Event("trace enabled");
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip($"Records what the plugin sees and decides, for troubleshooting.{Environment.NewLine}{Diagnostics.TracePath}");

        var links = this.config.ShowHeaderLinks;
        if (ImGui.Checkbox("Show Support and Discord buttons", ref links))
        {
            this.config.ShowHeaderLinks = links;
            this.config.Save();
        }
    }

    private void DrawTargetingSettings()
    {
        var hold = this.config.HoldMs;
        if (ImGui.SliderInt("Hold time (ms)", ref hold, Configuration.MinHoldMs, Configuration.MaxHoldMs) | Theme.ResetOnRightClick(ref hold, Configuration.DefaultHoldMs))
        {
            this.config.HoldMs = hold;
            this.config.Save();
        }

        var human = this.config.HumanTiming;
        if (ImGui.Checkbox("Human-like timing", ref human))
        {
            this.config.HumanTiming = human;
            this.config.Save();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Randomly varies each hold so it never ticks at a steady beat.");

        using (ImRaii.Disabled(!this.config.HumanTiming))
        {
            var jitter = this.config.JitterPercent;
            if (ImGui.SliderInt("Jitter (%)", ref jitter, 0, 100) | Theme.ResetOnRightClick(ref jitter, Configuration.DefaultJitterPercent))
            {
                this.config.JitterPercent = jitter;
                this.config.Save();
            }
        }

        var range = this.config.Range;
        if (ImGui.SliderFloat("Range (yalms)", ref range, Configuration.MinRange, Configuration.MaxRange, "%.0f") | Theme.ResetOnRightClick(ref range, Configuration.DefaultRange))
        {
            this.config.Range = range;
            this.config.Save();
        }

        var loop = this.config.Loop;
        if (ImGui.Checkbox("Loop", ref loop))
        {
            this.config.Loop = loop;
            this.config.Save();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Start over once everyone in range has been targeted.");

        using (ImRaii.Disabled(this.config.Loop))
        {
            var forget = this.config.ForgetMinutes;
            if (ImGui.SliderInt("Forget after (min)", ref forget, Configuration.MinForgetMinutes, Configuration.MaxForgetMinutes) | Theme.ResetOnRightClick(ref forget, Configuration.DefaultForgetMinutes))
            {
                this.config.ForgetMinutes = forget;
                this.config.Save();
            }
        }

        ImGui.Separator();
    }
}
