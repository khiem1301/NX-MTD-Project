using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>DEV-ALL-228: đọc và kiểm trần nhập liệu đơn hàng.</summary>
public static class OrderLimits
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static async Task<OrderLimitsDto> LoadAsync(IUnitOfWork uow, CancellationToken ct)
    {
        string[] keys = [SettingKeys.OrderMaxQtyPerSize, SettingKeys.OrderMaxUnitPrice];
        var rows = await uow.Repository<SystemSetting>().Query().AsNoTracking()
            .Where(s => keys.Contains(s.SettingKey)).ToListAsync(ct);
        decimal Value(string key) => decimal.TryParse(rows.FirstOrDefault(r => r.SettingKey == key)?.SettingValue,
            NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0m;
        return new OrderLimitsDto((int)Value(SettingKeys.OrderMaxQtyPerSize), Value(SettingKeys.OrderMaxUnitPrice));
    }

    /// <summary>
    /// Khi sửa đơn chỉ chặn phần mới hoặc tăng thêm: dòng giữ nguyên số cũ vẫn lưu được dù Admin đã hạ trần sau đó.
    /// </summary>
    public static async Task<Result?> CheckAsync(IUnitOfWork uow, IReadOnlyList<OrderLineInput> lines,
        IEnumerable<OrderLine> existing, CancellationToken ct)
    {
        var limits = await LoadAsync(uow, ct);
        var byId = existing.ToDictionary(l => l.OrderLineId);
        foreach (var line in lines)
        {
            var before = line.OrderLineId is { } id ? byId.GetValueOrDefault(id) : null;
            if (limits.MaxQtyPerSize > 0 && line.OrderedQty > limits.MaxQtyPerSize && line.OrderedQty > (before?.OrderedQty ?? 0))
                return Fail(Messages.OrderQtyAboveLimit, line.Color, line.SizeCode, limits.MaxQtyPerSize);
            if (limits.MaxUnitPrice > 0 && line.CmtUnitPrice > limits.MaxUnitPrice && line.CmtUnitPrice > (before?.CmtUnitPrice ?? 0))
                return Fail(Messages.OrderPriceAboveLimit, line.Color, line.SizeCode, limits.MaxUnitPrice);
        }
        return null;
    }

    private static Result Fail(string format, params object[] args) =>
        Result.Failure(ErrorCodes.OrderLimitExceeded, string.Format(Vietnamese, format, args));
}
