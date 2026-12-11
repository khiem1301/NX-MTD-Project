using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Integration.Tests.Seed;

public sealed record B10Order(CustomerOrder O, int ProductId, OrderLine L1, OrderLine L2);

public sealed class B10Context
{
    public Account Qa { get; set; } = null!;    // QaQc tổ TS
    public Account Qa2 { get; set; } = null!;   // QaQc tổ TS2
    public Account Qa0 { get; set; } = null!;   // QaQc không tổ
    public B10Order O1 { get; set; } = null!;   // OL1 đặt 100 (QC 80), OL2 đặt 50 (QC 40)
    public B10Order O2 { get; set; } = null!;   // mã P2, OL9 = L1 (TS2 QC 30)
    public B10Order O3 { get; set; } = null!;   // CANCELLED
    public Vehicle V1 { get; set; } = null!;    // ACTIVE 10 L/100km
    public Vehicle V2 { get; set; } = null!;    // ACTIVE, 1 chuyến COMPLETED 1000→1100 ngày T-7
    public Vehicle V3 { get; set; } = null!;    // DISCONTINUED
}

/// <summary>SEED-B10: QC → bàn giao thành phẩm → tồn FINISHED (qua usp_Stock_Post) → xuất giao. Ngày 2026-12-08 trong đặc tả = T.</summary>
public sealed partial class TestDataSeeder
{
    public async Task<B10Context> SeedBatch10BaseAsync(B2Context b, S0Context s0, CancellationToken ct = default)
    {
        var hash = _hasher.Hash(S0Context.Password);
        var k = new B10Context
        {
            Qa = await S0PersonAsync("qa_s1", "S0-B10-QA1", "Kiểm Hàng Một", RoleCodes.QaQc, PayTypes.Monthly, s0.TSew01.TeamId, null, hash, ct),
            Qa2 = await S0PersonAsync("qa_s2", "S0-B10-QA2", "Kiểm Hàng Hai", RoleCodes.QaQc, PayTypes.Monthly, s0.TSew02.TeamId, null, hash, ct),
            Qa0 = await S0PersonAsync("qa_s0", "S0-B10-QA0", "Kiểm Hàng Không Tổ", RoleCodes.QaQc, PayTypes.Monthly, null, null, hash, ct),
        };

        var color = new ProductColor { ProductId = b.Pr2.ProductId, Color = Rnd("Xanh-"), CreatedAt = _now };
        _db.ProductColors.Add(color);
        await _db.SaveChangesAsync(ct);
        var pv2 = new ProductVariant { ProductId = b.Pr2.ProductId, ProductColorId = color.ProductColorId, SizeCode = "M", Status = RecordStatus.Active };
        _db.ProductVariants.Add(pv2);
        await _db.SaveChangesAsync(ct);

        k.O1 = await NewOrder10Async(b, ct);
        k.O2 = await NewOrder10Async(b, ct, product2Variant: pv2);
        k.O3 = await NewOrder10Async(b, ct, status: "CANCELLED");
        await Qc10Async(s0.TSew01.TeamId, k.O1.L1, k.Qa, 80, ct);
        await Qc10Async(s0.TSew01.TeamId, k.O1.L2, k.Qa, 40, ct);
        await Qc10Async(s0.TSew02.TeamId, k.O2.L1, k.Qa2, 30, ct);
        await Qc10Async(s0.TSew01.TeamId, k.O3.L1, k.Qa, 10, ct);

        k.V1 = await Vehicle10Async(ct);
        k.V2 = await Vehicle10Async(ct);
        k.V3 = await Vehicle10Async(ct, "DISCONTINUED");
        await Trip10Async(k.V2.VehicleId, 1000, _t.AddDays(-7), 1100, ct: ct);
        return k;
    }

    public async Task<B10Order> NewOrder10Async(B2Context b, CancellationToken ct = default, ProductVariant? product2Variant = null, string? status = null)
    {
        var o = new CustomerOrder
        {
            OrderCode = Rnd("DH-B10-"), CustomerId = b.Cu1.CustomerId, ReceivedDate = _t.AddDays(-40), DueDate = _t.AddDays(30),
            Status = status ?? OrderStatuses.InProduction, MaterialStatus = OrderMaterialStatuses.Partial, DeliveryAddress = "KCN B10",
            StopReason = status == "CANCELLED" ? "Khách hủy" : null, CreatedAt = _now,
        };
        _db.CustomerOrders.Add(o);
        await _db.SaveChangesAsync(ct);
        var pid = product2Variant?.ProductId ?? b.Pr1.ProductId;
        var l1 = new OrderLine { OrderId = o.OrderId, ProductId = pid, ProductVariantId = (product2Variant ?? b.Pr1VarM).ProductVariantId, OrderedQty = 100, CmtUnitPrice = 25_000m };
        _db.OrderLines.Add(l1);
        OrderLine? l2 = null;
        if (product2Variant is null)
        {
            l2 = new OrderLine { OrderId = o.OrderId, ProductId = pid, ProductVariantId = b.Pr1VarL.ProductVariantId, OrderedQty = 50, CmtUnitPrice = 25_000m };
            _db.OrderLines.Add(l2);
        }

        await _db.SaveChangesAsync(ct);
        return new B10Order(o, pid, l1, l2 ?? l1);
    }

    public async Task Qc10Async(int teamId, OrderLine line, Account inspector, int qty, CancellationToken ct = default)
    {
        _db.QcBatches.Add(new QcBatch
        {
            WorkDate = _t, ShiftCode = "MORNING", BatchTime = new TimeOnly(9, 0), SewingTeamId = teamId, OrderLineId = line.OrderLineId, FinishedQty = qty,
            InspectorId = inspector.EmployeeId, EditDeadline = _now.AddDays(3), CreatedAt = _now,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<FgHandover> Handover10Async(B10Order o, int inspectorId, string status, int? confirmedBy, CancellationToken ct, params (OrderLine Line, int Qty)[] lines)
    {
        var h = new FgHandover
        {
            HandoverCode = Rnd("TP-B10-"), OrderId = o.O.OrderId, ProductId = o.ProductId, InspectorId = inspectorId, HandedAt = _now, Status = status,
            ConfirmedBy = status == "CONFIRMED" ? confirmedBy : null, ConfirmedAt = status == "CONFIRMED" ? _now : null,
            RejectReason = status == "REJECTED" ? "Sai số" : null,
        };
        _db.FgHandovers.Add(h);
        await _db.SaveChangesAsync(ct);
        foreach (var (line, qty) in lines)
            _db.FgHandoverLines.Add(new FgHandoverLine { FgHandoverId = h.FgHandoverId, OrderLineId = line.OrderLineId, HandedQty = qty, ConfirmedQty = status == "CONFIRMED" ? qty : null });
        await _db.SaveChangesAsync(ct);
        return h;
    }

    /// <summary>Tạo tồn FINISHED bằng phiếu bàn giao đã xác nhận + usp_Stock_Post.</summary>
    public async Task<FgHandover> StockIn10Async(B10Order o, int inspectorId, int whId, CancellationToken ct, params (OrderLine Line, int Qty)[] lines)
    {
        var h = await Handover10Async(o, inspectorId, "CONFIRMED", whId, ct, lines);
        foreach (var (line, qty) in lines)
            await PostAsync8("FINISHED", null, line.OrderLineId, null, "FG_HANDOVER", h.FgHandoverId, qty, _t, ct);
        return h;
    }

    public async Task<DispatchNote> Dispatch10Async(B10Order o, string status, int whId, CancellationToken ct, params (OrderLine Line, int Qty)[] lines)
    {
        var shipped = status is "IN_DELIVERY" or "DELIVERED";
        var d = new DispatchNote
        {
            DispatchCode = Rnd("XH-B10-"), OrderId = o.O.OrderId, DeliveryDate = _t.AddDays(1), DeliveryAddress = "12 Lê Lợi, Q1", Status = status, CreatedAt = _now,
            DispatchedBy = shipped ? whId : null, DispatchedAt = shipped ? _now : null, DeliveryMethod = shipped ? "CUSTOMER_PICKUP" : null,
            CustomerReceivedDate = status == "DELIVERED" ? _t : null, RejectReason = status == "REJECTED" ? "Thiếu xe" : null,
        };
        _db.DispatchNotes.Add(d);
        await _db.SaveChangesAsync(ct);
        foreach (var (line, qty) in lines)
            _db.DispatchNoteLines.Add(new DispatchNoteLine { DispatchNoteId = d.DispatchNoteId, OrderLineId = line.OrderLineId, IssueQty = qty });
        await _db.SaveChangesAsync(ct);
        // Ảnh phiếu xuất có ký / biên bản giao hàng: app bắt buộc trước khi xuất kho và xác nhận giao.
        await Photo10Async("DISPATCH_NOTE", d.DispatchNoteId, "SIGNED_ISSUE_SLIP", ct);
        await Photo10Async("DISPATCH_NOTE", d.DispatchNoteId, "SIGNED_DELIVERY_NOTE", ct);
        if (shipped)
            foreach (var (line, qty) in lines)
                await PostAsync8("FINISHED", null, line.OrderLineId, null, "DISPATCH_NOTE", d.DispatchNoteId, -qty, _t, ct);
        return d;
    }

    public async Task Photo10Async(string ownerType, int ownerId, string purpose, CancellationToken ct = default)
    {
        _db.Attachments.Add(new Attachment
        {
            OwnerType = ownerType, OwnerId = ownerId, Purpose = purpose, FileUrl = Rnd("it-b10/") + ".jpg", FileName = "anh.jpg", ContentType = "image/jpeg",
            IsCurrent = true, UploadedAt = _now,
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Vehicle> Vehicle10Async(CancellationToken ct = default, string status = "ACTIVE")
    {
        var v = new Vehicle { PlateNumber = Rnd("B10-"), VehicleType = "Tải 1T", FuelNormPer100Km = 10m, Status = status };
        _db.Vehicles.Add(v);
        await _db.SaveChangesAsync(ct);
        return v;
    }

    public async Task<VehicleTrip> Trip10Async(int vehicleId, int start, DateOnly date, int? end = null, int? driverEmployeeId = null, int? dispatchNoteId = null,
        CancellationToken ct = default)
    {
        var t = new VehicleTrip
        {
            VehicleId = vehicleId, TripDate = date, OdometerStart = start, OdometerEnd = end, Status = end is null ? "STARTED" : "COMPLETED",
            DriverName = driverEmployeeId is null ? "Tài xế B10" : null, DriverEmployeeId = driverEmployeeId, DispatchNoteId = dispatchNoteId, RecordedAt = _now,
        };
        _db.VehicleTrips.Add(t);
        await _db.SaveChangesAsync(ct);
        return t;
    }
}
