using TomFoolery.Core;
using Xunit;

namespace TomFoolery.Tests;

public class TargetPickerTests
{
    private static readonly DateTime T0 = new(2026, 12, 15, 12, 0, 0);
    private static readonly TimeSpan Ten = TimeSpan.FromMinutes(10);

    [Fact]
    public void PicksNearestFirst() =>
        Assert.Equal(2ul, new TargetPicker().Next([new(1, 20), new(2, 5), new(3, 10)], T0, Ten, false).Id);

    [Fact]
    public void NeverRepeatsWithinForgetWindow()
    {
        var picker = new TargetPicker();
        Candidate[] nearby = [new(1, 5), new(2, 10)];
        Assert.Equal(1ul, picker.Next(nearby, T0, Ten, false).Id);
        Assert.Equal(2ul, picker.Next(nearby, T0, Ten, false).Id);
        var third = picker.Next(nearby, T0.AddMinutes(9), Ten, false);
        Assert.Null(third.Id);
        Assert.Equal(0, third.Fresh);
    }

    [Fact]
    public void ForgetsAfterWindow()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5)], T0, Ten, false);
        Assert.Equal(1ul, picker.Next([new(1, 5)], T0.AddMinutes(10).AddSeconds(1), Ten, false).Id);
    }

    [Fact]
    public void EmptyCandidatesPickNothing() =>
        Assert.Equal(new Pick(null, 0, false), new TargetPicker().Next([], T0, Ten, true));

    [Fact]
    public void LoopRestartsWithoutRepeatingLastPick()
    {
        var picker = new TargetPicker();
        Candidate[] nearby = [new(1, 5), new(2, 10)];
        picker.Next(nearby, T0, Ten, true);
        picker.Next(nearby, T0, Ten, true);
        var restart = picker.Next(nearby, T0, Ten, true);
        Assert.True(restart.Restarted);
        Assert.Equal(1ul, restart.Id);
        Assert.Equal(1, restart.Fresh);
    }

    [Fact]
    public void LoopSkipsLastPickWhenItIsNearest()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5), new(2, 10)], T0, Ten, true);
        picker.Next([new(1, 5), new(2, 10)], T0, Ten, true);
        var restart = picker.Next([new(1, 10), new(2, 3)], T0, Ten, true);
        Assert.True(restart.Restarted);
        Assert.Equal(1ul, restart.Id);
    }

    [Fact]
    public void LoopIgnoresForgetWindow()
    {
        var picker = new TargetPicker();
        Candidate[] nearby = [new(1, 5), new(2, 10)];
        picker.Next(nearby, T0, Ten, true);
        Assert.Equal(2ul, picker.Next(nearby, T0.AddHours(1), Ten, true).Id);
    }

    [Fact]
    public void LoopWithOnePlayerKeepsTargetingThem()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5)], T0, Ten, true);
        Assert.Equal(1ul, picker.Next([new(1, 5)], T0, Ten, true).Id);
    }

    [Fact]
    public void FreshCountsRemaining() =>
        Assert.Equal(2, new TargetPicker().Next([new(1, 5), new(2, 6), new(3, 7)], T0, Ten, false).Fresh);

    [Fact]
    public void CountsEachPlayerOnce()
    {
        var picker = new TargetPicker();
        Candidate[] nearby = [new(1, 5), new(2, 9)];
        for (var i = 0; i < 5; i++)
            picker.Next(nearby, T0, Ten, true);
        Assert.Equal(2, picker.Unique);
    }

    [Fact]
    public void NewRunResetsCountButRemembersWhoIsDone()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5)], T0, Ten, false);
        picker.NewRun();
        Assert.Equal(0, picker.Unique);
        Assert.Null(picker.Next([new(1, 5)], T0.AddMinutes(1), Ten, false).Id);
    }

    [Fact]
    public void ForgottenPlayerIsNotCountedAgain()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5)], T0, Ten, false);
        picker.Next([new(1, 5)], T0.AddMinutes(11), Ten, false);
        Assert.Equal(1, picker.Unique);
    }

    [Fact]
    public void ResetForgetsEveryone()
    {
        var picker = new TargetPicker();
        picker.Next([new(1, 5)], T0, Ten, false);
        picker.Reset();
        Assert.Equal(0, picker.Unique);
        Assert.Equal(1ul, picker.Next([new(1, 5)], T0, Ten, false).Id);
    }
}
