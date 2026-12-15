namespace TomFoolery.Core;

public readonly record struct Candidate(ulong Id, float Distance);

public readonly record struct Pick(ulong? Id, int Fresh, bool Restarted);

public sealed class TargetPicker
{
    private readonly Dictionary<ulong, DateTime> done = [];
    private readonly List<ulong> expired = [];
    private readonly HashSet<ulong> seen = [];
    private ulong? last;

    public int Unique => this.seen.Count;

    public Pick Next(IReadOnlyList<Candidate> candidates, DateTime now, TimeSpan forgetAfter, bool loop)
    {
        if (!loop)
            this.Forget(now - forgetAfter);

        var best = this.Nearest(candidates, skip: null, out var fresh);
        var restarted = false;
        if (best is null && loop && candidates.Count > 0)
        {
            this.done.Clear();
            restarted = true;
            best = this.Nearest(candidates, candidates.Count > 1 ? this.last : null, out _);
            fresh = candidates.Count;
        }

        if (best is not { } pick)
            return new Pick(null, 0, false);

        this.done[pick.Id] = now;
        this.last = pick.Id;
        this.seen.Add(pick.Id);
        return new Pick(pick.Id, fresh - 1, restarted);
    }

    public void NewRun() => this.seen.Clear();

    public void Reset()
    {
        this.done.Clear();
        this.last = null;
        this.seen.Clear();
    }

    private Candidate? Nearest(IReadOnlyList<Candidate> candidates, ulong? skip, out int fresh)
    {
        fresh = 0;
        Candidate? best = null;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate.Id == skip || this.done.ContainsKey(candidate.Id))
                continue;

            fresh++;
            if (best is null || candidate.Distance < best.Value.Distance)
                best = candidate;
        }

        return best;
    }

    private void Forget(DateTime doneBefore)
    {
        this.expired.Clear();
        foreach (var (id, at) in this.done)
        {
            if (at < doneBefore)
                this.expired.Add(id);
        }

        foreach (var id in this.expired)
            this.done.Remove(id);
    }
}
