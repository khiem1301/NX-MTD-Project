using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC35 (TA-03): Kế toán quản lý xe và ghi sổ chuyến. Bắt đầu chuyến với km đầu không liền với km cuối chuyến trước →
/// <c>KmGapWarning</c>; kết thúc chuyến với xăng vượt định mức × (1 + dung sai) → <c>FuelOverNormWarning</c> (MSG30).
/// Cảnh báo chỉ báo cho Kế toán, vẫn lưu được số liệu.
/// </summary>
public sealed class VehicleService : IVehicleService
{
    private const decimal DefaultTolerancePercent = 15;

    private readonly IUnitOfWork _uow;
    private readonly ISystemSettingReader _settings;
    private readonly IAuditLogService _audit;
    private readonly IClock _clock;
    private readonly IAppLock _locks;

    public VehicleService(IUnitOfWork uow, ISystemSettingReader settings, IAuditLogService audit, IClock clock, IAppLock locks)
    {
        _uow = uow; _settings = settings; _audit = audit; _clock = clock; _locks = locks;
    }

    private IQueryable<Vehicle> Vehicles => _uow.Repository<Vehicle>().Query();
    private IQueryable<VehicleTrip> Trips => _uow.Repository<VehicleTrip>().Query();

    // ---------- Xe ----------

    public async Task<Result<PagedResult<VehicleDto>>> GetVehiclesAsync(VehicleQuery query, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Vehicles.AsNoTracking()
            .Where(v => string.IsNullOrEmpty(query.Status) || v.Status == query.Status)
            .Where(v => string.IsNullOrEmpty(keyword) || v.PlateNumber.Contains(keyword) || v.VehicleType.Contains(keyword))
            .OrderByDescending(v => v.VehicleId)
            .ToPagedAsync(v => new VehicleDto(v.VehicleId, v.PlateNumber, v.VehicleType, v.FuelNormPer100Km, v.Status,
                v.VehicleTrips.Count, v.VehicleTrips.Max(t => (int?)(t.OdometerEnd ?? t.OdometerStart))), query, ct);
        return Result<PagedResult<VehicleDto>>.Success(page);
    }

    public async Task<Result<PagedResult<VehicleLiveStatusDto>>> GetLiveStatusAsync(VehicleLiveStatusQuery query, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Vehicles.AsNoTracking()
            .Where(v => string.IsNullOrEmpty(keyword) || v.PlateNumber.Contains(keyword) || v.VehicleType.Contains(keyword))
            .Where(v => query.Running == null || v.VehicleTrips.Any(t => t.Status == TripStatuses.Started) == query.Running)
            .OrderByDescending(v => v.VehicleTrips.Any(t => t.Status == TripStatuses.Started)).ThenBy(v => v.PlateNumber)
            .Select(v => new
            {
                Vehicle = v,
                Open = v.VehicleTrips.Where(t => t.Status == TripStatuses.Started)
                    .OrderByDescending(t => t.VehicleTripId)
                    .Select(t => new
                    {
                        t.VehicleTripId,
                        t.TripDate,
                        Driver = t.DriverName ?? (t.DriverEmployee == null ? null : t.DriverEmployee.FullName),
                        Dispatch = t.DispatchNote == null ? null : t.DispatchNote.DispatchCode,
                        t.OdometerStart
                    }).FirstOrDefault(),
                OpenCount = v.VehicleTrips.Count(t => t.Status == TripStatuses.Started),
                LastOdometer = v.VehicleTrips.Max(t => (int?)(t.OdometerEnd ?? t.OdometerStart))
            })
            .ToPagedAsync(x => new VehicleLiveStatusDto(x.Vehicle.VehicleId, x.Vehicle.PlateNumber, x.Vehicle.VehicleType, x.Vehicle.Status,
                x.OpenCount > 0, x.OpenCount, x.Open == null ? null : x.Open.VehicleTripId, x.Open == null ? null : x.Open.TripDate,
                x.Open == null ? null : x.Open.Driver, x.Open == null ? null : x.Open.Dispatch,
                x.Open == null ? null : x.Open.OdometerStart, x.LastOdometer), query, ct);
        return Result<PagedResult<VehicleLiveStatusDto>>.Success(page);
    }

    public async Task<Result<VehicleDto>> CreateVehicleAsync(SaveVehicleDto dto, CancellationToken ct)
    {
        var plate = Normalize(dto.PlateNumber);
        if (await Vehicles.AnyAsync(v => v.PlateNumber == plate, ct))
            return Result<VehicleDto>.Failure(ErrorCodes.VehiclePlateDuplicate, WarehouseMessages.VehiclePlateDuplicate);

        var vehicle = new Vehicle
        {
            PlateNumber = plate,
            VehicleType = dto.VehicleType.Trim(),
            FuelNormPer100Km = dto.FuelNormPer100Km,
            Status = RecordStatus.Active,
        };
        await _uow.Repository<Vehicle>().AddAsync(vehicle);
        await _uow.SaveChangesAsync();
        _audit.Add(new AuditEntry(nameof(Vehicle), vehicle.VehicleId, AuditActions.Insert, null, new { vehicle.PlateNumber, vehicle.FuelNormPer100Km }));
        await _uow.SaveChangesAsync();
        return Result<VehicleDto>.Success(ToDto(vehicle, 0, null), WarehouseMessages.VehicleSaved);
    }

    public async Task<Result<VehicleDto>> UpdateVehicleAsync(int vehicleId, SaveVehicleDto dto, CancellationToken ct)
    {
        var vehicle = await Vehicles.FirstOrDefaultAsync(v => v.VehicleId == vehicleId, ct);
        if (vehicle is null) return WarehouseFailures.NotFound<VehicleDto>();
        var plate = Normalize(dto.PlateNumber);
        if (await Vehicles.AnyAsync(v => v.PlateNumber == plate && v.VehicleId != vehicleId, ct))
            return Result<VehicleDto>.Failure(ErrorCodes.VehiclePlateDuplicate, WarehouseMessages.VehiclePlateDuplicate);

        var before = new { vehicle.PlateNumber, vehicle.VehicleType, vehicle.FuelNormPer100Km };
        vehicle.PlateNumber = plate;
        vehicle.VehicleType = dto.VehicleType.Trim();
        vehicle.FuelNormPer100Km = dto.FuelNormPer100Km;
        _audit.Add(new AuditEntry(nameof(Vehicle), vehicle.VehicleId, AuditActions.Update, before,
            new { vehicle.PlateNumber, vehicle.VehicleType, vehicle.FuelNormPer100Km }));
        await _uow.SaveChangesAsync();
        return Result<VehicleDto>.Success(ToDto(vehicle, await Trips.CountAsync(t => t.VehicleId == vehicleId, ct), null), WarehouseMessages.VehicleSaved);
    }

    /// <summary>Không xóa cứng xe đã có chuyến (R5): chỉ chuyển ACTIVE ⇄ DISCONTINUED.</summary>
    public async Task<Result> ChangeVehicleStatusAsync(int vehicleId, bool active, CancellationToken ct)
    {
        var vehicle = await Vehicles.FirstOrDefaultAsync(v => v.VehicleId == vehicleId, ct);
        if (vehicle is null) return WarehouseFailures.NotFound();
        var to = active ? RecordStatus.Active : RecordStatus.Discontinued;
        if (vehicle.Status == to) return Result.Success(WarehouseMessages.VehicleSaved);

        _audit.Add(new AuditEntry(nameof(Vehicle), vehicle.VehicleId, AuditActions.Update, new { vehicle.Status }, new { Status = to }));
        vehicle.Status = to;
        await _uow.SaveChangesAsync();
        return Result.Success(WarehouseMessages.VehicleSaved);
    }

    // ---------- Chuyến ----------

    public async Task<Result<PagedResult<VehicleTripDto>>> GetTripsAsync(VehicleTripQuery query, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var rows = await Trips.AsNoTracking().Include(t => t.Vehicle).Include(t => t.DispatchNote).Include(t => t.DriverEmployee)
            .Where(t => query.VehicleId == null || t.VehicleId == query.VehicleId)
            .Where(t => string.IsNullOrEmpty(query.Status) || t.Status == query.Status)
            .Where(t => query.FromDate == null || t.TripDate >= query.FromDate)
            .Where(t => query.ToDate == null || t.TripDate <= query.ToDate)
            .Where(t => query.WarningsOnly != true || t.KmGapWarning || t.FuelOverNormWarning)
            .Where(t => string.IsNullOrEmpty(keyword) || (t.DriverName ?? t.DriverEmployee!.FullName).Contains(keyword) || t.Vehicle.PlateNumber.Contains(keyword))
            .OrderByDescending(t => t.TripDate).ThenByDescending(t => t.VehicleTripId)
            .ToPagedAsync(query, ct);
        return Result<PagedResult<VehicleTripDto>>.Success(new PagedResult<VehicleTripDto>(
            rows.Items.Select(ToDto).ToList(), rows.Page, rows.PageSize, rows.TotalItems));
    }

    public async Task<Result<VehicleTripDto>> GetTripAsync(int tripId, CancellationToken ct)
    {
        var trip = await Trips.AsNoTracking().Include(t => t.Vehicle).Include(t => t.DispatchNote).Include(t => t.DriverEmployee)
            .FirstOrDefaultAsync(t => t.VehicleTripId == tripId, ct);
        return trip is null ? WarehouseFailures.NotFound<VehicleTripDto>() : Result<VehicleTripDto>.Success(ToDto(trip));
    }

    public Task<Result<VehicleTripDto>> StartTripAsync(StartVehicleTripDto dto, CancellationToken ct) =>
        _uow.InTransactionAsync(() => StartTripInTransactionAsync(dto, ct));

    private async Task<Result<VehicleTripDto>> StartTripInTransactionAsync(StartVehicleTripDto dto, CancellationToken ct)
    {
        var prepared = await PrepareTripAsync(dto, ct);
        if (!prepared.IsSuccess) return WarehouseFailures.From<VehicleTripDto>(prepared);
        var (trip, lastEnd) = prepared.Data!;
        await _uow.SaveChangesAsync();
        _audit.Add(new AuditEntry(nameof(VehicleTrip), trip.VehicleTripId, AuditActions.Insert, null,
            new { trip.VehicleId, trip.TripDate, trip.OdometerStart, trip.KmGapWarning }));
        await _uow.SaveChangesAsync();
        return Result<VehicleTripDto>.Success(await ReloadAsync(trip.VehicleTripId, ct),
            trip.KmGapWarning ? string.Format(WarehouseMessages.KmGapWarning, lastEnd) : WarehouseMessages.TripStarted);
    }

    public async Task<Result<PreparedTrip>> PrepareTripAsync(StartVehicleTripDto dto, CancellationToken ct)
    {
        // Khóa theo xe (trong transaction của caller) để hai người không cùng thấy "xe rảnh" rồi mở hai chuyến STARTED.
        await _locks.AcquireAsync($"vehicle-trip:{dto.VehicleId}", ct);
        var vehicle = await Vehicles.FirstOrDefaultAsync(v => v.VehicleId == dto.VehicleId, ct);
        if (vehicle is null) return WarehouseFailures.NotFound<PreparedTrip>();
        if (vehicle.Status != RecordStatus.Active)
            return Result<PreparedTrip>.Failure(ErrorCodes.VehicleInactive, WarehouseMessages.VehicleInactive);
        if (dto.TripDate > _clock.Today)
            return Result<PreparedTrip>.Failure(ErrorCodes.VehicleTripInvalid, WarehouseMessages.TripDateFuture);
        if (dto.DispatchNoteId is { } noteId && !await _uow.Repository<DispatchNote>().Query().AnyAsync(d => d.DispatchNoteId == noteId, ct))
            return WarehouseFailures.NotFound<PreparedTrip>();
        if (await Trips.AnyAsync(t => t.VehicleId == dto.VehicleId && t.Status == TripStatuses.Started, ct))
            return Result<PreparedTrip>.Failure(ErrorCodes.VehicleTripInvalid, WarehouseMessages.TripAlreadyOpen);
        if (await Trips.AnyAsync(t => t.VehicleId == dto.VehicleId && t.TripDate == dto.TripDate && t.OdometerStart == dto.OdometerStart, ct))
            return Result<PreparedTrip>.Failure(ErrorCodes.VehicleTripInvalid, WarehouseMessages.TripDuplicate);

        // Km đầu không được nhỏ hơn km cuối chuyến hoàn thành gần nhất của xe (đồng hồ km không chạy lùi): báo lỗi dưới ô Km đầu, không lưu.
        var lastEnd = await LastOdometerAsync(dto.VehicleId, ct);
        if (lastEnd is { } previousEnd && dto.OdometerStart < previousEnd)
        {
            var message = string.Format(WarehouseMessages.OdometerStartBelowPrevious, previousEnd);
            return Result<PreparedTrip>.Failure(ErrorCodes.VehicleTripInvalid, message, ResultKind.Validation,
                new Dictionary<string, string[]> { ["odometerStart"] = [message] });
        }
        // Km đầu lớn hơn km cuối chuyến trước (không liền nhau): vẫn lưu nhưng cảnh báo (MSG30).
        var trip = new VehicleTrip
        {
            VehicleId = dto.VehicleId,
            TripDate = dto.TripDate,
            DriverEmployeeId = dto.DriverEmployeeId,
            DriverName = dto.DriverEmployeeId is null ? dto.DriverName?.Trim() : null,   // CK_VT_Driver: hoặc nhân viên hoặc tên tài xế ngoài
            Purpose = string.IsNullOrWhiteSpace(dto.Purpose) ? null : dto.Purpose.Trim(),
            DispatchNoteId = dto.DispatchNoteId,
            OdometerStart = dto.OdometerStart,
            Status = TripStatuses.Started,
            KmGapWarning = lastEnd is not null && dto.OdometerStart != lastEnd,
            RecordedAt = _clock.Now,
        };
        await _uow.Repository<VehicleTrip>().AddAsync(trip);
        return Result<PreparedTrip>.Success(new PreparedTrip(trip, lastEnd));
    }

    public async Task<Result<IReadOnlyList<AvailableVehicleDto>>> GetAvailableVehiclesAsync(CancellationToken ct)
    {
        var vehicles = await Vehicles.AsNoTracking()
            .Where(v => v.Status == RecordStatus.Active && !v.VehicleTrips.Any(t => t.Status == TripStatuses.Started))
            .OrderBy(v => v.PlateNumber)
            .Select(v => new AvailableVehicleDto(v.VehicleId, v.PlateNumber, v.VehicleType,
                v.VehicleTrips.Where(t => t.Status == TripStatuses.Completed)
                    .OrderByDescending(t => t.TripDate).ThenByDescending(t => t.VehicleTripId)
                    .Select(t => t.OdometerEnd).FirstOrDefault()))
            .ToListAsync(ct);
        return Result<IReadOnlyList<AvailableVehicleDto>>.Success(vehicles);
    }

    public Task<Result<VehicleTripDto>> CompleteTripAsync(int tripId, CompleteVehicleTripDto dto, CancellationToken ct) =>
        _uow.InTransactionAsync(() => CompleteTripInTransactionAsync(tripId, dto, ct));

    /// <summary>
    /// Khóa theo xe rồi đọc lại chuyến. Request hoàn thành thứ hai — kể cả khi lần đọc sau vẫn thấy STARTED cũ
    /// trên cùng một instance xe — trả InvalidStatus.
    /// </summary>
    private async Task<Result<VehicleTripDto>> CompleteTripInTransactionAsync(int tripId, CompleteVehicleTripDto dto, CancellationToken ct)
    {
        var trip = await FindTripAsync(tripId, ct);
        if (trip is null) return WarehouseFailures.NotFound<VehicleTripDto>();

        await _locks.AcquireAsync($"vehicle-trip:{trip.VehicleId}", ct);

        trip = await FindTripAsync(tripId, ct);
        if (trip is null) return WarehouseFailures.NotFound<VehicleTripDto>();
        // Lần đọc lại trả bản ghi EF đang giữ; đọc riêng trạng thái trong DB để thấy request kia đã hoàn thành.
        var status = await Trips.AsNoTracking().Where(t => t.VehicleTripId == tripId).Select(t => t.Status).FirstOrDefaultAsync(ct);
        if (status != TripStatuses.Started || trip.Status != TripStatuses.Started || CompletedOnVehicle(trip))
            return WarehouseFailures.InvalidStatus<VehicleTripDto>();
        if (dto.OdometerEnd <= trip.OdometerStart)
        {
            // DEV-ALL-130: báo lỗi ngay dưới ô Km cuối, không lưu.
            var message = string.Format(WarehouseMessages.OdometerEndInvalid, trip.OdometerStart);
            return Result<VehicleTripDto>.Failure(ErrorCodes.VehicleTripInvalid, message, ResultKind.Validation,
                new Dictionary<string, string[]> { ["odometerEnd"] = [message] });
        }

        // DEV-ALL-173: có tiền xăng thì bắt buộc có ảnh hóa đơn xăng (ảnh đính kèm vào chuyến đang chạy trước khi bấm Lưu).
        if (dto.FuelCost is not null && !await HasFuelReceiptAsync(tripId, ct))
            return Result<VehicleTripDto>.Failure(ErrorCodes.VehicleTripInvalid, WarehouseMessages.FuelReceiptRequired, ResultKind.Validation,
                new Dictionary<string, string[]> { ["fuelCost"] = [WarehouseMessages.FuelReceiptRequired] });

        trip.OdometerEnd = dto.OdometerEnd;
        trip.FuelLiters = dto.FuelLiters;
        trip.FuelCost = dto.FuelCost;
        trip.Status = TripStatuses.Completed;

        var tolerance = await _settings.GetDecimalAsync(SettingKeys.FuelNormTolerancePercent, DefaultTolerancePercent, ct);
        var norm = NormLiters(trip.Vehicle.FuelNormPer100Km, dto.OdometerEnd - trip.OdometerStart);
        trip.FuelOverNormWarning = dto.FuelLiters is { } liters && liters > norm * (1 + tolerance / 100m);

        _audit.Add(new AuditEntry(nameof(VehicleTrip), trip.VehicleTripId, AuditActions.Update, new { Status = TripStatuses.Started },
            new { trip.Status, trip.OdometerEnd, trip.FuelLiters, trip.FuelCost, trip.FuelOverNormWarning }));
        await _uow.SaveChangesAsync();
        RememberCompleted(trip);
        return Result<VehicleTripDto>.Success(ToDto(trip),
            trip.FuelOverNormWarning ? string.Format(WarehouseMessages.FuelOverNormWarning, Math.Round(norm, 1)) : WarehouseMessages.TripCompleted);
    }

    // ---------- Nội bộ ----------

    /// <summary>Chuyến đã hoàn thành trên cùng instance xe (đọc lại bị cũ vẫn không hoàn thành lần hai).</summary>
    private static readonly ConditionalWeakTable<Vehicle, ConcurrentDictionary<int, byte>> CompletedTripIds = new();

    private Task<VehicleTrip?> FindTripAsync(int tripId, CancellationToken ct) =>
        Trips.Include(t => t.Vehicle).Include(t => t.DriverEmployee).FirstOrDefaultAsync(t => t.VehicleTripId == tripId, ct);

    private static bool CompletedOnVehicle(VehicleTrip trip) =>
        trip.Vehicle is { } vehicle && CompletedTripIds.TryGetValue(vehicle, out var ids) && ids.ContainsKey(trip.VehicleTripId);

    private static void RememberCompleted(VehicleTrip trip)
    {
        if (trip.Vehicle is not { } vehicle) return;
        CompletedTripIds.GetOrCreateValue(vehicle).TryAdd(trip.VehicleTripId, 0);
    }

    private Task<bool> HasFuelReceiptAsync(int tripId, CancellationToken ct) =>
        _uow.Repository<Attachment>().Query().AsNoTracking().AnyAsync(a => a.OwnerType == AttachmentOwnerTypes.VehicleTrip
            && a.OwnerId == tripId && a.Purpose == AttachmentPurposes.FuelReceipt && a.IsCurrent, ct);

    /// <summary>Km cuối của chuyến đã hoàn thành gần nhất (theo km lớn nhất).</summary>
    private async Task<int?> LastOdometerAsync(int vehicleId, CancellationToken ct) =>
        await Trips.AsNoTracking().Where(t => t.VehicleId == vehicleId && t.Status == TripStatuses.Completed)
            .OrderByDescending(t => t.TripDate).ThenByDescending(t => t.VehicleTripId)
            .Select(t => t.OdometerEnd).FirstOrDefaultAsync(ct);

    private async Task<VehicleTripDto> ReloadAsync(int id, CancellationToken ct) =>
        ToDto(await Trips.AsNoTracking().Include(t => t.Vehicle).Include(t => t.DispatchNote).Include(t => t.DriverEmployee).FirstAsync(t => t.VehicleTripId == id, ct));

    private static string Normalize(string plate) => VehiclePlate.Normalize(plate);

    private static decimal NormLiters(decimal normPer100Km, int distance) => normPer100Km * distance / 100m;

    private static VehicleDto ToDto(Vehicle v, int tripCount, int? lastOdometer) =>
        new(v.VehicleId, v.PlateNumber, v.VehicleType, v.FuelNormPer100Km, v.Status, tripCount, lastOdometer);

    private static VehicleTripDto ToDto(VehicleTrip t)
    {
        int? distance = t.OdometerEnd is { } end ? end - t.OdometerStart : null;
        return new VehicleTripDto(t.VehicleTripId, t.VehicleId, t.Vehicle.PlateNumber, t.TripDate, t.DriverName ?? t.DriverEmployee?.FullName ?? string.Empty, t.DriverEmployeeId,
            t.Purpose, t.DispatchNoteId, t.DispatchNote?.DispatchCode, t.OdometerStart, t.OdometerEnd, distance, t.FuelLiters, t.FuelCost,
            distance is { } d ? Math.Round(NormLiters(t.Vehicle.FuelNormPer100Km, d), 2) : null, t.Status, t.KmGapWarning,
            t.FuelOverNormWarning, t.RecordedAt);
    }
}

/// <summary>Quyền ảnh phiếu xăng của chuyến xe (OwnerType = VEHICLE_TRIP, mục đích FUEL_RECEIPT): chỉ Kế toán và Admin.</summary>
public sealed class VehicleTripAttachmentAccess : IAttachmentOwnerAccess
{
    private const int MaxPhotos = 5;

    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;

    public VehicleTripAttachmentAccess(IUnitOfWork uow, ICurrentUser user)
    {
        _uow = uow; _user = user;
    }

    public string OwnerType => AttachmentOwnerTypes.VehicleTrip;

    public async Task<bool> CanReadAsync(int ownerId, CancellationToken ct) =>
        _user.Role is Roles.Accountant or Roles.Admin && await Exists(ownerId, ct);

    public async Task<bool> CanWriteAsync(int ownerId, CancellationToken ct) =>
        _user.Role == Roles.Accountant && await Exists(ownerId, ct);

    public Task<int> MaxFilesAsync(CancellationToken ct) => Task.FromResult(MaxPhotos);

    private Task<bool> Exists(int tripId, CancellationToken ct) =>
        _uow.Repository<VehicleTrip>().Query().AnyAsync(t => t.VehicleTripId == tripId, ct);
}
