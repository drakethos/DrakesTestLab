using System;
using System.Linq;
using DrakesTestLab.Util;
using Xunit;

namespace DrakesTestLab.UnitTests;

public class RingBufferTests
{
    [Fact]
    public void KeepsEverythingUnderCapacity()
    {
        var b = new RingBuffer<int>(5);
        for (var i = 0; i < 3; i++) b.Add(i);
        Assert.Equal(3, b.Count);
        Assert.Equal(new[] { 0, 1, 2 }, b.ToArray());
        Assert.Equal(0, b.Dropped);
    }

    [Fact]
    public void FullBufferDropsTheOldestAndKeepsOrder()
    {
        var b = new RingBuffer<int>(3);
        for (var i = 1; i <= 10; i++) b.Add(i);
        Assert.Equal(3, b.Count);
        Assert.Equal(new[] { 8, 9, 10 }, b.ToArray());
        Assert.Equal(8, b[0]);
        Assert.Equal(10, b[2]);
        Assert.Equal(7, b.Dropped);
    }

    [Fact]
    public void IndexerOutOfRangeThrows()
    {
        var b = new RingBuffer<int>(3);
        b.Add(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => b[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => b[-1]);
    }

    [Fact]
    public void ZeroCapacityIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RingBuffer<int>(0));
        var b = new RingBuffer<int>(2);
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Resize(0));
    }

    [Fact]
    public void ClearEmptiesAndResetsDropped()
    {
        var b = new RingBuffer<string>(2);
        b.Add("a"); b.Add("b"); b.Add("c");
        b.Clear();
        Assert.Equal(0, b.Count);
        Assert.Equal(0, b.Dropped);
        b.Add("x");
        Assert.Equal(new[] { "x" }, b.ToArray());
    }

    [Fact]
    public void GrowingKeepsAllAndOrderAcrossAWrap()
    {
        var b = new RingBuffer<int>(4);
        for (var i = 1; i <= 6; i++) b.Add(i); // 3,4,5,6 wrapped
        b.Resize(10);
        Assert.Equal(10, b.Capacity);
        Assert.Equal(new[] { 3, 4, 5, 6 }, b.ToArray());
        b.Add(7);
        Assert.Equal(new[] { 3, 4, 5, 6, 7 }, b.ToArray());
    }

    [Fact]
    public void ShrinkingKeepsTheNewest()
    {
        var b = new RingBuffer<int>(6);
        for (var i = 1; i <= 8; i++) b.Add(i); // 3..8
        b.Resize(2);
        Assert.Equal(new[] { 7, 8 }, b.ToArray());
        b.Add(9);
        Assert.Equal(new[] { 8, 9 }, b.ToArray());
    }

    [Fact]
    public void BigBufferHoldsTwoHundredThousandLines()
    {
        var b = new RingBuffer<int>(200_000);
        for (var i = 0; i < 250_000; i++) b.Add(i);
        Assert.Equal(200_000, b.Count);
        Assert.Equal(50_000, b[0]);
        Assert.Equal(249_999, b[199_999]);
        Assert.Equal(50_000, b.Dropped);
    }

    [Fact]
    public void AddIsConstantTimeNotAShift()
    {
        // 2 million adds into a 200k buffer: with List.RemoveAt(0) per line this would take minutes
        var b = new RingBuffer<int>(200_000);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 2_000_000; i++) b.Add(i);
        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds < 3000, $"took {sw.ElapsedMilliseconds} ms");
        Assert.Equal(1_800_000, b[0]);
    }

    [Fact]
    public void EnumeratesLikeTheIndexer()
    {
        var b = new RingBuffer<int>(5);
        for (var i = 0; i < 12; i++) b.Add(i);
        Assert.Equal(Enumerable.Range(0, b.Count).Select(i => b[i]), b);
    }
}
