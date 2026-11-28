using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Infrastructure.Realtime;

/// <summary>
/// DEV-ALL-202: sau mỗi lần lưu dữ liệu thành công, báo cho các trình duyệt đang mở để màn của người khác tự cập nhật. Thông báo mới
/// chỉ gửi cho người nhận; mọi thay đổi khác báo chung (trừ nhật ký thay đổi, chỉ là bản ghi phụ của thay đổi chính).
/// </summary>
public sealed class RealtimeSaveChangesInterceptor(IRealtimeBroadcaster broadcaster) : SaveChangesInterceptor
{
    private sealed record Pending(IReadOnlyList<string> Entities, IReadOnlyCollection<int> NotifiedEmployees);

    // Trạng thái từng DbContext: phải đọc trước khi lưu vì sau đó các dòng đã về Unchanged.
    private readonly ConditionalWeakTable<DbContext, Pending> _pending = new();

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Publish(eventData.Context);
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Publish(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) => Forget(eventData.Context);

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Forget(eventData.Context);
        return Task.CompletedTask;
    }

    private void Capture(DbContext? context)
    {
        if (context is null) return;
        var changed = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        var entities = changed.Select(e => e.Metadata.ClrType.Name)
            .Where(name => name is not nameof(Notification) and not nameof(AuditLog)).Distinct().ToList();
        var notified = changed.Where(e => e.State == EntityState.Added).Select(e => e.Entity).OfType<Notification>()
            .Select(n => n.RecipientId).Distinct().ToList();
        _pending.Remove(context);
        if (entities.Count > 0 || notified.Count > 0) _pending.Add(context, new Pending(entities, notified));
    }

    private void Publish(DbContext? context)
    {
        if (context is null || !_pending.TryGetValue(context, out var pending)) return;
        _pending.Remove(context);
        if (pending.Entities.Count > 0)
            broadcaster.Publish(new RealtimeEvent(RealtimeEventTypes.Changed, pending.Entities));
        if (pending.NotifiedEmployees.Count > 0)
            broadcaster.Publish(new RealtimeEvent(RealtimeEventTypes.Notification, []), pending.NotifiedEmployees);
    }

    private void Forget(DbContext? context)
    {
        if (context is not null) _pending.Remove(context);
    }
}
