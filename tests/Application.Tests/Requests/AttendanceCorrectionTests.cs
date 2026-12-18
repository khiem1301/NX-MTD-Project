using FluentAssertions;
using NSubstitute;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Application.Tests;

/// <summary>DEV-ALL-249: nội dung đơn Chấm công bù (mã nhân viên, giờ vào / ra chung) và kiểm đơn khi tổ trưởng tạo / sửa.</summary>
public class AttendanceCorrectionTests
{
    private static readonly DateOnly Today = new(2026, 12, 19);
    private const int TeamId = 5;

    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly List<Employee> _employees = [];

    public AttendanceCorrectionTests()
    {
        _clock.Today.Returns(Today);
        _user.TeamId.Returns(TeamId);
        var repo = Substitute.For<IGenericRepository<Employee>>();
        repo.Query().Returns(_ => _employees.AsTestAsyncQueryable());
        _uow.Repository<Employee>().Returns(repo);
        Add("CN001");
        Add("CN002");
    }

    private void Add(string code, int? teamId = TeamId, string status = RecordStatus.Active) =>
        _employees.Add(new Employee { EmployeeId = _employees.Count + 1, EmployeeCode = code, TeamId = teamId, Status = status });

    private AttendanceCorrectionRequestHandler Handler() => new(_uow, _user, _clock);

    private static string Content(string codes = "CN001, CN002", string? checkIn = "07:30", string? checkOut = "16:30") =>
        string.Join('\n', new[]
        {
            $"Nhân viên: {codes}",
            checkIn is null ? null : $"Giờ vào: {checkIn}",
            checkOut is null ? null : $"Giờ ra: {checkOut}",
            "Ghi chú: Quên quẹt thẻ",
        }.Where(l => l is not null));

    private static RequestDraft Draft(string? content, DateOnly? date = null, int lines = 0) =>
        new(RequestTypes.AttendanceCorrection, null, null, null, null, null, null, date ?? Today.AddDays(-1), "Chấm công bù", content,
            Enumerable.Range(0, lines).Select(_ => new RequestLineInput(null, null, null, "x", 1m)).ToList(), null);

    // ---------- AttendanceCorrectionContent ----------

    [Fact]
    public void TryParse_ReadsCodesTimesAndNote()
    {
        var parsed = AttendanceCorrectionContent.TryParse(Content("CN001, cn002;CN003"));

        parsed.Should().NotBeNull();
        parsed!.EmployeeCodes.Should().Equal("CN001", "cn002", "CN003");
        parsed.CheckIn.Should().Be(new TimeOnly(7, 30));
        parsed.CheckOut.Should().Be(new TimeOnly(16, 30));
        parsed.Note.Should().Be("Quên quẹt thẻ");
    }

    [Fact]
    public void TryParse_DuplicateCodes_AreKeptOnce()
    {
        AttendanceCorrectionContent.TryParse(Content("CN001, cn001, CN002"))!.EmployeeCodes.Should().Equal("CN001", "CN002");
    }

    [Fact]
    public void TryParse_NoteSpansLines_KeepsAllOfThem()
    {
        var parsed = AttendanceCorrectionContent.TryParse("Nhân viên: CN001\r\nGiờ vào: 07:30\r\nGhi chú: dòng 1\r\ndòng 2");

        parsed!.Note.Should().Be("dòng 1\ndòng 2");
        parsed.CheckOut.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Quên quẹt thẻ ngày 18")]
    public void TryParse_FreeText_ReturnsNull(string? content)
    {
        AttendanceCorrectionContent.TryParse(content).Should().BeNull();
    }

    [Fact]
    public void Build_ThenParse_RoundTrips()
    {
        var content = new AttendanceCorrectionContent(["CN001", "CN002"], new TimeOnly(7, 30), null, "Máy lỗi");

        var parsed = AttendanceCorrectionContent.TryParse(content.Build());

        parsed.Should().BeEquivalentTo(content);
    }

    // ---------- AttendanceCorrectionRequestHandler ----------

    [Fact]
    public async Task Validate_ValidContent_Succeeds()
    {
        var result = await Handler().ValidateAsync(Draft(Content()), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_FreeTextContent_IsAccepted()
    {
        var result = await Handler().ValidateAsync(Draft("Quên quẹt thẻ"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_WithLines_IsRejected()
    {
        var result = await Handler().ValidateAsync(Draft(Content(), lines: 1), CancellationToken.None);

        result.ErrorCode.Should().Be(ErrorCodes.RequestLinesInvalid);
        result.Message.Should().Be(Messages.AttendanceCorrectionNoLines);
    }

    [Fact]
    public async Task Validate_FutureDate_IsRejected()
    {
        var result = await Handler().ValidateAsync(Draft(Content(), Today.AddDays(1)), CancellationToken.None);

        result.Kind.Should().Be(ResultKind.Validation);
        result.Message.Should().Be(Messages.AttendanceCorrectionDateInvalid);
    }

    [Fact]
    public async Task Validate_TodayIsAllowed()
    {
        var result = await Handler().ValidateAsync(Draft(Content(), Today), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_NoTargetDate_IsRejected()
    {
        var draft = Draft(Content()) with { TargetDate = null };

        var result = await Handler().ValidateAsync(draft, CancellationToken.None);

        result.Message.Should().Be(Messages.AttendanceCorrectionDateInvalid);
    }

    [Fact]
    public async Task Validate_EmptyEmployeeList_IsRejected()
    {
        var result = await Handler().ValidateAsync(Draft("Nhân viên:\nGiờ vào: 07:30"), CancellationToken.None);

        result.Message.Should().Be(Messages.AttendanceCorrectionNoEmployee);
    }

    [Fact]
    public async Task Validate_TooManyEmployees_IsRejected()
    {
        var codes = string.Join(", ", Enumerable.Range(1, AttendanceCorrectionContent.MaxEmployees + 1).Select(i => $"CN{i:D3}"));

        var result = await Handler().ValidateAsync(Draft(Content(codes)), CancellationToken.None);

        result.Message.Should().Be(string.Format(Messages.AttendanceCorrectionTooMany, AttendanceCorrectionContent.MaxEmployees));
    }

    [Fact]
    public async Task Validate_NoTimes_IsRejected()
    {
        var result = await Handler().ValidateAsync(Draft(Content(checkIn: null, checkOut: null)), CancellationToken.None);

        result.Message.Should().Be(Messages.AttendanceAdjustmentNoTime);
    }

    [Fact]
    public async Task Validate_OnlyOneTime_IsAllowed()
    {
        var result = await Handler().ValidateAsync(Draft(Content(checkOut: null)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_CheckOutNotAfterCheckIn_IsRejected()
    {
        var result = await Handler().ValidateAsync(Draft(Content(checkIn: "16:30", checkOut: "07:30")), CancellationToken.None);

        result.Message.Should().Be(Messages.AttendanceCorrectionTimeOrder);
    }

    [Fact]
    public async Task Validate_UnknownCode_IsRejectedAndNamed()
    {
        var result = await Handler().ValidateAsync(Draft(Content("CN001, CN999")), CancellationToken.None);

        result.Kind.Should().Be(ResultKind.Validation);
        result.Message.Should().Contain("CN999").And.NotContain("CN001");
    }

    [Fact]
    public async Task Validate_EmployeeOfAnotherTeam_IsRejected()
    {
        Add("CN003", teamId: TeamId + 1);

        var result = await Handler().ValidateAsync(Draft(Content("CN001, CN003")), CancellationToken.None);

        result.Message.Should().Contain("CN003");
    }

    [Fact]
    public async Task Validate_ResignedEmployee_IsRejected()
    {
        Add("CN004", status: RecordStatus.Resigned);

        var result = await Handler().ValidateAsync(Draft(Content("CN004")), CancellationToken.None);

        result.Message.Should().Contain("CN004");
    }

    [Fact]
    public void Policy_TeamLeaderCreatesAndAccountantHandles()
    {
        var policy = RequestTypePolicies.All[RequestTypes.AttendanceCorrection];

        policy.HandlerRole.Should().Be(Roles.Accountant);
        policy.CanCreate(Roles.TeamLeader, TeamTypes.Sewing).Should().BeTrue();
        policy.CanCreate(Roles.Accountant, null).Should().BeFalse();
        Handler().AllowManualComplete.Should().BeTrue();
    }
}
