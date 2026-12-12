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

/// <summary>Đơn hàng: đơn giá vượt trần chỉ cảnh báo; tổng % mua NVL + % trả công phải nhỏ hơn 100.</summary>
public class OrderLimitsTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly List<SystemSetting> _settings = [];

    public OrderLimitsTests()
    {
        var repo = Substitute.For<IGenericRepository<SystemSetting>>();
        repo.Query().Returns(_ => _settings.AsTestAsyncQueryable());
        _uow.Repository<SystemSetting>().Returns(repo);
    }

    [Fact]
    public async Task Unit_price_above_the_limit_is_not_blocked_but_quantity_still_is()
    {
        _settings.Add(new SystemSetting { SettingKey = SettingKeys.OrderMaxUnitPrice, SettingValue = "100000" });
        _settings.Add(new SystemSetting { SettingKey = SettingKeys.OrderMaxQtyPerSize, SettingValue = "500" });

        (await OrderLimits.CheckAsync(_uow, [new OrderLineInput(null, 1, "Đỏ", "S", 500, 450_000m)], [], default))
            .Should().BeNull();
        (await OrderLimits.CheckAsync(_uow, [new OrderLineInput(null, 1, "Đỏ", "S", 501, 1000m)], [], default))
            .Should().NotBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public async Task Unconfigured_limits_show_the_system_ceiling(string? stored)
    {
        if (stored is not null)
        {
            _settings.Add(new SystemSetting { SettingKey = SettingKeys.OrderMaxUnitPrice, SettingValue = stored });
            _settings.Add(new SystemSetting { SettingKey = SettingKeys.OrderMaxQtyPerSize, SettingValue = stored });
        }

        (await OrderLimits.LoadAsync(_uow, default)).Should()
            .Be(new OrderLimitsDto(OrderInputCeiling.MaxQtyPerSize, OrderInputCeiling.MaxUnitPrice));
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(OrderInputCeiling.MaxQtyPerSize + 1, 1000)]
    [InlineData(10, 0)]
    [InlineData(10, 100_000_001)]
    public async Task Limit_must_be_positive_and_within_the_system_ceiling(int qty, int price)
    {
        var service = new OrderLimitService(_uow, Substitute.For<IAuditLogService>(), Substitute.For<IClock>());

        var result = await service.UpdateAsync(new OrderLimitsDto(qty, price), default);

        result.IsSuccess.Should().BeFalse();
        await _uow.DidNotReceive().SaveChangesAsync();
    }

    [Theory]
    [InlineData(10, 89.99, true)]
    [InlineData(10, 90, false)]
    [InlineData(10, 100, false)]
    public void Material_plus_labor_percent_must_be_below_100(double material, double labor, bool allowed)
    {
        var dto = new CreateOrderDto("DH-1", 1, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), "Hà Nội", null,
            [new OrderLineInput(null, 1, "Đỏ", "S", 10, 1000m)],
            MaterialBudgetPercent: (decimal)material, LaborBudgetPercent: (decimal)labor);

        var errors = new CreateOrderDtoValidator().Validate(dto).Errors.Select(e => e.ErrorMessage);

        errors.Contains(Messages.OrderBudgetTotalInvalid).Should().Be(!allowed);
    }
}
