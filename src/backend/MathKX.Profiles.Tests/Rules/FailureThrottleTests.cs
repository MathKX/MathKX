using MathKX.Profiles.Rules;
using Microsoft.Extensions.Time.Testing;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>
/// Throttling failed tries (specs/007 FR-007, research R5): 5 failures on one ID or 20 from one address in 15 minutes
/// refuse further tries until 60 seconds after the last failure. Successes are never counted, and the windows slide.
/// </summary>
public sealed class FailureThrottleTests
{
    private const string Id = "MKX7K3P9QXD";
    private const string Address = "203.0.113.7";

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Five_failures_on_one_id_refuse_further_tries_until_60_seconds_after_the_last()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 4; i++)
        {
            throttle.RecordFailure(Id, $"198.51.100.{i}");
            Assert.False(throttle.IsBlocked(Id, "198.51.100.200"));
        }

        _time.Advance(TimeSpan.FromMinutes(5));
        throttle.RecordFailure(Id, "198.51.100.4");
        Assert.True(throttle.IsBlocked(Id, "198.51.100.200"));
        Assert.False(throttle.IsBlocked("MKX22222222", "198.51.100.200"));

        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.True(throttle.IsBlocked(Id, "198.51.100.200"));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(throttle.IsBlocked(Id, "198.51.100.200"));
    }

    [Fact]
    public void A_failure_after_the_wait_starts_another_wait()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 5; i++)
        {
            throttle.RecordFailure(Id, Address);
        }

        _time.Advance(TimeSpan.FromSeconds(60));
        Assert.False(throttle.IsBlocked(Id, Address));

        throttle.RecordFailure(Id, Address);
        Assert.True(throttle.IsBlocked(Id, Address));
    }

    [Fact]
    public void Twenty_failures_from_one_address_across_ids_refuse_further_tries()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 19; i++)
        {
            throttle.RecordFailure($"MKX{i:D2}", Address);
            Assert.False(throttle.IsBlocked("MKX99999999", Address));
        }

        throttle.RecordFailure("MKX19", Address);
        Assert.True(throttle.IsBlocked("MKX99999999", Address));
        Assert.True(throttle.IsBlocked(null, Address));
        Assert.False(throttle.IsBlocked("MKX99999999", "203.0.113.8"));

        _time.Advance(TimeSpan.FromSeconds(60));
        Assert.False(throttle.IsBlocked("MKX99999999", Address));
    }

    [Fact]
    public void A_typed_id_that_is_not_one_is_counted_by_address_only()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 20; i++)
        {
            throttle.RecordFailure(null, Address);
        }

        Assert.True(throttle.IsBlocked(Id, Address));
        Assert.False(throttle.IsBlocked(Id, "203.0.113.8"));
    }

    [Fact]
    public void Successes_are_never_counted()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 100; i++)
        {
            // A success records nothing: the throttle has no call for it, and checking is free.
            Assert.False(throttle.IsBlocked(Id, Address));
        }
    }

    [Fact]
    public void The_window_slides()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < 4; i++)
        {
            throttle.RecordFailure(Id, Address);
            _time.Advance(TimeSpan.FromMinutes(4));
        }

        // The first failure is now 16 minutes old and has left the window, so the fifth makes only four.
        throttle.RecordFailure(Id, Address);
        Assert.False(throttle.IsBlocked(Id, Address));

        throttle.RecordFailure(Id, Address);
        Assert.True(throttle.IsBlocked(Id, Address));
    }

    [Fact]
    public void Tries_in_progress_hold_a_place_until_they_end()
    {
        var throttle = new FailureThrottle(_time);

        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, Address));
        }

        Assert.Equal(TryStart.Busy, throttle.TryBegin(Id, Address));

        throttle.End(Id, Address, failed: false);
        Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, Address));
    }

    [Fact]
    public void Tries_that_fail_while_others_wait_block_the_waiting_ones()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, Address));
        }

        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            throttle.End(Id, Address, failed: true);
        }

        Assert.Equal(TryStart.Blocked, throttle.TryBegin(Id, Address));
    }

    [Fact]
    public void A_try_that_succeeds_is_never_counted()
    {
        var throttle = new FailureThrottle(_time);

        for (var i = 0; i < 50; i++)
        {
            Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, Address));
            throttle.End(Id, Address, failed: false);
        }

        Assert.False(throttle.IsBlocked(Id, Address));
    }

    [Fact]
    public void Past_the_wait_tries_go_one_at_a_time()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            throttle.RecordFailure(Id, Address);
        }

        _time.Advance(FailureThrottle.Wait);

        Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, Address));
        Assert.Equal(TryStart.Busy, throttle.TryBegin(Id, Address));
    }

    [Fact]
    public void A_try_refused_by_its_address_holds_no_place_on_the_id()
    {
        var throttle = new FailureThrottle(_time);
        for (var i = 0; i < FailureThrottle.AddressLimit; i++)
        {
            throttle.RecordFailure(null, Address);
        }

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(TryStart.Blocked, throttle.TryBegin(Id, Address));
        }

        for (var i = 0; i < FailureThrottle.IdLimit; i++)
        {
            Assert.Equal(TryStart.Begun, throttle.TryBegin(Id, "198.51.100.9"));
        }
    }
}
