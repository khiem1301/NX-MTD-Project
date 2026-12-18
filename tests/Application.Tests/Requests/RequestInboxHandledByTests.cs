using FluentAssertions;
using NSubstitute;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Domain.Constants;

namespace Application.Tests;

/// <summary>DEV-ALL-252: Admin lọc hộp đơn thành "đơn Admin xử lý" và "đơn do vai trò khác xử lý".</summary>
public class RequestInboxHandledByTests
{
    private readonly IRequestRepository _requests = Substitute.For<IRequestRepository>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private RequestListFilter? _seen;

    public RequestInboxHandledByTests()
    {
        _requests.ListAsync(Arg.Any<RequestListFilter>(), Arg.Any<CancellationToken>()).Returns(ci =>
        {
            _seen = ci.Arg<RequestListFilter>();
            return new PagedResult<RequestListItemDto>(Array.Empty<RequestListItemDto>(), 1, 20, 0);
        });
    }

    private RequestQueryService Service(string role)
    {
        _user.Role.Returns(role);
        return new RequestQueryService(_requests, _user, Substitute.For<IAuditLogService>(),
            Substitute.For<ISystemSettingReader>(), new RequestAccess(_user), new RequestTypeHandlers([]));
    }

    [Fact]
    public async Task Admin_NoFilter_SeesEverything()
    {
        var result = await Service(Roles.Admin).ListInboxAsync(new RequestQuery(), default);

        result.IsSuccess.Should().BeTrue();
        _seen!.RequestTypes.Should().BeNull();
        _seen.ExcludeHandled.Should().BeNull();
    }

    [Fact]
    public async Task Admin_Me_OnlyTypesAdminHandles()
    {
        var result = await Service(Roles.Admin).ListInboxAsync(new RequestQuery { HandledBy = "Me" }, default);

        result.IsSuccess.Should().BeTrue();
        _seen!.ExcludeHandled.Should().BeNull();
        var handled = new RequestAccess(_user).HandledTypes();
        handled.Should().NotBeEmpty();
        _seen.RequestTypes.Should().BeEquivalentTo(handled);
    }

    [Fact]
    public async Task Admin_Others_ExcludesWhatAdminHandles()
    {
        var result = await Service(Roles.Admin).ListInboxAsync(new RequestQuery { HandledBy = "others" }, default);

        result.IsSuccess.Should().BeTrue();
        _seen!.RequestTypes.Should().BeNull();
        _seen.ExcludeHandled.Should().NotBeNull();
        _seen.ExcludeHandled!.Types.Should().BeEquivalentTo(new RequestAccess(_user).HandledTypes());
        _seen.ExcludeHandled.OtherRoleCodes.Should().Contain(RoleCodes.Manager);
    }

    [Fact]
    public async Task Admin_Others_KeepsTypeFilter()
    {
        await Service(Roles.Admin).ListInboxAsync(new RequestQuery { HandledBy = "Others", RequestType = "Other" }, default);

        _seen!.RequestTypes.Should().BeEquivalentTo(new[] { RequestTypes.Other });
        _seen.ExcludeHandled.Should().NotBeNull();
    }

    [Fact]
    public async Task Admin_UnknownHandledBy_IsBadRequest()
    {
        var result = await Service(Roles.Admin).ListInboxAsync(new RequestQuery { HandledBy = "Everyone" }, default);

        result.IsSuccess.Should().BeFalse();
        await _requests.DidNotReceive().ListAsync(Arg.Any<RequestListFilter>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Accountant_IgnoresHandledBy_StillOnlyOwnTypes()
    {
        await Service(Roles.Accountant).ListInboxAsync(new RequestQuery { HandledBy = "Others" }, default);

        _seen!.ExcludeHandled.Should().BeNull();
        _seen.RequestTypes.Should().BeEquivalentTo(new RequestAccess(_user).HandledTypes());
    }
}
