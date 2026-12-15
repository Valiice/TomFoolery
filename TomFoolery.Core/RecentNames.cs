namespace TomFoolery.Core;

public sealed class RecentNames(int capacity)
{
    private readonly List<string> items = new(capacity);

    public IReadOnlyList<string> Items => this.items;

    public void Add(string name)
    {
        if (!this.items.Remove(name) && this.items.Count == capacity)
            this.items.RemoveAt(capacity - 1);
        this.items.Insert(0, name);
    }

    public void Clear() => this.items.Clear();
}
