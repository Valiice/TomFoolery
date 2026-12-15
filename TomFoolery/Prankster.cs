using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using TomFoolery.Core;

namespace TomFoolery;

public sealed class Prankster : IDisposable
{
    private readonly Configuration config;
    private readonly TargetPicker picker = new();
    private readonly Random rng = new();
    private readonly List<Candidate> candidates = [];
    private readonly List<IPlayerCharacter> players = [];
    private TimeSpan elapsed;
    private TimeSpan hold;
    private DateTime lastSetAt;
    private ulong? lastSetId;
    private ulong lastEcho;
    private string lastCandidateTrace = string.Empty;

    public Prankster(Configuration config) => this.config = config;

    public bool Active { get; private set; }

    public int Targeted => this.picker.Targeted;

    public int Fresh { get; private set; }

    public string? StopReason { get; private set; }

    public void Start()
    {
        if (this.Active)
            return;

        this.Active = true;
        this.StopReason = null;
        this.Fresh = 0;
        this.picker.Reset();
        this.elapsed = TimeSpan.Zero;
        this.hold = this.NextHold();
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
        this.Active = false;
        this.StopReason = reason;
        this.players.Clear();
        if (Services.TargetManager.Target?.GameObjectId == this.lastSetId)
            Services.TargetManager.Target = null;
        Diagnostics.Event($"off: {reason}, {this.Targeted} targeted");
    }

    public void Dispose() => this.Stop("unload");

    private void OnTerritoryChanged(uint territory) => this.Stop("zone change");

    private void OnUpdate(IFramework framework)
    {
        var local = Services.ObjectTable.LocalPlayer;
        if (local is null)
        {
            this.Stop("no player");
            return;
        }

        if (Services.Condition[ConditionFlag.InCombat])
        {
            this.Stop("in combat");
            return;
        }

        if (Services.Condition[ConditionFlag.BoundByDuty] || Services.Condition[ConditionFlag.BoundByDuty56] || Services.Condition[ConditionFlag.BoundByDuty95])
        {
            this.Stop("in a duty");
            return;
        }

        if (Diagnostics.Enabled)
            this.TraceEcho(local.TargetObjectId);

        this.elapsed += framework.UpdateDelta;
        if (this.elapsed < this.hold)
            return;

        this.elapsed = TimeSpan.Zero;
        this.hold = this.NextHold();
        this.TargetNext(local);
    }

    private void TargetNext(IPlayerCharacter local)
    {
        this.CollectCandidates(local);
        var pick = this.picker.Next(this.candidates, DateTime.UtcNow, TimeSpan.FromMinutes(this.config.ForgetMinutes), this.config.Loop);
        this.Fresh = pick.Fresh;
        if (pick.Id is not { } id)
            return;

        var index = this.IndexOf(id);
        var player = this.players[index];
        Services.TargetManager.Target = player;
        this.lastSetAt = DateTime.UtcNow;
        this.lastSetId = id;
        if (!Diagnostics.Enabled)
            return;

        if (pick.Restarted)
            Diagnostics.Event("loop restart");
        Diagnostics.Event($"target {player.Name} {this.candidates[index].Distance:0}y fresh {pick.Fresh} next hold {this.hold.TotalMilliseconds:0}ms");
    }

    private void CollectCandidates(IPlayerCharacter local)
    {
        this.candidates.Clear();
        this.players.Clear();
        foreach (var obj in Services.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter player || player.GameObjectId == local.GameObjectId || !player.IsTargetable || player.StatusFlags.HasFlag(StatusFlags.InCombat))
                continue;

            var distance = Vector3.Distance(local.Position, player.Position);
            if (distance > this.config.Range)
                continue;

            this.candidates.Add(new Candidate(player.GameObjectId, distance));
            this.players.Add(player);
        }

        if (Diagnostics.Enabled)
            Diagnostics.Changed(ref this.lastCandidateTrace, this.candidates.Count == 0 ? "no players in range" : "players in range");
    }

    private int IndexOf(ulong id)
    {
        for (var i = 0; i < this.candidates.Count; i++)
        {
            if (this.candidates[i].Id == id)
                return i;
        }

        throw new InvalidOperationException($"picked {id:X} is not a candidate");
    }

    private void TraceEcho(ulong targetId)
    {
        if (targetId == this.lastEcho)
            return;

        this.lastEcho = targetId;
        Diagnostics.Event($"own target now {targetId:X}, {(DateTime.UtcNow - this.lastSetAt).TotalMilliseconds:0}ms after set");
    }

    private TimeSpan NextHold()
    {
        var jitter = this.config.HumanTiming ? this.config.JitterPercent / 100f : 0f;
        return Hold.Jittered(TimeSpan.FromMilliseconds(this.config.HoldMs), jitter, this.rng);
    }
}
