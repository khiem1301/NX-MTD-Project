using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Common;

/// <summary>
/// DEV-ALL-202: kênh thời gian thực (Server-Sent Events) cho mọi vai trò. Trình duyệt gọi bằng header Authorization (không đưa token
/// lên URL), giữ kết nối mở và nhận sự kiện "changed" / "notification". Kết nối tự đóng sau <see cref="MaxLifetime"/> để trình duyệt
/// nối lại bằng token còn hạn.
/// </summary>
[Authorize]
public sealed class RealtimeController(IRealtimeBroadcaster broadcaster, ICurrentUser user) : CommonBaseController
{
    private static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(25);
    private static readonly TimeSpan MaxLifetime = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [HttpGet("stream")]
    public async Task Stream(CancellationToken ct)
    {
        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no"; // nginx không gom đệm: sự kiện tới trình duyệt ngay

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(ct);
        lifetime.CancelAfter(MaxLifetime);
        using var subscription = broadcaster.Subscribe(user.EmployeeId);

        try
        {
            await WriteAsync(": connected\n\n", lifetime.Token);
            while (!lifetime.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                wait.CancelAfter(KeepAlive);
                try
                {
                    var item = await subscription.Reader.ReadAsync(wait.Token);
                    var data = JsonSerializer.Serialize(new { entities = item.Entities }, Json);
                    await WriteAsync($"event: {item.Type}\ndata: {data}\n\n", lifetime.Token);
                }
                catch (OperationCanceledException) when (!lifetime.IsCancellationRequested)
                {
                    await WriteAsync(": ping\n\n", lifetime.Token); // giữ kết nối qua proxy
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Trình duyệt đóng kết nối hoặc hết thời gian tối đa: kết thúc bình thường.
        }
    }

    private async Task WriteAsync(string text, CancellationToken ct)
    {
        await Response.WriteAsync(text, ct);
        await Response.Body.FlushAsync(ct);
    }
}
