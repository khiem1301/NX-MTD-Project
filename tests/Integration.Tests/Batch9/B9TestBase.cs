using FluentAssertions;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;

namespace Integration.Tests.Batch9;

public static class B9Url
{
    public const string Oa = "/api/v1/team-leader/operation-assignments";
    public const string Wa = "/api/v1/team-leader/work-allocations";
    public const string Wkr = "/api/v1/worker/work-allocations";
    public const string OutUrl = "/api/v1/team-leader/output-records";
    public const string MOut = "/api/v1/manager/output-records";
    public const string Df = "/api/v1/team-leader/defect-records";
    public const string MDf = "/api/v1/manager/defect-records";
    public const string My = "/api/v1/common/my-defects";
    public const string Qc = "/api/v1/qa-qc/qc-batches";
    public const string MQc = "/api/v1/manager/qc-batches";
}

/// <summary>Dựng dữ liệu sản xuất trực tiếp (dùng chung cho ca rollback và ca đồng thời).</summary>
public static class B9Data
{
    private static readonly DateOnly T = FixedClock.Default.Today;

    public static async Task<WorkAllocation> AllocAsync(NxMtdDbContext db, int teamId, int workerId, int orderLineId, int operationId, int qty,
        string status = "CONFIRMED", string movement = "HANDOVER", DateTime? createdAt = null)
    {
        var a = new WorkAllocation
        {
            WorkDate = T, MovementType = movement, SewingTeamId = teamId, WorkerId = workerId, OrderLineId = orderLineId, OperationId = operationId, Quantity = qty,
            Status = status, ConfirmMode = movement == "HANDOVER" ? "WORKER" : "LEADER", RetrievalReason = movement == "RETRIEVAL" ? "ADJUSTED" : null,
            ConfirmedQty = status == "CONFIRMED" ? qty : null, ConfirmedAt = status == "CONFIRMED" ? FixedClock.Default.Now : null,
            CreatedAt = createdAt ?? FixedClock.Default.Now,
        };
        db.WorkAllocations.Add(a);
        await db.SaveChangesAsync();
        return a;
    }

    public static async Task<OperationAssignment> AssignAsync(NxMtdDbContext db, int teamId, int orderId, int operationId, int workerId, DateOnly? from = null)
    {
        var a = new OperationAssignment { SewingTeamId = teamId, OrderId = orderId, OperationId = operationId, WorkerId = workerId, ValidFrom = from ?? T, AssignedAt = FixedClock.Default.Now };
        db.OperationAssignments.Add(a);
        await db.SaveChangesAsync();
        return a;
    }

    public static async Task<QcBatch> QcAsync(NxMtdDbContext db, int teamId, int orderLineId, int inspectorId, int qty, TimeOnly time, int? defectId = null, DateOnly? date = null)
    {
        var q = new QcBatch
        {
            WorkDate = date ?? T, ShiftCode = "MORNING", BatchTime = time, SewingTeamId = teamId, OrderLineId = orderLineId, FinishedQty = qty, InspectorId = inspectorId,
            EditDeadline = FixedClock.Default.Now.AddDays(3), CreatedAt = FixedClock.Default.Now, DefectRecordId = defectId,
        };
        db.QcBatches.Add(q);
        await db.SaveChangesAsync();
        return q;
    }
}

public abstract class B9TestBase : ItTestBase
{
    protected B9Context K { get; private set; } = null!;
    protected B9TestBase(ITestOutputHelper output) : base(output) { }

    protected override string[] SnapTables => ["OperationAssignment", "WorkAllocation", "OutputRecord", "DefectRecord", "QcBatch"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        K = await seeder.SeedBatch9BaseAsync(B, S0);
        Extra["dep_s"] = K.DepS;
        Extra["w1"] = S0.W1;
        Extra["w2"] = K.W2;
        Extra["qa"] = K.Qa;
        Extra["qa2"] = K.Qa2;
        Extra["tl_s2"] = K.TlS2;
    }

    protected int TS => S0.TSew01.TeamId;
    protected int TS2 => S0.TSew02.TeamId;
    protected int W1 => S0.W1.EmployeeId;
    protected int W2 => K.W2.EmployeeId;
    protected int W3 => S0.W2.EmployeeId;   // công nhân tổ TS2
    protected static string B64(byte[] v) => Convert.ToBase64String(v);

    protected Task<OperationAssignment> AssignAsync(int? workerId = null, Operation? op = null, int? orderId = null, int? teamId = null, DateOnly? from = null) =>
        B9Data.AssignAsync(Db, teamId ?? TS, orderId ?? K.O1.OrderId, (op ?? K.Op1).OperationId, workerId ?? W1, from);

    protected Task<WorkAllocation> AllocAsync(int qty = 30, string status = "CONFIRMED", int? workerId = null, Operation? op = null, int? teamId = null,
        string movement = "HANDOVER", DateTime? createdAt = null) =>
        B9Data.AllocAsync(Db, teamId ?? TS, workerId ?? W1, K.Ol1.OrderLineId, (op ?? K.Op1).OperationId, qty, status, movement, createdAt);

    protected async Task<OutputRecord> OutputAsync(int qty = 20, int? workerId = null, Operation? op = null, int? teamId = null, DateTime? deadline = null)
    {
        var o = op ?? K.Op1;
        var r = new OutputRecord
        {
            WorkDate = T, ShiftCode = "MORNING", SewingTeamId = teamId ?? TS, WorkerId = workerId ?? W1, OperationId = o.OperationId, OrderLineId = K.Ol1.OrderLineId,
            Quantity = qty, PieceRateId = o.OperationId == K.Op2.OperationId ? K.Pr2.PieceRateId : K.Pr1.PieceRateId, Status = "SAVED",
            EditDeadline = deadline ?? Clock.Now.AddDays(2), EnteredAt = Clock.Now,
        };
        Db.OutputRecords.Add(r);
        await Db.SaveChangesAsync();
        return r;
    }

    /// <summary>w nhận xác nhận + có sản lượng.</summary>
    protected async Task<OutputRecord> ProducedAsync(int alloc = 30, int output = 20, int? workerId = null, Operation? op = null)
    {
        await AllocAsync(alloc, workerId: workerId, op: op);
        return await OutputAsync(output, workerId, op);
    }

    protected async Task<DefectRecord> DefectAsync(string type = "REWORK", int qty = 2, int? workerId = null, int? teamId = null, string status = "RECORDED", DateTime? deadline = null)
    {
        var d = new DefectRecord
        {
            DefectCode = "LOI-" + Guid.NewGuid().ToString("N")[..10], WorkDate = T, ShiftCode = "MORNING", SewingTeamId = teamId ?? TS, OrderLineId = K.Ol1.OrderLineId,
            OperationId = type == "QC_LOSS" ? null : K.Op1.OperationId, ResponsibleWorkerId = workerId ?? W1, DefectType = type, Quantity = qty, DefectReasonCode = "TORN",
            PieceRateId = type is "SCRAP" or "OUTPUT_ERR" ? K.Pr1.PieceRateId : null, EditDeadline = deadline ?? Clock.Now.AddHours(24), Status = status,
            // App tính hạn sửa = lúc lập + 24 giờ: seed hạn đã qua thì lùi luôn lúc lập cho khớp.
            RecordedBy = S0.Tl1.EmployeeId, RecordedAt = deadline?.AddHours(-24) ?? Clock.Now,
        };
        Db.DefectRecords.Add(d);
        await Db.SaveChangesAsync();
        return d;
    }

    protected Task<QcBatch> QcAsync(int qty = 15, int? teamId = null, int? inspectorId = null, TimeOnly? time = null, int? defectId = null, DateOnly? date = null) =>
        B9Data.QcAsync(Db, teamId ?? TS, K.Ol1.OrderLineId, inspectorId ?? K.Qa.EmployeeId, qty, time ?? new TimeOnly(9, 30), defectId, date);

    protected Task<List<OperationAssignment>> Assignments(int orderId) =>
        Q(db => db.OperationAssignments.AsNoTracking().Where(x => x.OrderId == orderId).OrderBy(x => x.OperationAssignmentId).ToListAsync());
    protected Task<List<WorkAllocation>> Allocs() =>
        Q(db => db.WorkAllocations.AsNoTracking().Where(x => x.OrderLineId == K.Ol1.OrderLineId).OrderBy(x => x.WorkAllocationId).ToListAsync());
    protected Task<WorkAllocation> Alloc(int id) => Q(db => db.WorkAllocations.AsNoTracking().SingleAsync(x => x.WorkAllocationId == id));
    protected Task<List<OutputRecord>> Outputs() =>
        Q(db => db.OutputRecords.AsNoTracking().Where(x => x.OrderLineId == K.Ol1.OrderLineId).OrderBy(x => x.OutputRecordId).ToListAsync());
    protected Task<List<DefectRecord>> Defects() =>
        Q(db => db.DefectRecords.AsNoTracking().Where(x => x.OrderLineId == K.Ol1.OrderLineId).OrderBy(x => x.DefectRecordId).ToListAsync());
    protected Task<DefectRecord> Defect(int id) => Q(db => db.DefectRecords.AsNoTracking().SingleAsync(x => x.DefectRecordId == id));
    protected Task<List<QcBatch>> Qcs() =>
        Q(db => db.QcBatches.AsNoTracking().Where(x => x.OrderLineId == K.Ol1.OrderLineId).OrderBy(x => x.QcBatchId).ToListAsync());
    protected Task<long> LastAuditAsync() => Q(async db => await db.AuditLogs.MaxAsync(x => (long?)x.AuditLogId) ?? 0);
    protected Task<List<AuditLog>> AuditsAfter(long id) => Q(db => db.AuditLogs.AsNoTracking().Where(x => x.AuditLogId > id).ToListAsync());

    /// <summary>Tổng số giao còn hiệu lực trong ngày của (w, OL1, op): giao − thu hồi, bỏ phiếu bị từ chối.</summary>
    protected async Task<int> DayTotal(int workerId, Operation op) =>
        (await Allocs()).Where(x => x.WorkerId == workerId && x.OperationId == op.OperationId && x.Status != "REJECTED" && x.WorkDate == T)
            .Sum(x => x.MovementType == "HANDOVER" ? x.Quantity : -x.Quantity);
}
