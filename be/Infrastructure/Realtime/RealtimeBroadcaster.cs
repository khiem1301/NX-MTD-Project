using System.Collections.Concurrent;
using System.Threading.Channels;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.Infrastructure.Realtime;

/// <summary>
/// Giữ các kết nối thời gian thực trong bộ nhớ. Mỗi kết nối có hàng đợi giới hạn: trình duyệt chậm thì bỏ sự kiện cũ nhất (sự kiện
/// chỉ báo "có thay đổi", mất bớt không sao vì lần sau vẫn nạp lại đủ dữ liệu).
/// </summary>
public sealed class RealtimeBroadcaster : IRealtimeBroadcaster
{
    private const int QueueCapacity = 32;

    private readonly ConcurrentDictionary<Guid, (int EmployeeId, ChannelWriter<RealtimeEvent> Writer)> _connections = new();

    public RealtimeSubscription Subscribe(int employeeId)
    {
        var channel = Channel.CreateBounded<RealtimeEvent>(new BoundedChannelOptions(QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });
        var id = Guid.NewGuid();
        _connections[id] = (employeeId, channel.Writer);
        return new RealtimeSubscription(channel.Reader, () =>
        {
            _connections.TryRemove(id, out _);
            channel.Writer.TryComplete();
        });
    }

    public void Publish(RealtimeEvent realtimeEvent, IReadOnlyCollection<int>? employeeIds = null)
    {
        foreach (var (_, (employeeId, writer)) in _connections)
            if (employeeIds is null || employeeIds.Contains(employeeId))
                writer.TryWrite(realtimeEvent);
    }
}
