using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Integration.Tests.Batch2;
using Integration.Tests.Seed;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;

namespace Integration.Tests.Infrastructure;

public sealed record ItSnap(DbSnapshot Counts, Dictionary<string, string> Tables);

public static class ItSql
{
    public static readonly string[] Leaks = ["UQ_", "UX_", "FK_", "CK_", "trg_", "usp_", "SqlException", "StackTrace", "   at "];

    /// <summary>SHA-256 toàn bộ nội dung từng bảng (mọi cột, gồm RowVer).</summary>
    public static async Task<Dictionary<string, string>> HashAsync(NxMtdDbContext db, IEnumerable<string> tables)
    {
        var map = new Dictionary<string, string>();
        foreach (var t in tables)
        {
            var sql = $"SELECT ISNULL(CONVERT(varchar(64), HASHBYTES('SHA2_256', (SELECT * FROM dbo.[{t}] ORDER BY 1 FOR JSON PATH, INCLUDE_NULL_VALUES)), 2), '-') AS Value";
            map[t] = (await db.Database.SqlQueryRaw<string>(sql).ToListAsync())[0];
        }

        return map;
    }

    public static string Alias(string who) => who switch
    {
        "adm" => "admin01", "mgr" => "mgr01", "acc" => "acc01", "wk" => "wh01", "tl_s" => "tl01", "tl_c" => "tl02", "wkr" => "wk01", _ => who,
    };

    public static void Graceful(Api r, params int[] codes)
    {
        r.ShouldNotBeServerError();
        if (codes.Length > 0) r.Code.Should().BeOneOf(codes, r.ToString());
        r.Body.Should().NotContainAny(Leaks);
    }
}

/// <summary>Nền chung IT_B8–B12: S0 + danh mục B2, chạy trong ambient transaction (Rollback sau mỗi ca).</summary>
public abstract class ItTestBase : B2TestBase
{
    protected static readonly DateOnly T = FixedClock.Default.Today;
    protected TestDataSeeder Seeder { get; private set; } = null!;
    protected Dictionary<string, Account> Extra { get; } = new(StringComparer.OrdinalIgnoreCase);

    protected ItTestBase(ITestOutputHelper output) : base(output) { }

    /// <summary>Các bảng phải giữ nguyên nội dung khi ca kỳ vọng "DB không đổi".</summary>
    protected abstract string[] SnapTables { get; }

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        Seeder = seeder;
    }

    protected override Account? ResolveExtraAccount(string key) =>
        Extra.TryGetValue(key, out var a) ? a
        : ItSql.Alias(key) is var u && u != key ? S0.AllAccounts.First(x => x.Username == u) : null;

    protected async Task<Api> Call(string who, HttpMethod method, string url, object? body = null)
    {
        var (res, json) = await SendAsAsync(who, method, url, body);
        return new Api { Status = res.StatusCode, Body = await res.Content.ReadAsStringAsync(), Root = json ?? default, IsJson = json is not null };
    }

    protected Task<Api> Get(string who, string url) => Call(who, HttpMethod.Get, url);
    protected Task<Api> Post(string who, string url, object? body = null) => Call(who, HttpMethod.Post, url, body);
    protected Task<Api> Put(string who, string url, object? body = null) => Call(who, HttpMethod.Put, url, body);
    protected Task<Api> Del(string who, string url) => Call(who, HttpMethod.Delete, url);

    protected async Task<T> Q<T>(Func<NxMtdDbContext, Task<T>> query)
    {
        await using var db = NewDb();
        return await query(db);
    }

    protected async Task<ItSnap> Snap()
    {
        var counts = await CaptureDbSnapshotAsync();
        return new ItSnap(counts, await Q(db => ItSql.HashAsync(db, SnapTables)));
    }

    protected async Task Same(ItSnap before)
    {
        await before.Counts.AssertUnchangedAsync();
        var after = await Q(db => ItSql.HashAsync(db, SnapTables));
        after.Where(kv => before.Tables[kv.Key] != kv.Value).Select(kv => kv.Key).Should().BeEmpty("[DB] không được thay đổi");
    }

    /// <summary>Request phải bị từ chối bằng một trong <paramref name="codes"/> (không 5xx, không lộ constraint) và DB không đổi.</summary>
    protected async Task<Api> Deny(string who, HttpMethod m, string url, object? body, params int[] codes)
    {
        var before = await Snap();
        var r = await Call(who, m, url, body);
        ItSql.Graceful(r, codes);
        await Same(before);
        return r;
    }

    /// <summary>Kỳ vọng dạng "400" hoặc "409:COMMON_DUPLICATE": thỏa một trong các phương án, không 5xx, không lộ constraint.</summary>
    protected static void Expect(Api r, params string[] oneOf)
    {
        ItSql.Graceful(r);
        if (!oneOf.Any(o => o.Split(':') is var p && int.Parse(p[0]) == r.Code && (p.Length == 1 || p[1] == r.ErrorCode)))
            Assert.Fail($"Thực tế {r.Code} {r.ErrorCode} \"{r.Message}\"; kỳ vọng {string.Join(" | ", oneOf)}");
    }

    /// <summary><see cref="Expect"/> + DB không đổi.</summary>
    protected async Task<Api> Reject(string who, HttpMethod m, string url, object? body, params string[] oneOf)
    {
        var before = await Snap();
        var r = await Call(who, m, url, body);
        Expect(r, oneOf);
        await Same(before);
        return r;
    }

    /// <summary>401/403 đúng mã, không lộ dữ liệu, DB không đổi.</summary>
    protected async Task Rbac(string who, HttpMethod m, string url, object? body, int code)
    {
        var before = await Snap();
        var (res, _) = await SendAsAsync(who, m, url, body);
        await AssertErrorAsync(res, code);
        await Same(before);
    }

    /// <summary>GET thành công và DB không đổi.</summary>
    protected async Task<Api> Read(string who, string url)
    {
        var before = await Snap();
        var r = await Get(who, url);
        Ok(r);
        await Same(before);
        return r;
    }

    protected static Api Ok(Api r)
    {
        r.Code.Should().Be(200, r.ToString());
        B1Json.Bool(r.Root, "success").Should().BeTrue(r.ToString());
        return r;
    }

    protected static string Str(int n) => new('x', n);
    protected static int? JInt(JsonElement e, string n) => B1Json.Int(e, n);
    protected static decimal? JDec(JsonElement e, string n) => B1Json.Dec(e, n);
    protected static string? JStr(JsonElement e, string n) => B1Json.Str(e, n);

    /// <summary>data là id (số) hoặc object chứa <paramref name="name"/> / "id".</summary>
    protected static int IdOf(Api r, string name) =>
        r.Data.ValueKind == JsonValueKind.Number ? r.Data.GetInt32() : JInt(r.Data, name) ?? JInt(r.Data, "id") ?? -1;
}

/// <summary>Nền ca đồng thời IT_B8–B12: connection độc lập, dữ liệu commit thật, tự xóa sạch sau test.</summary>
public abstract class ItConcurrentTestBase : B2ConcurrentTestBase
{
    protected const int Rounds = 6;
    protected static readonly DateOnly T = FixedClock.Default.Today;
    protected Dictionary<string, Account> Extra { get; } = new(StringComparer.OrdinalIgnoreCase);
    private long _requestMark;

    protected ItConcurrentTestBase(ITestOutputHelper output) : base(output) { }

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        _requestMark = await seedDb.Requests.AsNoTracking().MaxAsync(x => (int?)x.RequestId) ?? 0;
    }

    private static async Task ExecAsync(SqlConnection conn, string sql, long mark = 0)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@r", mark);
        await cmd.ExecuteNonQueryAsync();
    }

    protected override async Task BeforeCleanupAsync(SqlConnection conn)
    {
        await ExecAsync(conn, "DISABLE TRIGGER ALL ON dbo.StockTransaction");
        await ExecAsync(conn, "DISABLE TRIGGER ALL ON dbo.PieceRate");
        await ExecAsync(conn, "UPDATE dbo.MaterialIssue SET RequestId = NULL WHERE RequestId > @r", _requestMark);
        await ExecAsync(conn, "DELETE FROM dbo.RequestLine WHERE RequestId > @r", _requestMark);
    }

    protected override async Task AfterCleanupAsync(SqlConnection conn)
    {
        await ExecAsync(conn, "ENABLE TRIGGER ALL ON dbo.StockTransaction");
        await ExecAsync(conn, "ENABLE TRIGGER ALL ON dbo.PieceRate");
    }

    protected Task<string> Token(string who) =>
        TokenAsync(Extra.TryGetValue(who, out var a) ? a : S0.AllAccounts.First(x => x.Username == ItSql.Alias(who)));

    protected async Task<Api> Call(string who, HttpMethod m, string url, object? body = null) => await SendAsync(m, url, await Token(who), body);

    /// <summary>Lấy token trước, rồi thả đồng loạt các request.</summary>
    protected async Task<Api[]> Race(params (string Who, HttpMethod M, string Url, object? Body)[] reqs)
    {
        var calls = new List<Func<Task<Api>>>();
        foreach (var q in reqs)
        {
            var token = await Token(q.Who);
            calls.Add(() => SendAsync(q.M, q.Url, token, q.Body));
        }

        return await RaceAsync([.. calls]);
    }

    protected async Task<T> Q<T>(Func<NxMtdDbContext, Task<T>> query)
    {
        await using var db = NewDb();
        return await query(db);
    }

    protected static void OneWinner(Api[] results, params int[] loserCodes)
    {
        AssertRaceNoServerError(results);
        results.Count(IsSuccess).Should().Be(1, "đúng 1 request thắng. " + Summary(results));
        results.Where(r => !IsSuccess(r)).Should().OnlyContain(r => loserCodes.Contains(r.Code), Summary(results));
    }
}
