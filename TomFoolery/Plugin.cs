using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using TomFoolery.Core;
using TomFoolery.Windows;

namespace TomFoolery;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/tomfoolery";

    private readonly WindowSystem windowSystem = new("TomFoolery");
    private readonly MainWindow mainWindow;
    private readonly LogWindow logWindow;
    private readonly ChangelogWindow changelogWindow;
    private readonly Prankster prankster;
    private DevBridge? devBridge;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Services>();
        var config = Configuration.Load(pluginInterface);
        Diagnostics.Start(config.DebugTrace);
        var current = typeof(Plugin).Assembly.GetName().Version ?? new Version();
        var all = LoadChangelog();
        // Dev builds keep the csproj version, so notes for the next release would otherwise be hidden.
        var releases = pluginInterface.IsDev ? all : Changelog.Shipped(all, current);
        var seenUpTo = releases.Select(r => r.Version).Append(current).Max()!;
        this.changelogWindow = new ChangelogWindow(releases, config, () => MarkSeen(config, seenUpTo));
        this.prankster = new Prankster(config);
        this.logWindow = new LogWindow(this.prankster);
        this.mainWindow = new MainWindow(config, this.prankster, this.logWindow);
        this.windowSystem.AddWindow(this.mainWindow);
        this.windowSystem.AddWindow(this.logWindow);
        this.windowSystem.AddWindow(this.changelogWindow);

        var unseen = Changelog.Unseen(releases, config.LastSeenVersion, freshInstall: pluginInterface.Reason == PluginLoadReason.Installer);
        Diagnostics.Event($"changelog: last seen {config.LastSeenVersion ?? "none"}, running {current}, {releases.Count} releases, {unseen.Count} unseen");
        if (unseen.Count > 0)
            this.changelogWindow.Show(unseen);
        else
            MarkSeen(config, seenUpTo);

        // Dalamud never calls Dispose on a plugin whose ctor threw, so tear down ourselves.
        try
        {
            pluginInterface.UiBuilder.Draw += this.windowSystem.Draw;
            pluginInterface.UiBuilder.OpenMainUi += this.OpenMain;
            pluginInterface.UiBuilder.OpenConfigUi += this.OpenMain;
            Services.CommandManager.AddHandler(CommandName, new CommandInfo((_, args) => this.OnCommand(args))
            {
                HelpMessage = "Open TomFoolery. /tomfoolery on|off switches targeting.",
            });
            this.devBridge = new DevBridge(
                "TomFoolery",
                () => new { windowOpen = this.mainWindow.IsOpen, changelogOpen = this.changelogWindow.IsOpen, lastSeen = config.LastSeenVersion, discordDismissed = config.DiscordNoticeDismissed, trace = Diagnostics.Enabled, active = this.prankster.Active, unique = this.prankster.Unique, recent = this.prankster.Recent, loop = config.Loop, holdMs = config.HoldMs, fresh = this.prankster.Fresh, stopReason = this.prankster.StopReason },
                new Dictionary<string, Action>
                {
                    ["open"] = this.OpenMain,
                    ["close"] = () => this.mainWindow.IsOpen = false,
                    ["log"] = this.logWindow.Toggle,
                    ["clear"] = this.prankster.Clear,
                    ["changelog"] = () => this.changelogWindow.Show(releases),
                    ["close-changelog"] = () => this.changelogWindow.IsOpen = false,
                    ["discord-reset"] = () => config.DiscordNoticeDismissed = false,
                    ["trace-on"] = () => Diagnostics.Enabled = true,
                    ["trace-off"] = () => Diagnostics.Enabled = false,
                    ["on"] = this.prankster.Start,
                    ["off"] = () => this.prankster.Stop("dev bridge"),
                    ["loop-on"] = () => config.Loop = true,
                    ["loop-off"] = () => config.Loop = false,
                });
        }
        catch
        {
            this.Teardown();
            throw;
        }
    }

    public void Dispose() => this.Teardown();

    private void Teardown()
    {
        this.prankster.Dispose();
        this.devBridge?.Dispose();
        Services.CommandManager.RemoveHandler(CommandName);
        Services.PluginInterface.UiBuilder.OpenConfigUi -= this.OpenMain;
        Services.PluginInterface.UiBuilder.OpenMainUi -= this.OpenMain;
        Services.PluginInterface.UiBuilder.Draw -= this.windowSystem.Draw;
        this.windowSystem.RemoveAllWindows();
    }

    private static IReadOnlyList<Release> LoadChangelog()
    {
        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream("CHANGELOG.md");
        if (stream is null)
            return [];
        using var reader = new StreamReader(stream);
        return Changelog.Parse(reader.ReadToEnd());
    }

    private static void MarkSeen(Configuration config, Version seen)
    {
        var version = seen.ToString();
        if (config.LastSeenVersion == version)
            return;
        config.LastSeenVersion = version;
        config.Save();
        Diagnostics.Event($"changelog seen up to {version}");
    }

    private void OnCommand(string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "on":
                this.prankster.Start();
                break;
            case "off":
                this.prankster.Stop("command");
                break;
            default:
                this.mainWindow.Toggle();
                break;
        }
    }

    private void OpenMain() => this.mainWindow.IsOpen = true;
}
