namespace System.Tests;

/// <summary>
/// Dữ liệu mồi dùng chung cho cả một file test: xUnit tạo một lần trước ca đầu và hủy sau ca cuối.
/// Dùng: <c>class ModuleNTests : BaseSystemTest, IClassFixture&lt;ModuleNFixture&gt;</c> rồi nhận fixture qua constructor.
/// Chỉ để ở đây dữ liệu các ca ĐỌC; ca nào làm đổi trạng thái bản ghi thì tự tạo bản ghi riêng.
/// </summary>
public abstract class SeedFixture : IAsyncLifetime
{
    protected abstract Task SeedAsync();
    protected virtual Task CleanupAsync() => Task.CompletedTask;

    // Lỗi mồi được giữ lại để mỗi ca báo đúng nguyên nhân thay vì NullReference
    private Exception? _error;

    public async Task InitializeAsync()
    {
        try { await SeedAsync(); }
        catch (Exception e) { _error = e; }
    }

    public Task DisposeAsync() => CleanupAsync();

    /// <summary>Gọi trong constructor của lớp test.</summary>
    public void EnsureSeeded()
    {
        if (_error is not null) throw new InvalidOperationException("Dữ liệu mồi cấp lớp lỗi: " + _error.Message, _error);
    }
}
