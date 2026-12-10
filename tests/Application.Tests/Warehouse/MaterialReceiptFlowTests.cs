using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Application.Validators;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Application.Tests;

/// <summary>
/// TH-12 / TH-13: nhập NVL từ nhà cung cấp theo đơn mua; thiếu hàng tự tính khi đã nhận đủ số lần giao dự kiến
/// (<c>ExpectedDeliveryCount</c>) mà còn thiếu → đơn SHORT_DELIVERY; phiếu bổ sung = phiếu có ShortageRequestId.
/// </summary>
public class MaterialReceiptFlowTests
{
    private static readonly DateTime Now = new(2026, 10, 27, 9, 0, 0);
    private static readonly DateOnly Today = new(2026, 10, 27);

    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IStockService _stock = Substitute.For<IStockService>();
    private readonly IDocumentCodeGenerator _codes = Substitute.For<IDocumentCodeGenerator>();
    private readonly IRequestService _requests = Substitute.For<IRequestService>();
    private readonly INotificationService _notifier = Substitute.For<INotificationService>();
    private readonly IAuditLogService _audit = Substitute.For<IAuditLogService>();
    private readonly IClock _clock = Substitute.For<IClock>();

    private readonly List<MaterialReceipt> _receipts = new();
    private readonly List<MaterialReceiptLine> _receiptLines = new();
    private readonly List<PurchaseOrder> _pos = new();
    private readonly List<PurchaseOrderLine> _poLines = new();
    private readonly List<CustomerOrder> _orders = new();
    private readonly List<OrderMaterial> _orderMaterials = new();
    private readonly List<Request> _requestList = new();
    private readonly List<RequestLine> _requestLines = new();
    private readonly List<Attachment> _attachments = new();
    private readonly List<DeliveryScheduleDate> _schedule = new();

    public MaterialReceiptFlowTests()
    {
        _clock.Now.Returns(Now);
        _clock.Today.Returns(Today);
        _stock.PostAsync(Arg.Any<IReadOnlyList<StockMovement>>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _requests.MarkCompletedAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
        _requests.StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>())
            .Returns(_ => new Request { RequestId = 900, RequestCode = "YC261027-001" });
        Setup(_receipts); Setup(_receiptLines); Setup(_pos); Setup(_poLines); Setup(_orders); Setup(_orderMaterials);
        Setup(_requestList); Setup(_requestLines); Setup(_attachments); Setup(_schedule); Setup(new List<Material>());
    }

    private void Setup<T>(List<T> backing) where T : class
    {
        var repo = Substitute.For<IGenericRepository<T>>();
        repo.Query().Returns(_ => backing.AsTestAsyncQueryable());
        _uow.Repository<T>().Returns(repo);
    }

    private MaterialSupplyUpdater Supply() => new(_uow);

    private ShortageTracker Shortages() => new(_uow, _requests, Supply(), new DeliveryCountGuard(_uow));

    private MaterialReceiptService Receipts() =>
        new(_uow, _stock, _codes, _requests, Supply(), _clock, _notifier, new DeliveryCountGuard(_uow), Shortages(),
            NullLogger<MaterialReceiptService>.Instance, Substitute.For<IAppLock>());

    private ShortDeliveryService ShortDeliveries() =>
        new(_uow, _requests, Supply(), _notifier, _audit, new DeliveryCountGuard(_uow), Shortages(), _clock);

    private void ShortDelivery(int id, string status, string? resolution) => _requestList.Add(new Request
    {
        RequestId = id, RequestCode = "YC" + id, RequestTypeCode = RequestTypes.ShortDelivery, Status = status, ShortageResolution = resolution,
        MaterialReceiptId = 1, MaterialReceipt = new MaterialReceipt { MaterialReceiptId = 1, ReceiptCode = "PN1", Source = MaterialSources.Customer },
    });

    [Fact]
    public async Task GetPagedAsync_ResolvedOnly_HidesRequestsTheManagerHasNotHandled()
    {
        ShortDelivery(1, RequestStatuses.PendingProcessing, null);
        ShortDelivery(2, RequestStatuses.PendingProcessing, ShortageResolutions.Replenish);
        ShortDelivery(3, RequestStatuses.Completed, ShortageResolutions.NoReplenish);
        ShortDelivery(4, RequestStatuses.Completed, ShortageResolutions.Replenish);

        var page = await ShortDeliveries().GetPagedAsync(new ShortDeliveryQuery { ResolvedOnly = true }, default);

        page.Data!.Items.Select(i => i.RequestId).Should().BeEquivalentTo([2, 3, 4]);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsTheSourceOfTheReceipt()
    {
        ShortDelivery(2, RequestStatuses.PendingProcessing, null);

        var page = await ShortDeliveries().GetPagedAsync(new ShortDeliveryQuery(), default);

        page.Data!.Items.Single().Source.Should().Be(MaterialSources.Customer);
    }

    [Fact]
    public async Task GetPagedAsync_AwaitingReplenish_OnlyShowsRequestsStillWaitingForGoods()
    {
        ShortDelivery(2, RequestStatuses.PendingProcessing, ShortageResolutions.Replenish);
        ShortDelivery(3, RequestStatuses.Completed, ShortageResolutions.NoReplenish);

        var page = await ShortDeliveries().GetPagedAsync(new ShortDeliveryQuery { ResolvedOnly = true, AwaitingReplenish = true }, default);

        page.Data!.Items.Select(i => i.RequestId).Should().Equal(2);
    }

    // ---------- Dữ liệu mẫu ----------

    private static readonly Material Fabric = new() { MaterialId = 1, MaterialCode = "V-0001", MaterialName = "Vải", Unit = "m" };

    private (PurchaseOrder Po, PurchaseOrderLine Line, OrderMaterial Om, CustomerOrder Order) PlacedPo(
        string goodsStatus = PurchaseGoodsStatuses.Ordered, decimal ordered = 100, decimal required = 100,
        short? expectedDeliveries = null)
    {
        var order = new CustomerOrder { OrderId = 7, OrderCode = "DH-1", Status = OrderStatuses.InProduction, MaterialStatus = OrderMaterialStatuses.Awaiting };
        var om = new OrderMaterial { OrderMaterialId = 21, OrderId = 7, MaterialId = 1, Material = Fabric, RequiredQty = required };
        var po = new PurchaseOrder { PurchaseOrderId = 5, PoCode = "DM-001", OrderId = 7, GoodsStatus = goodsStatus, ExpectedDeliveryCount = expectedDeliveries };
        var line = new PurchaseOrderLine { PurchaseOrderLineId = 11, PurchaseOrderId = 5, PurchaseOrder = po, OrderMaterialId = 21, OrderMaterial = om, OrderedQty = ordered };
        po.PurchaseOrderLines.Add(line);
        _orders.Add(order); _orderMaterials.Add(om); _pos.Add(po); _poLines.Add(line);
        return (po, line, om, order);
    }

    private MaterialReceipt PendingSupplierReceipt(PurchaseOrder po, PurchaseOrderLine pol, OrderMaterial om,
        decimal accepted, int id = 50, int? shortageRequestId = null)
    {
        var receipt = new MaterialReceipt
        {
            MaterialReceiptId = id, ReceiptCode = $"PN-{id}", ShortageRequestId = shortageRequestId, Source = MaterialSources.Supplier,
            OrderId = po.OrderId, PurchaseOrderId = po.PurchaseOrderId, Status = ReceiptStatuses.Pending,
        };
        var line = new MaterialReceiptLine
        {
            MaterialReceiptLineId = id * 10 + 1, MaterialReceiptId = id, MaterialReceipt = receipt, OrderMaterialId = om.OrderMaterialId,
            OrderMaterial = om, PurchaseOrderLineId = pol.PurchaseOrderLineId, PurchaseOrderLine = pol,
            AcceptedQty = accepted,
        };
        receipt.MaterialReceiptLines.Add(line);
        _receipts.Add(receipt); _receiptLines.Add(line);
        AddPhoto(id);   // mặc định phiếu đã có ảnh chứng từ; test "thiếu ảnh" gỡ đi
        return receipt;
    }

    private void AddPhoto(int receiptId) => _attachments.Add(new Attachment
    {
        OwnerType = AttachmentOwnerTypes.MaterialReceipt, OwnerId = receiptId, Purpose = AttachmentPurposes.DocumentPhoto, IsCurrent = true,
    });

    private static SaveMaterialReceiptDto SupplierDto(int poId, int polId, decimal accepted) =>
        new(null, MaterialSources.Supplier, poId, Today, null,
            new[] { new SaveReceiptLineDto(null, polId, accepted) });

    // ---------- Lập phiếu nhập từ NCC (TH-12) ----------

    [Fact]
    public async Task Create_supplier_receipt_is_rejected_when_purchase_order_is_not_placed()
    {
        var (po, line, _, _) = PlacedPo(PurchaseOrderStatuses.PendingFinalisation);

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 10), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.WarehouseInvalidStatus);
    }

    [Fact]
    public async Task Create_supplier_receipt_is_rejected_when_purchase_line_belongs_to_another_order()
    {
        var (po, _, _, _) = PlacedPo();

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, 999, 10), default);

        result.ErrorCode.Should().Be(ErrorCodes.WarehouseInvalidReference);
    }

    [Fact]
    public async Task Create_supplier_receipt_cannot_exceed_outstanding_qty()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, expectedDeliveries: 2);   // còn lượt giao, chỉ kiểm số lượng
        line.NotReplenishedQty = 10;
        var earlier = PendingSupplierReceipt(po, line, om, accepted: 60, id: 40);
        earlier.Status = ReceiptStatuses.Confirmed;   // đã nhận 60 + không bù 10 → còn 30

        var over = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 31), default);

        over.IsSuccess.Should().BeFalse();
        over.ErrorCode.Should().Be(ErrorCodes.ReceiptExceedsPurchase);
        over.Message.Should().Contain("còn 30");
    }

    /// <summary>Gắn navigation cho phiếu mới thêm để GetByIdAsync (LINQ to Objects) chạy được như EF.</summary>
    private List<MaterialReceipt> CaptureAdds(OrderMaterial om, PurchaseOrderLine pol)
    {
        var added = new List<MaterialReceipt>();
        _uow.Repository<MaterialReceipt>().AddAsync(Arg.Do<MaterialReceipt>(r =>
        {
            foreach (var l in r.MaterialReceiptLines) { l.MaterialReceipt = r; l.OrderMaterial = om; l.PurchaseOrderLine = pol; }
            added.Add(r); _receipts.Add(r); _receiptLines.AddRange(r.MaterialReceiptLines);
        }));
        return added;
    }

    [Fact]
    public async Task Create_supplier_receipt_takes_order_and_target_from_the_purchase_order()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100);
        var added = CaptureAdds(om, line);
        _codes.NextAsync<MaterialReceipt>(Arg.Any<string>(), Arg.Any<System.Linq.Expressions.Expression<Func<MaterialReceipt, string>>>(), Arg.Any<CancellationToken>())
            .Returns("PN-NEW");

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 100), default);

        result.IsSuccess.Should().BeTrue();
        var receipt = added.Should().ContainSingle().Subject;
        receipt.PurchaseOrderId.Should().Be(5);   // Source là cột tính của DB (có đơn mua = NCC)
        receipt.OrderId.Should().Be(7);
        receipt.Status.Should().Be(ReceiptStatuses.Pending);
        var saved = receipt.MaterialReceiptLines.Should().ContainSingle().Subject;
        saved.PurchaseOrderLineId.Should().Be(11);
        saved.OrderMaterialId.Should().Be(21);
        result.Data!.Lines.Single().MaterialCode.Should().Be("V-0001");
    }

    [Fact]
    public async Task A_second_receipt_for_the_same_purchase_line_is_blocked_while_one_is_pending()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100);
        PendingSupplierReceipt(po, line, om, accepted: 90, id: 41);   // còn chờ Quản đốc: không gửi tiếp cùng NVL
        CaptureAdds(om, line);

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 10), default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDuplicatePending);
        result.Message.Should().Contain("PN-41");
    }

    [Fact]
    public async Task Editing_the_pending_receipt_itself_is_not_a_duplicate_and_a_returned_one_does_not_block()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100);
        var pending = PendingSupplierReceipt(po, line, om, accepted: 90, id: 41);

        _uow.When(u => u.SaveChangesAsync()).Do(_ =>   // gắn navigation cho dòng mới như EF
        {
            foreach (var l in pending.MaterialReceiptLines) { l.MaterialReceipt = pending; l.OrderMaterial = om; l.PurchaseOrderLine = line; }
        });
        var edited = await Receipts().UpdateAsync(41, SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 50), default);
        edited.IsSuccess.Should().BeTrue();

        pending.Status = ReceiptStatuses.Returned;
        CaptureAdds(om, line);
        var next = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 10), default);
        next.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Confirming_checks_the_cap_again_so_two_receipts_cannot_both_add_the_full_quantity()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100);
        var first = PendingSupplierReceipt(po, line, om, accepted: 100, id: 41);
        var second = PendingSupplierReceipt(po, line, om, accepted: 100, id: 42);   // lập khi phiếu 1 chưa được xác nhận (dữ liệu cũ)

        (await Receipts().ConfirmAsync(first.MaterialReceiptId, 3, default)).IsSuccess.Should().BeTrue();
        var result = await Receipts().ConfirmAsync(second.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ReceiptExceedsPurchase);
        result.Message.Should().Contain("còn 0");
        second.Status.Should().Be(ReceiptStatuses.Pending);
        await _stock.Received(1).PostAsync(Arg.Any<IReadOnlyList<StockMovement>>(), Arg.Any<CancellationToken>());   // chỉ phiếu 1 vào kho
    }

    private static SaveMaterialReceiptDto CustomerDto(int orderMaterialId, decimal accepted) =>
        new(7, MaterialSources.Customer, null, Today, null, new[] { new SaveReceiptLineDto(orderMaterialId, null, accepted) });

    [Fact]
    public async Task Customer_receipt_cannot_exceed_the_customer_supplied_qty_and_cannot_be_sent_twice()
    {
        var (_, _, om, _) = PlacedPo(ordered: 100);
        om.CustomerQty = 50;
        _orders.Single(o => o.OrderId == 7).CustomerDeliveryCount = 2;   // còn lượt giao, chỉ kiểm số lượng
        _receipts.Add(new MaterialReceipt { MaterialReceiptId = 30, ReceiptCode = "PN-30", OrderId = 7, Status = ReceiptStatuses.Confirmed });
        _receiptLines.Add(new MaterialReceiptLine { MaterialReceiptLineId = 300, MaterialReceiptId = 30, OrderMaterialId = 21, AcceptedQty = 30,
            MaterialReceipt = _receipts.Last() });
        CaptureAdds(om, new PurchaseOrderLine());

        var tooMuch = await Receipts().CreateAsync(CustomerDto(21, 25), default);   // còn 20
        tooMuch.ErrorCode.Should().Be(ErrorCodes.ReceiptExceedsPurchase);
        tooMuch.Message.Should().Contain("còn 20");

        var ok = await Receipts().CreateAsync(CustomerDto(21, 20), default);
        ok.IsSuccess.Should().BeTrue();

        var again = await Receipts().CreateAsync(CustomerDto(21, 20), default);   // phiếu trước còn chờ
        again.ErrorCode.Should().Be(ErrorCodes.ReceiptDuplicatePending);
    }

    // ---------- Xác nhận phiếu: trạng thái đơn mua, MaterialStatus, đơn thiếu (TH-12 / TH-13) ----------

    [Fact]
    public async Task Confirm_full_delivery_marks_purchase_order_received_and_materials_complete()
    {
        var (po, line, om, order) = PlacedPo(ordered: 100, required: 100);
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 100);

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeTrue();
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.Received);
        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Complete);
        await _requests.DidNotReceive().StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_partial_delivery_with_shortfall_stages_short_delivery_request()
    {
        // Mặc định NCC giao 1 lần: phiếu xác nhận đầu tiên là lần giao cuối, còn thiếu 20 → tự sinh đơn thiếu NVL.
        var (po, line, om, order) = PlacedPo(ordered: 100, required: 100);
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 80);
        var staged = new Request { RequestId = 900, RequestCode = "YC261027-001" };
        _requests.StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>()).Returns(staged);

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().Contain(WarehouseMessages.ShortDeliveryCreated);   // MSG31
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.PartiallyReceived);
        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Partial);
        await _requests.Received(1).StageSystemRequestAsync(
            Arg.Is<RequestDraft>(d => d.RequestType == RequestTypes.ShortDelivery && d.MaterialReceiptId == 50 && d.OrderId == 7),
            Arg.Any<CancellationToken>());
        var requestLine = staged.RequestLines.Should().ContainSingle().Subject;
        requestLine.Quantity.Should().Be(20);
        requestLine.MaterialId.Should().Be(1);
        requestLine.MaterialReceiptLineId.Should().Be(501);
    }

    [Fact]
    public async Task GetById_shows_the_delivery_number_and_what_is_still_missing_after_this_receipt()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, required: 100, expectedDeliveries: 2);
        var first = PendingSupplierReceipt(po, line, om, accepted: 60, id: 40);
        first.Status = ReceiptStatuses.Confirmed;
        first.ConfirmedAt = Now.AddDays(-1);
        var second = PendingSupplierReceipt(po, line, om, accepted: 30, id: 50);

        var pending = (await Receipts().GetByIdAsync(second.MaterialReceiptId, default)).Data!.Lines.Single();
        pending.DeliveryNo.Should().Be(2);
        pending.ExpectedDeliveryCount.Should().Be(2);
        pending.ToReplenishQty.Should().Be(10);   // 100 − 60 − 30

        second.Status = ReceiptStatuses.Confirmed;
        second.ConfirmedAt = Now;
        var earlier = (await Receipts().GetByIdAsync(first.MaterialReceiptId, default)).Data!.Lines.Single();
        earlier.DeliveryNo.Should().Be(1);           // phiếu xác nhận sau không tính là lần trước
        earlier.ToReplenishQty.Should().Be(40);      // 100 − 60 tại lần nhận đó
    }

    [Fact]
    public async Task GetById_customer_receipt_counts_against_the_customer_supplied_qty()
    {
        var om = new OrderMaterial { OrderMaterialId = 31, OrderId = 7, MaterialId = 1, Material = Fabric, CustomerQty = 100 };
        _orderMaterials.Add(om);
        var receipt = new MaterialReceipt
        {
            MaterialReceiptId = 60, ReceiptCode = "PN-60", Source = MaterialSources.Customer, OrderId = 7, Status = ReceiptStatuses.Pending,
        };
        var receiptLine = new MaterialReceiptLine
        {
            MaterialReceiptLineId = 601, MaterialReceiptId = 60, MaterialReceipt = receipt, OrderMaterialId = 31, OrderMaterial = om, AcceptedQty = 70,
        };
        receipt.MaterialReceiptLines.Add(receiptLine);
        _receipts.Add(receipt); _receiptLines.Add(receiptLine);

        var dtoLine = (await Receipts().GetByIdAsync(60, default)).Data!.Lines.Single();

        dtoLine.ToReplenishQty.Should().Be(30);
        dtoLine.DeliveryNo.Should().Be(1);
        dtoLine.ExpectedDeliveryCount.Should().Be(1);
    }

    [Fact]
    public async Task Confirm_does_not_stage_a_shortage_while_more_deliveries_are_expected()
    {
        var (po, line, om, order) = PlacedPo(ordered: 100, required: 100, expectedDeliveries: 2);
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 60);

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeTrue();
        result.Message.Should().NotContain(WarehouseMessages.ShortDeliveryCreated);
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.PartiallyReceived);
        await _requests.DidNotReceive().StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_stages_the_shortage_once_the_expected_number_of_deliveries_is_reached()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, required: 100, expectedDeliveries: 2);
        var first = PendingSupplierReceipt(po, line, om, accepted: 60, id: 40);
        first.Status = ReceiptStatuses.Confirmed;
        var second = PendingSupplierReceipt(po, line, om, accepted: 30, id: 50);
        var staged = new Request { RequestId = 900, RequestCode = "YC261027-001" };
        _requests.StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>()).Returns(staged);

        var result = await Receipts().ConfirmAsync(second.MaterialReceiptId, 3, default);

        result.Message.Should().Contain(WarehouseMessages.ShortDeliveryCreated);
        staged.RequestLines.Should().ContainSingle().Which.Quantity.Should().Be(10);   // 100 − 60 − 30
    }

    [Fact]
    public async Task Confirm_does_not_stage_a_second_shortage_while_one_is_still_open()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, required: 100);
        var first = PendingSupplierReceipt(po, line, om, accepted: 80, id: 40);
        first.Status = ReceiptStatuses.Confirmed;
        OpenShortDelivery(first, qty: 20);
        var again = PendingSupplierReceipt(po, line, om, accepted: 5, id: 50);

        await Receipts().ConfirmAsync(again.MaterialReceiptId, 3, default);

        await _requests.DidNotReceive().StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_posts_only_the_accepted_qty_to_the_material_warehouse()
    {
        var (po, line, om, _) = PlacedPo();
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 80);

        await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        await _stock.Received(1).PostAsync(
            Arg.Is<IReadOnlyList<StockMovement>>(m => m.Count == 1 && m[0].QtyChange == 80
                && m[0].Key.MaterialId == 1),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_requires_the_delivery_document_photo()
    {
        var (po, line, om, _) = PlacedPo();
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 10);
        _attachments.Clear();

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.ReceiptPhotoRequired);
        receipt.Status.Should().Be(ReceiptStatuses.Pending);
        await _stock.DidNotReceive().PostAsync(Arg.Any<IReadOnlyList<StockMovement>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Confirm_ignores_replaced_photos_when_looking_for_the_current_one()
    {
        var (po, line, om, _) = PlacedPo();
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 10);
        _attachments.Single().IsCurrent = false;   // ảnh cũ đã bị thay

        (await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default)).ErrorCode.Should().Be(ErrorCodes.ReceiptPhotoRequired);
    }

    [Fact]
    public async Task Confirm_fails_for_a_receipt_that_is_not_pending()
    {
        var (po, line, om, _) = PlacedPo();
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 10);
        receipt.Status = ReceiptStatuses.Confirmed;

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.ErrorCode.Should().Be(ErrorCodes.WarehouseInvalidStatus);
    }

    // ---------- Xử lý đơn thiếu NVL (TH-13) ----------

    private (Request Request, RequestLine Line) OpenShortDelivery(MaterialReceipt receipt, decimal qty = 20)
    {
        var request = new Request
        {
            RequestId = 900, RequestCode = "YC261027-001", RequestTypeCode = RequestTypes.ShortDelivery,
            Status = RequestStatuses.PendingProcessing, OrderId = receipt.OrderId, MaterialReceiptId = receipt.MaterialReceiptId,
            MaterialReceipt = receipt,
        };
        var line = new RequestLine
        {
            RequestLineId = 901, RequestId = 900, Request = request, MaterialId = 1, Material = Fabric,
            Quantity = qty, MaterialReceiptLineId = receipt.MaterialReceiptLines.First().MaterialReceiptLineId,
            MaterialReceiptLine = receipt.MaterialReceiptLines.First(),
            // DEV-ALL-95: dòng đơn thiếu trỏ thẳng về nguồn (dòng đơn mua / NVL khách cấp).
            PurchaseOrderLineId = receipt.MaterialReceiptLines.First().PurchaseOrderLineId,
            OrderMaterialId = receipt.MaterialReceiptLines.First().PurchaseOrderLineId is null
                ? receipt.MaterialReceiptLines.First().OrderMaterialId : null,
        };
        request.RequestLines.Add(line);
        _requestList.Add(request); _requestLines.Add(line);
        return (request, line);
    }

    [Fact]
    public async Task Resolve_no_replenish_closes_the_shortfall_and_marks_purchase_order_closed_short()
    {
        var (po, pol, om, order) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived, ordered: 100, required: 100);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (request, _) = OpenShortDelivery(receipt);

        var result = await ShortDeliveries().ResolveAsync(900,
            new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, "Nhà cung cấp hết hàng"), 3, default);

        result.IsSuccess.Should().BeTrue();
        request.ShortageResolution.Should().Be(ShortageResolutions.NoReplenish);
        pol.NotReplenishedQty.Should().Be(20);
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.ClosedShort);
        // Đã nhận 80/100 và chốt không bù 20: đơn mua đóng thiếu nhưng NVL của đơn vẫn chưa đủ (Partially Received).
        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Partial);
        await _requests.Received(1).MarkCompletedAsync(900, "Nhà cung cấp hết hàng", Arg.Any<CancellationToken>());
    }

    /// <summary>Đơn hàng khách hứa cấp 100, đã nhận <paramref name="accepted"/>, Quản đốc đang xử lý phần thiếu.</summary>
    private OrderMaterial CustomerShortage(decimal accepted, decimal promised = 100)
    {
        var (_, _, om, _) = PlacedPo();
        om.CustomerQty = promised;
        _orders.Single(o => o.OrderId == 7).CustomerDeliveryCount = 1;
        var receipt = new MaterialReceipt
        {
            MaterialReceiptId = 60, ReceiptCode = "PN-60", Source = MaterialSources.Customer, OrderId = om.OrderId, Status = ReceiptStatuses.Confirmed,
        };
        var line = new MaterialReceiptLine
        {
            MaterialReceiptLineId = 601, MaterialReceiptId = 60, MaterialReceipt = receipt, OrderMaterialId = om.OrderMaterialId, OrderMaterial = om,
            AcceptedQty = accepted,
        };
        receipt.MaterialReceiptLines.Add(line);
        _receipts.Add(receipt); _receiptLines.Add(line);
        OpenShortDelivery(receipt, qty: promised - accepted);
        return om;
    }

    private Task<Result> CloseWithoutReplenish(string? note = null) =>
        ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, note), 3, default);

    [Fact]
    public async Task Resolve_no_replenish_of_customer_supply_lowers_it_to_what_was_received()
    {
        var om = CustomerShortage(accepted: 70);

        var result = await CloseWithoutReplenish("Khách hết hàng");

        result.IsSuccess.Should().BeTrue();
        om.CustomerQty.Should().Be(70);
        _audit.Received().Add(Arg.Is<AuditEntry>(e => e.TableName == nameof(OrderMaterial) && e.Reason == "Khách hết hàng"));
    }

    [Fact]
    public async Task Resolve_no_replenish_when_the_customer_delivered_nothing_clears_the_delivery_count()
    {
        var om = CustomerShortage(accepted: 0);

        (await CloseWithoutReplenish()).IsSuccess.Should().BeTrue();

        om.CustomerQty.Should().Be(0);
    }

    [Fact]
    public async Task Resolve_no_replenish_ignores_receipts_that_are_not_confirmed()
    {
        var om = CustomerShortage(accepted: 70);
        var pending = new MaterialReceipt { MaterialReceiptId = 61, Status = ReceiptStatuses.Pending };
        _receiptLines.Add(new MaterialReceiptLine { MaterialReceiptId = 61, MaterialReceipt = pending, OrderMaterialId = om.OrderMaterialId, AcceptedQty = 30 });

        await CloseWithoutReplenish();

        om.CustomerQty.Should().Be(70);
    }

    [Fact]
    public async Task Resolve_no_replenish_of_a_purchase_order_leaves_the_customer_supply_alone()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        om.CustomerQty = 40;
        _orders.Single(o => o.OrderId == 7).CustomerDeliveryCount = 1;
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        OpenShortDelivery(receipt);

        await CloseWithoutReplenish();

        om.CustomerQty.Should().Be(40);
    }

    [Fact]
    public async Task Resolve_no_replenish_never_pushes_received_plus_not_replenished_above_ordered()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived, ordered: 100);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 95);
        receipt.Status = ReceiptStatuses.Confirmed;
        OpenShortDelivery(receipt, qty: 50);   // số thiếu khai lớn hơn phần còn lại trên đơn mua

        await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, null), 3, default);

        pol.NotReplenishedQty.Should().Be(5);   // chỉ còn 100 − 95 = 5 để chốt
    }

    [Fact]
    public async Task Resolve_replenish_records_qty_per_line_and_notifies_warehouse_keeper()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (request, line) = OpenShortDelivery(receipt);

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish,
            new[] { new ReplenishInputDto(901, 15) }, null, 1, [Today]), 3, default);

        result.IsSuccess.Should().BeTrue();
        request.ShortageResolution.Should().Be(ShortageResolutions.Replenish);
        line.ReplenishQty.Should().Be(15);
        request.Status.Should().Be(RequestStatuses.PendingProcessing);   // chưa xong: chờ phiếu bổ sung
        await _notifier.Received(1).NotifyRoleAsync(RoleCodes.WarehouseKeeper, Arg.Any<NotificationMessage>(), Arg.Any<CancellationToken>());
        await _requests.DidNotReceive().MarkCompletedAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Resolve_replenish_defaults_to_the_whole_shortfall()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (_, line) = OpenShortDelivery(receipt, qty: 20);

        await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null, 1, [Today]), 3, default);

        line.ReplenishQty.Should().Be(20);
    }

    [Fact]
    public async Task Resolve_replenish_rejects_qty_above_the_shortfall()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        OpenShortDelivery(receipt, qty: 20);

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish,
            new[] { new ReplenishInputDto(901, 21) }, null, 1, [Today]), 3, default);

        result.ErrorCode.Should().Be(ErrorCodes.ShortageExceeded);
    }

    [Fact]
    public async Task A_resolved_short_delivery_cannot_be_resolved_twice()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (request, _) = OpenShortDelivery(receipt);
        request.ShortageResolution = ShortageResolutions.Replenish;

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, null), 3, default);

        result.ErrorCode.Should().Be(ErrorCodes.ShortageNotResolvable);
    }

    // ---------- Phiếu bổ sung ----------

    [Fact]
    public async Task Supplementary_receipt_requires_the_replenish_resolution()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var original = PendingSupplierReceipt(po, pol, om, accepted: 80);
        original.Status = ReceiptStatuses.Confirmed;
        OpenShortDelivery(original);   // chưa chọn giao bù

        var result = await Receipts().CreateSupplementaryAsync(new SaveSupplementaryReceiptDto(900, Today, null,
            new[] { new SupplementaryLineDto(901, 10) }), default);

        result.ErrorCode.Should().Be(ErrorCodes.ShortageNotResolvable);
    }

    [Fact]
    public async Task Supplementary_receipt_cannot_receive_more_than_the_remaining_replenish_qty()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var original = PendingSupplierReceipt(po, pol, om, accepted: 80);
        original.Status = ReceiptStatuses.Confirmed;
        var (request, line) = OpenShortDelivery(original);
        request.ShortageResolution = ShortageResolutions.Replenish;
        line.ReplenishQty = 20;
        PendingSupplierReceipt(po, pol, om, accepted: 12, id: 60, shortageRequestId: 900);
        _receiptLines.Last().OriginalReceiptLineId = 501;   // đã có phiếu bổ sung chờ xác nhận 12

        var result = await Receipts().CreateSupplementaryAsync(new SaveSupplementaryReceiptDto(900, Today, null,
            new[] { new SupplementaryLineDto(901, 9) }), default);   // chỉ còn 8

        result.ErrorCode.Should().Be(ErrorCodes.ShortageExceeded);
        result.Message.Should().Contain("còn 8");
    }

    [Fact]
    public async Task Confirming_supplementary_receipt_completes_the_request_only_when_fully_replenished()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var original = PendingSupplierReceipt(po, pol, om, accepted: 80);
        original.Status = ReceiptStatuses.Confirmed;
        var (request, line) = OpenShortDelivery(original);
        request.ShortageResolution = ShortageResolutions.Replenish;
        line.ReplenishQty = 20;

        PendingSupplierReceipt(po, pol, om, accepted: 12, id: 60, shortageRequestId: 900);
        _receiptLines.Last().OriginalReceiptLineId = 501;
        await Receipts().ConfirmAsync(60, 3, default);
        await _requests.DidNotReceive().MarkCompletedAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());

        PendingSupplierReceipt(po, pol, om, accepted: 8, id: 61, shortageRequestId: 900);
        _receiptLines.Last().OriginalReceiptLineId = 501;
        await Receipts().ConfirmAsync(61, 3, default);

        await _requests.Received(1).MarkCompletedAsync(900, Arg.Any<string?>(), Arg.Any<CancellationToken>());
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.Received);   // 80 + 12 + 8 = 100
    }

    // ---------- Validator ----------

    [Fact]
    public void Validator_requires_order_for_customer_and_purchase_order_for_supplier()
    {
        var validator = new SaveMaterialReceiptDtoValidator();
        var line = new[] { new SaveReceiptLineDto(1, null, 5) };
        var supplierLine = new[] { new SaveReceiptLineDto(null, 3, 5) };

        validator.Validate(new SaveMaterialReceiptDto(null, MaterialSources.Customer, null, Today, null, line)).IsValid.Should().BeFalse();
        validator.Validate(new SaveMaterialReceiptDto(7, MaterialSources.Customer, null, Today, null, line)).IsValid.Should().BeTrue();
        validator.Validate(new SaveMaterialReceiptDto(null, MaterialSources.Supplier, null, Today, null, supplierLine)).IsValid.Should().BeFalse();
        validator.Validate(new SaveMaterialReceiptDto(null, MaterialSources.Supplier, 5, Today, null, supplierLine)).IsValid.Should().BeTrue();
        validator.Validate(new SaveMaterialReceiptDto(7, "OTHER", null, Today, null, line)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validator_rejects_a_line_with_neither_order_material_nor_purchase_line()
    {
        var validator = new SaveMaterialReceiptDtoValidator();
        var dto = new SaveMaterialReceiptDto(7, MaterialSources.Customer, null, Today, null,
            new[] { new SaveReceiptLineDto(null, null, 5) });

        validator.Validate(dto).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Resolve_validator_accepts_only_the_two_resolutions()
    {
        var validator = new ResolveShortDeliveryDtoValidator();

        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, [new ReplenishInputDto(1, 5m)], null, 1, [Today])).IsValid.Should().BeTrue();
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null, 1, [Today])).IsValid.Should().BeFalse();   // giao bù phải có số lượng
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, null)).IsValid.Should().BeFalse();   // DEV-ALL-226
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.NoReplenish, null, "Hết hàng")).IsValid.Should().BeTrue();
        validator.Validate(new ResolveShortDeliveryDto("MAYBE", null, null)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_ReplenishWithoutCountOrDateRange_IsInvalid()
    {
        var validator = new ResolveShortDeliveryDtoValidator();

        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null)).IsValid.Should().BeFalse();
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null, 1, null)).IsValid.Should().BeFalse();
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null, 2, [Today])).IsValid.Should().BeFalse();
        validator.Validate(new ResolveShortDeliveryDto(ShortageResolutions.Replenish, [new ReplenishInputDto(1, 5m)], null, 2, [Today, Today.AddDays(5)]))
            .IsValid.Should().BeTrue();
    }

    // ---------- Số lần giao (DEV-ALL-94) ----------

    [Fact]
    public async Task CreateAsync_SupplierDeliveriesReached_ReturnsDeliveryCountReached()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, expectedDeliveries: 1);
        PendingSupplierReceipt(po, line, om, accepted: 60, id: 40).Status = ReceiptStatuses.Confirmed;

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, line.PurchaseOrderLineId, 10), default);

        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDeliveryCountReached);
        result.Message.Should().Contain("DM-001");   // số lần giao dùng chung cả đơn mua (DEV-ALL-95)
    }

    [Fact]
    public async Task CreateAsync_CustomerDeliveriesReached_ReturnsDeliveryCountReached()
    {
        var (_, _, om, _) = PlacedPo(ordered: 100);
        om.CustomerQty = 50;
        _orders.Single(o => o.OrderId == 7).CustomerDeliveryCount = 1;
        _receipts.Add(new MaterialReceipt { MaterialReceiptId = 30, ReceiptCode = "PN-30", OrderId = 7, Status = ReceiptStatuses.Confirmed });
        _receiptLines.Add(new MaterialReceiptLine { MaterialReceiptLineId = 300, MaterialReceiptId = 30, OrderMaterialId = 21, AcceptedQty = 30,
            MaterialReceipt = _receipts.Last() });

        var result = await Receipts().CreateAsync(CustomerDto(21, 10), default);

        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDeliveryCountReached);
        result.Message.Should().Contain("DH-1");     // số lần giao dùng chung cả đơn hàng (DEV-ALL-95)
    }

    [Fact]
    public async Task ConfirmAsync_AnotherReceiptFilledTheDeliveries_ReturnsDeliveryCountReached()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, expectedDeliveries: 1);
        var pending = PendingSupplierReceipt(po, line, om, accepted: 30);
        PendingSupplierReceipt(po, line, om, accepted: 40, id: 40).Status = ReceiptStatuses.Confirmed;

        var result = await Receipts().ConfirmAsync(pending.MaterialReceiptId, 3, default);

        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDeliveryCountReached);
        pending.Status.Should().Be(ReceiptStatuses.Pending);
    }

    /// <summary>Dòng chỉ (C-0001, đặt 50) của đơn mua DM-001, chưa về lần nào.</summary>
    private PurchaseOrderLine ThreadLine(PurchaseOrder po)
    {
        var thread = new PurchaseOrderLine
        {
            PurchaseOrderLineId = 12, PurchaseOrderId = po.PurchaseOrderId, PurchaseOrder = po, MaterialId = 2, OrderedQty = 50,
            Material = new Material { MaterialId = 2, MaterialCode = "C-0001", MaterialName = "Chỉ", Unit = "cuộn" },
        };
        po.PurchaseOrderLines.Add(thread);
        _poLines.Add(thread);
        return thread;
    }

    private Request StagedShortage()
    {
        var staged = new Request { RequestId = 900, RequestCode = "YC261027-001" };
        _requests.StageSystemRequestAsync(Arg.Any<RequestDraft>(), Arg.Any<CancellationToken>()).Returns(staged);
        return staged;
    }

    [Fact]
    public async Task ConfirmAsync_PurchaseOrderReachedDeliveries_ShortageIncludesLineNeverDelivered()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, expectedDeliveries: 1);
        ThreadLine(po);
        var receipt = PendingSupplierReceipt(po, line, om, accepted: 100);   // chỉ có vải về
        var staged = StagedShortage();

        var result = await Receipts().ConfirmAsync(receipt.MaterialReceiptId, 3, default);

        result.IsSuccess.Should().BeTrue();
        var shortage = staged.RequestLines.Should().ContainSingle().Subject;   // vải đã đủ, chỉ chưa về lần nào
        shortage.PurchaseOrderLineId.Should().Be(12);
        shortage.MaterialReceiptLineId.Should().BeNull();
        shortage.MaterialId.Should().Be(2);
        shortage.Quantity.Should().Be(50);
    }

    [Fact]
    public async Task CreateAsync_PurchaseOrderReachedDeliveries_BlocksLineNeverDelivered()
    {
        var (po, line, om, _) = PlacedPo(ordered: 100, expectedDeliveries: 1);
        ThreadLine(po);
        PendingSupplierReceipt(po, line, om, accepted: 100, id: 40).Status = ReceiptStatuses.Confirmed;

        var result = await Receipts().CreateAsync(SupplierDto(po.PurchaseOrderId, 12, 50), default);

        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDeliveryCountReached);   // đơn mua đã giao đủ 1 lần: chỉ nhận qua phiếu bổ sung
    }

    [Fact]
    public async Task CreateSupplementaryAsync_LineNeverDelivered_UsesPurchaseLineAsSource()
    {
        var (po, line, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived, expectedDeliveries: 1);
        var thread = ThreadLine(po);
        var original = PendingSupplierReceipt(po, line, om, accepted: 100);
        original.Status = ReceiptStatuses.Confirmed;
        var (request, _) = OpenShortDelivery(original);
        request.ShortageResolution = ShortageResolutions.Replenish;
        var never = new RequestLine
        {
            RequestLineId = 902, RequestId = 900, Request = request, MaterialId = 2, Quantity = 50, ReplenishQty = 50,
            PurchaseOrderLineId = 12,
        };
        request.RequestLines.Add(never);
        _requestLines.Add(never);
        var added = CaptureAdds(om, thread);

        var result = await Receipts().CreateSupplementaryAsync(new SaveSupplementaryReceiptDto(900, Today, null,
            new[] { new SupplementaryLineDto(902, 50) }), default);

        result.IsSuccess.Should().BeTrue();
        var supplementary = added.Single().MaterialReceiptLines.Single();
        supplementary.PurchaseOrderLineId.Should().Be(12);
        supplementary.OriginalReceiptLineId.Should().BeNull();
        supplementary.MaterialId.Should().Be(2);
    }

    [Fact]
    public async Task ConfirmAsync_CustomerOrderReachedDeliveries_ShortageIncludesMaterialNotInReceipt()
    {
        var (_, _, om, order) = PlacedPo();
        om.CustomerQty = 50;
        order.CustomerDeliveryCount = 1;
        var thread = new OrderMaterial
        {
            OrderMaterialId = 22, OrderId = 7, Order = order, MaterialId = 2, CustomerQty = 30,
            Material = new Material { MaterialId = 2, MaterialCode = "C-0001", MaterialName = "Chỉ", Unit = "cuộn" },
        };
        _orderMaterials.Add(thread);
        var receipt = new MaterialReceipt
        {
            MaterialReceiptId = 60, ReceiptCode = "PN-60", OrderId = 7, Source = MaterialSources.Customer, Status = ReceiptStatuses.Pending,
        };
        var receiptLine = new MaterialReceiptLine
        {
            MaterialReceiptLineId = 601, MaterialReceiptId = 60, MaterialReceipt = receipt, OrderMaterialId = 21, OrderMaterial = om,
            AcceptedQty = 50,
        };
        receipt.MaterialReceiptLines.Add(receiptLine);
        _receipts.Add(receipt); _receiptLines.Add(receiptLine);
        AddPhoto(60);
        var staged = StagedShortage();

        var result = await Receipts().ConfirmAsync(60, 3, default);

        result.IsSuccess.Should().BeTrue();
        var shortage = staged.RequestLines.Should().ContainSingle().Subject;   // phiếu chỉ có vải: 1 lần giao của cả đơn
        shortage.OrderMaterialId.Should().Be(22);
        shortage.MaterialReceiptLineId.Should().BeNull();
        shortage.Quantity.Should().Be(30);
    }

    [Fact]
    public async Task ResolveAsync_Replenish_StoresDeliveryCountAndDateRange()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (request, _) = OpenShortDelivery(receipt);

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null,
            2, [Today.AddDays(1), Today.AddDays(9)]), 3, default);

        result.IsSuccess.Should().BeTrue();
        request.ExpectedDeliveryCount.Should().Be(2);
        request.TargetDate.Should().Be(Today.AddDays(1));
        request.TargetDateTo.Should().Be(Today.AddDays(9));
    }

    [Fact]
    public async Task ResolveAsync_ReplenishDateInThePast_ReturnsFailure()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 80);
        receipt.Status = ReceiptStatuses.Confirmed;
        var (request, _) = OpenShortDelivery(receipt);

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish, null, null,
            1, [Today.AddDays(-1)]), 3, default);

        result.IsSuccess.Should().BeFalse();
        request.ShortageResolution.Should().BeNull();
    }

    /// <summary>Đơn thiếu 20, đã chọn giao bù 1 lần và đã nhận bù 12 (phiếu bổ sung 60 đã xác nhận).</summary>
    private (PurchaseOrder Po, PurchaseOrderLine Pol, OrderMaterial Om, Request Request, RequestLine Line) ReplenishedOnce()
    {
        var (po, pol, om, _) = PlacedPo(PurchaseGoodsStatuses.PartiallyReceived);
        var original = PendingSupplierReceipt(po, pol, om, accepted: 80);
        original.Status = ReceiptStatuses.Confirmed;
        var (request, line) = OpenShortDelivery(original);
        request.ShortageResolution = ShortageResolutions.Replenish;
        request.ExpectedDeliveryCount = 1;
        line.ReplenishQty = 20;
        PendingSupplierReceipt(po, pol, om, accepted: 12, id: 60, shortageRequestId: 900).Status = ReceiptStatuses.Confirmed;
        _receiptLines.Last().OriginalReceiptLineId = 501;
        return (po, pol, om, request, line);
    }

    [Fact]
    public async Task CreateSupplementaryAsync_ReplenishDeliveriesReached_ReturnsDeliveryCountReached()
    {
        ReplenishedOnce();

        var result = await Receipts().CreateSupplementaryAsync(new SaveSupplementaryReceiptDto(900, Today, null,
            new[] { new SupplementaryLineDto(901, 8) }), default);

        result.ErrorCode.Should().Be(ErrorCodes.ReceiptDeliveryCountReached);
    }

    [Fact]
    public async Task ConfirmAsync_LastReplenishDeliveryStillShort_ReopensRequestForTheManager()
    {
        var (po, pol, om, request, _) = ReplenishedOnce();
        request.ExpectedDeliveryCount = 2;
        PendingSupplierReceipt(po, pol, om, accepted: 5, id: 61, shortageRequestId: 900);
        _receiptLines.Last().OriginalReceiptLineId = 501;

        var result = await Receipts().ConfirmAsync(61, 3, default);

        result.IsSuccess.Should().BeTrue();
        request.ShortageResolution.Should().BeNull();   // 12 + 5 < 20: chờ Quản đốc quyết định lại
        await _notifier.Received(1).NotifyRoleAsync(RoleCodes.Manager,
            Arg.Is<NotificationMessage>(m => m.Title == WarehouseMessages.ReplenishRoundShortTitle), Arg.Any<CancellationToken>());
        await _requests.DidNotReceive().MarkCompletedAsync(Arg.Any<int>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveAsync_ReplenishAgain_AddsToDeliveredCountAndQty()
    {
        var (_, _, _, request, line) = ReplenishedOnce();
        request.ShortageResolution = null;   // đã trả về sau khi giao bù chưa đủ

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish,
            new[] { new ReplenishInputDto(901, 8) }, null, 1, [Today]), 3, default);

        result.IsSuccess.Should().BeTrue();
        request.ExpectedDeliveryCount.Should().Be(2);   // đã giao bù 1 lần + 1 lần đợt này
        line.ReplenishQty.Should().Be(20);               // đã nhận bù 12 + bù thêm 8
    }

    [Fact]
    public async Task ResolveAsync_ReplenishAgainAboveRemaining_ReturnsShortageExceeded()
    {
        var (_, _, _, request, _) = ReplenishedOnce();
        request.ShortageResolution = null;

        var result = await ShortDeliveries().ResolveAsync(900, new ResolveShortDeliveryDto(ShortageResolutions.Replenish,
            new[] { new ReplenishInputDto(901, 9) }, null, 1, [Today]), 3, default);

        result.ErrorCode.Should().Be(ErrorCodes.ShortageExceeded);
        result.Message.Should().Contain("tối đa 8");
    }

    // ---------- Tính lại trạng thái ----------

    [Fact]
    public async Task Material_status_is_awaiting_until_something_is_received_then_partial()
    {
        var (po, pol, om, order) = PlacedPo(ordered: 100, required: 100);
        await Supply().RecalculateMaterialStatusAsync(7, default);
        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Awaiting);

        var receipt = PendingSupplierReceipt(po, pol, om, accepted: 40);
        receipt.Status = ReceiptStatuses.Confirmed;
        await Supply().RecalculateMaterialStatusAsync(7, default);

        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Partial);
    }

    [Fact]
    public async Task Pending_or_returned_receipts_do_not_count_as_received()
    {
        var (po, pol, om, order) = PlacedPo(ordered: 100, required: 100);
        PendingSupplierReceipt(po, pol, om, accepted: 100, id: 70);   // PENDING
        PendingSupplierReceipt(po, pol, om, accepted: 100, id: 71).Status = ReceiptStatuses.Returned;

        await Supply().RecalculateMaterialStatusAsync(7, default);
        await Supply().RecalculatePurchaseOrderAsync(5, default);

        order.MaterialStatus.Should().Be(OrderMaterialStatuses.Awaiting);
        po.GoodsStatus.Should().Be(PurchaseGoodsStatuses.Ordered);
    }
}
