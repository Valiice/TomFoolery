using TomFoolery.Core;
using Xunit;

namespace TomFoolery.Tests;

public class RecentNamesTests
{
    [Fact]
    public void NewestFirst()
    {
        var recent = new RecentNames(3);
        recent.Add("a");
        recent.Add("b");
        Assert.Equal(["b", "a"], recent.Items);
    }

    [Fact]
    public void RepeatMovesToTopWithoutDuplicate()
    {
        var recent = new RecentNames(3);
        recent.Add("a");
        recent.Add("b");
        recent.Add("a");
        Assert.Equal(["a", "b"], recent.Items);
    }

    [Fact]
    public void FullListDropsOldest()
    {
        var recent = new RecentNames(3);
        foreach (var name in new[] { "a", "b", "c", "d" })
            recent.Add(name);
        Assert.Equal(["d", "c", "b"], recent.Items);
    }

    [Fact]
    public void RepeatInFullListKeepsEveryoneElse()
    {
        var recent = new RecentNames(3);
        foreach (var name in new[] { "a", "b", "c", "a" })
            recent.Add(name);
        Assert.Equal(["a", "c", "b"], recent.Items);
    }

    [Fact]
    public void ClearEmpties()
    {
        var recent = new RecentNames(3);
        recent.Add("a");
        recent.Clear();
        Assert.Empty(recent.Items);
    }
}
