using MathKX.Profiles.Rules;
using Microsoft.Extensions.Time.Testing;

namespace MathKX.Profiles.Tests.Rules;

/// <summary>The send limits (specs/007 research R3): 5 an hour per address and per profile.</summary>
public sealed class EmailSendLimitTests
{
    [Fact]
    public void An_address_gets_five_messages_an_hour_whatever_its_case()
    {
        var time = new FakeTimeProvider();
        var limit = new EmailSendLimit(time);

        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            Assert.True(limit.TryTake(i % 2 == 0 ? "kari@example.no" : "KARI@example.no", Guid.NewGuid()));
        }

        Assert.False(limit.TryTake("kari@example.no", Guid.NewGuid()));
        Assert.True(limit.TryTake("ola@example.no", Guid.NewGuid()));

        time.Advance(TimeSpan.FromHours(1));
        Assert.True(limit.TryTake("kari@example.no", Guid.NewGuid()));
    }

    [Fact]
    public void A_profile_gets_five_messages_an_hour_to_any_addresses()
    {
        var limit = new EmailSendLimit(new FakeTimeProvider());
        var profile = Guid.NewGuid();

        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            Assert.True(limit.TryTake($"address{i}@example.no", profile));
        }

        Assert.False(limit.TryTake("another@example.no", profile));
    }

    [Fact]
    public void A_refused_send_counts_against_neither()
    {
        var limit = new EmailSendLimit(new FakeTimeProvider());
        var busy = Guid.NewGuid();
        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            limit.TryTake($"address{i}@example.no", busy);
        }

        // Refused for the profile, so the address keeps all of its sends.
        Assert.False(limit.TryTake("kari@example.no", busy));
        for (var i = 0; i < EmailSendLimit.PerHour; i++)
        {
            Assert.True(limit.TryTake("kari@example.no"));
        }
    }
}
