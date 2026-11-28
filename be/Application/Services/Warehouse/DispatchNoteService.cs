using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC45 / UC46 / UC47: phiếu xuất hàng kiêm lệnh giao. Quản đốc lập (thành phẩm được giữ chỗ) → Thủ kho chụp ảnh phiếu có
/// Quản đốc ký rồi xuất (IN_DELIVERY, trừ kho FINISHED) hoặc từ chối có lý do khi không đủ hàng → Kế toán xác nhận khách đã
/// nhận kèm ảnh biên bản giao → DELIVERED / PARTIALLY_DELIVERED.
/// Đơn hàng DELIVERED khi tổng khách đã nhận ≥ số đặt (GBR-23). Giao hàng luôn thành công (GBR-24).
/// </summary>
public sealed class DispatchNoteService : IDispatchNoteService
{
    private readonly IUnitOfWork _uow;
    private readonly IStockService _stock;
    private readonly IDocumentCodeGenerator _codes;
    private readonly INotificationService _notifier;
    private readonly IAuditLogService _audit;
    private readonly IAppLock _locks;
    private readonly IClock _clock;
    private readonly ILogger<DispatchNoteService> _logger;
    private readonly IVehicleService _vehicles;

    public DispatchNoteService(IUnitOfWork uow, IStockService stock, IDocumentCodeGenerator codes,
        INotificationService notifier, IAuditLogService audit, IAppLock locks, IClock clock,
        ILogger<DispatchNoteService> logger, IVehicleService vehicles)
    {
        _uow = uow; _stock = stock; _codes = codes; _notifier = notifier; _audit = audit; _locks = locks;
        _clock = clock; _logger = logger; _vehicles = vehicles;
    }

    private const int MaxDeliveryDaysAhead = 366;

    private IQueryable<DispatchNote> Notes => _uow.Repository<DispatchNote>().Query();

    public async Task<Result<PagedResult<DispatchNoteListItemDto>>> GetPagedAsync(DispatchNoteQuery query,
        CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Notes.AsNoTracking()
            .Where(d => string.IsNullOrEmpty(query.Status) || d.Status == query.Status)
            .Where(d => query.OrderId == null || d.OrderId == query.OrderId)
            .Where(d => string.IsNullOrEmpty(keyword) || d.DispatchCode.Contains(keyword)
                        || d.Order.OrderCode.Contains(keyword) || d.Order.Customer.CustomerName.Contains(keyword))
            .OrderByDescending(d => d.DispatchNoteId)
            .ToPagedAsync(d => new DispatchNoteListItemDto(d.DispatchNoteId, d.DispatchCode, d.OrderId, d.Order.OrderCode,
                d.Order.Customer.CustomerName, d.DeliveryDate, d.Status, d.CreatedAt,
                d.DispatchNoteLines.Sum(l => l.IssueQty)), query, ct);
        return Result<PagedResult<DispatchNoteListItemDto>>.Success(page);
    }

    public async Task<Result<DispatchNoteDto>> GetByIdAsync(int dispatchNoteId, CancellationToken ct)
    {
        var dto = await Notes.AsNoTracking().Where(d => d.DispatchNoteId == dispatchNoteId)
            .Select(d => new DispatchNoteDto(d.DispatchNoteId, d.DispatchCode, d.OrderId, d.Order.OrderCode,
                d.Order.Customer.CustomerName, d.DeliveryDate, d.DeliveryAddress, d.Note, d.Status, d.CreatedAt,
                d.RejectReason, d.DispatchedByNavigation == null ? null : d.DispatchedByNavigation.FullName,
                d.DispatchedAt, d.CustomerReceivedDate,
                d.DispatchNoteLines.OrderBy(l => l.DispatchNoteLineId).Select(l => new DispatchNoteLineDto(
                    l.DispatchNoteLineId, l.OrderLineId, l.OrderLine.ProductVariant.Product.ProductCode, l.OrderLine.ProductVariant.ProductColor.Color,
                    l.OrderLine.ProductVariant.SizeCode, l.IssueQty)).ToList(), d.RowVer, d.DeliveryMethod,
                d.VehicleTrips.OrderByDescending(t => t.VehicleTripId).Select(t => t.Vehicle.PlateNumber).FirstOrDefault(),
                d.VehicleTrips.OrderByDescending(t => t.VehicleTripId)
                    .Select(t => t.DriverName ?? (t.DriverEmployee == null ? null : t.DriverEmployee.FullName)).FirstOrDefault()))
            .FirstOrDefaultAsync(ct);
        return dto is null ? WarehouseFailures.NotFound<DispatchNoteDto>() : Result<DispatchNoteDto>.Success(dto);
    }

    public async Task<Result<IReadOnlyList<DispatchableLineDto>>> GetDispatchableAsync(int orderId, CancellationToken ct)
    {
        var exists = await _uow.Repository<CustomerOrder>().Query().AnyAsync(o => o.OrderId == orderId, ct);
        if (!exists) return WarehouseFailures.NotFound<IReadOnlyList<DispatchableLineDto>>();
        return Result<IReadOnlyList<DispatchableLineDto>>.Success(await DispatchableAsync(orderId, ct));
    }

    /// <summary>Khóa theo đơn rồi kiểm dòng thuộc đơn, số xuất không vượt số còn phải giao và thành phẩm khả dụng (GBR-07, MSG13).</summary>
    private async Task<Result<int>?> CheckQuantitiesAsync(CreateDispatchNoteDto dto, CustomerOrder order, CancellationToken ct)
    {
        await _locks.AcquireAsync($"dispatch:{order.OrderId}", ct);
        var lines = (await DispatchableAsync(order.OrderId, ct)).ToDictionary(l => l.OrderLineId);
        if (dto.Lines.Any(l => !lines.ContainsKey(l.OrderLineId)))
            return Result<int>.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.DispatchLineNotInOrder);
        var over = dto.Lines.Where(l => l.IssueQty > lines[l.OrderLineId].RemainingQty)
            .Select(l => $"{lines[l.OrderLineId].Color}-{lines[l.OrderLineId].SizeCode}: còn {lines[l.OrderLineId].RemainingQty}, xuất {l.IssueQty}")
            .ToList();
        if (over.Count > 0)
            return Result<int>.Failure(ErrorCodes.DispatchExceedsOrder,
                $"{WarehouseMessages.DispatchExceedsOrder}: {string.Join("; ", over)}.");

        // Giữ chỗ thành phẩm: không xuất vượt số khả dụng (GBR-07, MSG13). vw_StockBalance tính phiếu PENDING là đã giữ.
        var enough = await _stock.EnsureAvailableAsync(
            dto.Lines.Select(l => new StockRequirement(StockKey.Finished(l.OrderLineId), l.IssueQty)).ToList(), ct);
        return enough.IsSuccess ? null : WarehouseFailures.From<int>(enough);
    }

    /// <summary>Ngày giao từ hôm nay đến 366 ngày sau; null là hợp lệ.</summary>
    private string? CheckDeliveryDate(DateOnly date) =>
        date < _clock.Today ? WarehouseMessages.DispatchDeliveryDatePast
        : date > _clock.Today.AddDays(MaxDeliveryDaysAhead) ? WarehouseMessages.DispatchDeliveryDateTooFar
        : null;

    public async Task<Result<DispatchNoteDto>> CreateAsync(CreateDispatchNoteDto dto, CancellationToken ct)
    {
        var created = await _uow.InTransactionAsync(async () =>
        {
            var order = await _uow.Repository<CustomerOrder>().Query().FirstOrDefaultAsync(o => o.OrderId == dto.OrderId, ct);
            if (order is null) return WarehouseFailures.NotFound<int>();
            if (OrderStatuses.Closed.Contains(order.Status))
                return Result<int>.Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderClosed);
            var dateError = CheckDeliveryDate(dto.DeliveryDate);
            if (dateError is not null) return Result<int>.Failure(ErrorCodes.WarehouseInvalidReference, dateError, ResultKind.Validation);

            var invalid = await CheckQuantitiesAsync(dto, order, ct);
            if (invalid is not null) return invalid;

            var note = new DispatchNote
            {
                DispatchCode = await _codes.NextAsync<DispatchNote>(DocumentPrefixes.DispatchNote, d => d.DispatchCode, ct),
                OrderId = order.OrderId,
                DeliveryDate = dto.DeliveryDate,
                DeliveryAddress = dto.DeliveryAddress.Trim(),
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
                Status = DispatchStatuses.Pending,
                CreatedAt = _clock.Now,
                DispatchNoteLines = dto.Lines.Select(l => new DispatchNoteLine { OrderLineId = l.OrderLineId, IssueQty = l.IssueQty }).ToList(),
            };
            await _uow.Repository<DispatchNote>().AddAsync(note);
            await _notifier.NotifyRoleAsync(RoleCodes.WarehouseKeeper, new NotificationMessage(NotificationSources.Warehouse,
                "Có phiếu xuất hàng chờ xuất", $"Phiếu {note.DispatchCode} cho đơn {order.OrderCode}: Thủ kho vui lòng chụp ảnh phiếu có ký và xuất hàng.", "/warehouse/dispatch-notes"), ct);
            await _uow.SaveChangesAsync();
            _audit.Add(new AuditEntry(nameof(DispatchNote), note.DispatchNoteId, AuditActions.Insert, null,
                new { note.DispatchCode, note.Status, Qty = dto.Lines.Sum(l => l.IssueQty) }));
            await _uow.SaveChangesAsync();
            return Result<int>.Success(note.DispatchNoteId, WarehouseMessages.DispatchCreated);
        });
        return created.IsSuccess ? await GetByIdAsync(created.Data, ct) : WarehouseFailures.From<DispatchNoteDto>(created);
    }

    public async Task<Result> CancelAsync(int dispatchNoteId, DispatchActionDto dto, CancellationToken ct)
    {
        var note = await Notes.FirstOrDefaultAsync(d => d.DispatchNoteId == dispatchNoteId, ct);
        if (note is null) return WarehouseFailures.NotFound();
        if (note.Status != DispatchStatuses.Pending) return WarehouseFailures.InvalidStatus();
        _uow.Repository<DispatchNote>().SetOriginalRowVersion(note, dto.RowVer);

        var from = note.Status;
        note.Status = DispatchStatuses.Cancelled;
        _audit.Add(new AuditEntry(nameof(DispatchNote), note.DispatchNoteId, AuditActions.Update,
            new { Status = from }, new { note.Status }));
        await _notifier.NotifyRoleAsync(RoleCodes.WarehouseKeeper, new NotificationMessage(NotificationSources.Warehouse,
            WarehouseMessages.DispatchCancelledNotifyTitle,
            string.Format(WarehouseMessages.DispatchCancelledNotifyBody, note.DispatchCode), "/warehouse/dispatch-notes",
            nameof(DispatchNote), note.DispatchNoteId), ct);
        await _uow.SaveChangesAsync();
        return Result.Success(WarehouseMessages.DispatchCancelled);
    }

    public Task<Result> ExportAsync(int dispatchNoteId, ExportDispatchDto dto, int employeeId, CancellationToken ct) =>
        _uow.InTransactionAsync(async () =>
        {
            var note = await Notes.Include(d => d.DispatchNoteLines).Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.DispatchNoteId == dispatchNoteId, ct);
            if (note is null) return WarehouseFailures.NotFound();
            if (note.Status != DispatchStatuses.Pending) return WarehouseFailures.InvalidStatus();
            // Đơn đã hủy / dừng / hoàn tất sau khi lập phiếu thì không xuất kho nữa.
            if (OrderStatuses.Closed.Contains(note.Order.Status))
                return Result.Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderClosed);
            // Thủ kho chụp ảnh phiếu xuất có Quản đốc ký rồi mới xuất.
            if (!await HasPhotoAsync(dispatchNoteId, AttachmentPurposes.SignedIssueSlip, ct))
                return Result.Failure(ErrorCodes.DispatchIssuePhotoRequired, WarehouseMessages.DispatchIssuePhotoRequired);

            _uow.Repository<DispatchNote>().SetOriginalRowVersion(note, dto.RowVer);
            var today = _clock.Today;
            var posted = await _stock.PostAsync(note.DispatchNoteLines
                .Select(l => new StockMovement(StockKey.Finished(l.OrderLineId), -l.IssueQty, StockDocTypes.DispatchNote,
                    note.DispatchNoteId, l.DispatchNoteLineId, today)).ToList(), ct);
            if (!posted.IsSuccess) return posted;

            var trip = await StartDeliveryTripAsync(note, dto, ct);
            if (!trip.IsSuccess) return trip;

            note.Status = DispatchStatuses.InDelivery;
            note.DeliveryMethod = dto.DeliveryMethod;
            note.DispatchedBy = employeeId;
            note.DispatchedAt = _clock.Now;
            if (OrderStatuses.Running.Contains(note.Order.Status)) note.Order.Status = OrderStatuses.InDelivery;
            await NotifyExportedAsync(note, ct);
            _audit.Add(new AuditEntry(nameof(DispatchNote), note.DispatchNoteId, AuditActions.Confirm,
                new { Status = DispatchStatuses.Pending },
                new { note.Status, note.DeliveryMethod, dto.VehicleId, dto.DriverName, dto.OdometerStart }));
            await _uow.SaveChangesAsync();
            _logger.LogInformation("Dispatch note {Code} exported by employee {EmployeeId} ({Method})",
                note.DispatchCode, employeeId, note.DeliveryMethod);
            return Result.Success(trip.Data ?? WarehouseMessages.DispatchExported);
        });

    /// <summary>
    /// DEV-ALL-127: xe công ty giao thì tạo luôn chuyến xe STARTED gắn phiếu (cùng kiểm tra với Kế toán bắt đầu chuyến:
    /// xe hoạt động, không có chuyến đang chạy, cảnh báo lệch km). Trả câu báo thành công, null khi khách tự lấy.
    /// </summary>
    private async Task<Result<string?>> StartDeliveryTripAsync(DispatchNote note, ExportDispatchDto dto, CancellationToken ct)
    {
        if (dto.DeliveryMethod != DeliveryMethods.CompanyVehicle) return Result<string?>.Success(null);
        var prepared = await _vehicles.PrepareTripAsync(new StartVehicleTripDto(dto.VehicleId!.Value, _clock.Today,
            dto.DriverName, null, string.Format(WarehouseMessages.DispatchTripPurpose, note.DispatchCode, note.Order.OrderCode),
            note.DispatchNoteId, dto.OdometerStart!.Value), ct);
        if (!prepared.IsSuccess) return WarehouseFailures.From<string?>(prepared);
        var (trip, lastEnd) = prepared.Data!;
        var plate = await _uow.Repository<Vehicle>().Query().AsNoTracking()
            .Where(v => v.VehicleId == trip.VehicleId).Select(v => v.PlateNumber).FirstAsync(ct);
        var message = string.Format(WarehouseMessages.DispatchExportedWithTrip, plate);
        return Result<string?>.Success(trip.KmGapWarning ? $"{message} {string.Format(WarehouseMessages.KmGapWarning, lastEnd)}" : message);
    }

    public async Task<Result> RejectAsync(int dispatchNoteId, RejectDispatchDto dto, int employeeId, CancellationToken ct)
    {
        var note = await Notes.Include(d => d.Order).FirstOrDefaultAsync(d => d.DispatchNoteId == dispatchNoteId, ct);
        if (note is null) return WarehouseFailures.NotFound();
        if (note.Status != DispatchStatuses.Pending) return WarehouseFailures.InvalidStatus();
        _uow.Repository<DispatchNote>().SetOriginalRowVersion(note, dto.RowVer);

        note.Status = DispatchStatuses.Rejected;
        note.RejectReason = dto.Reason.Trim();
        note.DispatchedBy = employeeId;
        note.DispatchedAt = _clock.Now;
        await _notifier.NotifyRoleAsync(RoleCodes.Manager, new NotificationMessage(NotificationSources.Warehouse,
            "Phiếu xuất hàng bị từ chối", $"Thủ kho từ chối phiếu {note.DispatchCode}: {note.RejectReason}", null), ct);
        _audit.Add(new AuditEntry(nameof(DispatchNote), note.DispatchNoteId, AuditActions.Reject,
            new { Status = DispatchStatuses.Pending }, new { note.Status }, note.RejectReason));
        await _uow.SaveChangesAsync();
        return Result.Success(WarehouseMessages.DispatchRejected);
    }

    public Task<Result> ConfirmDeliveryAsync(int dispatchNoteId, ConfirmDeliveryDto dto, CancellationToken ct) =>
        _uow.InTransactionAsync(async () =>
        {
            var note = await Notes.Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.DispatchNoteId == dispatchNoteId, ct);
            if (note is null) return WarehouseFailures.NotFound();
            if (note.Status != DispatchStatuses.InDelivery) return WarehouseFailures.InvalidStatus();
            // Biên bản giao hàng có khách ký là chứng từ xác nhận khách đã nhận.
            if (!await HasPhotoAsync(dispatchNoteId, AttachmentPurposes.SignedDeliveryNote, ct))
                return Result.Failure(ErrorCodes.DispatchDeliveryPhotoRequired, WarehouseMessages.DispatchDeliveryPhotoRequired);
            if (dto.CustomerReceivedDate > _clock.Today)
                return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.DispatchReceivedDateFuture, ResultKind.Validation);
            if (note.DispatchedAt is { } sent && dto.CustomerReceivedDate < DateOnly.FromDateTime(sent))
                return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.DispatchReceivedDateInvalid);

            _uow.Repository<DispatchNote>().SetOriginalRowVersion(note, dto.RowVer);
            // Giao hàng luôn thành công (GBR-24): khách nhận đúng số đã xuất (DEV-ALL-66, DEV-ALL-70).
            note.Status = DispatchStatuses.Delivered;
            note.CustomerReceivedDate = dto.CustomerReceivedDate;
            await _uow.SaveChangesAsync();   // lưu trạng thái đã giao trước khi cộng dồn trạng thái đơn hàng

            await UpdateOrderDeliveryStatusAsync(note.Order, ct);
            _audit.Add(new AuditEntry(nameof(DispatchNote), note.DispatchNoteId, AuditActions.Confirm,
                new { Status = DispatchStatuses.InDelivery }, new { note.Status, note.CustomerReceivedDate }));
            await _uow.SaveChangesAsync();
            return Result.Success(WarehouseMessages.DispatchDelivered);
        });

    /// <summary>GBR-23: đơn DELIVERED khi tổng số xuất của các phiếu đã giao ≥ số đặt; còn lại PARTIALLY_DELIVERED.</summary>
    private async Task UpdateOrderDeliveryStatusAsync(CustomerOrder order, CancellationToken ct)
    {
        if (OrderStatuses.Closed.Contains(order.Status)) return;
        var ordered = await _uow.Repository<OrderLine>().Query().Where(l => l.OrderId == order.OrderId).SumAsync(l => l.OrderedQty, ct);
        var delivered = await _uow.Repository<DispatchNoteLine>().Query()
            .Where(l => l.DispatchNote.OrderId == order.OrderId
                        && l.DispatchNote.Status == DispatchStatuses.Delivered)
            .SumAsync(l => l.IssueQty, ct);
        order.Status = delivered >= ordered ? OrderStatuses.Delivered : OrderStatuses.PartiallyDelivered;
    }

    /// <summary>
    /// Hàng rời kho: Kế toán chờ xác nhận khách nhận; Quản đốc nắm phiếu đã xuất (DEV-ALL-66), Admin nhận bản sao
    /// thông báo của Quản đốc (DEV-ALL-67).
    /// </summary>
    private async Task NotifyExportedAsync(DispatchNote note, CancellationToken ct)
    {
        await _notifier.NotifyRoleAsync(RoleCodes.Accountant, new NotificationMessage(NotificationSources.Warehouse,
            "Hàng đã xuất, chờ xác nhận khách nhận",
            $"Phiếu {note.DispatchCode} đã xuất kho; khi khách nhận hàng vui lòng xác nhận và chụp biên bản giao.", null), ct);
        var exported = new NotificationMessage(NotificationSources.Warehouse, "Hàng đã xuất kho",
            $"Thủ kho đã xuất kho phiếu {note.DispatchCode} cho đơn {note.Order.OrderCode}, hàng đang giao.", null);
        await _notifier.NotifyRoleAsync(RoleCodes.Manager, exported, ct);
    }

    private Task<bool> HasPhotoAsync(int dispatchNoteId, string purpose, CancellationToken ct) =>
        _uow.Repository<Attachment>().Query().AnyAsync(a => a.OwnerType == AttachmentOwnerTypes.DispatchNote
            && a.OwnerId == dispatchNoteId && a.Purpose == purpose && a.IsCurrent, ct);

    private async Task<IReadOnlyList<DispatchableLineDto>> DispatchableAsync(int orderId, CancellationToken ct)
    {
        var lines = await _uow.Repository<OrderLine>().Query().AsNoTracking().Where(l => l.OrderId == orderId)
            .OrderBy(l => l.ProductVariant.Product.ProductCode).ThenBy(l => l.ProductVariant.ProductColor.Color).ThenBy(l => l.ProductVariant.SizeCode)
            .Select(l => new { l.OrderLineId, l.ProductVariant.Product.ProductCode, l.ProductVariant.ProductColor.Color, l.ProductVariant.SizeCode, l.OrderedQty })
            .ToListAsync(ct);
        var ids = lines.Select(l => l.OrderLineId).ToList();
        // Mảng (không phải IReadOnlySet) để EF dịch được thành IN (...).
        var issuing = DispatchStatuses.Issuing.ToArray();
        var issued = await _uow.Repository<DispatchNoteLine>().Query()
            .Where(l => ids.Contains(l.OrderLineId) && issuing.Contains(l.DispatchNote.Status))
            .GroupBy(l => l.OrderLineId).Select(g => new { g.Key, Qty = g.Sum(l => l.IssueQty) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

        var result = new List<DispatchableLineDto>(lines.Count);
        foreach (var l in lines)
        {
            var done = issued.GetValueOrDefault(l.OrderLineId);
            var available = await _stock.GetAvailableAsync(StockKey.Finished(l.OrderLineId), ct);
            result.Add(new DispatchableLineDto(l.OrderLineId, l.ProductCode, l.Color, l.SizeCode, l.OrderedQty, done,
                Math.Max(0, l.OrderedQty - done), available));
        }
        return result;
    }
}

/// <summary>
/// Quyền ảnh phiếu xuất hàng (OwnerType = DISPATCH_NOTE): ảnh phiếu xuất có Quản đốc ký do Thủ kho chụp (SIGNED_ISSUE_SLIP) và
/// biên bản giao có khách ký do Kế toán chụp (SIGNED_DELIVERY_NOTE) — hai ảnh khác nhau, cùng chủ sở hữu là phiếu xuất.
/// </summary>
public sealed class DispatchNoteAttachmentAccess : IAttachmentOwnerAccess
{
    private const int MaxPhotos = 5;

    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;

    public DispatchNoteAttachmentAccess(IUnitOfWork uow, ICurrentUser user)
    {
        _uow = uow; _user = user;
    }

    public string OwnerType => AttachmentOwnerTypes.DispatchNote;

    public async Task<bool> CanReadAsync(int ownerId, CancellationToken ct) =>
        _user.Role is Roles.WarehouseKeeper or Roles.Manager or Roles.Accountant or Roles.Admin
        && await GetStatusAsync(ownerId, ct) is not null;

    public async Task<bool> CanWriteAsync(int ownerId, CancellationToken ct)
    {
        var status = await GetStatusAsync(ownerId, ct);
        return _user.Role switch
        {
            // Thủ kho chụp ảnh phiếu xuất có Quản đốc ký trước / lúc xuất hàng; Kế toán chụp biên bản khi hàng đang giao hoặc vừa xác nhận.
            Roles.WarehouseKeeper => status is DispatchStatuses.Pending or DispatchStatuses.InDelivery,
            Roles.Accountant => status is DispatchStatuses.InDelivery or DispatchStatuses.Delivered,
            _ => false,
        };
    }

    public Task<int> MaxFilesAsync(CancellationToken ct) => Task.FromResult(MaxPhotos);

    /// <summary>DEV-ALL-128: Thủ kho chỉ tải ảnh phiếu xuất đã ký, Kế toán chỉ tải biên bản giao có khách ký.</summary>
    public bool CanWritePurpose(string purpose) => _user.Role switch
    {
        Roles.WarehouseKeeper => purpose == AttachmentPurposes.SignedIssueSlip,
        Roles.Accountant => purpose == AttachmentPurposes.SignedDeliveryNote,
        _ => false,
    };

    private Task<string?> GetStatusAsync(int dispatchNoteId, CancellationToken ct) =>
        _uow.Repository<DispatchNote>().Query().AsNoTracking().Where(d => d.DispatchNoteId == dispatchNoteId)
            .Select(d => (string?)d.Status).FirstOrDefaultAsync(ct);
}
