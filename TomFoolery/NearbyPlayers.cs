using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using TomFoolery.Core;

namespace TomFoolery;

public sealed class NearbyPlayers
{
    private readonly List<Candidate> candidates = [];
    private readonly List<IPlayerCharacter> players = [];

    public IReadOnlyList<Candidate> Candidates => this.candidates;

    public void Scan(IPlayerCharacter local, float range)
    {
        this.Clear();
        foreach (var obj in Services.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter player || !IsTargetable(player, local))
                continue;

            var distance = Vector3.Distance(local.Position, player.Position);
            if (distance > range)
                continue;

            this.candidates.Add(new Candidate(player.GameObjectId, distance));
            this.players.Add(player);
        }
    }

    public (IPlayerCharacter Player, float Distance) Get(ulong id)
    {
        for (var i = 0; i < this.candidates.Count; i++)
        {
            if (this.candidates[i].Id == id)
                return (this.players[i], this.candidates[i].Distance);
        }

        throw new InvalidOperationException($"picked {id:X} is not a nearby player");
    }

    public void Clear()
    {
        this.candidates.Clear();
        this.players.Clear();
    }

    // Peeping Tom ignores targeters that are in combat by default.
    private static bool IsTargetable(IPlayerCharacter player, IPlayerCharacter local) =>
        player.GameObjectId != local.GameObjectId
        && player.IsTargetable
        && !player.StatusFlags.HasFlag(StatusFlags.InCombat);
}
