using ClosedXML.Excel;
using System.Text.Json;

// dotnet run --project tests/PerfExporter -- --dump   : in cấu trúc sheet Performance
// dotnet run --project tests/PerfExporter -- --apply  : ghi tests/docs/ST_RESULTS/perf/*.json vào sheet Performance
var root = new DirectoryInfo(AppContext.BaseDirectory);
while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "tests", "docs"))) root = root.Parent;
var xlsx = Path.Combine(root!.FullName, "tests", "docs", "Report-5.4_System Test_NFRs.xlsx");
using var wb = new XLWorkbook(xlsx);
var ws = wb.Worksheet("Performance");

if (args.Contains("--summary"))
{
    foreach (var sh in wb.Worksheets)
    {
        var h = sh.RowsUsed().FirstOrDefault(r => r.CellsUsed().Any(c => c.GetString().Trim() == "Test Case ID"));
        if (h is null) continue;
        int ci = h.CellsUsed().First(c => c.GetString().Trim() == "Test Case ID").Address.ColumnNumber;
        int si = h.CellsUsed().First(c => c.GetString().Trim() == "Status").Address.ColumnNumber;
        var di = h.CellsUsed().FirstOrDefault(c => c.GetString().Trim() == "Defect IDs")?.Address.ColumnNumber ?? 0;
        var data = sh.RowsUsed().Where(r => r.RowNumber() > h.RowNumber() && r.Cell(ci).GetString().Trim().Length > 0).ToList();
        Console.WriteLine($"== {sh.Name}: {data.Count} ca; " + string.Join(", ", data.GroupBy(r => r.Cell(si).GetString()).Select(g => $"{g.Key}={g.Count()}")));
        foreach (var r in data) Console.WriteLine($"{r.Cell(ci).GetString()} | {r.Cell(si).GetString()} | {(di > 0 ? r.Cell(di).GetString() : "")}");
    }
    return;
}
if (args.Contains("--dump"))
{
    foreach (var r in ws.RowsUsed().Take(40))
        Console.WriteLine($"{r.RowNumber()}: " + string.Join(" | ", r.CellsUsed().Select(c => $"{c.Address.ColumnLetter}={Trunc(c.GetString(), 40)}")));
    Console.WriteLine("Sheets: " + string.Join(", ", wb.Worksheets.Select(w => w.Name)));
    return;
}

var dir = Path.Combine(root.FullName, "tests", "docs", "ST_RESULTS", "perf");
var rows = Directory.GetFiles(dir, "TC-PERF-*.json").Order()
    .Select(f => JsonSerializer.Deserialize<Row>(File.ReadAllText(f), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!).ToList();

var header = ws.RowsUsed().First(r => r.CellsUsed().Any(c => c.GetString().Trim() == "Test Case ID"));
int Col(string name) => header.CellsUsed().First(c => c.GetString().Trim() == name).Address.ColumnNumber;
var cActual = Col("Actual"); var cStatus = Col("Status"); var cDefect = Col("Defect IDs"); var cNotes = Col("Notes");
var cId = Col("Test Case ID");
var cScn = Col("Scenario"); var cTool = Col("Tool"); var cTarget = Col("Target");
var spec = File.ReadAllLines(Path.Combine(root.FullName, "tests", "docs", "Performance_Test_Cases_TC-PERF-001-015.md"))
    .Where(l => l.StartsWith("| TC-PERF-")).Select(l => l.Split('|').Select(x => x.Trim()).ToArray()).ToList();
var template = ws.RowsUsed().First(r => r.Cell(cId).GetString().StartsWith("TC-PERF-"));
var defectSeq = 0;
foreach (var sp in spec)
{
    var id = sp[1];
    var r = ws.RowsUsed().FirstOrDefault(x => x.Cell(cId).GetString().Trim() == id);
    if (r is null)
    {
        var next = ws.LastRowUsed()!.RowNumber() + 1;
        template.CopyTo(ws.Row(next));
        r = ws.Row(next);
        r.Cell(cId).Value = id;
    }
    r.Cell(cScn).Value = sp[2]; r.Cell(cTool).Value = sp[3]; r.Cell(cTarget).Value = sp[4];
    var res = rows.FirstOrDefault(x => x.TestCaseId == id);
    r.Cell(cActual).Value = res?.Actual ?? "";
    r.Cell(cStatus).Value = res?.Status ?? "Not Run";
    r.Cell(cNotes).Value = res?.Notes ?? "";
    r.Cell(cDefect).Value = res?.Status == "Fail" ? $"DF_NFR_PERF_{++defectSeq:000}" : "";
}
wb.Save();
foreach (var row in rows)
    Console.WriteLine($"{row.TestCaseId} | {row.Status,-7} | {row.Actual}");
Console.WriteLine($"Tổng: {rows.Count} ca; Pass={rows.Count(r => r.Status == "Pass")} Fail={rows.Count(r => r.Status == "Fail")} Khác={rows.Count(r => r.Status is not ("Pass" or "Fail"))}");

static string Trunc(string s, int n) => s.Length <= n ? s : s[..n] + "…";
record Row(string TestCaseId, string Actual, string Status, string Notes, string DefectHint);
