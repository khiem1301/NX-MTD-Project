using System.Threading.Channels;

namespace NX_MTD.Application.Interfaces;

/// <summary>Tên sự kiện thời gian thực gửi tới trình duyệt (DEV-ALL-202).</summary>
public static class RealtimeEventTypes
{
    /// <summary>Dữ liệu nghiệp vụ vừa đổi: trình duyệt nạp lại các màn đang mở.</summary>
    public const string Changed = "changed";

    /// <summary>Có thông báo mới cho riêng người nhận: chuông và toast cập nhật ngay.</summary>
    public const string Notification = "notification";
}

/// <summary>Sự kiện gửi qua kênh thời gian thực; <paramref name="Entities"/> là tên các bảng vừa đổi (chỉ để tham khảo).</summary>
public sealed record RealtimeEvent(string Type, IReadOnlyList<string> Entities);

/// <summary>Một kết nối đang mở của một nhân viên; hủy (Dispose) khi kết nối đóng.</summary>
public sealed class RealtimeSubscription(ChannelReader<RealtimeEvent> reader, Action unsubscribe) : IDisposable
{
    public ChannelReader<RealtimeEvent> Reader { get; } = reader;

    public void Dispose() => unsubscribe();
}

/// <summary>Đẩy sự kiện tới các trình duyệt đang mở (một máy chủ, giữ trong bộ nhớ).</summary>
public interface IRealtimeBroadcaster
{
    RealtimeSubscription Subscribe(int employeeId);

    /// <summary>Gửi cho mọi kết nối, hoặc chỉ các nhân viên trong <paramref name="employeeIds"/> nếu có.</summary>
    void Publish(RealtimeEvent realtimeEvent, IReadOnlyCollection<int>? employeeIds = null);
}
