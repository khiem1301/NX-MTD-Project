using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>UC09 (phần NVL): NVL khách cấp / phải mua của đơn; số cần nhập tay theo số khách báo.</summary>
public sealed partial class OrderMaterialService : IOrderMaterialService
{
    private const string IncomingLink = "/warehouse/incoming-materials";

    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifier;
    private readonly DeliveryCountGuard _deliveries;
    private readonly IExcelOrderMaterialParser _excel;

    public OrderMaterialService(IUnitOfWork uow, INotificationService notifier, DeliveryCountGuard deliveries,
        IExcelOrderMaterialParser excel)
    {
        _uow = uow; _notifier = notifier; _deliveries = deliveries; _excel = excel;
    }

    private IQueryable<OrderMaterial> OrderMaterials => _uow.Repository<OrderMaterial>().Query();

    public async Task<Result<IReadOnlyList<OrderMaterialDto>>> GetByOrderAsync(int orderId, CancellationToken ct)
    {
        var rows = await OrderMaterials.AsNoTracking().Where(om => om.OrderId == orderId)
            .Include(om => om.Material)
            .OrderBy(om => om.Material.MaterialType).ThenBy(om => om.Material.MaterialCode).ThenBy(om => om.Material.Color)
            .ToListAsync(ct);

        var received = await ReceivedQtyAsync(orderId, ct);
        var deliveries = await ReceivedCountsAsync(orderId, ct);
        var used = await UsedQtyAsync(orderId, ct);
        var onOrder = await OnOrderQtyAsync(rows.Select(r => r.OrderMaterialId).ToList(), ct);
        var plan = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == orderId, ct) ?? new CustomerOrder();

        return Result<IReadOnlyList<OrderMaterialDto>>.Success(rows
            .Select(om => ToDto(om, received.GetValueOrDefault(om.OrderMaterialId),
                deliveries.GetValueOrDefault(om.OrderMaterialId), plan, used.GetValueOrDefault(om.MaterialId),
                onOrder.GetValueOrDefault(om.OrderMaterialId)))
            .ToList());
    }

    /// <summary>DEV-ALL-119: số đã nhận tách theo nguồn — phiếu khách giao (không gắn đơn mua) và phiếu nhập theo đơn mua.</summary>
    private sealed record Received(decimal Customer, decimal Purchased)
    {
        public decimal Total => Customer + Purchased;
    }

    /// <summary>Số đã nhận tính từ phiếu nhập nên lọc trên danh sách đã dựng; số dòng của một đơn không lớn.</summary>
    public async Task<Result<PagedResult<OrderMaterialDto>>> GetPagedAsync(OrderMaterialPageQuery query, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var all = (await GetByOrderAsync(query.OrderId, ct)).Data!;
        var rows = all
            .Where(m => string.IsNullOrEmpty(keyword) || new[] { m.MaterialCode, m.MaterialName, m.MaterialColor }
                .Any(text => text?.Contains(keyword, StringComparison.OrdinalIgnoreCase) == true))
            .Where(m => query.Supply != OrderMaterialSupplies.Customer || m.CustomerQty > 0)
            .Where(m => query.Supply != OrderMaterialSupplies.Purchase || m.PurchaseQty > 0)
            .Where(m => string.IsNullOrEmpty(query.ReceiptState)
                        || IsFullyReceived(m) == (query.ReceiptState == OrderMaterialReceiptStates.Done))
            .OrderByDescending(m => m.OrderMaterialId)
            .ToList();
        // Số cần nhận, đã nhận... tính trong bộ nhớ nên sắp theo cột cũng làm trong bộ nhớ (mặc định mới thêm lên đầu).
        var items = SortableSelect.OrderInMemory(rows, query.SortBy, query.Desc).Skip(query.Skip).Take(query.SafePageSize).ToList();
        return Result<PagedResult<OrderMaterialDto>>.Success(
            new PagedResult<OrderMaterialDto>(items, query.SafePage, query.SafePageSize, rows.Count));
    }

    private static bool IsFullyReceived(OrderMaterialDto m) => m.RequiredQty > 0 && m.ReceivedQty >= m.RequiredQty;

    /// <summary>Chỉ lấy NVL của những màu áo đơn đặt (định mức theo màu, DEV-ALL-87); NVL hoặc thành phần đã ngừng dùng không khai báo được nên bỏ qua.</summary>
    public async Task<Result<IReadOnlyList<OrderProductMaterialsDto>>> GetProductMaterialsAsync(int orderId, CancellationToken ct)
    {
        if (!await _uow.Repository<CustomerOrder>().Query().AnyAsync(o => o.OrderId == orderId, ct))
            return Fail.NotFound<IReadOnlyList<OrderProductMaterialsDto>>();

        var lines = await _uow.Repository<OrderLine>().Query().AsNoTracking().Where(l => l.OrderId == orderId)
            .Select(l => new { l.ProductVariant.ProductColorId, l.ProductId, l.ProductVariant.Product.ProductCode })
            .ToListAsync(ct);
        var colorIds = lines.Select(l => l.ProductColorId).Distinct().ToList();
        var norms = await _uow.Repository<ProductComponentMaterial>().Query().AsNoTracking()
            .Where(n => colorIds.Contains(n.ProductColorId) && n.Material.Status == MaterialStatuses.Active
                && n.ProductComponent.Status == RecordStatus.Active && n.Status == RecordStatus.Active)
            .Select(n => new
            {
                n.ProductId,
                Material = new ProductMaterialOptionDto(n.MaterialId, n.Material.MaterialCode, n.Material.MaterialName,
                    n.Material.MaterialType ?? string.Empty, n.Material.Unit, n.Material.Color),
            })
            .ToListAsync(ct);

        return Result<IReadOnlyList<OrderProductMaterialsDto>>.Success(lines
            .GroupBy(l => (l.ProductId, l.ProductCode))
            .OrderBy(g => g.Key.ProductCode)
            .Select(g => new OrderProductMaterialsDto(g.Key.ProductId, g.Key.ProductCode, norms
                .Where(n => n.ProductId == g.Key.ProductId)
                .Select(n => n.Material)
                .Distinct()
                .OrderBy(m => m.MaterialType).ThenBy(m => m.MaterialCode).ThenBy(m => m.Color)
                .ToList()))
            .ToList());
    }

    /// <summary>Kiểm tra hết các dòng rồi mới thêm và lưu một lần, nên một dòng lỗi thì không lưu dòng nào.</summary>
    public async Task<Result<IReadOnlyList<OrderMaterialDto>>> CreateBatchAsync(CreateOrderMaterialBatchDto dto, CancellationToken ct)
    {
        var order = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == dto.OrderId, ct);
        if (order is null) return Fail.As<IReadOnlyList<OrderMaterialDto>>(NotFound());
        if (OrderStatuses.Closed.Contains(order.Status))
            return Fail.As<IReadOnlyList<OrderMaterialDto>>(Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderMaterialOrderClosed));

        var entities = new List<OrderMaterial>();
        foreach (var line in dto.Lines)
        {
            var entity = new OrderMaterial { OrderId = dto.OrderId };
            var check = await ApplyAsync(entity, line, ct);
            if (check is not null) return Fail.As<IReadOnlyList<OrderMaterialDto>>(check);
            entities.Add(entity);
        }

        foreach (var entity in entities)
        {
            await _uow.Repository<OrderMaterial>().AddAsync(entity);
            if (entity.CustomerQty > 0) await NotifyCustomerSupplyAsync(order.OrderId, order.OrderCode, entity, ct);
        }
        await _uow.SaveChangesAsync();
        return await GetByOrderAsync(dto.OrderId, ct);
    }

    public async Task<Result<OrderMaterialDto>> CreateAsync(CreateOrderMaterialDto dto, CancellationToken ct)
    {
        var order = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == dto.OrderId, ct);
        if (order is null) return NotFound();
        if (OrderStatuses.Closed.Contains(order.Status))
            return Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderMaterialOrderClosed);

        var entity = new OrderMaterial { OrderId = dto.OrderId };
        var check = await ApplyAsync(entity, dto, ct);
        if (check is not null) return check;

        await _uow.Repository<OrderMaterial>().AddAsync(entity);
        if (entity.CustomerQty > 0) await NotifyCustomerSupplyAsync(order.OrderId, order.OrderCode, entity, ct);
        await _uow.SaveChangesAsync();
        return await GetOneAsync(entity.OrderId, entity.OrderMaterialId, ct);
    }

    public async Task<Result<OrderMaterialDto>> UpdateAsync(int orderMaterialId, UpdateOrderMaterialDto dto,
        CancellationToken ct)
    {
        var entity = await OrderMaterials.FirstOrDefaultAsync(om => om.OrderMaterialId == orderMaterialId, ct);
        if (entity is null) return NotFound();

        if (await IsOrderClosedAsync(entity.OrderId, ct))
            return Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderMaterialOrderClosed);

        var oldCustomerQty = entity.CustomerQty;
        var keyChanged = entity.MaterialId != dto.MaterialId;
        if (keyChanged && await HasReceiptsAsync(orderMaterialId, ct))
            return Failure(ErrorCodes.WarehouseOrderMaterialInUse, WarehouseMessages.OrderMaterialInUse);

        var check = await ApplyAsync(entity, dto, ct);
        if (check is not null) return check;

        // Báo Thủ kho khi số khách cấp thay đổi (không báo lại khi chỉ sửa ghi chú; lịch giao báo khi khai ở cả đơn).
        if (entity.CustomerQty > 0 && entity.CustomerQty != oldCustomerQty)
        {
            var orderCode = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
                .Where(o => o.OrderId == entity.OrderId).Select(o => o.OrderCode).FirstAsync(ct);
            await NotifyCustomerSupplyAsync(entity.OrderId, orderCode, entity, ct);
        }
        await _uow.SaveChangesAsync();
        return await GetOneAsync(entity.OrderId, entity.OrderMaterialId, ct);
    }

    public async Task<Result> DeleteAsync(int orderMaterialId, CancellationToken ct)
    {
        var entity = await OrderMaterials.FirstOrDefaultAsync(om => om.OrderMaterialId == orderMaterialId, ct);
        if (entity is null) return Result.Failure(ErrorCodes.CommonNotFound, WarehouseMessages.NotFound, ResultKind.NotFound);
        if (await IsOrderClosedAsync(entity.OrderId, ct))
            return Result.Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderMaterialOrderClosed);
        if (await HasReceiptsAsync(orderMaterialId, ct))
            return Result.Failure(ErrorCodes.WarehouseOrderMaterialInUse, WarehouseMessages.OrderMaterialInUse);

        _uow.Repository<OrderMaterial>().Remove(entity);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    /// <summary>Kiểm tra nghiệp vụ rồi gán dữ liệu vào entity; trả Failure nếu sai, null nếu hợp lệ.</summary>
    private async Task<Result<OrderMaterialDto>?> ApplyAsync(OrderMaterial entity, IOrderMaterialInput dto,
        CancellationToken ct)
    {
        var material = await _uow.Repository<Material>().Query().AsNoTracking()
            .FirstOrDefaultAsync(m => m.MaterialId == dto.MaterialId, ct);
        if (material is null) return NotFound();
        if (material.Status != MaterialStatuses.Active
            && (entity.MaterialId != dto.MaterialId || entity.OrderMaterialId == 0))
            return Failure(ErrorCodes.WarehouseMaterialInactive, WarehouseMessages.MaterialInactive);

        // UQ_OM (đơn, NVL): NVL đã gồm màu nên mỗi màu là một dòng riêng.
        var duplicate = await OrderMaterials.AnyAsync(om => om.OrderId == entity.OrderId && om.MaterialId == dto.MaterialId
            && om.OrderMaterialId != entity.OrderMaterialId, ct);
        if (duplicate)
            return Failure(ErrorCodes.WarehouseOrderMaterialDuplicate, string.Format(WarehouseMessages.OrderMaterialDuplicateOf,
                MaterialLabel(material)));
        if (dto.CustomerQty > entity.CustomerQty && await CustomerDeliveriesFullAsync(entity.OrderId, ct) is { } full)
            return Failure(ErrorCodes.CustomerDeliveryFull, full);

        // Không hạ số cần xuống dưới số kho đã nhận (phiếu nhập đã xác nhận) của NVL này.
        if (entity.OrderMaterialId != 0 && dto.RequiredQty < entity.RequiredQty)
        {
            var received = await _uow.Repository<MaterialReceiptLine>().Query().AsNoTracking()
                .Where(l => l.OrderMaterialId == entity.OrderMaterialId && l.MaterialReceipt.Status == ReceiptStatuses.Confirmed)
                .SumAsync(l => (decimal?)l.AcceptedQty, ct) ?? 0m;
            if (dto.RequiredQty < received)
                return Failure(ErrorCodes.WarehouseOrderMaterialInUse,
                    string.Format(WarehouseMessages.OrderMaterialBelowReceived, received.ToString("0.###")));
        }

        entity.MaterialId = dto.MaterialId;
        entity.RequiredQty = dto.RequiredQty;
        entity.CustomerQty = dto.CustomerQty;
        entity.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        return null;
    }

    /// <summary>
    /// DEV-ALL-95: thêm / tăng NVL khách cấp khi đơn đã nhận đủ số lần khách giao thì NVL đó không còn lượt giao nào (phiếu thường bị
    /// chặn, cũng không phải hàng thiếu) — bắt Quản đốc tăng số lần giao trước. Trả thông báo lỗi, null nếu còn lượt giao.
    /// </summary>
    private async Task<string?> CustomerDeliveriesFullAsync(int orderId, CancellationToken ct)
    {
        var expected = await _uow.Repository<CustomerOrder>().Query().AsNoTracking().Where(o => o.OrderId == orderId)
            .Select(o => o.CustomerDeliveryCount).FirstOrDefaultAsync(ct) ?? 1;
        return await _deliveries.CustomerDeliveriesAsync(orderId, null, ct) >= expected
            ? string.Format(WarehouseMessages.CustomerDeliveryFull, expected)
            : null;
    }

    private async Task<Result<OrderMaterialDto>> GetOneAsync(int orderId, int orderMaterialId, CancellationToken ct)
    {
        var all = await GetByOrderAsync(orderId, ct);
        var one = all.Data!.FirstOrDefault(x => x.OrderMaterialId == orderMaterialId);
        return one is null ? NotFound() : Result<OrderMaterialDto>.Success(one);
    }

    /// <summary>Thủ kho cần biết khách sẽ cấp NVL gì, bao nhiêu để chuẩn bị nhận hàng (lịch giao báo khi khai ở cả đơn).</summary>
    private async Task NotifyCustomerSupplyAsync(int orderId, string orderCode, OrderMaterial entity, CancellationToken ct)
    {
        var material = await _uow.Repository<Material>().Query().AsNoTracking().Where(m => m.MaterialId == entity.MaterialId)
            .Select(m => new { m.MaterialName, m.Unit }).FirstAsync(ct);
        await _notifier.NotifyRoleAsync(RoleCodes.WarehouseKeeper, new NotificationMessage(NotificationSources.Warehouse,
            Messages.NotifyIncomingCustomerTitle,
            string.Format(Messages.NotifyIncomingCustomerBody, orderCode, entity.CustomerQty.ToString("0.###"), material.Unit,
                material.MaterialName),
            IncomingLink, nameof(CustomerOrder), orderId), ct);
    }

    private async Task<Dictionary<int, Received>> ReceivedQtyAsync(int orderId, CancellationToken ct) =>
        (await _uow.Repository<MaterialReceiptLine>().Query().AsNoTracking()
            .Where(l => l.MaterialReceipt.OrderId == orderId && l.MaterialReceipt.Status == ReceiptStatuses.Confirmed
                && l.OrderMaterialId != null)
            .GroupBy(l => new { Id = l.OrderMaterialId!.Value, FromCustomer = l.MaterialReceipt.PurchaseOrderId == null })
            .Select(g => new { g.Key.Id, g.Key.FromCustomer, Qty = g.Sum(l => l.AcceptedQty) })
            .ToListAsync(ct))
        .GroupBy(x => x.Id)
        .ToDictionary(g => g.Key, g => new Received(
            g.Where(x => x.FromCustomer).Sum(x => x.Qty), g.Where(x => !x.FromCustomer).Sum(x => x.Qty)));

    /// <summary>DEV-ALL-232: số đang đặt mua theo NVL của đơn; đơn mua bị từ chối / chuyển khách cấp và phần chốt không bù không tính.</summary>
    private async Task<Dictionary<int, decimal>> OnOrderQtyAsync(List<int> orderMaterialIds, CancellationToken ct) =>
        (await _uow.Repository<PurchaseOrderLine>().Query().AsNoTracking()
            .Where(l => l.OrderMaterialId != null && orderMaterialIds.Contains(l.OrderMaterialId.Value)
                && l.PurchaseOrder.GoodsStatus != PurchaseGoodsStatuses.Rejected
                && l.PurchaseOrder.GoodsStatus != PurchaseGoodsStatuses.CustomerSupplied)
            .Select(l => new { Id = l.OrderMaterialId!.Value, Qty = l.OrderedQty - l.NotReplenishedQty })
            .ToListAsync(ct))
        .GroupBy(x => x.Id)
        .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

    /// <summary>
    /// DEV-ALL-220: số đã sử dụng theo NVL của đơn. Vải đã có bàn cắt thì lấy Σ số mét các bàn (bàn cũ chưa có số mét không cộng được);
    /// NVL khác lấy Σ số kho đã xuất cho sản xuất (phiếu cấp tổ đã nhận: số xác nhận).
    /// </summary>
    private async Task<Dictionary<int, decimal>> UsedQtyAsync(int orderId, CancellationToken ct)
    {
        var issued = (await _uow.Repository<MaterialIssueLine>().Query().AsNoTracking()
                .Where(l => l.MaterialIssue.OrderId == orderId && l.MaterialIssue.Status == IssueStatuses.Received && l.MaterialId != null)
                .Select(l => new { Id = l.MaterialId!.Value, Qty = l.ConfirmedQty ?? l.IssuedQty })
                .ToListAsync(ct))
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
        var cut = (await _uow.Repository<CuttingLayFabric>().Query().AsNoTracking()
                .Where(f => f.CuttingLay.WorkOrder.OrderId == orderId)
                .Select(f => new { f.MaterialId, f.UsedM })
                .ToListAsync(ct))
            .GroupBy(f => f.MaterialId);
        foreach (var g in cut) issued[g.Key] = g.Sum(f => f.UsedM ?? 0m);
        return issued;
    }

    /// <summary>Thêm, sửa, xóa NVL của đơn đều bị chặn khi đơn đã đóng (hủy, dừng, đã giao, hoàn tất), không chỉ thêm mới.</summary>
    private async Task<bool> IsOrderClosedAsync(int orderId, CancellationToken ct)
    {
        var status = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .Where(o => o.OrderId == orderId).Select(o => o.Status).FirstOrDefaultAsync(ct);
        return status is not null && OrderStatuses.Closed.Contains(status);
    }

    private Task<bool> HasReceiptsAsync(int orderMaterialId, CancellationToken ct) =>
        _uow.Repository<MaterialReceiptLine>().Query().AnyAsync(l => l.OrderMaterialId == orderMaterialId, ct);

    /// <summary>Số lần khách đã giao (của cả đơn, giống nhau ở mọi NVL khách cấp — vw_OrderMaterialDelivery.ReceivedCount).</summary>
    private async Task<Dictionary<int, int>> ReceivedCountsAsync(int orderId, CancellationToken ct) =>
        await _uow.Repository<VwOrderMaterialDelivery>().Query().AsNoTracking().Where(v => v.OrderId == orderId)
            .ToDictionaryAsync(v => v.OrderMaterialId, v => v.ReceivedCount, ct);

    /// <summary>Lịch khách giao (của cả đơn) chỉ gắn vào NVL khách có cấp.</summary>
    private static OrderMaterialDto ToDto(OrderMaterial om, Received? received, int receivedCount, CustomerOrder plan, decimal usedQty = 0,
        decimal onOrderQty = 0)
    {
        var supplied = om.CustomerQty > 0;
        var r = received ?? new Received(0, 0);
        return new(om.OrderMaterialId, om.OrderId, om.MaterialId, om.Material.MaterialCode, om.Material.MaterialName,
            (om.Material.MaterialType ?? string.Empty), om.Material.Unit, om.Material.Color, om.RequiredQty, om.CustomerQty,
            supplied ? plan.CustomerDeliveryCount : null, receivedCount, om.PurchaseQty, om.Source, om.Note, r.Total,
            supplied ? plan.CustomerDeliveryDate : null, supplied ? plan.CustomerDeliveryDateTo : null,
            r.Customer, r.Purchased, Math.Max(om.RequiredQty - r.Total, 0), usedQty,
            Math.Max((om.PurchaseQty ?? 0) - onOrderQty, 0));
    }

    private static string MaterialLabel(Material m) =>
        string.IsNullOrEmpty(m.Color) ? $"{m.MaterialCode} {m.MaterialName}" : $"{m.MaterialCode} {m.MaterialName} ({m.Color})";

    private static Result<OrderMaterialDto> NotFound() =>
        Result<OrderMaterialDto>.Failure(ErrorCodes.CommonNotFound, WarehouseMessages.NotFound, ResultKind.NotFound);

    private static Result<OrderMaterialDto> Failure(string code, string message, ResultKind kind) =>
        Result<OrderMaterialDto>.Failure(code, message, kind);

    private static Result<OrderMaterialDto> Failure(string code, string message) =>
        Result<OrderMaterialDto>.Failure(code, message);
}
