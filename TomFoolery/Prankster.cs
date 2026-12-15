using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using TomFoolery.Core;

namespace TomFoolery;

public sealed class Prankster : IDisposable
{
    private const int RecentCapacity = 20;

    private readonly Configuration config;
    private readonly TargetPicker picker = new();
    private readonly NearbyPlayers nearby = new();
    private readonly Random rng = new();
    private readonly List<string> recent = new(RecentCapacity);
    private TimeSpan elapsed;
    private TimeSpan hold;
    private DateTime lastSetAt;
    private ulong? lastSetId;
    private ulong lastEcho;
    private string lastNearbyTrace = string.Empty;

    public Prankster(Configuration config) => this.config = config;

    public bool Active { get; private set; }

    public int Unique => this.picker.Unique;

    public IReadOnlyList<string> Recent => this.recent;

    public int Fresh { get; private set; }

    public string? StopReason { get; private set; }

    public void Start()
    {
        if (this.Active)
            return;

        var blocked = Services.ObjectTable.LocalPlayer is null ? "no player" : BlockedReason();
        if (blocked is not null)
        {
            this.StopReason = blocked;
            Diagnostics.Event($"not started: {blocked}");
            return;
        }

        this.Active = true;
        this.StopReason = null;
        this.Fresh = 0;
        this.picker.Reset();
        this.recent.Clear();
        this.elapsed = TimeSpan.Zero;
        this.hold = this.NextHold();
        Services.Condition.ConditionChange += this.OnConditionChange;
        Services.ClientState.TerritoryChanged += this.OnTerritoryChanged;
        Services.Framework.Update += this.OnUpdate;
        Diagnostics.Event($"on: hold {this.config.HoldMs}ms human {this.config.HumanTiming} jitter {this.config.JitterPercent}% range {this.config.Range:0}y loop {this.config.Loop} forget {this.config.ForgetMinutes}m");
    }

    public void Stop(string reason)
    {
        if (!this.Active)
            return;

        Services.Framework.Update -= this.OnUpdate;
        Services.ClientState.TerritoryChanged -= this.OnTerritoryChanged;
        Services.Condition.ConditionChange -= this.OnConditionChange;
        this.Active = false;
        this.StopReason = reason;
        this.nearby.Clear();
        this.ReleaseTarget();
        Diagnostics.Event($"off: {reason}, {this.Unique} unique players");
    }

    public void Dispose() => this.Stop("unload");

    private static string? BlockedReason()
    {
        var condition = Services.Condition;
        if (condition[ConditionFlag.InCombat])
            return "in combat";
        if (condition[ConditionFlag.BoundByDuty] || condition[ConditionFlag.BoundByDuty56] || condition[ConditionFlag.BoundByDuty95])
            return "in a duty";
        return null;
    }

    private void OnConditionChange(ConditionFlag flag, bool value)
    {
        if (value && BlockedReason() is { } reason)
            this.Stop(reason);
    }

    private void OnTerritoryChanged(uint territory) => this.Stop("zone change");

    private void OnUpdate(IFramework framework)
    {
        if (Diagnostics.Enabled)
            this.TraceEcho();

        this.elapsed += framework.UpdateDelta;
        if (this.elapsed < this.hold)
            return;

        this.elapsed = TimeSpan.Zero;
        this.hold = this.NextHold();
        this.TargetNext();
    }

    private void TargetNext()
    {
        var local = Services.ObjectTable.LocalPlayer;
        if (local is null)
        {
            this.Stop("no player");
            return;
        }

        this.nearby.Scan(local, this.config.Range);
        var pick = this.picker.Next(this.nearby.Candidates, DateTime.UtcNow, TimeSpan.FromMinutes(this.config.ForgetMinutes), this.config.Loop);
        this.Fresh = pick.Fresh;
        if (Diagnostics.Enabled)
            Diagnostics.Changed(ref this.lastNearbyTrace, this.nearby.Candidates.Count == 0 ? "no players in range" : "players in range");
        if (pick.Id is not { } id)
        {
            this.ReleaseTarget();
            return;
        }

        var (player, distance) = this.nearby.Get(id);
        Services.TargetManager.Target = player;
        this.lastSetAt = DateTime.UtcNow;
        this.lastSetId = id;
        this.Remember($"{player.Name.TextValue}@{player.HomeWorld.Value.Name.ExtractText()}");
        if (!Diagnostics.Enabled)
            return;

        if (pick.Restarted)
            Diagnostics.Event("loop restart");
        Diagnostics.Event($"target {player.Name} {distance:0}y fresh {pick.Fresh} next hold {this.hold.TotalMilliseconds:0}ms");
    }

    private void Remember(string name)
    {
        if (!this.recent.Remove(name) && this.recent.Count == RecentCapacity)
            this.recent.RemoveAt(RecentCapacity - 1);
        this.recent.Insert(0, name);
    }

    private void ReleaseTarget()
    {
        if (this.lastSetId is null)
            return;

        if (Services.TargetManager.Target?.GameObjectId == this.lastSetId)
            Services.TargetManager.Target = null;
        this.lastSetId = null;
        Diagnostics.Event("released target");
    }

    private void TraceEcho()
    {
        var targetId = Services.ObjectTable.LocalPlayer?.TargetObjectId ?? 0;
        if (targetId == this.lastEcho)
            return;

        this.lastEcho = targetId;
        var since = this.lastSetAt == default ? "before any set" : $"{(DateTime.UtcNow - this.lastSetAt).TotalMilliseconds:0}ms after set";
        Diagnostics.Event($"own target now {targetId:X}, {since}");
    }

    private TimeSpan NextHold()
    {
        var jitter = this.config.HumanTiming ? this.config.JitterPercent / 100f : 0f;
        return Hold.Jittered(TimeSpan.FromMilliseconds(this.config.HoldMs), jitter, this.rng);
    }
}
