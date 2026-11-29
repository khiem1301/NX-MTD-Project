using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Entities;
using NX_MTD.Infrastructure.Data;
using NX_MTD.Infrastructure.Realtime;

namespace Application.Tests;

/// <summary>DEV-ALL-202: kênh thời gian thực - phát sự kiện tới đúng người và tự phát sau mỗi lần lưu dữ liệu.</summary>
public class RealtimeTests
{
    private static RealtimeEvent Event(string type = RealtimeEventTypes.Changed) => new(type, []);

    private static List<RealtimeEvent> Drain(RealtimeSubscription subscription)
    {
        var items = new List<RealtimeEvent>();
        while (subscription.Reader.TryRead(out var item)) items.Add(item);
        return items;
    }

    [Fact]
    public void Publish_WithoutTarget_ReachesEveryConnection()
    {
        var hub = new RealtimeBroadcaster();
        using var a = hub.Subscribe(1);
        using var b = hub.Subscribe(2);

        hub.Publish(Event());

        Drain(a).Should().HaveCount(1);
        Drain(b).Should().HaveCount(1);
    }

    [Fact]
    public void Publish_WithTarget_ReachesOnlyThoseEmployees()
    {
        var hub = new RealtimeBroadcaster();
        using var target = hub.Subscribe(1);
        using var other = hub.Subscribe(2);

        hub.Publish(Event(RealtimeEventTypes.Notification), [1]);

        Drain(target).Should().ContainSingle().Which.Type.Should().Be(RealtimeEventTypes.Notification);
        Drain(other).Should().BeEmpty();
    }

    [Fact]
    public void Dispose_StopsDeliveryToThatConnection()
    {
        var hub = new RealtimeBroadcaster();
        var gone = hub.Subscribe(1);
        gone.Dispose();

        hub.Publish(Event());

        Drain(gone).Should().BeEmpty();
    }

    [Fact]
    public void Publish_SlowConnection_KeepsOnlyTheNewestEvents()
    {
        var hub = new RealtimeBroadcaster();
        using var slow = hub.Subscribe(1);

        for (var i = 0; i < 100; i++) hub.Publish(new RealtimeEvent(RealtimeEventTypes.Changed, [$"E{i}"]));

        var kept = Drain(slow);
        kept.Should().HaveCount(32);
        kept[^1].Entities.Should().Equal("E99");
    }

    private static (NxMtdDbContext Db, RealtimeBroadcaster Hub) NewDb()
    {
        var hub = new RealtimeBroadcaster();
        var options = new DbContextOptionsBuilder<NxMtdDbContext>()
            .UseInMemoryDatabase($"realtime-{Guid.NewGuid()}")
            .AddInterceptors(new RealtimeSaveChangesInterceptor(hub)).Options;
        return (new NxMtdDbContext(options), hub);
    }

    private static Team NewTeam(string code) => new() { TeamCode = code, TeamType = "SEWING", Status = "ACTIVE", CreatedAt = DateTime.UtcNow };

    private static Notification NewNotification(int recipientId) => new()
    {
        RecipientId = recipientId, SourceType = "WAREHOUSE", Title = "t", Message = "m", PushStatus = "SKIPPED", CreatedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task SaveChanges_BusinessChange_BroadcastsChangedWithTableNameToEveryone()
    {
        var (db, hub) = NewDb();
        using var anyone = hub.Subscribe(99);
        db.Teams.Add(NewTeam("MAY1"));

        await db.SaveChangesAsync();

        var item = Drain(anyone).Should().ContainSingle().Subject;
        item.Type.Should().Be(RealtimeEventTypes.Changed);
        item.Entities.Should().Equal(nameof(Team));
    }

    [Fact]
    public async Task SaveChanges_OnlyANewNotification_NotifiesOnlyItsRecipientAndSkipsTheGlobalEvent()
    {
        var (db, hub) = NewDb();
        using var recipient = hub.Subscribe(7);
        using var other = hub.Subscribe(8);
        db.Notifications.Add(NewNotification(7));

        await db.SaveChangesAsync();

        Drain(recipient).Should().ContainSingle().Which.Type.Should().Be(RealtimeEventTypes.Notification);
        Drain(other).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChanges_NothingChanged_BroadcastsNothing()
    {
        var (db, hub) = NewDb();
        using var anyone = hub.Subscribe(1);

        await db.SaveChangesAsync();

        Drain(anyone).Should().BeEmpty();
    }
}
