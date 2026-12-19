using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NX_MTD.Application.Common;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Application.Tests;

/// <summary>Quản đốc đóng lệnh cắt thiếu (DEV-ALL-52): BTP đã cắt phải được kho xác nhận hết, không còn phiếu chờ kho.</summary>
public class WorkOrderFinishCuttingTests : ProductionTestBase
{
    private const int TeamId = 2, LineId = 11;

    private readonly List<WorkOrder> _workOrders = [];
    private readonly List<CutHandoverLine> _handoverLines = [];
    private readonly List<CuttingLayLine> _layLines = [];
    private readonly List<MaterialIssueLine> _issueLines = [];
    private readonly List<MaterialReturnLine> _returnLines = [];
    private readonly List<MaterialReturn> _returns = [];
    private readonly List<ProductComponentMaterial> _norms = [];
    private readonly List<CuttingLayFabric> _layFabrics = [];
    private readonly WorkOrder _wo;

    public WorkOrderFinishCuttingTests()
    {
        SetupQueryable(_workOrders); SetupQueryable(_handoverLines); SetupQueryable(_layLines);
        SetupQueryable(_issueLines); SetupQueryable(_returnLines); SetupQueryable(_returns); SetupQueryable(_norms);
        SetupQueryable(new List<Material> { _fabric });
        SetupQueryable(new List<CuttingLay>());
        SetupQueryable(_layFabrics);
        Uow.SaveChangesAsync().Returns(Task.FromResult(1));
        _wo = new WorkOrder
        {
            WorkOrderId = 7, WorkOrderCode = "LC-7", CuttingTeamId = TeamId, Status = WorkOrderStatuses.Cutting,
            Order = new CustomerOrder { OrderId = 1, OrderCode = "DH001" },
        };
        _wo.WorkOrderLines.Add(new WorkOrderLine
        {
            WorkOrderId = 7, OrderLineId = LineId, PlannedQty = 100,
            OrderLine = new OrderLine { OrderLineId = LineId, ProductVariantId = 5, ProductVariant = new ProductVariant { ProductVariantId = 5, ProductColorId = 5 } },
        });
        _workOrders.Add(_wo);
    }

    private WorkOrderService Sut() => new(Uow, Substitute.For<IStockService>(), new FabricPlanner(Uow),
        Substitute.For<IDocumentCodeGenerator>(), Notifier, NullLogger<WorkOrderService>.Instance, Clock,
        new WorkOrderFabricChecker(Uow, Substitute.For<IStockService>(), new FabricPlanner(Uow), new BranchAndBoundMarkerSolver()), Substitute.For<NX_MTD.Application.Interfaces.IAppLock>(), Substitute.For<NX_MTD.Application.Interfaces.IAuditLogService>());

    private readonly Material _fabric = new()
    {
        MaterialId = 100, MaterialCode = "V01", MaterialName = "Vải gió", Unit = "m", Color = "Đen", MaterialType = MaterialTypes.Fabric,
    };

    /// <summary>Dòng định mức vải thân (PANEL) của màu 5 (biến thể 5): cho biết vải nào thuộc lệnh cắt.</summary>
    private void Norm() => _norms.Add(new ProductComponentMaterial
    {
        ProductComponentMaterialId = 900, ProductColorId = 5, ProductComponentId = 1, MaterialId = 100,
        Material = _fabric, ProductComponent = new ProductComponent { ProductComponentId = 1, ComponentType = ComponentTypes.Panel, PiecesPerGarment = 1 },
    });

    private MaterialIssueLine IssueReceived(decimal qty) => AddIssueLine(qty, IssueStatuses.Received);

    private MaterialIssueLine AddIssueLine(decimal qty, string status)
    {
        var line = new MaterialIssueLine
        {
            MaterialIssueLineId = _issueLines.Count + 1, MaterialId = 100, IssuedQty = qty, ConfirmedQty = status == IssueStatuses.Received ? qty : null,
            MaterialIssue = new MaterialIssue { WorkOrderId = 7, Status = status },
        };
        _issueLines.Add(line);
        return line;
    }

    private void Return(MaterialIssueLine issue, decimal qty, string status) => _returnLines.Add(new MaterialReturnLine
    {
        MaterialId = issue.MaterialId, Material = new Material { MaterialId = issue.MaterialId!.Value },
        ConfirmedQty = status == HandoverStatuses.Confirmed ? qty : null, ReturnedQty = qty,
        MaterialReturn = new MaterialReturn { Status = status, WorkOrderId = issue.MaterialIssue.WorkOrderId },
    });

    private void Cut(int qty) => _layLines.Add(new CuttingLayLine
    {
        OrderLineId = LineId, ActualQty = qty, CuttingLay = new CuttingLay { WorkOrderId = 7 },
    });

    private void Handover(string status, int handed, int? confirmed) => _handoverLines.Add(new CutHandoverLine
    {
        OrderLineId = LineId, HandedQty = handed, ConfirmedQty = confirmed, CutHandover = new CutHandover { WorkOrderId = 7, Status = status },
    });

    [Fact]
    public async Task ShortCut_EverythingHandedAndConfirmed_ClosesWithReasonAndTellsTheCuttingTeam()
    {
        Cut(80); Handover(HandoverStatuses.Confirmed, 80, 80);

        var result = await Sut().CloseShortAsync(7, "Hết vải", default);

        result.IsSuccess.Should().BeTrue();
        _wo.Status.Should().Be(WorkOrderStatuses.Completed);
        _wo.Note.Should().Contain("Hết vải");
        await Notifier.Received(1).NotifyTeamLeadersAsync(TeamId,
            Arg.Is<NotificationMessage>(m => m.Message.Contains("80/100") && m.Message.Contains("Hết vải")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task OnlyACuttingWorkOrder_CanBeClosed()
    {
        _wo.Status = WorkOrderStatuses.Open;

        (await Sut().CloseShortAsync(7, "Hết vải", default)).Message.Should().Be(WarehouseMessages.WorkOrderNotFinishable);
    }

    [Fact]
    public async Task APendingFabricReturn_BlocksFinishing_UntilTheWarehouseConfirmsIt()
    {
        // Cắt thiếu (80/100) để sau khi hết phiếu trả chờ kho vẫn đóng thiếu được (không dính “đã cắt đủ”).
        Cut(80); Handover(HandoverStatuses.Confirmed, 80, 80);
        var issue = IssueReceived(120);
        _returns.Add(new MaterialReturn { Status = HandoverStatuses.Pending, WorkOrderId = issue.MaterialIssue.WorkOrderId });

        var blocked = await Sut().CloseShortAsync(7, "Hết vải", default);

        blocked.Message.Should().Be(WarehouseMessages.WorkOrderHasPendingReturn);
        _wo.Status.Should().Be(WorkOrderStatuses.Cutting);

        _returns.Clear();
        (await Sut().CloseShortAsync(7, "Hết vải", default)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task AutoCompletion_TellsTheManagerHowMuchFabricWasReceivedReturnedAndUsed()
    {
        Cut(100); Handover(HandoverStatuses.Confirmed, 100, 100);
        Norm();
        var issue = IssueReceived(120);             // nhận 120 m
        // DEV-ALL-234: thực dùng lấy theo số mét nhập ở bàn cắt.
        _layFabrics.Add(new CuttingLayFabric { MaterialId = 100, UsedM = 105, CuttingLay = new CuttingLay { WorkOrderId = 7 } });
        Return(issue, 15, HandoverStatuses.Confirmed);   // trả 15 m
        Return(issue, 40, HandoverStatuses.Pending);     // phiếu trả chưa xác nhận không tính

        var completed = await new WorkOrderCompletion(Uow, new FabricPlanner(Uow), Notifier, Clock).CompleteIfFullyReceivedAsync(7, default);

        completed.Should().BeTrue();
        _wo.Status.Should().Be(WorkOrderStatuses.Completed);
        await Notifier.Received(1).NotifyRoleAsync(RoleCodes.Manager,
            Arg.Is<NotificationMessage>(m => m.Message.Contains("V01") && m.Message.Contains("nhận 120")
                && m.Message.Contains("trả 15") && m.Message.Contains("thực dùng 105") && !m.Message.Contains("định mức")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ShortCut_WithoutAReason_IsRefused()
    {
        Cut(80); Handover(HandoverStatuses.Confirmed, 80, 80);

        var result = await Sut().CloseShortAsync(7, "  ", default);

        result.ErrorCode.Should().Be(ErrorCodes.WarehouseInvalidReference);
        result.Message.Should().Contain("80/100");
        _wo.Status.Should().Be(WorkOrderStatuses.Cutting);
    }

    [Fact]
    public async Task APendingHandover_OrCutNotYetHandedOver_BlocksFinishing()
    {
        Cut(80); Handover(HandoverStatuses.Pending, 80, null);
        (await Sut().CloseShortAsync(7, "x", default)).Message.Should().Be(WarehouseMessages.WorkOrderHasPendingHandoverToFinish);

        _handoverLines.Clear();
        Cut(10); Handover(HandoverStatuses.Confirmed, 80, 80);   // cắt 90, kho mới nhận 80
        var result = await Sut().CloseShortAsync(7, "x", default);
        result.ErrorCode.Should().Be(ErrorCodes.WarehouseInvalidStatus);
        result.Message.Should().Contain("10");
        _wo.Status.Should().Be(WorkOrderStatuses.Cutting);
    }

    [Fact]
    public async Task AnUnknownWorkOrder_IsNotFound()
    {
        (await Sut().CloseShortAsync(99, "x", default)).Kind.Should().Be(ResultKind.NotFound);
    }
}
