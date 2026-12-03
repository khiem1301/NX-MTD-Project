using FluentAssertions;
using NSubstitute;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Application.Validators;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Application.Tests;

/// <summary>DEV-ALL-215: đơn giá đặt, gửi duyệt và duyệt theo cả mã hàng.</summary>
public class ProductRateServiceTests : ProductionTestBase
{
    private readonly List<Product> _products = [new() { ProductId = 1, ProductCode = "MH001", Status = RecordStatus.Active }];
    private readonly List<Operation> _operations = [];
    private readonly List<PieceRate> _rates = [];
    private readonly ProductRateService _sut;
    private static readonly DateOnly Later = Today.AddDays(7);
    private int _nextRateId = 500;

    public ProductRateServiceTests()
    {
        SetupQueryable(_products);
        SetupQueryable(_operations);
        SetupQueryable(_rates);
        SetupQueryable(new List<OrderLine>());
        Repo<PieceRate>().When(r => r.AddRangeAsync(Arg.Any<IEnumerable<PieceRate>>())).Do(c =>
        {
            foreach (var rate in c.Arg<IEnumerable<PieceRate>>())
            {
                rate.PieceRateId = _nextRateId++;
                rate.Operation = _operations.Single(o => o.OperationId == rate.OperationId);
                _rates.Add(rate);
            }
        });
        _sut = new ProductRateService(Uow, Audit, Notifier, Clock);
        // TGQĐ: 10×1 = 10 và 10×1,14 = 11,4; tổng 21,4
        AddOperation(1, skill: 1);
        AddOperation(2, skill: 3);
    }

    private Operation AddOperation(int id, byte? skill, string status = OperationStatuses.Active)
    {
        var operation = new Operation
        {
            OperationId = id, ProductId = 1, OperationCode = $"OP0{id}", OperationName = "May", StationSequence = (short)id,
            SkillLevel = skill, StandardTimeSec = 10, TeamType = TeamTypes.Sewing, Status = status, Product = _products[0],
        };
        _operations.Add(operation);
        return operation;
    }

    private PieceRate AddRate(int operationId, decimal rate, DateOnly date, string status)
    {
        var item = new PieceRate
        {
            PieceRateId = _nextRateId++, OperationId = operationId, Rate = rate, EffectiveDate = date, Status = status,
            Operation = _operations.Single(o => o.OperationId == operationId),
        };
        _rates.Add(item);
        return item;
    }

    [Fact]
    public async Task SetAsync_TotalPrice_SplitsToEveryActiveOperationAsDraft()
    {
        AddOperation(3, skill: 1, status: OperationStatuses.Discontinued);

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, false), default);

        result.IsSuccess.Should().BeTrue(result.Message);
        _rates.Select(r => (r.OperationId, r.Rate, r.Status))
            .Should().Equal((1, 1000m, PieceRateStatuses.Draft), (2, 1140m, PieceRateStatuses.Draft));
        await Notifier.DidNotReceiveWithAnyArgs().NotifyRoleAsync(default!, default!, default);
    }

    [Fact]
    public async Task SetAsync_Submit_MakesBatchPendingAndNotifiesAdminOnce()
    {
        await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, true), default);

        _rates.Should().HaveCount(2).And.OnlyContain(r => r.Status == PieceRateStatuses.PendingApproval && r.SubmittedAt == Now);
        await Notifier.Received(1).NotifyRoleAsync(RoleCodes.Admin, Arg.Any<NotificationMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetAsync_RejectedBatchSameDate_IsRewrittenNotDuplicated()
    {
        AddRate(1, 900m, Today, PieceRateStatuses.Rejected).DecisionNote = "Cao";
        AddRate(2, 900m, Today, PieceRateStatuses.Rejected).DecisionNote = "Cao";

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, false), default);

        result.IsSuccess.Should().BeTrue();
        _rates.Should().HaveCount(2).And.OnlyContain(r => r.Status == PieceRateStatuses.Draft && r.DecisionNote == null);
    }

    [Fact]
    public async Task SetAsync_PendingBatchExists_ReturnsPendingError()
    {
        AddRate(1, 900m, Today, PieceRateStatuses.PendingApproval);

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Later, false), default);

        result.ErrorCode.Should().Be(ErrorCodes.ProductRatePending);
        _rates.Should().ContainSingle();
    }

    [Fact]
    public async Task SetAsync_DateAlreadyApproved_ReturnsDateError()
    {
        AddRate(1, 900m, Today, PieceRateStatuses.Approved);

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, false), default);

        result.ErrorCode.Should().Be(ErrorCodes.ProductRateDateApproved);
    }

    [Fact]
    public async Task SetAsync_SamePriceAsCurrent_ReturnsUnchanged()
    {
        AddRate(1, 1000m, Today.AddDays(-3), PieceRateStatuses.Approved);
        AddRate(2, 1140m, Today.AddDays(-3), PieceRateStatuses.Approved);

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, true), default);

        result.ErrorCode.Should().Be(ErrorCodes.ProductRateUnchanged);
        _rates.Should().HaveCount(2);
    }

    [Fact]
    public async Task SetAsync_OperationWithoutSkill_ReturnsNotPriceable()
    {
        AddOperation(3, skill: null);

        var result = await _sut.SetAsync(new SetProductRateDto(1, 2140m, Today, false), default);

        result.ErrorCode.Should().Be(ErrorCodes.ProductRateNotPriceable);
        result.Message.Should().Contain("OP03");
        _rates.Should().BeEmpty();
    }

    [Fact]
    public async Task SubmitAsync_DraftBatch_BecomesPending()
    {
        AddRate(1, 1000m, Today, PieceRateStatuses.Draft);
        AddRate(2, 1140m, Today, PieceRateStatuses.Draft);

        var result = await _sut.SubmitAsync(new ProductRateKeyDto(1, Today), default);

        result.IsSuccess.Should().BeTrue();
        _rates.Should().OnlyContain(r => r.Status == PieceRateStatuses.PendingApproval);
    }

    [Fact]
    public async Task ApproveAsync_PendingBatch_ApprovesEveryOperationAndLogsEach()
    {
        AddRate(1, 1000m, Today, PieceRateStatuses.PendingApproval);
        AddRate(2, 1140m, Today, PieceRateStatuses.PendingApproval);
        var otherDate = AddRate(1, 800m, Later, PieceRateStatuses.Draft);

        var result = await _sut.ApproveAsync(new ApproveProductRateDto(1, Today, " ok "), default);

        result.IsSuccess.Should().BeTrue();
        _rates.Where(r => r.EffectiveDate == Today).Should().OnlyContain(r =>
            r.Status == PieceRateStatuses.Approved && r.ApprovedAt == Now && r.DecisionNote == "ok");
        otherDate.Status.Should().Be(PieceRateStatuses.Draft);
        Audit.Received(2).Add(Arg.Is<AuditEntry>(e => e.Action == AuditActions.Approve));
        await Notifier.Received(1).NotifyRoleAsync(RoleCodes.Accountant, Arg.Any<NotificationMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RejectAsync_PendingBatch_StoresReasonOnEveryOperation()
    {
        AddRate(1, 1000m, Today, PieceRateStatuses.PendingApproval);
        AddRate(2, 1140m, Today, PieceRateStatuses.PendingApproval);

        await _sut.RejectAsync(new RejectProductRateDto(1, Today, " Giá cao "), default);

        _rates.Should().OnlyContain(r => r.Status == PieceRateStatuses.Rejected && r.DecisionNote == "Giá cao");
    }

    [Fact]
    public async Task ApproveAsync_NothingPending_ReturnsInvalidStatus()
    {
        AddRate(1, 1000m, Today, PieceRateStatuses.Approved);

        var result = await _sut.ApproveAsync(new ApproveProductRateDto(1, Today, null), default);

        result.ErrorCode.Should().Be(ErrorCodes.PieceRateInvalidStatus);
    }

    [Fact]
    public async Task ListAsync_GroupsRatesByProductDateAndStatus_HidingDraftsForAdmin()
    {
        AddRate(1, 1000m, Today, PieceRateStatuses.PendingApproval);
        AddRate(2, 1140m, Today, PieceRateStatuses.PendingApproval);
        AddRate(1, 500m, Later, PieceRateStatuses.Draft);

        var result = await _sut.ListAsync(new ProductRateQuery(), default, includeDraft: false);

        var batch = result.Data!.Items.Should().ContainSingle().Subject;
        (batch.ProductCode, batch.OperationCount, batch.TotalRate, batch.Status)
            .Should().Be(("MH001", 2, 2140m, "PendingApproval"));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(100.001, false)]
    [InlineData(100000000.01, false)]
    [InlineData(32727, true)]
    public void SetValidator_TotalPriceBounds(double total, bool valid) =>
        new SetProductRateDtoValidator().Validate(new SetProductRateDto(1, (decimal)total, Today, false)).IsValid.Should().Be(valid);

    [Fact]
    public void RejectValidator_BlankReason_IsInvalid() =>
        new RejectProductRateDtoValidator().Validate(new RejectProductRateDto(1, Today, " ")).IsValid.Should().BeFalse();
}
