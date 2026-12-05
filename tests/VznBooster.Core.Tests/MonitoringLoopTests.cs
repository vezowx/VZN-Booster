using System;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Monitoring;
using VznBooster.Core.Settings;
using Xunit;

namespace VznBooster.Core.Tests;

public class MonitoringLoopTests
{
    [Theory]
    [InlineData(100, 250)]
    [InlineData(250, 250)]
    [InlineData(1000, 1000)]
    [InlineData(5000, 5000)]
    [InlineData(60000, 5000)]
    public void Interval_is_clamped_to_250_through_5000_ms(int input, int expected)
    {
        var n = (AppSettings.Default with { MonitorIntervalMs = input }).Normalize();
        Assert.Equal(expected, n.MonitorIntervalMs);
    }

    [Fact]
    public void Default_interval_is_five_seconds()
    {
        Assert.Equal(5000, AppSettings.Default.MonitorIntervalMs);
    }

    [Fact]
    public void Backoff_doubles_and_is_capped()
    {
        var i = TimeSpan.FromMilliseconds(500);
        Assert.Equal(i, SamplingLoop.NextDelay(i, 0));
        Assert.Equal(TimeSpan.FromSeconds(1), SamplingLoop.NextDelay(i, 1));
        Assert.Equal(TimeSpan.FromSeconds(2), SamplingLoop.NextDelay(i, 2));
        Assert.Equal(SamplingLoop.MaxBackoff, SamplingLoop.NextDelay(i, 50));
    }

    [Fact]
    public async Task Loop_keeps_running_after_a_failure_and_reports_it_once()
    {
        int calls = 0, reported = 0;
        var recovered = new TaskCompletionSource();
        var loop = new SamplingLoop(_ =>
        {
            int n = Interlocked.Increment(ref calls);
            if (n <= 3) throw new InvalidOperationException("sensor gone");
            recovered.TrySetResult();
            return Task.CompletedTask;
        }, () => TimeSpan.FromMilliseconds(1), _ => Interlocked.Increment(ref reported));

        loop.Start();
        await recovered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await loop.StopAsync();

        Assert.True(calls >= 4);
        Assert.Equal(1, reported);
        Assert.Equal(0, loop.ConsecutiveFailures);
        Assert.False(loop.IsRunning);
    }

    [Fact]
    public async Task Samples_never_overlap()
    {
        int active = 0, maxActive = 0, count = 0;
        var loop = new SamplingLoop(async _ =>
        {
            int a = Interlocked.Increment(ref active);
            InterlockedMax(ref maxActive, a);
            await Task.Delay(5);
            Interlocked.Decrement(ref active);
            Interlocked.Increment(ref count);
        }, () => TimeSpan.FromMilliseconds(1));

        loop.Start();
        loop.Start();
        while (Volatile.Read(ref count) < 5) await Task.Delay(5);
        await loop.StopAsync();
        loop.Start();
        await Task.Delay(30);
        await loop.StopAsync();

        Assert.Equal(1, maxActive);
        Assert.Equal(0, active);
    }

    [Fact]
    public async Task Stop_waits_for_the_sample_in_flight()
    {
        var entered = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        bool finished = false;
        var loop = new SamplingLoop(async _ =>
        {
            entered.TrySetResult();
            await release.Task;
            finished = true;
        }, () => TimeSpan.FromSeconds(10));

        loop.Start();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var stop = loop.StopAsync();
        Assert.False(stop.IsCompleted);
        release.SetResult();
        await stop.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(finished);
    }

    [Fact]
    public async Task Interval_change_applies_on_the_next_cycle()
    {
        int ms = 60_000;
        int count = 0;
        var second = new TaskCompletionSource();
        var loop = new SamplingLoop(_ =>
        {
            if (Interlocked.Increment(ref count) == 2) second.TrySetResult();
            return Task.CompletedTask;
        }, () => TimeSpan.FromMilliseconds(Volatile.Read(ref ms)));

        loop.Start();
        await Task.Delay(50);
        Assert.Equal(1, count);
        Volatile.Write(ref ms, 1);
        loop.Reschedule();
        await second.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await loop.StopAsync();
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value &&
               Interlocked.CompareExchange(ref target, value, current) != current) { }
    }
}
