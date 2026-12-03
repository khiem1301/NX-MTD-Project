using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-213: chia giá tổng của quy trình cho từng công đoạn như file Excel của phòng kỹ thuật:
/// TGQĐ = TGCT × hệ số bậc; đơn giá = giá tổng / tổng TGQĐ × TGQĐ của công đoạn.
/// </summary>
public static class OperationPricing
{
    private const int RateDecimals = 2;   // cột PieceRate.Rate

    public static decimal ConvertedTime(decimal standardTimeSec, decimal factor) => standardTimeSec * factor;

    /// <summary>TGQĐ của công đoạn đã lưu; null khi thiếu bậc, thiếu TGCT hoặc bậc chưa có hệ số.</summary>
    public static decimal? ConvertedTimeOf(Operation operation, IReadOnlyDictionary<byte, decimal> factors) =>
        operation is { SkillLevel: { } skill, StandardTimeSec: { } time } && time > 0 && factors.TryGetValue(skill, out var factor)
            ? ConvertedTime(time, factor)
            : null;

    /// <summary>Làm tròn từng dòng 2 số lẻ (đúng số Excel hiển thị) nên tổng các dòng có thể lệch giá tổng vài phần trăm đồng.</summary>
    public static decimal Rate(decimal totalPrice, decimal totalConvertedTime, decimal convertedTime) =>
        Math.Round(totalPrice * convertedTime / totalConvertedTime, RateDecimals, MidpointRounding.AwayFromZero);
}
