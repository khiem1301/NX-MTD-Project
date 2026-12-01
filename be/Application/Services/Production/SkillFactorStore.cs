using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-213: hệ số quy đổi TGQĐ theo bậc, lưu một dòng SystemSetting dạng "1=1;2=1.07;3=1.14;4=1.21". Bậc không có
/// trong chuỗi là chưa cấu hình. Chưa có khóa (DB cũ) thì dùng hệ số của file quy trình công nghệ.
/// </summary>
public static class SkillFactorStore
{
    private const char PairSeparator = ';';
    private const char ValueSeparator = '=';

    private static readonly IReadOnlyDictionary<byte, decimal> Defaults =
        new Dictionary<byte, decimal> { [1] = 1m, [2] = 1.07m, [3] = 1.14m, [4] = 1.21m };

    public static async Task<IReadOnlyDictionary<byte, decimal>> LoadAsync(IUnitOfWork uow, CancellationToken ct)
    {
        var raw = await uow.Repository<SystemSetting>().Query().AsNoTracking()
            .Where(s => s.SettingKey == SettingKeys.OperationSkillFactors)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync(ct);
        return raw is null ? Defaults : Parse(raw);
    }

    public static string Format(IEnumerable<KeyValuePair<byte, decimal>> factors) =>
        string.Join(PairSeparator, factors.OrderBy(f => f.Key)
            .Select(f => string.Create(CultureInfo.InvariantCulture, $"{f.Key}{ValueSeparator}{f.Value:0.####}")));

    private static Dictionary<byte, decimal> Parse(string raw)
    {
        var factors = new Dictionary<byte, decimal>();
        foreach (var pair in raw.Split(PairSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split(ValueSeparator);
            if (parts.Length == 2
                && byte.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var level)
                && decimal.TryParse(parts[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var factor)
                && factor > 0)
                factors[level] = factor;
        }
        return factors;
    }
}
