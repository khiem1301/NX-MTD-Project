// Thay parse_trx.py + export_it_report.py cho System Test (máy không cần Python).
//   dotnet run --project tests/TrxExporter -- --trx <file.trx> --round <1|2|3> [--module N] [--tester Tên] [--force] [--merge] [--sync-spec ID,ID]
// Xuất tests/docs/ST_RESULTS/ST_M<N>_Round<R>.json, ..._Failed.md và điền Report-5.3_System Test_FRs.xlsx.
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ClosedXML.Excel;

Console.OutputEncoding = Encoding.UTF8;

string? Arg(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

var trx = Arg("--trx") ?? throw new ArgumentException("Thiếu --trx <file.trx>");
var round = int.Parse(Arg("--round") ?? "1");
if (round is < 1 or > 3) throw new ArgumentException("--round chỉ nhận 1, 2, 3");
var only = Arg("--module") is { } m ? int.Parse(m) : (int?)null;
var tester = Arg("--tester") ?? "";

var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "tests", "docs"))) root = root.Parent;
var docs = Path.Combine(root?.FullName ?? throw new InvalidOperationException("Chạy trong thư mục dự án"), "tests", "docs");
var results = Path.Combine(docs, "ST_RESULTS");
var workbookPath = Path.Combine(docs, "Report-5.3_System Test_FRs.xlsx");
Directory.CreateDirectory(results);

// ---------------------------------------------------------------- đọc trx
var xml = XDocument.Load(trx);
var ns = xml.Root!.Name.Namespace;
var idPattern = new Regex(@"ST_M(\d+)_\d+");
var rows = new SortedDictionary<string, Result>(StringComparer.Ordinal);
foreach (var r in xml.Descendants(ns + "UnitTestResult"))
{
    var match = idPattern.Match((string?)r.Attribute("testName") ?? "");
    if (!match.Success) continue;
    var raw = (string?)r.Attribute("outcome");
    var passed = raw == "Passed";
    var text = r.Descendants(ns + "Message").FirstOrDefault()?.Value ?? raw ?? "";
    // Ca bị bỏ qua (Skip, vd thiếu khóa dịch vụ ngoài): ghi N/A, không đếm Failed
    var skipped = raw is "NotExecuted" or "Skipped" || text.Contains("SkipException");
    var outcome = passed ? "Passed" : skipped ? "N/A" : "Failed";
    var message = passed ? "" : Shorten(text);
    // Theory: một lần Failed là cả ca Failed
    if (!rows.TryGetValue(match.Value, out var previous) || (previous.Outcome != "Failed" && outcome == "Failed") || (previous.Outcome == "Passed" && outcome == "N/A"))
        rows[match.Value] = new Result(match.Value, outcome, message);
}
if (rows.Count == 0) throw new InvalidOperationException("Không có mã ca ST_M<N>_<NNN> trong trx");

var modules = rows.Values.GroupBy(x => int.Parse(idPattern.Match(x.Id).Groups[1].Value))
    .Where(g => only is null || g.Key == only).OrderBy(g => g.Key).ToList();

var json = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
foreach (var module in modules)
{
    var stem = $"ST_M{module.Key}_Round{round}";
    var jsonPath = Path.Combine(results, stem + ".json");
    // --merge: trx chỉ chạy lẻ vài ca, giữ kết quả các ca còn lại của round
    var all = new SortedDictionary<string, Result>(StringComparer.Ordinal);
    if (args.Contains("--merge") && File.Exists(jsonPath))
        foreach (var old in JsonSerializer.Deserialize<List<Result>>(File.ReadAllText(jsonPath))!) all[old.Id] = old;
    foreach (var x in module) all[x.Id] = x;
    File.WriteAllText(jsonPath, JsonSerializer.Serialize(all.Values.ToList(), json));
    var failed = all.Values.Where(x => x.Outcome == "Failed").ToList();
    var md = Path.Combine(results, stem + "_Failed.md");
    if (!File.Exists(md) || args.Contains("--force"))
        File.WriteAllLines(md, new[]
        {
            $"# ST Module {module.Key} — Round {round}: các ca Failed", "",
            $"Kết quả: **{all.Count} ca, {all.Count - failed.Count} Passed, {failed.Count} Failed**. Log: `{Path.GetFileName(trx)}`.", "",
            "| Ca | Thông báo lỗi |", "|---|---|",
        }.Concat(failed.Select(x => $"| {x.Id[^3..]} | {x.Message.Replace("|", "\\|")} |")));
    Console.WriteLine($"Module {module.Key}: {all.Count} ca; {all.Count - failed.Count} Passed; {failed.Count} Failed");
}

// ---------------------------------------------------------------- điền Excel
using var workbook = new XLWorkbook(workbookPath);
foreach (var module in modules)
{
    var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name.StartsWith($"Module{module.Key}_")) ?? CreateSheet(workbook, module.Key);
    var resultColumn = new[] { 6, 9, 12 }[round - 1];
    var filled = 0;
    var last = sheet.LastRowUsed()!.RowNumber();
    for (var row = 11; row <= last; row++)
    {
        if (!rows.TryGetValue(sheet.Cell(row, 1).GetString().Trim(), out var result)) continue;
        sheet.Cell(row, resultColumn).Value = result.Outcome;
        sheet.Cell(row, resultColumn + 1).Value = DateTime.Now.ToString("dd/MM/yyyy");
        sheet.Cell(row, resultColumn + 2).Value = tester;
        var note = sheet.Cell(row, 16);
        var kept = note.GetString().Split($"[Round {round}]")[0].TrimEnd();
        if (result.Outcome != "Passed" || kept.Length > 0)
        {
            var shot = $"tests/docs/ST_RESULTS/screenshots/{sheet.Cell(row, 1).GetString().Trim()}.png";
            var added = $"[Round {round}] " + (result.Outcome == "Passed" ? "Passed" : result.Message + (File.Exists(Path.Combine(docs, "ST_RESULTS", "screenshots", Path.GetFileName(shot))) ? $" (ảnh: {shot})" : ""));
            note.Value = kept.Length > 0 ? kept + "\n" + added : added;
            note.Style.Alignment.WrapText = true;
        }
        else if (note.GetString().Contains($"[Round {round}]")) note.Value = "";
        filled++;
    }
    Console.WriteLine($"  {sheet.Name}: điền Round {round} cho {filled} ca");
}
// --sync-spec ID,ID: chép lại Input / Expected / Pre-condition từ ST_TESTCASE vào sheet đã có
foreach (var id in Arg("--sync-spec")?.Split(',') ?? [])
{
    var number = int.Parse(idPattern.Match(id).Groups[1].Value);
    var file = Directory.GetFiles(Path.Combine(docs, "ST_TESTCASE"), $"ST_M{number}_*.md").Single();
    var cells = File.ReadLines(file).Single(l => l.StartsWith($"| {id} |")).Trim().Trim('|').Split('|').Select(Clean).ToArray();
    var sheet = workbook.Worksheets.Single(w => w.Name.StartsWith($"Module{number}_"));
    var row = sheet.Column(1).CellsUsed().Single(c => c.GetString().Trim() == id).Address.RowNumber;
    sheet.Cell(row, 3).Value = cells[2];
    sheet.Cell(row, 4).Value = string.Join("|", cells[3..^1]);
    sheet.Cell(row, 5).Value = cells[1];
}
workbook.Save();
return;

static string Clean(string text) => Regex.Replace(text.Trim(), "<br\\s*/?>", "\n").Replace("`", "").Replace("**", "");

static string Shorten(string text)
{
    var s = Regex.Replace(text, @"\s+", " ").Trim();
    return s.Length <= 200 ? s : s[..199] + "…";
}

// Module chưa có sheet: nhân bản sheet mẫu, đổ đặc tả từ ST_TESTCASE và nối vào Test Statistics.
IXLWorksheet CreateSheet(XLWorkbook wb, int module)
{
    var spec = Directory.GetFiles(Path.Combine(docs, "ST_TESTCASE"), $"ST_M{module}_*.md").Single();
    var name = $"Module{module}_" + Path.GetFileNameWithoutExtension(spec).Split("TestCases_", 2)[^1];
    var template = wb.Worksheets.FirstOrDefault(w => w.Name == "Workflow Name1") ?? wb.Worksheets.First(w => w.Name.StartsWith("Module"));
    var sheet = template.CopyTo(name.Length > 31 ? name[..31] : name);
    var groupStyle = template.Range("A11:P11");
    var caseStyle = template.Range("A13:P13");
    sheet.Range(11, 1, Math.Max(sheet.LastRowUsed()!.RowNumber(), 11), 16).Clear();
    sheet.Cell("B2").Value = $"Module {module}";
    sheet.Cell("B3").Value = "System Test E2E (Playwright, Chromium) trên giao diện Frontend. Phạm vi theo tests/docs/ST_MODULES.md.";
    var row = 11;
    var group = "";
    var title = "";
    foreach (var line in File.ReadAllLines(spec))
    {
        if (line.StartsWith("## ")) title = line[3..].Trim();
        if (!Regex.IsMatch(line, $@"^\|\s*ST_M{module}_\d{{3}}\b")) continue;
        var cells = line.Trim().Trim('|').Split('|').Select(Clean).ToArray();
        if (title != group)
        {
            group = title;
            groupStyle.CopyTo(sheet.Cell(row, 1));
            sheet.Range(row, 1, row, 16).Clear(XLClearOptions.Contents);
            sheet.Cell(row++, 1).Value = group;
        }
        caseStyle.CopyTo(sheet.Cell(row, 1));
        sheet.Range(row, 1, row, 16).Clear(XLClearOptions.Contents);
        var values = new[] { cells[0], $"{group}\nLoại: {cells[^1]}", cells[2], string.Join("|", cells[3..^1]), cells[1] };
        for (var c = 0; c < values.Length; c++) sheet.Cell(row, c + 1).Value = values[c];
        sheet.Range(row, 1, row, 16).Style.Alignment.WrapText = true;
        row++;
    }
    sheet.Cell("B4").FormulaA1 = $"COUNTIF(A11:A998,\"ST_M{module}_*\")";
    foreach (var (r, col) in new[] { (6, "F"), (7, "I"), (8, "L") })
        foreach (var k in new[] { "B", "C", "D", "E" })
            sheet.Cell($"{k}{r}").FormulaA1 = $"COUNTIF(${col}10:${col}998,{k}5)";
    var stats = wb.Worksheet("Test Statistics");
    var free = Enumerable.Range(11, 15).First(r => stats.Cell(r, 3).IsEmpty() && !stats.Cell(r, 3).HasFormula);
    stats.Cell(free, 2).Value = free - 10;
    var q = $"'{sheet.Name}'";
    foreach (var (col, source) in new[] { ("C", "B2"), ("D", "B6"), ("E", "C6"), ("F", "D6"), ("G", "E6"), ("H", "B4") })
        stats.Cell($"{col}{free}").FormulaA1 = $"{q}!{source}";
    return sheet;
}

internal sealed record Result(string Id, string Outcome, string Message);
