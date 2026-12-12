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
        // DEV-ALL-240: chưa cấu hình (hoặc giá trị cũ 0 / vượt mức hệ thống) thì áp trần của hệ thống.
        decimal Effective(string key, decimal ceiling) => Value(key) is var v && v > 0 && v <= ceiling ? v : ceiling;
        return new OrderLimitsDto(
            (int)Effective(SettingKeys.OrderMaxQtyPerSize, OrderInputCeiling.MaxQtyPerSize),
            Effective(SettingKeys.OrderMaxUnitPrice, OrderInputCeiling.MaxUnitPrice));
    }

    /// <summary>
    /// Chỉ chặn số lượng; đơn giá vượt trần vẫn lưu được, form chỉ cảnh báo.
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
            if (line.OrderedQty > limits.MaxQtyPerSize && line.OrderedQty > (before?.OrderedQty ?? 0))
                return Fail(Messages.OrderQtyAboveLimit, line.Color, line.SizeCode, limits.MaxQtyPerSize);
        }
        return null;
    }

    private static Result Fail(string format, params object[] args) =>
        Result.Failure(ErrorCodes.OrderLimitExceeded, string.Format(Vietnamese, format, args));
}
