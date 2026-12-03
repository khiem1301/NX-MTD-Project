using FluentAssertions;
using NSubstitute;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Services;
using NX_MTD.Application.Validators;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Application.Tests;

/// <summary>DEV-ALL-213: Admin cấu hình hệ số TGQĐ theo bậc.</summary>
public class SkillFactorServiceTests : ProductionTestBase
{
    private readonly List<SystemSetting> _settings = [];
    private readonly SkillFactorService _sut;

    public SkillFactorServiceTests()
    {
        SetupQueryable(_settings);
        Repo<SystemSetting>().When(r => r.AddAsync(Arg.Any<SystemSetting>())).Do(c => _settings.Add(c.Arg<SystemSetting>()));
        _sut = new SkillFactorService(Uow, Audit, Clock);
    }

    [Fact]
    public async Task GetAsync_NotConfigured_ReturnsWorkbookFactors()
    {
        var result = await _sut.GetAsync(default);

        result.Data!.Factors.Should().Equal(new SkillFactorDto(1, 1m), new SkillFactorDto(2, 1.07m),
            new SkillFactorDto(3, 1.14m), new SkillFactorDto(4, 1.21m));
    }

    [Fact]
    public async Task UpdateAsync_NewFactors_SavesInvariantTextAndLogs()
    {
        var result = await _sut.UpdateAsync(new SkillFactorsDto([new(2, 1.28m), new(1, 1m)]), default);

        result.IsSuccess.Should().BeTrue();
        _settings.Single().SettingKey.Should().Be(SettingKeys.OperationSkillFactors);
        _settings.Single().SettingValue.Should().Be("1=1;2=1.28");
        (await _sut.GetAsync(default)).Data!.Factors.Select(f => f.SkillLevel).Should().Equal((byte)1, (byte)2);
        Audit.Received(1).Add(Arg.Any<NX_MTD.Application.Interfaces.AuditEntry>());
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(10.5, false)]
    [InlineData(1.00001, false)]
    [InlineData(10.0, true)]
    [InlineData(1.07, true)]
    public void Validate_FactorBounds(double factor, bool valid)
    {
        var result = new SkillFactorsDtoValidator().Validate(new SkillFactorsDto([new(1, (decimal)factor)]));

        result.IsValid.Should().Be(valid);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3 }, true)]
    [InlineData(new[] { 3, 1, 2 }, true)]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, true)]
    [InlineData(new[] { 1, 3 }, false)]                                   // hở số
    [InlineData(new[] { 2, 3 }, false)]                                   // không bắt đầu từ 1
    [InlineData(new[] { 0, 1 }, false)]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, false)]          // quá bậc cao nhất
    public void Validate_LevelsMustBeSequentialFromOne(int[] levels, bool valid)
    {
        var factors = levels.Select(l => new SkillFactorDto((byte)l, 1m)).ToList();

        new SkillFactorsDtoValidator().Validate(new SkillFactorsDto(factors)).IsValid.Should().Be(valid);
    }

    [Fact]
    public void Validate_EmptyOrDuplicateLevels_Invalid()
    {
        var validator = new SkillFactorsDtoValidator();

        validator.Validate(new SkillFactorsDto([])).IsValid.Should().BeFalse();
        validator.Validate(new SkillFactorsDto([new(1, 1m), new(1, 1.1m)])).IsValid.Should().BeFalse();
    }
}
