using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

public sealed class RequestQueryService : IRequestQueryService
{
    private const int DefaultMaxPhotos = 5;

    private readonly IRequestRepository _requests;
    private readonly ICurrentUser _user;
    private readonly IAuditLogService _audit;
    private readonly ISystemSettingReader _settings;
    private readonly RequestAccess _access;
    private readonly RequestTypeHandlers _handlers;

    public RequestQueryService(IRequestRepository requests, ICurrentUser user, IAuditLogService audit,
        ISystemSettingReader settings, RequestAccess access, RequestTypeHandlers handlers)
    {
        _requests = requests; _user = user; _audit = audit; _settings = settings; _access = access; _handlers = handlers;
    }

    public IReadOnlyList<RequestTypeOptionDto> GetCreatableTypes() =>
        _access.CreatableTypes()
            .Select(p => new RequestTypeOptionDto(CodeText.ToPascal(p.RequestType), p.Label, p.NeedsApproval, p.HandlerRole,
                p.HandlerChosenOnCreate ? _access.ChoosableHandlerRoles() : null))
            .ToList();

    public async Task<Result<PagedResult<RequestListItemDto>>> ListMineAsync(RequestQuery query, CancellationToken ct)
    {
        var filter = BuildFilter(query, null, out var invalid);
        if (invalid is not null) return Fail.As<PagedResult<RequestListItemDto>>(invalid);

        if (Roles.IsTeamRole(_user.Role))
        {
            if (_user.TeamId is not int teamId)
                return Result<PagedResult<RequestListItemDto>>.Success(
                    new PagedResult<RequestListItemDto>(Array.Empty<RequestListItemDto>(), query.SafePage, query.SafePageSize, 0));
            filter = filter with { CreatedByTeamId = teamId };
        }
        else
        {
            filter = filter with { CreatedBy = _user.EmployeeId };
        }
        return Result<PagedResult<RequestListItemDto>>.Success(await _requests.ListAsync(filter, ct));
    }

    public async Task<Result<PagedResult<RequestListItemDto>>> ListInboxAsync(RequestQuery query, CancellationToken ct)
    {
        var handled = _access.HandledTypes();
        var filter = BuildFilter(query, RequestStatuses.Open, out var invalid);
        if (invalid is not null) return Fail.As<PagedResult<RequestListItemDto>>(invalid);

        // Admin xem mọi đơn (không lọc theo loại mình xử lý); nút duyệt / từ chối vẫn chỉ hiện ở đơn Admin được xử lý.
        // Có thể lọc riêng đơn Admin xử lý (Me) hoặc đơn do vai trò khác xử lý (Others) — DEV-ALL-252.
        if (_access.CanViewAll)
        {
            var scope = ParseHandledBy(query.HandledBy);
            if (scope == HandledScope.Invalid) return Fail.As<PagedResult<RequestListItemDto>>(BadFilter(nameof(query.HandledBy)));
            if (scope == HandledScope.Others)
                return Result<PagedResult<RequestListItemDto>>.Success(await _requests.ListAsync(
                    filter with { ExcludeHandled = new HandledSet(handled, _access.HandledRoleCodes(), _access.HandledTeamId()) }, ct));
            if (scope != HandledScope.Me)
                return Result<PagedResult<RequestListItemDto>>.Success(await _requests.ListAsync(filter, ct));
        }

        var types = filter.RequestTypes is null ? handled : handled.Intersect(filter.RequestTypes).ToList();
        var withOther = filter.RequestTypes is null || filter.RequestTypes.Contains(RequestTypes.Other);
        return Result<PagedResult<RequestListItemDto>>.Success(await _requests.ListAsync(filter with
        {
            RequestTypes = types,
            OtherHandlerRoleCodes = withOther ? _access.HandledRoleCodes() : null,
            OtherHandlerTeamId = withOther ? _access.HandledTeamId() : null,
        }, ct));
    }

    public async Task<Result<RequestDetailDto>> GetDetailAsync(int requestId, CancellationToken ct)
    {
        var detail = await _requests.GetDetailAsync(requestId, ct);
        if (detail is null) return Fail.NotFound<RequestDetailDto>();

        var type = CodeText.ToCode(detail.RequestType);
        var chosen = new ChosenHandler(detail.HandlerRole is null ? null : Roles.ToRoleCode(detail.HandlerRole), detail.HandlerTeamId);
        if (!_access.CanView(type, detail.CreatedBy, detail.CreatedByTeamId, chosen)) return Fail.NotFound<RequestDetailDto>();

        var history = await _audit.GetHistoryAsync(nameof(Request), requestId, ct);
        var permissions = _access.PermissionsFor(type, CodeText.ToCode(detail.Status), detail.CreatedBy,
            detail.CreatedByTeamId, _handlers.For(type).AllowManualComplete, chosen);
        var maxPhotos = await _settings.GetIntAsync(SettingKeys.RequestMaxPhotos, DefaultMaxPhotos, ct);
        return Result<RequestDetailDto>.Success(detail with { History = history, Permissions = permissions, MaxPhotos = maxPhotos });
    }

    private enum HandledScope { All, Me, Others, Invalid }

    private static HandledScope ParseHandledBy(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return HandledScope.All;
        if (string.Equals(value.Trim(), RequestHandledBy.Me, StringComparison.OrdinalIgnoreCase)) return HandledScope.Me;
        if (string.Equals(value.Trim(), RequestHandledBy.Others, StringComparison.OrdinalIgnoreCase)) return HandledScope.Others;
        return HandledScope.Invalid;
    }

    /// <summary>Giá trị Status xin tất cả trạng thái (không lọc).</summary>
    public const string AllStatuses = "All";

    /// <summary>Đổi RequestType / Status PascalCase sang mã DB; giá trị lạ → 400. defaultStatuses dùng khi không truyền Status.</summary>
    private static RequestListFilter BuildFilter(RequestQuery q, IReadOnlySet<string>? defaultStatuses, out Result? invalid)
    {
        invalid = null;
        IReadOnlyCollection<string>? types = null;
        IReadOnlyCollection<string>? statuses = defaultStatuses;

        if (!string.IsNullOrWhiteSpace(q.RequestType))
        {
            var code = CodeText.ToCode(q.RequestType);
            if (!RequestTypes.All.Contains(code)) invalid = BadFilter("requestType");
            types = new[] { code };
        }
        if (string.Equals(q.Status?.Trim(), AllStatuses, StringComparison.OrdinalIgnoreCase))
            statuses = null;   // "Tất cả": bỏ lọc trạng thái (mặc định hộp đơn chỉ hiện đơn đang mở)
        else if (!string.IsNullOrWhiteSpace(q.Status))
        {
            var code = CodeText.ToCode(q.Status);
            if (!RequestTypePolicies.StatusLabels.ContainsKey(code)) invalid = BadFilter("status");
            statuses = new[] { code };
        }
        return new RequestListFilter(q, null, null, types, statuses);
    }

    private static Result BadFilter(string field) => Result.Failure(ErrorCodes.CommonValidation, "Dữ liệu không hợp lệ.",
        ResultKind.Validation, new Dictionary<string, string[]> { [field] = new[] { "Giá trị không hợp lệ." } });
}
