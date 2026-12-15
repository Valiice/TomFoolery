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
    private const float HoldDragSpeed = 2;

    private static readonly string Title = "TomFoolery".ToUpperInvariant();

    private readonly Configuration config;
    private readonly Prankster prankster;
    private readonly LogWindow log;
    private bool showSettings;
    private bool saveQueued;
    private int shownUnique = -1;
    private int shownFresh = -1;
    private string uniqueText = string.Empty;
    private string freshText = string.Empty;

    public MainWindow(Configuration config, Prankster prankster, LogWindow log)
        : base("TomFoolery###TomFooleryMain", Theme.CardFlags)
    {
        this.config = config;
        this.prankster = prankster;
        this.log = log;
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
        if (this.shownUnique != this.prankster.Unique)
        {
            this.shownUnique = this.prankster.Unique;
            this.uniqueText = this.shownUnique == 1 ? "1 player" : $"{this.shownUnique} players";
        }

        Theme.Pill(this.uniqueText, Theme.Blue, "Different players targeted this run.");
        if (this.prankster.Active)
        {
            ImGui.SameLine();
            if (this.shownFresh != this.prankster.Fresh)
            {
                this.shownFresh = this.prankster.Fresh;
                this.freshText = $"{this.shownFresh} new nearby";
            }

            Theme.Pill(this.freshText, Theme.Amber);
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Log"))
            this.log.Toggle();

        ImGui.SameLine();
        if (ImGui.SmallButton("Clear"))
            this.prankster.Clear();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Forget everyone targeted so far, so they can be targeted again.");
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
        if (this.DragInt("Hold time (ms)", ref hold, HoldDragSpeed, Configuration.MinHoldMs, Configuration.MaxHoldMs, Configuration.DefaultHoldMs))
            this.config.HoldMs = hold;

        var human = this.config.HumanTiming;
        if (this.Checkbox("Human-like timing", ref human, "Randomly varies each hold so it never ticks at a steady beat."))
            this.config.HumanTiming = human;

        using (ImRaii.Disabled(!human))
        {
            var jitter = this.config.JitterPercent;
            if (this.SliderInt("Jitter (%)", ref jitter, 0, 100, Configuration.DefaultJitterPercent))
                this.config.JitterPercent = jitter;
        }

        var range = this.config.Range;
        var rangeChanged = ImGui.SliderFloat("Range (yalms)", ref range, Configuration.MinRange, Configuration.MaxRange, "%.0f", ImGuiSliderFlags.AlwaysClamp);
        if (this.Committed(rangeChanged, Theme.ResetOnRightClick(ref range, Configuration.DefaultRange)))
            this.config.Range = MathF.Round(range);

        var loop = this.config.Loop;
        if (this.Checkbox("Loop", ref loop, "Start over once everyone in range has been targeted."))
            this.config.Loop = loop;

        using (ImRaii.Disabled(loop))
        {
            var forget = this.config.ForgetMinutes;
            if (this.SliderInt("Forget after (min)", ref forget, Configuration.MinForgetMinutes, Configuration.MaxForgetMinutes, Configuration.DefaultForgetMinutes))
                this.config.ForgetMinutes = forget;
        }

        if (this.saveQueued)
        {
            this.saveQueued = false;
            this.config.Save();
        }

        ImGui.Separator();
    }

    private bool SliderInt(string label, ref int value, int min, int max, int fallback)
    {
        var changed = ImGui.SliderInt(label, ref value, min, max, "%d", ImGuiSliderFlags.AlwaysClamp);
        return this.Committed(changed, Theme.ResetOnRightClick(ref value, fallback));
    }

    private bool DragInt(string label, ref int value, float speed, int min, int max, int fallback)
    {
        var changed = ImGui.DragInt(label, ref value, speed, min, max, "%d", ImGuiSliderFlags.AlwaysClamp);
        return this.Committed(changed, Theme.ResetOnRightClick(ref value, fallback));
    }

    // Saves once the drag ends instead of writing the config file every frame of it.
    private bool Committed(bool changed, bool reset)
    {
        this.saveQueued |= reset || ImGui.IsItemDeactivatedAfterEdit();
        return changed || reset;
    }

    private bool Checkbox(string label, ref bool value, string tooltip)
    {
        var changed = ImGui.Checkbox(label, ref value);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);

        this.saveQueued |= changed;
        return changed;
    }
}
