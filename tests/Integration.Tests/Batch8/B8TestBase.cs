using FluentAssertions;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;

namespace Integration.Tests.Batch8;

public static class B8Url
{
    public const string WkI = "/api/v1/warehouse-keeper/material-issues";
    public const string TlI = "/api/v1/team-leader/material-issues";
    public const string WkR = "/api/v1/warehouse-keeper/material-returns";
    public const string TlR = "/api/v1/team-leader/material-returns";
    public const string WkSt = "/api/v1/warehouse-keeper/stocktakes";
    public const string MgrSt = "/api/v1/manager/stocktakes";
    public const string AdmSt = "/api/v1/admin/stocktakes";
    public const string WkInv = "/api/v1/warehouse-keeper/inventories";
}

/// <summary>Dựng dữ liệu phiếu trực tiếp (dùng chung cho ca rollback và ca đồng thời).</summary>
public static class B8Data
{
    private static string Code(string p) => p + Guid.NewGuid().ToString("N")[..10];

    public static async Task<(MaterialIssue Issue, List<MaterialIssueLine> Lines)> IssueAsync(NxMtdDbContext db, B8Context k, int teamId, int issuedBy,
        params (int MaterialId, decimal Qty)[] lines)
    {
        var i = new MaterialIssue
        {
            IssueCode = Code("PC-B8-"), WarehouseType = "MATERIAL", OrderId = k.O1.OrderId, ReceivingTeamId = teamId, IssueDate = FixedClock.Default.Today,
            IssuedBy = issuedBy, Status = "PENDING_RECEIPT", CreatedAt = FixedClock.Default.Now,
        };
        db.MaterialIssues.Add(i);
        await db.SaveChangesAsync();
        var ls = lines.Select(l => new MaterialIssueLine { MaterialIssueId = i.MaterialIssueId, MaterialId = l.MaterialId, IssuedQty = l.Qty }).ToList();
        db.MaterialIssueLines.AddRange(ls);
        await db.SaveChangesAsync();
        return (i, ls);
    }

    public static async Task<(MaterialReturn Ret, List<MaterialReturnLine> Lines)> ReturnAsync(NxMtdDbContext db, B8Context k, int teamId,
        params (int MaterialId, decimal Qty)[] lines)
    {
        var r = new MaterialReturn
        {
            ReturnCode = Code("TV-B8-"), ReturningTeamId = teamId, WarehouseType = "MATERIAL", OrderId = k.O1.OrderId, Status = "PENDING", CreatedAt = FixedClock.Default.Now,
        };
        db.MaterialReturns.Add(r);
        await db.SaveChangesAsync();
        var ls = lines.Select(l => new MaterialReturnLine { MaterialReturnId = r.MaterialReturnId, MaterialId = l.MaterialId, ReturnedQty = l.Qty }).ToList();
        db.MaterialReturnLines.AddRange(ls);
        await db.SaveChangesAsync();
        return (r, ls);
    }

    public static async Task<Stocktake> StocktakeAsync(NxMtdDbContext db, params (int MaterialId, decimal? Counted)[] lines)
    {
        var s = new Stocktake
        {
            StocktakeCode = Code("KK-B8-"), WarehouseType = "MATERIAL", Scope = "Kho vải", StocktakeDate = FixedClock.Default.Today,
            Status = "PENDING_APPROVAL", CreatedAt = FixedClock.Default.Now,
        };
        db.Stocktakes.Add(s);
        await db.SaveChangesAsync();
        foreach (var (materialId, counted) in lines)
        {
            var sb = await db.StockBalances.AsNoTracking().SingleAsync(x => x.WarehouseType == "MATERIAL" && x.MaterialId == materialId);
            db.StocktakeLines.Add(new StocktakeLine { StocktakeId = s.StocktakeId, StockBalanceId = sb.StockBalanceId, BookQty = sb.OnHandQty, CountedQty = counted });
        }

        await db.SaveChangesAsync();
        return s;
    }

    public static async Task<decimal> OnHandAsync(NxMtdDbContext db, int materialId) =>
        await db.StockBalances.AsNoTracking().Where(x => x.WarehouseType == "MATERIAL" && x.MaterialId == materialId).Select(x => (decimal?)x.OnHandQty).SingleOrDefaultAsync() ?? 0m;
}

public abstract class B8TestBase : ItTestBase
{
    protected B8Context K { get; private set; } = null!;
    protected B8TestBase(ITestOutputHelper output) : base(output) { }

    protected override string[] SnapTables =>
        ["MaterialIssue", "MaterialIssueLine", "MaterialReturn", "MaterialReturnLine", "Stocktake", "StocktakeLine", "StockBalance", "StockTransaction", "Request"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        K = await seeder.SeedBatch8BaseAsync(B, S0);
        Extra["tl_s2"] = K.TlS2;
    }

    protected int TC => S0.TCut01.TeamId;
    protected int TS => S0.TSew01.TeamId;

    protected static object L(int materialId, decimal qty) => new { MaterialId = materialId, IssuedQty = qty };

    protected Dictionary<string, object?> IssueBody(params object[] lines) => new()
    {
        ["warehouseType"] = "MATERIAL", ["orderId"] = K.O1.OrderId, ["receivingTeamId"] = TC, ["issueDate"] = T,
        ["lines"] = lines.Length > 0 ? lines : [L(K.M1.MaterialId, 100), L(K.M2.MaterialId, 200)],
    };

    protected Dictionary<string, object?> IssueWith(string key, object? value, params object[] lines)
    {
        var b = IssueBody(lines);
        b[key] = value;
        return b;
    }

    protected Task<(MaterialIssue Issue, List<MaterialIssueLine> Lines)> I1Async(int? teamId = null) =>
        B8Data.IssueAsync(Db, K, teamId ?? TC, S0.Wh.EmployeeId, (K.M1.MaterialId, 100m), (K.M2.MaterialId, 200m));

    /// <summary>Tổ đã nhận phiếu cấp: phiếu RECEIVED + thẻ kho trừ tồn qua usp_Stock_Post.</summary>
    protected async Task<MaterialIssue> ReceivedAsync(int teamId, int materialId, decimal qty, DateOnly? date = null)
    {
        var (i, lines) = await B8Data.IssueAsync(Db, K, teamId, S0.Wh.EmployeeId, (materialId, qty));
        i.Status = "RECEIVED";
        i.ReceivedBy = teamId == TC ? S0.Tl2.EmployeeId : S0.Tl1.EmployeeId;
        i.ReceivedAt = Clock.Now;
        i.IssueDate = date ?? T;
        if (teamId == TC) i.WorkOrderId = K.Wo.WorkOrderId;
        lines[0].ConfirmedQty = qty;
        await Db.SaveChangesAsync();
        await Seeder.PostAsync8("MATERIAL", materialId, null, null, "MATERIAL_ISSUE", i.MaterialIssueId, -qty, date ?? T);
        return i;
    }

    protected static object CL(int lineId, decimal qty, string? reason = null) => new { MaterialIssueLineId = lineId, ConfirmedQty = qty, DiscrepancyReason = reason };
    protected static object RL(int lineId, decimal qty, string? reason = null) => new { MaterialReturnLineId = lineId, ConfirmedQty = qty, DiscrepancyReason = reason };
    protected static object Lines(params object[] lines) => new { Lines = lines };

    protected Task<(MaterialReturn Ret, List<MaterialReturnLine> Lines)> Rt1Async(int? teamId = null) =>
        B8Data.ReturnAsync(Db, K, teamId ?? TC, (K.M1.MaterialId, 20m), (K.M9.MaterialId, 5m));

    protected async Task<(MaterialReturn Ret, List<MaterialReturnLine> Lines)> Rt1HeldAsync()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        return await Rt1Async();
    }

    protected Task<Stocktake> Kk1Async() => B8Data.StocktakeAsync(Db, (K.M1.MaterialId, 495m), (K.M2.MaterialId, null));

    protected Task<decimal> OnHand(int materialId) => Q(db => B8Data.OnHandAsync(db, materialId));
    protected Task<MaterialIssue> IssueAsync(int id) => Q(db => db.MaterialIssues.AsNoTracking().SingleAsync(x => x.MaterialIssueId == id));
    protected Task<List<MaterialIssueLine>> IssueLinesAsync(int id) =>
        Q(db => db.MaterialIssueLines.AsNoTracking().Where(x => x.MaterialIssueId == id).OrderBy(x => x.MaterialIssueLineId).ToListAsync());
    protected Task<MaterialReturn> ReturnRowAsync(int id) => Q(db => db.MaterialReturns.AsNoTracking().SingleAsync(x => x.MaterialReturnId == id));
    protected Task<Stocktake> KkAsync(int id) => Q(db => db.Stocktakes.AsNoTracking().SingleAsync(x => x.StocktakeId == id));
    protected Task<List<StockTransaction>> StAsync(string docType, int docId) =>
        Q(db => db.StockTransactions.AsNoTracking().Include(x => x.StockBalance).Where(x => x.SourceDocType == docType && x.SourceDocId == docId).ToListAsync());

    protected async Task<MaterialIssue> NewIssueRowAsync(Integration.Tests.Batch1.Api r)
    {
        var id = IdOf(r, "materialIssueId");
        return await IssueAsync(id);
    }

    protected Task<int> MissingIssueIdAsync() => Q(async db => (await db.MaterialIssues.MaxAsync(x => x.MaterialIssueId)) + 1_000_000);
    protected async Task<int> MissingMaterialIdAsync() => await Q(async db => (await db.Materials.MaxAsync(x => x.MaterialId)) + 1_000_000);
    protected async Task<int> MissingTeamIdAsync() => await Q(async db => (await db.Teams.MaxAsync(x => x.TeamId)) + 1_000_000);
}
