using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;

namespace System.Tests;

/// <summary>
/// Dữ liệu mồi tối thiểu (tiền tố ST_AUTO_) tạo qua API công khai, để bộ test chạy được trên server mới.
/// Khách hàng, mã hàng, NVL dùng lại giữa các lần chạy; đơn hàng tạo mới theo từng ca.
/// </summary>
public static class SeedKit
{
    public const string Customer = "ST_AUTO_ Khach mau";
    public const string StoppedCustomer = "ST_AUTO_ Khach ngung";
    public const string Product = "ST_AUTO_SPMAU";
    public const string StoppedProduct = "ST_AUTO_SPNGUNG";
    public const string Fabric = "ST_AUTO_VAI01";
    public const string Trim = "ST_AUTO_PL01";

    public sealed record Order(int Id, string Code);

    /// <summary>Hậu tố ngày để dữ liệu mới không trùng dữ liệu cũ còn trên server.</summary>
    public static readonly string Stamp = DateTime.Now.ToString("MMdd");
    public static string NewOrderCode() => $"ST_AUTO_{Stamp}_DH{UiKit.Next()}";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private static readonly ConcurrentDictionary<string, string> Tokens = new();

    private static string Url(string path) => $"{BaseSystemTest.BaseUrl}/api/v1{path}";
    private static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");

    private static async Task<string> TokenAsync(string role)
    {
        if (Tokens.TryGetValue(role, out var t)) return t;
        var (u, p) = BaseSystemTest.GetAccount(role);
        var r = await Http.PostAsJsonAsync(Url("/common/auth/login"), new { username = u, password = p });
        var body = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        return Tokens[role] = body.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    public static async Task<JsonElement> CallAsync(string role, HttpMethod method, string path, object? data = null, HttpContent? content = null)
    {
        async Task<HttpResponseMessage> SendAsync()
        {
            var req = new HttpRequestMessage(method, Url(path));
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(role));
            req.Content = content ?? (data is null ? null : JsonContent.Create(data));
            try { return await Http.SendAsync(req); }
            catch (Exception e) when (e is HttpRequestException or IOException)
            {   // lỗi mạng nhất thời: thử lại đúng 1 lần với request mới
                var again = new HttpRequestMessage(method, Url(path));
                again.Headers.Authorization = req.Headers.Authorization;
                again.Content = content is null ? (data is null ? null : JsonContent.Create(data)) : null;
                if (content is not null) throw;   // nội dung multipart đã gửi một lần: không phát lại
                return await Http.SendAsync(again);
            }
        }
        var res = await SendAsync();
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            Tokens.TryRemove(role, out _);
            res = await SendAsync();
        }
        var text = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException($"Dữ liệu mồi {method} {path} -> {(int)res.StatusCode}: {text}");
        var root = JsonDocument.Parse(text).RootElement;
        return root.TryGetProperty("data", out var d) ? d.Clone() : default;
    }

    private static Task<JsonElement> GetAsync(string role, string path) => CallAsync(role, HttpMethod.Get, path);
    private static Task<JsonElement> PostAsync(string role, string path, object? data = null) => CallAsync(role, HttpMethod.Post, path, data ?? new { });

    private static readonly SemaphoreSlim CleanGate = new(1, 1);
    private static bool _cleaned;

    /// <summary>
    /// Dọn rác ST_AUTO_ của các lượt chạy trước (đúng 1 lần mỗi tiến trình, trước khi ca đầu tiên dựng dữ liệu): hủy đơn 'Mới' và ngừng NVL còn dùng.
    /// Giao diện chọn đơn / NVL lấy danh sách giới hạn (50 đơn đang chạy, 100 NVL), rác tích tụ sẽ đẩy bản ghi vừa tạo ra khỏi danh sách.
    /// </summary>
    public static async Task CleanStaleAutoDataAsync()
    {
        if (_cleaned) return;
        await CleanGate.WaitAsync();
        try
        {
            if (_cleaned) return;
            for (var round = 0; round < 6; round++)
            {
                var orders = Items(await GetAsync("Admin", "/admin/customer-orders?page=1&pageSize=100&keyword=ST_AUTO_&status=New")).ToList();
                if (orders.Count == 0) break;
                foreach (var o in orders)
                {
                    var id = o.GetProperty("orderId").GetInt32();
                    try
                    {
                        var detail = await GetAsync("Admin", $"/admin/customer-orders/{id}");
                        await PostAsync("Admin", $"/admin/customer-orders/{id}/cancel", new { reason = "ST_AUTO_ don dep", rowVer = detail.GetProperty("rowVer").GetString() });
                    }
                    catch (InvalidOperationException) { }
                }
            }
            // NVL dùng chung (mã ST_AUTO_V-..., ...-XN, ...) phải còn hoạt động; chỉ ngừng NVL từng ca tự sinh (mã ST_AUTO_ + chữ số)
            var perCase = new System.Text.RegularExpressions.Regex(@"^ST_AUTO_[A-Za-z]{0,6}\d{6,}$");
            for (var page = 1; page <= 6; page++)
            foreach (var m in Items(await GetAsync("Admin", $"/admin/materials?page={page}&pageSize=100&keyword=ST_AUTO_&status=DISCONTINUED")))
                if (!perCase.IsMatch(m.GetProperty("materialCode").GetString()!))
                    try { await CallAsync("Admin", HttpMethod.Patch, $"/admin/materials/{m.GetProperty("materialId").GetInt32()}/status", new { status = "ACTIVE" }); }
                    catch (InvalidOperationException) { }
            for (var round = 0; round < 6; round++)
            {
                var mats = Items(await GetAsync("Admin", "/admin/materials?page=1&pageSize=100&keyword=ST_AUTO_&status=ACTIVE"))
                    .Where(m => perCase.IsMatch(m.GetProperty("materialCode").GetString()!)).ToList();
                if (mats.Count == 0) break;
                var changed = 0;
                foreach (var m in mats)
                    try { await CallAsync("Admin", HttpMethod.Patch, $"/admin/materials/{m.GetProperty("materialId").GetInt32()}/status", new { status = "DISCONTINUED" }); changed++; }
                    catch (InvalidOperationException) { }
                if (changed == 0) break;
            }
            // Mã hàng từng ca tự sinh (ST_AUTO_P12345...) dồn lại làm ô chọn mã hàng (chỉ nạp 50 mã đầu) không thấy mã mới: ngừng các mã này
            var perCaseProduct = new System.Text.RegularExpressions.Regex(@"^ST_AUTO_[A-Z]\d{4,}$");
            for (var round = 0; round < 3; round++)
            {
                var prods = Items(await GetAsync("Admin", "/admin/products?page=1&pageSize=100&keyword=ST_AUTO_"))
                    .Where(p => perCaseProduct.IsMatch(p.GetProperty("productCode").GetString()!)
                        && !p.GetProperty("status").GetString()!.Contains("Discontinued", StringComparison.OrdinalIgnoreCase)).ToList();
                if (prods.Count == 0) break;
                var stopped = 0;
                foreach (var p in prods)
                    try { await PostAsync("Admin", $"/admin/products/{p.GetProperty("productId").GetInt32()}/discontinue"); stopped++; }
                    catch (InvalidOperationException) { }
                if (stopped == 0) break;
            }
            _cleaned = true;
        }
        finally { CleanGate.Release(); }
    }

    private static IEnumerable<JsonElement> Items(JsonElement data) =>
        (data.ValueKind == JsonValueKind.Array ? data : data.GetProperty("items")).EnumerateArray();

    private static JsonElement? Find(JsonElement data, string key, string value)
    {
        foreach (var x in Items(data))
            if (string.Equals(x.GetProperty(key).GetString(), value, StringComparison.OrdinalIgnoreCase)) return x;
        return null;
    }

    private static bool IsActive(JsonElement x) =>
        x.GetProperty("status").GetString()!.Equals("Active", StringComparison.OrdinalIgnoreCase);

    public static async Task<int> CustomerAsync(string name = Customer)
    {
        var path = $"/admin/customers?page=1&pageSize=100&keyword={Uri.EscapeDataString(name)}";
        var found = Find(await GetAsync("Admin", path), "customerName", name);
        if (found is null)
        {
            await PostAsync("Admin", "/admin/customers", new
            {
                customerName = name, phone = "09" + Random.Shared.Next(10_000_000, 99_999_999),
                email = $"st_auto{UiKit.Next()}@example.com", defaultAddress = "ST_AUTO_ dia chi",
            });
            found = Find(await GetAsync("Admin", path), "customerName", name);
        }
        return found!.Value.GetProperty("customerId").GetInt32();
    }

    public static async Task<int> StoppedCustomerAsync()
    {
        var id = await CustomerAsync(StoppedCustomer);
        var all = await GetAsync("Admin", $"/admin/customers?page=1&pageSize=100&keyword={Uri.EscapeDataString(StoppedCustomer)}");
        if (IsActive(Find(all, "customerName", StoppedCustomer)!.Value))
            await PostAsync("Admin", $"/admin/customers/{id}/discontinue", new { reason = "ST_AUTO_ du lieu moi" });
        return id;
    }

    private static async Task<JsonElement?> FindProductAsync(string code) =>
        Find(await GetAsync("Admin", $"/admin/products?page=1&pageSize=100&keyword={code}"), "productCode", code);

    public static async Task<int> ProductAsync(string code = Product)
    {
        var found = await FindProductAsync(code);
        if (found is null)
        {
            await PostAsync("Admin", "/admin/products", new { productCode = code, description = "ST_AUTO_ ma hang mau" });
            found = await FindProductAsync(code);
        }
        return found!.Value.GetProperty("productId").GetInt32();
    }

    public static async Task<int> StoppedProductAsync()
    {
        var id = await ProductAsync(StoppedProduct);
        var status = (await FindProductAsync(StoppedProduct))!.Value.GetProperty("status").GetString()!;
        if (!status.Contains("Discontinued", StringComparison.OrdinalIgnoreCase))
            await PostAsync("Admin", $"/admin/products/{id}/discontinue");
        return id;
    }

    public static async Task<int> MaterialAsync(string code = Fabric)
    {
        var path = $"/common/lookups/materials?keyword={code}";
        var found = Find(await GetAsync("Admin", path), "materialCode", code);
        if (found is not null) return found.Value.GetProperty("materialId").GetInt32();
        var fabric = code == Fabric || code.StartsWith("ST_AUTO_V-");
        var created = await PostAsync("Admin", "/admin/materials", new
        {
            materialCode = code, materialName = $"ST_AUTO_ {code}", materialType = fabric ? "FABRIC" : "TRIM",
            unit = fabric ? "m" : "cái", color = code.EndsWith("-XN") ? "Xanh nhạt" : "Trắng", widthM = fabric ? 1.5m : (decimal?)null,
        });
        return created.GetProperty("materialId").GetInt32();
    }

    /// <summary>Đổi mã NVL của file mẫu sang ST_AUTO_ và tạo sẵn trong danh mục, để nhập được trên server mới.</summary>
    public static void DeclareMaterials(XLWorkbook wb)
    {
        var codes = new SortedSet<string>();
        foreach (var ws in wb.Worksheets.ToList())
            foreach (var cell in ws.CellsUsed().Where(c => System.Text.RegularExpressions.Regex.IsMatch(c.GetString(), "^[VT]-[A-Z0-9-]+$")).ToList())
            {
                var renamed = "ST_AUTO_" + cell.GetString();
                cell.Value = renamed;
                codes.Add(renamed);
            }
        foreach (var code in codes) MaterialAsync(code).GetAwaiter().GetResult();
    }

    public const string MarkerProduct = "ST_AUTO_SPBIA2";

    /// <summary>Mã hàng có sẵn định mức và nhóm bìa (nhập từ file mẫu).</summary>
    public static async Task<int> MarkerProductAsync()
    {
        var found = await FindProductAsync(MarkerProduct);
        if (found is not null) return found.Value.GetProperty("productId").GetInt32();
        var id = await ProductAsync(MarkerProduct);
        using var wb = new XLWorkbook(Path.Combine(AppContext.BaseDirectory, "TestData", "product_template.xlsx"));
        wb.Worksheet("Mã hàng").Cell("A4").Value = MarkerProduct;
        DeclareMaterials(wb);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var form = new MultipartFormDataContent { { new ByteArrayContent(ms.ToArray()), "file", "st_auto_mahang.xlsx" } };
        await CallAsync("Admin", HttpMethod.Post, $"/admin/products/{id}/import", content: form);
        return id;
    }

    public static async Task EnsureBasicsAsync()
    {
        await CustomerAsync();
        await ProductAsync();
        await MaterialAsync();
    }

    /// <summary>File "NVL của đơn" (bắt buộc khi tạo đơn trên giao diện).</summary>
    public static byte[] OrderMaterialsWorkbook()
    {
        using var wb = new XLWorkbook();
        void Sheet(string name, string[] header, object[] row)
        {
            var ws = wb.AddWorksheet(name);
            ws.Cell(1, 1).Value = name;
            for (var c = 0; c < header.Length; c++) ws.Cell(3, c + 1).Value = header[c];
            for (var c = 0; c < row.Length; c++) ws.Cell(4, c + 1).Value = XLCellValue.FromObject(row[c]);
        }
        Sheet("NVL của đơn", new[] { "Mã NVL", "Số cần", "Khách cấp", "Ghi chú" },
            new object[] { Fabric, 20, 20, "ST_AUTO_ du lieu moi" });
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>Đơn mới 2 dòng (size S, M), NVL khách cấp đã nhập kho đủ; start = true thì chuyển luôn sang sản xuất.</summary>
    public static async Task<Order> NewOrderAsync(bool start = false, bool withMarkers = false)
    {
        await CleanStaleAutoDataAsync();
        var customerId = await CustomerAsync();
        var productId = withMarkers ? await MarkerProductAsync() : await ProductAsync();
        var colors = withMarkers ? new[] { "Trắng", "Xanh nhạt" } : new[] { "Trắng" };
        var materialId = await MaterialAsync();
        var code = SeedKit.NewOrderCode();
        var saved = await PostAsync("Admin", "/admin/customer-orders", new
        {
            orderCode = code, customerId, receivedDate = Iso(), dueDate = Iso(30),
            deliveryAddress = "ST_AUTO_ dia chi giao", note = "ST_AUTO_ du lieu moi",
            materialBudgetPercent = 30, laborBudgetPercent = 30,
            lines = colors.SelectMany(color => new[] { "S", "M" },
                (color, s) => new { productId, color, sizeCode = s, orderedQty = 10, cmtUnitPrice = 15000 }),
        });
        var orderId = saved.GetProperty("orderId").GetInt32();
        var material = await PostAsync("Admin", "/admin/order-materials",
            new { orderId, materialId, requiredQty = 20, customerQty = 20, note = "ST_AUTO_" });
        var receipt = await PostAsync("WarehouseKeeper", "/warehouse-keeper/material-receipts", new
        {
            orderId, source = "CUSTOMER", receiptDate = Iso(), note = "ST_AUTO_",
            lines = new[] { new { orderMaterialId = material.GetProperty("orderMaterialId").GetInt32(), acceptedQty = 20 } },
        });
        var receiptId = receipt.GetProperty("materialReceiptId").GetInt32();
        var form = new MultipartFormDataContent
        {
            { new StringContent("MaterialReceipt"), "ownerType" },
            { new StringContent(receiptId.ToString()), "ownerId" },
            { new StringContent("DocumentPhoto"), "purpose" },
        };
        var file = new ByteArrayContent(Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "st_auto.png");
        await CallAsync("WarehouseKeeper", HttpMethod.Post, "/common/attachments", content: form);
        await PostAsync("Manager", $"/manager/material-receipts/{receiptId}/confirm");
        if (start)
        {
            var detail = await GetAsync("Admin", $"/admin/customer-orders/{orderId}");
            await PostAsync("Admin", $"/admin/customer-orders/{orderId}/start-production",
                new { rowVer = detail.GetProperty("rowVer").GetString() });
        }
        return new Order(orderId, code);
    }

    /// <summary>Đơn đang sản xuất đã có sản lượng: không tạo được bằng vài API nên tìm đơn sẵn có theo trạng thái.</summary>
    public static async Task<string> OrderWithProgressAsync()
    {
        var data = await GetAsync("Admin", "/admin/customer-orders?page=1&pageSize=100");
        foreach (var status in new[] { "PartiallyDelivered", "InDelivery" })
            if (Items(data).FirstOrDefault(x => x.GetProperty("status").GetString() == status) is { ValueKind: JsonValueKind.Object } o)
                return o.GetProperty("orderCode").GetString()!;
        throw new Xunit.SkipException("Server không có đơn đang sản xuất đã có sản lượng (thiếu dữ liệu mồi): bỏ qua (N/A).");
    }

    /// <summary>Dừng các đơn ST_AUTO_ đang sản xuất để tổ may được nhận đơn mới.</summary>
    public static async Task StopAutoOrdersAsync()
    {
        var data = await GetAsync("Admin", "/admin/customer-orders?page=1&pageSize=100&keyword=ST_AUTO_");
        var open = new[] { "InProduction", "PartiallyDelivered", "InDelivery" };
        foreach (var o in Items(data).Where(o => open.Contains(o.GetProperty("status").GetString())))
        {
            var id = o.GetProperty("orderId").GetInt32();
            var detail = await GetAsync("Admin", $"/admin/customer-orders/{id}");
            try { await PostAsync("Admin", $"/admin/customer-orders/{id}/stop",
                new { reason = "ST_AUTO_ don dep", rowVer = detail.GetProperty("rowVer").GetString() }); }
            catch (InvalidOperationException) { }
        }
    }

    /// <summary>Ngừng các tổ ST_AUTO_ còn hoạt động (rác của lượt chạy bị ngắt); tổ còn người thì server từ chối, bỏ qua.</summary>
    public static async Task DiscontinueAutoTeamsAsync()
    {
        var teams = await GetAsync("Admin", "/admin/teams?includeDiscontinued=true");
        foreach (var t in Items(teams).Where(t => t.GetProperty("teamCode").GetString()!.StartsWith("ST_AUTO_") && IsActive(t)))
            try { await PostAsync("Admin", $"/admin/teams/{t.GetProperty("teamId").GetInt32()}/discontinue"); }
            catch (InvalidOperationException) { }
    }

    public static async Task<int> StoppedTeamAsync()
    {
        var teams = await GetAsync("Admin", "/admin/teams?includeDiscontinued=true");
        var stopped = Items(teams).First(t => t.GetProperty("teamType").GetString() == "Sewing" && !IsActive(t));
        return stopped.GetProperty("teamId").GetInt32();
    }
    // ---------------------------------------------------------------- Chấm công & bảng lương (M12, M13)

    /// <summary>Tháng dựng bảng lương: 11/2026 là tháng đã qua duy nhất chưa khóa (bảng đang Nháp, 0 phiếu).</summary>
    public const string PayrollMonth = "2026-11";
    public const string PayrollMonthUi = "11/2026";
    /// <summary>Công nhân cnmay1 (CNMAY1), mã chấm công 23.</summary>
    public const int WorkerEmployeeId = 18;
    public const int WorkerAttendanceCode = 23;

    private static MultipartFormDataContent XlsxForm(byte[] bytes, string name)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        return new MultipartFormDataContent { { file, "file", name } };
    }

    private static byte[] Workbook(string sheet, params object?[][] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(sheet);
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                if (rows[r][c] is { } v) ws.Cell(r + 1, c + 1).Value = XLCellValue.FromObject(v);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>"Bảng thanh toán lương": một sheet mỗi tổ, tiêu đề hai dòng; tên cột theo mẫu xưởng (docs/CODE_DEVIATIONS.md DEV-MI-09-7).</summary>
    public static byte[] PayrollWorkbook(int attendanceCode = WorkerAttendanceCode, int netPay = 5_000_000) => Workbook("MAY1",
        new object?[] { "STT", "Họ và tên", "SLĐ", "Ngày công SP", "Lương" },
        new object?[] { null, null, null, null, "Thực lĩnh" },
        new object?[] { 1, "Nguyễn Thị Lan", attendanceCode, 23, netPay });

    private static async Task<JsonElement> PayrollOfAsync(string month) =>
        await GetAsync("Accountant", $"/accountant/payrolls?periodMonth={month}");

    private static string? PayrollStatus(JsonElement p) =>
        p.ValueKind == JsonValueKind.Object ? p.GetProperty("status").GetString() : null;

    /// <summary>Mở khóa nút 'Nhập từ Excel': bảng lương đã duyệt / chờ duyệt (do ca trước để lại) được mở lại / rút về Nháp; chưa có bảng lương thì giữ nguyên.</summary>
    public static async Task PayrollUnlockAsync(string month = PayrollMonth)
    {
        JsonElement current = default;
        try { current = await PayrollOfAsync(month); }
        catch (InvalidOperationException) { return; }
        if (PayrollStatus(current) == "Approved")
            await PostAsync("Admin", $"/admin/payrolls/{current.GetProperty("payrollId").GetInt32()}/reopen", new { reason = "ST_AUTO_ mo khoa de nhap lai" });
        else if (PayrollStatus(current) == "PendingApproval")
            await PostAsync("Accountant", $"/accountant/payrolls/{current.GetProperty("payrollId").GetInt32()}/withdraw");
    }

    /// <summary>Đưa bảng lương của <see cref="PayrollMonth"/> về Nháp (mới nhập) hoặc Chờ duyệt, dù trước đó đang ở trạng thái nào.</summary>
    public static async Task<int> PayrollAsync(bool submit, string month = PayrollMonth)
    {
        JsonElement current = default;
        try { current = await PayrollOfAsync(month); }
        catch (InvalidOperationException) { }   // tháng chưa có bảng lương
        if (PayrollStatus(current) == "Approved")
            await PostAsync("Admin", $"/admin/payrolls/{current.GetProperty("payrollId").GetInt32()}/reopen", new { reason = "ST_AUTO_ dung lai du lieu moi" });
        else if (PayrollStatus(current) == "PendingApproval")
            await PostAsync("Accountant", $"/accountant/payrolls/{current.GetProperty("payrollId").GetInt32()}/withdraw");
        await CallAsync("Accountant", HttpMethod.Post, $"/accountant/payrolls/import?periodMonth={month}",
            content: XlsxForm(PayrollWorkbook(), "st_auto_luong.xlsx"));
        var id = (await PayrollOfAsync(month)).GetProperty("payrollId").GetInt32();
        if (submit) await PostAsync("Accountant", $"/accountant/payrolls/{id}/submit");
        return id;
    }

    /// <summary>File quẹt vân tay dự phòng: Mã chấm công, Ngày, Giờ vào, Giờ ra.</summary>
    public static byte[] PunchWorkbook(int attendanceCode, DateTime date) => Workbook("ChamCong",
        new object?[] { "Mã chấm công", "Ngày", "Giờ vào", "Giờ ra" },
        new object?[] { attendanceCode, date.Date, "07:30", "16:30" });

    public static async Task ImportPunchAsync(int attendanceCode, DateTime date) =>
        await CallAsync("Admin", HttpMethod.Post, "/accountant/attendance/import",
            content: XlsxForm(PunchWorkbook(attendanceCode, date), "st_auto_chamcong.xlsx"));

    /// <summary>Đơn xin chấm công bù của tổ MAY1 (tổ phó lập: công nhân không có quyền), Kế toán duyệt.</summary>
    public static async Task<string> ApprovedAttendanceRequestAsync(DateTime day)
    {
        var title = $"ST_AUTO_{Stamp} cham bu " + UiKit.Next();
        var r = await PostAsync("TeamDeputy", "/common/requests", new
        {
            requestType = "AttendanceCorrection", handlerRole = "Accountant", title, content = "ST_AUTO_ quen quet", targetDate = day.ToString("yyyy-MM-dd"),
        });
        var id = r.ValueKind == JsonValueKind.Number ? r.GetInt32() : r.GetProperty("requestId").GetInt32();
        var detail = await GetAsync("Accountant", $"/common/requests/{id}");
        await PostAsync("Accountant", $"/common/request-inbox/{id}/approve", new { note = "ST_AUTO_", rowVer = detail.GetProperty("rowVer").GetString() });
        return title;
    }
}
