using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace TomFoolery.Windows;

public class MainWindow : Window
{
    private const float MinWidth = 260;
    private const float NoticeWidth = 300;

    private static readonly string Title = "TomFoolery".ToUpperInvariant();

    private readonly Configuration config;
    private bool showSettings;

    public MainWindow(Configuration config)
        : base("TomFoolery###TomFooleryMain", Theme.CardFlags)
    {
        this.config = config;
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

        ImGui.TextColored(Theme.Bright, "Nothing here yet.");
        Theme.Pill("ready", Theme.Green, "Replace this with real content.");
    }

    private void DrawSettings()
    {
        using var colors = Theme.ControlColors();
        using var style = Theme.ControlStyle();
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
}
