using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

public sealed class OrderLimitService : IOrderLimitService
{
    private const string Description = "Trần nhập liệu đơn hàng (0 = không giới hạn)";

    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _audit;
    private readonly IClock _clock;

    public OrderLimitService(IUnitOfWork uow, IAuditLogService audit, IClock clock)
    {
        _uow = uow; _audit = audit; _clock = clock;
    }

    public async Task<Result<OrderLimitsDto>> GetAsync(CancellationToken ct) =>
        Result<OrderLimitsDto>.Success(await OrderLimits.LoadAsync(_uow, ct));

    public async Task<Result<OrderLimitsDto>> UpdateAsync(OrderLimitsDto dto, CancellationToken ct)
    {
        if (dto.MaxQtyPerSize < 0 || dto.MaxUnitPrice < 0)
            return Result<OrderLimitsDto>.Failure(ErrorCodes.CommonValidation, Messages.OrderLimitInvalid, ResultKind.Validation);

        var before = await OrderLimits.LoadAsync(_uow, ct);
        await SaveAsync(SettingKeys.OrderMaxQtyPerSize, dto.MaxQtyPerSize, ct);
        await SaveAsync(SettingKeys.OrderMaxUnitPrice, dto.MaxUnitPrice, ct);
        _audit.Add(new AuditEntry(nameof(SystemSetting), 0, AuditActions.Update, before, dto, "Cấu hình trần nhập liệu đơn hàng"));
        await _uow.SaveChangesAsync();
        return Result<OrderLimitsDto>.Success(dto, Messages.Saved);
    }

    private async Task SaveAsync(string key, decimal value, CancellationToken ct)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);
        var row = await _uow.Repository<SystemSetting>().Query().FirstOrDefaultAsync(s => s.SettingKey == key, ct);
        if (row is null)
        {
            await _uow.Repository<SystemSetting>().AddAsync(new SystemSetting
            {
                SettingKey = key, SettingValue = text, Description = Description, UpdatedAt = _clock.Now,
            });
            return;
        }
        row.SettingValue = text;
        row.UpdatedAt = _clock.Now;
    }
}
