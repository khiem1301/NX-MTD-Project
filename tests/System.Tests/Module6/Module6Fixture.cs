namespace System.Tests.Module6;

/// <summary>Mồi dùng chung cho Module 6 (kho NVL): khách, mã hàng, NVL và một đơn đang chạy.</summary>
public sealed class Module6Fixture : SeedFixture
{
    public SeedKit.Order Order { get; private set; } = null!;

    protected override async Task SeedAsync()
    {
        await SeedKit.EnsureBasicsAsync();
        Order = await SeedKit.NewOrderAsync(start: true);
    }
}
