using System.Globalization;

namespace NX_MTD.Application.Common;

/// <summary>
/// Nội dung đơn "Chấm công bù" (DEV-ALL-249). Bảng Request không có cột nhân viên nên mã nhân viên, giờ vào / ra chung và ghi chú
/// được ghi thành các dòng có nhãn trong <c>Request.Content</c>; Kế toán mở đơn thì hệ thống đọc lại để điền sẵn.
/// <code>
/// Nhân viên: CN001, CN002
/// Giờ vào: 07:30
/// Giờ ra: 16:30
/// Ghi chú: Quên quẹt thẻ
/// </code>
/// Bản FE (<c>attendanceCorrection.ts</c>) dựng và đọc đúng định dạng này; đổi nhãn ở đây phải đổi cả bên kia.
/// </summary>
public sealed record AttendanceCorrectionContent(
    IReadOnlyList<string> EmployeeCodes, TimeOnly? CheckIn, TimeOnly? CheckOut, string? Note)
{
    public const string EmployeesLabel = "Nhân viên:";
    public const string CheckInLabel = "Giờ vào:";
    public const string CheckOutLabel = "Giờ ra:";
    public const string NoteLabel = "Ghi chú:";

    /// <summary>Số nhân viên tối đa một đơn (vừa trong 2000 ký tự của cột Content).</summary>
    public const int MaxEmployees = 100;

    private const string TimeFormat = "HH:mm";

    /// <summary>Đọc nội dung đơn; trả null khi không có dòng "Nhân viên:" (đơn viết tay kiểu cũ).</summary>
    public static AttendanceCorrectionContent? TryParse(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;

        var lines = content.Replace("\r\n", "\n").Split('\n');
        List<string>? codes = null;
        TimeOnly? checkIn = null, checkOut = null;
        string? note = null;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (TryValue(line, EmployeesLabel, out var employees))
                codes = employees.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            else if (TryValue(line, CheckInLabel, out var checkInText)) checkIn = ParseTime(checkInText);
            else if (TryValue(line, CheckOutLabel, out var checkOutText)) checkOut = ParseTime(checkOutText);
            else if (TryValue(line, NoteLabel, out var noteText))
            {
                // Ghi chú là phần cuối, có thể nhiều dòng.
                note = string.Join('\n', new[] { noteText }.Concat(lines.Skip(i + 1))).Trim();
                break;
            }
        }

        if (codes is null) return null;
        return new AttendanceCorrectionContent(codes, checkIn, checkOut, string.IsNullOrEmpty(note) ? null : note);
    }

    /// <summary>Dựng nội dung đơn đúng định dạng <see cref="TryParse"/> đọc được.</summary>
    public string Build()
    {
        var lines = new List<string> { $"{EmployeesLabel} {string.Join(", ", EmployeeCodes)}" };
        if (CheckIn is { } checkIn) lines.Add($"{CheckInLabel} {checkIn.ToString(TimeFormat, CultureInfo.InvariantCulture)}");
        if (CheckOut is { } checkOut) lines.Add($"{CheckOutLabel} {checkOut.ToString(TimeFormat, CultureInfo.InvariantCulture)}");
        if (!string.IsNullOrWhiteSpace(Note)) lines.Add($"{NoteLabel} {Note.Trim()}");
        return string.Join('\n', lines);
    }

    private static bool TryValue(string line, string label, out string value)
    {
        if (line.StartsWith(label, StringComparison.OrdinalIgnoreCase))
        {
            value = line[label.Length..].Trim();
            return true;
        }
        value = string.Empty;
        return false;
    }

    private static TimeOnly? ParseTime(string text) =>
        TimeOnly.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ? time : null;
}
