using ClosedXML.Excel;
using FluentAssertions;
using NSubstitute;
using NX_MTD.Application.Services;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using NX_MTD.Infrastructure.Excel;

namespace Application.Tests;

/// <summary>KI-01: nhập công đoạn từ file Excel quy trình công nghệ (sheet "BƯỚC CÔNG VIỆC").</summary>
[Collection(ExcelTestCollection.Name)]
public class OperationImportTests : ProductionTestBase
{
    private readonly List<Product> _products = [new() { ProductId = 1, ProductCode = "LUNA", Status = RecordStatus.Active }];
    private readonly List<Operation> _operations = [];
    private readonly List<PieceRate> _rates = [];
    private readonly OperationService _sut;
    private int _nextId = 100;
    private int _nextRateId = 500;
    /// <summary>TGQĐ của file mẫu: 5×1 + 5×1 + 7×1,14 = 17,98 nên giá tổng 1798 chia thành 500 / 500 / 798.</summary>
    private const decimal Total = 1798m;
    /// <summary>DEV-ALL-237: file mẫu không có cột CUỐI nên lúc nhập phải chọn (STT 4).</summary>
    private const int FinalStt = 4;

    public OperationImportTests()
    {
        SetupQueryable(_products);
        SetupQueryable(_operations);
        SetupQueryable(_rates);
        Repo<PieceRate>().When(r => r.AddRangeAsync(Arg.Any<IEnumerable<PieceRate>>())).Do(c =>
        {
            foreach (var rate in c.Arg<IEnumerable<PieceRate>>())
            {
                rate.PieceRateId = _nextRateId++;
                _rates.Add(rate);
            }
        });
        Repo<Operation>().When(r => r.AddRangeAsync(Arg.Any<IEnumerable<Operation>>())).Do(c =>
        {
            foreach (var op in c.Arg<IEnumerable<Operation>>())
            {
                op.OperationId = _nextId++;
                _operations.Add(op);
            }
        });
        SetupQueryable(new List<OrderLine>());
        _sut = new OperationService(Uow, Audit, Clock, new ClosedXmlOperationParser(), Notifier);
    }

    /// <summary>Mô phỏng sheet quy trình: tiêu đề ở dòng 6, có dòng nhóm, chỗ trống đã đánh số và dòng tổng.</summary>
    private static MemoryStream Workbook(Action<IXLWorkbook>? extra = null)
    {
        var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("gốc(trơn)");
        ws.Cell(1, 1).Value = "CTY CP MAY";
        ws.Cell(3, 1).Value = "MÃ : LUNA(màu trơn)-   KHÁCH HÀNG : H&M";
        string[] headers = ["STT", "BƯỚC CÔNG VIỆC", "BẬC", "TGCT", "TGQĐ", "TIỀN", "THIẾT BỊ"];
        for (var c = 0; c < headers.Length; c++) ws.Cell(6, c + 1).Value = headers[c];

        void Row(int r, int stt, string? name, int? skill, double? time, string? equipment = null)
        {
            ws.Cell(r, 1).Value = stt;
            if (name is not null) ws.Cell(r, 2).Value = name;
            if (skill is not null) ws.Cell(r, 3).Value = skill.Value;
            if (time is not null) ws.Cell(r, 4).Value = time.Value;
            ws.Cell(r, 6).Value = 19.7;
            if (equipment is not null) ws.Cell(r, 7).Value = equipment;
        }

        Row(7, 1, "KT cơi  lót túi sườn", 1, 5, "Thợ phụ");
        Row(8, 2, "KT nẹp ve", 1, 5, "Thợ phụ");
        Row(9, 3, null, null, null);                       // chỗ trống đã đánh số
        ws.Cell(10, 2).Value = "LÀ";                       // tiêu đề nhóm, không có STT
        Row(11, 4, "Là dây treo", 3, 7, "Là");
        ws.Cell(12, 2).Value = "148.4";                    // dòng tổng cuối bảng
        ws.Cell(12, 4).Value = 4007;
        Row(13, 5, "Dự Phòng", 3, 25);                     // dòng dự phòng, bỏ qua

        extra?.Invoke(wb);
        var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }

    // ========== Parser ==========

    [Fact]
    public void Parser_ReadsOperationRows_SkipsSectionHeadersBlanksAndTotals()
    {
        var sheets = new ClosedXmlOperationParser().Parse(Workbook());

        var sheet = sheets.Should().ContainSingle().Subject;
        sheet.SheetName.Should().Be("gốc(trơn)");
        sheet.ProductText.Should().Be("MÃ : LUNA(màu trơn)- KHÁCH HÀNG : H&M");
        sheet.Rows.Select(r => r.Stt).Should().Equal(1, 2, 4);
        var first = sheet.Rows[0];
        first.Name.Should().Be("KT cơi lót túi sườn");   // gộp khoảng trắng thừa
        first.SkillLevel.Should().Be(1);
        first.StandardTimeSec.Should().Be(5m);
        first.Equipment.Should().Be("Thợ phụ");
        first.ParseError.Should().BeNull();
    }

    [Fact]
    public void Parser_IgnoresHiddenSheets()
    {
        using var stream = Workbook(wb =>
        {
            var hidden = wb.Worksheets.Add("nháp");
            hidden.Cell(1, 1).Value = "STT";
            hidden.Cell(1, 2).Value = "BƯỚC CÔNG VIỆC";
            hidden.Cell(1, 4).Value = "TGCT";
            hidden.Cell(2, 1).Value = 1;
            hidden.Cell(2, 2).Value = "Việc cũ";
            hidden.Visibility = XLWorksheetVisibility.Hidden;
        });

        var sheets = new ClosedXmlOperationParser().Parse(stream);

        sheets.Select(s => s.SheetName).Should().Equal("gốc(trơn)");
    }

    [Fact]
    public void Parser_WorkbookWithoutProcessSheet_Throws()
    {
        using var wb = new XLWorkbook();
        wb.Worksheets.Add("Sheet1").Cell(1, 1).Value = "Không liên quan";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var act = () => new ClosedXmlOperationParser().Parse(ms);

        act.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Parser_InvalidSkill_MarksRowAsError()
    {
        using var stream = Workbook(wb => wb.Worksheet(1).Cell(8, 3).Value = 12);

        var rows = new ClosedXmlOperationParser().Parse(stream)[0].Rows;

        rows.Single(r => r.Stt == 2).ParseError.Should().Contain("Bậc");
        rows.Single(r => r.Stt == 1).ParseError.Should().BeNull();
    }

    // ========== Xem trước ==========

    [Fact]
    public async Task Preview_NewProduct_AllRowsAreNewWithGeneratedCodes()
    {
        var result = await _sut.PreviewImportAsync(1, Workbook(), null, null, default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.NewCount.Should().Be(3);
        result.Data.Rows.Select(r => r.OperationCode).Should().Equal("OP01", "OP02", "OP04");
        result.Data.ProductHasFinalStep.Should().BeFalse();
        _operations.Should().BeEmpty();   // xem trước không ghi gì
    }

    [Fact]
    public async Task Preview_ExistingOperations_ClassifiesUpdateAndUnchanged()
    {
        _operations.Add(new Operation { OperationId = 1, ProductId = 1, OperationCode = "OP01", OperationName = "KT cơi lót túi sườn",
            StationSequence = 1, SkillLevel = 1, StandardTimeSec = 5, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing });
        _operations.Add(new Operation { OperationId = 2, ProductId = 1, OperationCode = "OP02", OperationName = "Tên cũ",
            StationSequence = 2, SkillLevel = 1, StandardTimeSec = 5, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing });

        var result = await _sut.PreviewImportAsync(1, Workbook(), null, null, default);

        result.Data!.Rows.Select(r => r.Action).Should().Equal("Unchanged", "Update", "New");
    }

    [Fact]
    public async Task Preview_UnknownProduct_ReturnsNotFound()
    {
        var result = await _sut.PreviewImportAsync(99, Workbook(), null, null, default);

        result.Kind.Should().Be(ResultKind.NotFound);
    }

    [Fact]
    public async Task Preview_UnknownSheet_ReturnsValidationError()
    {
        var result = await _sut.PreviewImportAsync(1, Workbook(), "không có", null, default);

        result.ErrorCode.Should().Be(ErrorCodes.OperationImportSheetNotFound);
    }

    [Fact]
    public async Task Preview_FileWithoutProcessSheet_ReturnsExcelInvalid()
    {
        using var wb = new XLWorkbook();
        wb.Worksheets.Add("A").Cell(1, 1).Value = "x";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var result = await _sut.PreviewImportAsync(1, ms, null, null, default);

        result.ErrorCode.Should().Be(ErrorCodes.OperationExcelInvalid);
    }

    // ========== Nhập ==========

    [Fact]
    public async Task Import_CreatesOperationsAsActiveSewingAndLogsEach()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Created.Should().Be(3);
        _operations.Should().HaveCount(3).And.OnlyContain(o => o.Status == OperationStatuses.Active
            && o.TeamType == TeamTypes.Sewing);
        _operations.Single(o => o.OperationCode == "OP04").StationSequence.Should().Be(4);
        Audit.Received(3).Add(Arg.Is<AuditEntry>(e => e.TableName == nameof(Operation) && e.Action == AuditActions.Insert));
    }

    [Fact]
    public async Task Import_ExistingRow_IsUpdatedNotDuplicated()
    {
        _operations.Add(new Operation { OperationId = 1, ProductId = 1, OperationCode = "OP02", OperationName = "Tên cũ",
            StationSequence = 2, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing });

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total);

        (result.Data!.Created, result.Data.Updated).Should().Be((2, 1));
        _operations.Count(o => o.OperationCode == "OP02").Should().Be(1);
        _operations.Single(o => o.OperationCode == "OP02").OperationName.Should().Be("KT nẹp ve");
        Audit.Received(1).Add(Arg.Is<AuditEntry>(e => e.Action == AuditActions.Update));
    }

    [Fact]
    public async Task Import_ChangesSkillOrTimeOfExistingRow_NotifiesAdminOnce()
    {
        _operations.Add(new Operation { OperationId = 1, ProductId = 1, OperationCode = "OP02", OperationName = "Tên cũ",
            StationSequence = 2, SkillLevel = 2, StandardTimeSec = 99, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing });

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total);

        result.IsSuccess.Should().BeTrue();
        await Notifier.Received(1).NotifyRoleAsync(RoleCodes.Admin,
            Arg.Is<NotificationMessage>(m => m.Title == Messages.NotifyOperationEditedTitle && m.Message.Contains("OP02")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Import_WithFinalStt_MarksThatOperationAsFinal()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, 4, null, false, default, totalPrice: Total);

        result.IsSuccess.Should().BeTrue();
        _operations.Single(o => o.IsFinalStep).OperationCode.Should().Be("OP04");
    }

    [Fact]
    public async Task ImportAsync_NoFinalStepDetermined_IsRejectedAndWritesNothing()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, null, null, false, default, totalPrice: Total);

        result.ErrorCode.Should().Be(ErrorCodes.OperationFinalStepRequired);
        _operations.Should().BeEmpty();
        _rates.Should().BeEmpty();
    }

    [Fact]
    public async Task ImportAsync_ReplaceRemovesFinalStep_RequiresNewFinal()
    {
        ExistingOperationsForReplace();
        _operations.Single(o => o.OperationCode == "OP09").IsFinalStep = true;

        var preview = (await _sut.PreviewImportAsync(1, Workbook(), null, null, default, replace: true)).Data!;
        var result = await _sut.ImportAsync(1, Workbook(), null, null, null, false, default, replace: true, totalPrice: Total);

        preview.ProductHasFinalStep.Should().BeFalse();
        result.ErrorCode.Should().Be(ErrorCodes.OperationFinalStepRequired);
    }

    [Fact]
    public async Task Import_FinalSttNotInFile_IsRejectedAndWritesNothing()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, 3, null, false, default, totalPrice: Total);   // STT 3 là chỗ trống

        result.ErrorCode.Should().Be(ErrorCodes.OperationImportFinalNotFound);
        _operations.Should().BeEmpty();
    }

    [Fact]
    public async Task Import_ProductAlreadyHasFinalStep_RejectsAnotherFinal()
    {
        _operations.Add(new Operation { OperationId = 1, ProductId = 1, OperationCode = "OP99", OperationName = "Đóng gói",
            StationSequence = 99, IsFinalStep = true, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing });

        var result = await _sut.ImportAsync(1, Workbook(), null, 4, null, false, default, totalPrice: Total);

        result.ErrorCode.Should().Be(ErrorCodes.OperationFinalStepExists);
        _operations.Should().HaveCount(1);
    }

    [Fact]
    public async Task ImportAsync_MoveFinal_MovesFlagToChosenRow()
    {
        var old = ExistingOp(9, "OP09", "Đóng gói");
        old.IsFinalStep = true;

        var preview = (await _sut.PreviewImportAsync(1, Workbook(), null, null, default)).Data!;
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total, moveFinal: true);

        preview.CurrentFinalStep.Should().Be("OP09 Đóng gói");
        preview.CurrentFinalStt.Should().BeNull();
        result.IsSuccess.Should().BeTrue(result.Message);
        _operations.Single(o => o.IsFinalStep).OperationCode.Should().Be("OP04");
    }

    [Fact]
    public async Task ImportAsync_AnyErrorRow_RejectsAndWritesNothing()
    {
        using var stream = Workbook(wb => wb.Worksheet(1).Cell(8, 3).Value = 12);   // STT 2 có bậc sai

        var result = await _sut.ImportAsync(1, stream, null, null, null, false, default, totalPrice: Total);

        result.ErrorCode.Should().Be(ErrorCodes.OperationImportHasErrors);
        _operations.Should().BeEmpty();
        _rates.Should().BeEmpty();
    }

    [Fact]
    public async Task ImportAsync_NoTotalPrice_ReturnsValidationError()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default);

        result.Message.Should().Be(Messages.OperationImportTotalRequired);
        _operations.Should().BeEmpty();
    }

    // ========== Đơn giá chia từ giá tổng (DEV-ALL-213) ==========
    // ========== Đơn giá từ cột TIỀN ==========

    private static readonly DateOnly RateDate = new(2026, 11, 1);

    private Operation ExistingOp(int id, string code, string name)
    {
        var op = new Operation { OperationId = id, ProductId = 1, OperationCode = code, OperationName = name,
            StationSequence = short.Parse(code[2..]), SkillLevel = 1, StandardTimeSec = 5, Status = OperationStatuses.Active,
            TeamType = TeamTypes.Sewing };
        _operations.Add(op);
        return op;
    }

    private PieceRate ExistingRate(int id, Operation op, decimal rate, DateOnly date, string status)
    {
        var r = new PieceRate { PieceRateId = id, OperationId = op.OperationId, Operation = op, Rate = rate,
            EffectiveDate = date, Status = status };
        _rates.Add(r);
        return r;
    }

    [Fact]
    public async Task PreviewAsync_NoTotalPrice_ShowsConvertedTimeButNoRates()
    {
        var data = (await _sut.PreviewImportAsync(1, Workbook(), null, null, default)).Data!;

        data.Rows.Select(r => r.ConvertedTime).Should().Equal(5m, 5m, 7.98m);   // cột TIỀN trong file không đọc
        data.TotalConvertedTime.Should().Be(17.98m);
        data.Rows.Should().OnlyContain(r => r.Rate == null && r.RateAction == "None" && r.Action == "New");
        data.RateSum.Should().BeNull();
    }

    [Fact]
    public async Task PreviewAsync_WithTotalPrice_SplitsByConvertedTime()
    {
        var data = (await _sut.PreviewImportAsync(1, Workbook(), null, RateDate, default, totalPrice: Total)).Data!;

        data.Rows.Select(r => r.Rate).Should().Equal(500m, 500m, 798m);
        data.RateSum.Should().Be(Total);
        data.RateNewCount.Should().Be(3);
        data.SkillFactors.Select(f => f.Factor).Should().Equal(1m, 1.07m, 1.14m, 1.21m);
        _rates.Should().BeEmpty();   // xem trước không ghi gì
    }

    [Fact]
    public async Task PreviewAsync_AdminChangedFactors_UsesThem()
    {
        SetupQueryable(new List<SystemSetting>
        {
            new() { SettingKey = SettingKeys.OperationSkillFactors, SettingValue = "1=1;3=2" },
        });

        var data = (await _sut.PreviewImportAsync(1, Workbook(), null, null, default)).Data!;

        data.Rows.Select(r => r.ConvertedTime).Should().Equal(5m, 5m, 14m);
    }

    /// <summary>Số trong file "DESERT (làm)": giá tổng 32727, tổng TGQĐ 6154,08, công đoạn TGCT 15 bậc 2.</summary>
    [Fact]
    public void Rate_DesertWorkbookRow_MatchesExcel() =>
        OperationPricing.Rate(32727m, 6154.08m, OperationPricing.ConvertedTime(15m, 1.07m)).Should().Be(85.35m);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100.001)]
    [InlineData(100000000.01)]
    public async Task PreviewAsync_BadTotalPrice_ReturnsValidationError(double total)
    {
        var result = await _sut.PreviewImportAsync(1, Workbook(), null, null, default, totalPrice: (decimal)total);

        result.Kind.Should().Be(ResultKind.Validation);
    }

    [Fact]
    public async Task Import_WithEffectiveDate_CreatesDraftRatesAndLogsThem()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, false, default, totalPrice: Total);

        result.IsSuccess.Should().BeTrue();
        result.Data!.RateCreated.Should().Be(3);
        _rates.Should().HaveCount(3).And.OnlyContain(r => r.Status == PieceRateStatuses.Draft
            && r.EffectiveDate == RateDate && r.SubmittedAt == null);
        _rates.Select(r => r.Rate).Should().Equal(500m, 500m, 798m);
        _rates.Select(r => r.OperationId).Should().BeEquivalentTo(_operations.Select(o => o.OperationId));
        Audit.Received(3).Add(Arg.Is<AuditEntry>(e => e.TableName == nameof(PieceRate) && e.Action == AuditActions.Insert));
        await Notifier.DidNotReceiveWithAnyArgs().NotifyRoleAsync(default!, default!, default);
    }

    [Fact]
    public async Task Import_WithSubmit_CreatesPendingRatesAndNotifiesAdminOnce()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, true, default, totalPrice: Total);

        result.IsSuccess.Should().BeTrue();
        _rates.Should().HaveCount(3).And.OnlyContain(r => r.Status == PieceRateStatuses.PendingApproval && r.SubmittedAt == Now);
        await Notifier.Received(1).NotifyRoleAsync(RoleCodes.Admin, Arg.Any<NotificationMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Import_WithoutEffectiveDate_StillCreatesDraftRatesFromToday()
    {
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total);

        result.Data!.RateCreated.Should().Be(3);
        _rates.Should().OnlyContain(r => r.Status == PieceRateStatuses.Draft);
    }

    [Fact]
    public async Task ImportAsync_DateAlreadyApproved_RejectsWholeImport()
    {
        var op2 = ExistingOp(2, "OP02", "KT nẹp ve");
        ExistingRate(2, op2, 12m, RateDate, PieceRateStatuses.Approved);

        var preview = await _sut.PreviewImportAsync(1, Workbook(), null, RateDate, default, totalPrice: Total);
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, false, default, totalPrice: Total);

        preview.Data!.RateProblem.Should().Be(string.Format(Messages.ProductRateDateApproved, RateDate));
        preview.Data.Rows.Should().OnlyContain(r => r.RateAction == "Skipped");
        result.ErrorCode.Should().Be(ErrorCodes.ProductRateDateApproved);
        _rates.Should().ContainSingle().Which.Rate.Should().Be(12m);   // bản đã duyệt không bị đụng tới
    }

    [Fact]
    public async Task ImportAsync_DraftAndCurrentRates_WritesWholePriceListForTheDate()
    {
        var op1 = ExistingOp(1, "OP01", "KT cơi lót túi sườn");   // Nháp cùng ngày, giá khác → cập nhật
        var op4 = ExistingOp(4, "OP04", "Là dây treo");           // giá hiện hành bằng giá mới: vẫn nằm trong bảng giá mới
        var draft = ExistingRate(1, op1, 10m, RateDate, PieceRateStatuses.Draft);
        ExistingRate(3, op4, 798m, RateDate.AddMonths(-1), PieceRateStatuses.Approved);

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, false, default, totalPrice: Total);

        result.Data!.Should().BeEquivalentTo(new { RateCreated = 2, RateUpdated = 1, RateUnchanged = 0, RateSkipped = 0 });
        draft.Rate.Should().Be(500m);
        _rates.Where(r => r.EffectiveDate == RateDate).Sum(r => r.Rate).Should().Be(Total);
    }

    [Fact]
    public async Task ImportAsync_OtherActiveOperationNotInFile_SharesTheTotalPrice()
    {
        ExistingOp(9, "OP09", "Việc ngoài file");   // TGQĐ 5 → tổng TGQĐ 22,98

        var preview = (await _sut.PreviewImportAsync(1, Workbook(), null, RateDate, default, totalPrice: 2298m)).Data!;
        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, false, default, totalPrice: 2298m);

        preview.OutsideFile.Should().Equal("OP09 Việc ngoài file");
        preview.RateSum.Should().Be(2298m);
        result.Data!.RateCreated.Should().Be(4);
        _rates.Single(r => r.OperationId == 9).Rate.Should().Be(500m);
    }

    [Fact]
    public async Task ImportAsync_SamePriceAsCurrent_KeepsRates()
    {
        foreach (var (id, code, name, rate) in new[] { (1, "OP01", "KT cơi lót túi sườn", 500m), (2, "OP02", "KT nẹp ve", 500m), (4, "OP04", "Là dây treo", 798m) })
            ExistingRate(id, ExistingOp(id, code, name), rate, RateDate.AddMonths(-1), PieceRateStatuses.Approved);

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, true, default, totalPrice: Total);

        result.Data!.Should().BeEquivalentTo(new { RateCreated = 0, RateUpdated = 0, RateUnchanged = 3 });
        _rates.Should().HaveCount(3);
    }

    [Fact]
    public async Task Import_RejectedRateOnSameDate_GoesBackToDraftOrPending()
    {
        var op1 = ExistingOp(1, "OP01", "KT cơi lót túi sườn");
        var rejected = ExistingRate(1, op1, 500m, RateDate, PieceRateStatuses.Rejected);
        rejected.DecisionNote = "Sai giá";

        await _sut.ImportAsync(1, Workbook(), null, FinalStt, RateDate, true, default, totalPrice: Total);

        rejected.Status.Should().Be(PieceRateStatuses.PendingApproval);
        rejected.DecisionNote.Should().BeNull();
    }

    // ---------- Giá trị biên của file (DEV-ALL-50) ----------

    private async Task<OperationImportRowDto> PreviewFirstRow(Action<IXLWorksheet> edit)
    {
        var file = Workbook(wb => edit(wb.Worksheets.First()));
        var result = await _sut.PreviewImportAsync(1, file, null, null, default);
        return result.Data!.Rows.First(r => r.Stt == 1);
    }

    [Theory]
    [InlineData(9999999.99, true)]
    [InlineData(10000000, false)]
    public async Task Preview_StandardTimeBound(double time, bool ok)
    {
        var row = await PreviewFirstRow(ws => ws.Cell(7, 4).Value = time);

        (row.Action != "Error").Should().Be(ok);
    }

    [Fact]
    public async Task Preview_TinyStandardTimeRoundingToZero_IsAMissingTimeError()
    {
        var row = await PreviewFirstRow(ws => ws.Cell(7, 4).Value = 0.001);

        row.Error.Should().Be(Messages.OperationImportTimeMissing);
    }

    [Fact]
    public async Task Preview_ProductDiscontinued_IsRejected()
    {
        _products[0].Status = RecordStatus.Discontinued;

        var result = await _sut.PreviewImportAsync(1, Workbook(), null, null, default);

        result.ErrorCode.Should().Be(ErrorCodes.ProductNotActive);
    }

    [Fact]
    public async Task Import_FinalStepOnDiscontinuedOperation_IsRejected()
    {
        _operations.Add(new Operation { OperationId = 1, ProductId = 1, OperationCode = "OP01", OperationName = "KT", StationSequence = 1,
            Status = OperationStatuses.Discontinued, TeamType = TeamTypes.Sewing });

        var result = await _sut.ImportAsync(1, Workbook(), null, 1, null, false, default, totalPrice: Total);

        result.ErrorCode.Should().Be(ErrorCodes.OperationNotActive);
    }

    // ========== Chế độ thay thế ==========

    private void ExistingOperationsForReplace()
    {
        Operation Op(int id, string code, string team = TeamTypes.Sewing) => new()
        {
            OperationId = id, ProductId = 1, OperationCode = code, OperationName = "Việc " + code, StationSequence = (short)id,
            TeamType = team, Status = OperationStatuses.Active, SkillLevel = 1, StandardTimeSec = 5,
        };
        _operations.AddRange([Op(1, "OP01"), Op(9, "OP09"), Op(10, "OP10"), Op(20, "CUT01", TeamTypes.Cutting)]);
        // OP10 đã được dùng (có sản lượng ghi nhận): không được xóa hay sửa
        SetupQueryable(new List<WorkAllocation>());
        SetupQueryable(new List<OperationAssignment>());
        SetupQueryable(new List<DefectRecord>());
        SetupQueryable(new List<OutputRecord> { new() { OperationId = 10 } });
        SetupQueryable(new List<OperationComponent>());
    }

    [Fact]
    public async Task Import_Replace_DeletesUnusedSewingOperationsNotInFile_KeepsUsedOnes()
    {
        ExistingOperationsForReplace();

        var preview = (await _sut.PreviewImportAsync(1, Workbook(), null, null, default, replace: true)).Data!;
        preview.RemoveCount.Should().Be(1);
        preview.Removed.Should().Equal("OP09 Việc OP09");
        preview.Blocked.Should().Equal("OP10 Việc OP10");

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, replace: true, totalPrice: Total);

        result.IsSuccess.Should().BeTrue(result.Message);
        result.Data!.Removed.Should().Be(1);
        Repo<Operation>().Received(1).Remove(Arg.Is<Operation>(o => o.OperationCode == "OP09"));
        Repo<Operation>().DidNotReceive().Remove(Arg.Is<Operation>(o => o.OperationCode != "OP09"));
        _operations.Single(o => o.OperationCode == "OP10").Status.Should().Be(OperationStatuses.Active);    // đã dùng: giữ nguyên
        _operations.Single(o => o.OperationCode == "OP09").Status.Should().Be(OperationStatuses.Active);    // bị xóa chứ không đổi trạng thái
        result.Message.Should().Contain("Đã xóa 1");
    }

    [Fact]
    public async Task Import_WithoutReplace_NeverRemoves()
    {
        ExistingOperationsForReplace();

        var result = await _sut.ImportAsync(1, Workbook(), null, FinalStt, null, false, default, totalPrice: Total);

        result.Data!.Removed.Should().Be(0);
        Repo<Operation>().DidNotReceive().Remove(Arg.Any<Operation>());
    }
}
