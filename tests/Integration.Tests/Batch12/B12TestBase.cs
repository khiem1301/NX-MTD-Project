using System.IO.Compression;
using ClosedXML.Excel;
using Integration.Tests.Batch11;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch12;

public static class B12Url
{
    public const string Pay = "/api/v1/accountant/order-payments";
    public const string Pr = "/api/v1/accountant/payrolls";
    public const string AdPr = "/api/v1/admin/payrolls";
    public const string Slips = "/api/v1/common/my-payslips";
    public const string Est = "/api/v1/common/my-estimated-pay";
    public const string Cost = "/api/v1/accountant/monthly-costs";
}

public static class B12Files
{
    public static readonly string[] CostHead = ["costCategoryCode", "costType", "productCode", "amount", "quantity", "note"];

    private static byte[] Save(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void Row(IXLWorksheet ws, int row, object?[] values)
    {
        for (var i = 0; i < values.Length; i++)
            if (values[i] is { } v) ws.Cell(row, i + 1).Value = XLCellValue.FromObject(v);
    }

    /// <summary>Mẫu bảng lương: SLĐ = mã chấm công. money cho phép nhét chữ / số quá lớn vào ô "Thưởng PL".</summary>
    public static byte[] Payroll(string productColumn, params (object Code, string Name, object Money, decimal Net)[] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Luong");
        Row(ws, 1, ["STT", "Họ và tên", "SLĐ", "Thưởng PL", productColumn, "Tổng các mã", "BHXH 10.5%", "Thuế TNCN", "Ngày công SP", "Thực lĩnh"]);
        for (var i = 0; i < rows.Length; i++)
            Row(ws, i + 3, [i + 1, rows[i].Name, rows[i].Code, rows[i].Money, 500_000, 500_000, 100_000, 50_000, 22, rows[i].Net]);
        return Save(wb);
    }

    public static byte[] PayrollOk(decimal w1Net = 5_000_000) =>
        Payroll("WES SHORT", (1001, "Công Nhân Một", 200_000, w1Net), (1002, "Công Nhân Hai", 200_000, 4_000_000));

    public static byte[] Costs(params object?[][] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("ChiPhi");
        Row(ws, 1, CostHead);
        for (var i = 0; i < rows.Length; i++) Row(ws, i + 2, rows[i]);
        return Save(wb);
    }

    /// <summary>Nới file .xlsx tới đúng <paramref name="size"/> byte: thêm 1 entry zip rồi bù phần dư bằng comment của zip.</summary>
    public static byte[] Pad(byte[] xlsx, int size)
    {
        var filler = new byte[size - xlsx.Length - 20_000];
        new Random(12).NextBytes(filler);
        using var ms = new MemoryStream();
        ms.Write(xlsx);
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, leaveOpen: true))
        using (var entry = zip.CreateEntry("xl/media/pad.bin", CompressionLevel.NoCompression).Open())
            entry.Write(filler);
        var bytes = ms.ToArray();
        var extra = size - bytes.Length;
        if (extra is < 0 or > ushort.MaxValue) throw new InvalidOperationException($"Không nới được file: dư {extra} byte.");
        var result = new byte[size];
        bytes.CopyTo(result, 0);
        result[bytes.Length - 2] = (byte)(extra & 0xFF);
        result[bytes.Length - 1] = (byte)(extra >> 8);
        return result;
    }
}

public abstract class B12TestBase : B11TestBase
{
    protected const string M10 = "2026-10", M11 = "2026-11";
    protected B12Order O1 { get; private set; } = null!;
    protected B12Order O2 { get; private set; } = null!;
    protected B12Order O3 { get; private set; } = null!;
    protected OrderPayment Op9 { get; private set; } = null!;
    protected Payroll Pr10 { get; private set; } = null!;

    protected B12TestBase(ITestOutputHelper output) : base(output) { }

    protected override string[] SnapTables =>
        ["CustomerOrder", "OrderPayment", "AccountingPeriod", "Payroll", "Payslip", "PayslipItem", "MonthlyCost", "Attachment", "AttendanceAdjustment"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        O1 = await seeder.Order12Async(B);
        O2 = await seeder.Order12Async(B, "IN_PRODUCTION");
        O3 = await seeder.Order12Async(B);
        Op9 = await AddPaymentAsync(O3.O.OrderId, 1_000_000m);

        // Kỳ 2026-10: thay bảng lương có sẵn bằng PR10 rồi khóa; kỳ 2026-11 chưa tồn tại. Tất cả được Rollback.
        var p10 = await seeder.UpsertPeriodAsync8(M10, "OPEN");
        await Db.Database.ExecuteSqlRawAsync("""
            DECLARE @p TABLE (Id int); INSERT @p SELECT PeriodId FROM dbo.AccountingPeriod WHERE PeriodMonth IN ('2026-10','2026-11');
            IF EXISTS (SELECT 1 FROM dbo.Payroll WHERE PeriodId IN (SELECT Id FROM @p))
            BEGIN
                DELETE i FROM dbo.PayslipItem i JOIN dbo.Payslip s ON s.PayslipId = i.PayslipId JOIN dbo.Payroll y ON y.PayrollId = s.PayrollId WHERE y.PeriodId IN (SELECT Id FROM @p);
                DELETE s FROM dbo.Payslip s JOIN dbo.Payroll y ON y.PayrollId = s.PayrollId WHERE y.PeriodId IN (SELECT Id FROM @p);
                DELETE FROM dbo.Payroll WHERE PeriodId IN (SELECT Id FROM @p);
            END
            IF EXISTS (SELECT 1 FROM dbo.AccountingPeriod WHERE PeriodMonth = '2026-11')
                DELETE FROM dbo.AccountingPeriod WHERE PeriodMonth = '2026-11';
            """);
        foreach (var e in Db.ChangeTracker.Entries<AccountingPeriod>().Where(e => e.Entity.PeriodMonth == M11).ToList()) e.State = EntityState.Detached;
        Pr10 = await seeder.Payroll12Async(p10.PeriodId, "APPROVED", default, (W1, 3_000_000m));
        await seeder.UpsertPeriodAsync8(M10, "LOCKED");
    }

    protected async Task<OrderPayment> AddPaymentAsync(int orderId, decimal amount, DateTime? createdAt = null)
    {
        var p = new OrderPayment { OrderId = orderId, PaymentDate = T, Amount = amount, PaymentMethod = "BANK_TRANSFER", CreatedAt = createdAt ?? Clock.Now.AddHours(-1) };
        Db.OrderPayments.Add(p);
        await Db.SaveChangesAsync();
        return p;
    }

    /// <summary>Chốt giá trị O1 = 9 500 000 tại thời điểm <paramref name="setAt"/> (mặc định now − 1 giờ).</summary>
    protected async Task SetFinalAsync(DateTime? setAt = null)
    {
        O1.O.FinalAmount = 9_500_000m;
        O1.O.FinalAmountReason = "Trừ 500k hàng lỗi";
        O1.O.FinalAmountSetAt = setAt ?? Clock.Now.AddHours(-1);
        await Db.SaveChangesAsync();
    }

    protected Task<CustomerOrder> Order(int id) => Q(db => db.CustomerOrders.AsNoTracking().SingleAsync(x => x.OrderId == id));
    protected Task<List<OrderPayment>> Payments(int orderId) =>
        Q(db => db.OrderPayments.AsNoTracking().Where(x => x.OrderId == orderId).OrderBy(x => x.OrderPaymentId).ToListAsync());
    protected async Task<string> RowVer1() => B64((await Order(O1.O.OrderId)).RowVer);

    protected Task<AccountingPeriod?> Period(string month) => Q(db => db.AccountingPeriods.AsNoTracking().SingleOrDefaultAsync(x => x.PeriodMonth == month));
    protected Task<List<Payroll>> Payrolls(string month) => Q(db => db.Payrolls.AsNoTracking().Where(x => x.Period.PeriodMonth == month).ToListAsync());
    protected Task<Payroll> PayrollRow(int id) => Q(db => db.Payrolls.AsNoTracking().SingleAsync(x => x.PayrollId == id));
    protected Task<List<Payslip>> SlipsOf(int payrollId) =>
        Q(db => db.Payslips.AsNoTracking().Include(x => x.PayslipItems).Where(x => x.PayrollId == payrollId).ToListAsync());
    protected Task<List<Attachment>> Files(string ownerType, int ownerId) =>
        Q(db => db.Attachments.AsNoTracking().Where(x => x.OwnerType == ownerType && x.OwnerId == ownerId).ToListAsync());

    /// <summary>PR11: kỳ 2026-11 OPEN + bảng lương 2 phiếu.</summary>
    protected async Task<Payroll> Pr11Async(string status = "DRAFT")
    {
        var period = await Seeder.UpsertPeriodAsync8(M11, status == "APPROVED" ? "LOCKED" : "OPEN");
        var p = await Seeder.Payroll12Async(period.PeriodId, status, default, (W1, 5_000_000m), (W2, 4_000_000m));
        await Seeder.Photo10Async("PAYROLL", p.PayrollId, "IMPORT_FILE");
        return p;
    }

    protected Task<Integration.Tests.Batch1.Api> ImportPayroll(byte[]? file, string? month = M11, string name = "luong.xlsx", string path = "/import") =>
        Upload("acc", B12Url.Pr + path + (month is null ? "" : $"?periodMonth={month}"), file, name);

    protected Task<Integration.Tests.Batch1.Api> ImportCost(byte[]? file, string? month = M11, string name = "chiphi.xlsx", string path = "/import") =>
        Upload("acc", B12Url.Cost + path + (month is null ? "" : $"?periodMonth={month}"), file, name);
}
