using System.Diagnostics;

namespace System.Tests;

/// <summary>
/// Chạy lệnh SQL lên DB test cục bộ để dựng điều kiện mà API công khai không dựng được (lùi thời điểm tạo phiếu, cho hai đơn cùng chạy trong một tổ…).
/// Chỉ bật khi đặt ST_LOCAL_DB (tên DB trên SQL Server local); trên server chung biến này trống nên các ca đó vẫn được bỏ qua (N/A).
/// </summary>
public static class LocalDb
{
    public static string? Name => Environment.GetEnvironmentVariable("ST_LOCAL_DB") is { Length: > 0 } n ? n : null;
    public static bool Enabled => Name is not null;

    public static string Query(string sql)
    {
        if (Name is null) throw new InvalidOperationException("Chưa đặt ST_LOCAL_DB.");
        var psi = new ProcessStartInfo("sqlcmd") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in new[] { "-S", "localhost", "-C", "-b", "-h", "-1", "-W", "-d", Name, "-Q", "SET NOCOUNT ON; " + sql }) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        var error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"sqlcmd lỗi: {output} {error}");
        return output.Trim();
    }
}
