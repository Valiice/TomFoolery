using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace TomFoolery.Windows;

public class LogWindow : Window
{
    private const float MinWidth = 220;
    private const float MaxHeight = 400;

    private readonly Prankster prankster;

    public LogWindow(Prankster prankster)
        : base("TomFoolery log###TomFooleryLog", Theme.CardFlags)
    {
        this.prankster = prankster;
        this.SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(MinWidth, 0), MaximumSize = new Vector2(float.MaxValue, MaxHeight) };
    }

    public override void PreDraw() => Theme.PushWindow();

    public override void PostDraw() => Theme.PopWindow();

    public override void Draw()
    {
        var open = this.IsOpen;
        Theme.CloseHeader("RECENT TARGETS", ref open, "Close the log.");
        this.IsOpen = open;

        var recent = this.prankster.Recent;
        if (recent.Count == 0)
            ImGui.TextColored(Theme.Muted, "Nobody yet.");

        for (var i = 0; i < recent.Count; i++)
            ImGui.TextColored(i == 0 ? Theme.Bright : Theme.Muted, recent[i]);
    }
}
