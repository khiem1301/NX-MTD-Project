namespace NX_MTD.Domain.Constants;

/// <summary>
/// Giới hạn độ dài chữ dùng chung (DEV-ALL-72). FE giữ cùng giá trị ở <c>src/constants/limits.ts</c>.
/// </summary>
public static class TextLimits
{
    /// <summary>Mọi ô "Lý do" (từ chối, trả lại, lệch số, sửa sau hạn…); khớp các cột lý do NVARCHAR(500).</summary>
    public const int Reason = 500;

    /// <summary>Mật khẩu mới khi đổi mật khẩu.</summary>
    public const int Password = 50;
}

/// <summary>
/// DEV-ALL-240: mức cao nhất hệ thống nhận khi tạo / sửa đơn hàng; trần Admin đặt không được vượt, chưa đặt thì áp đúng
/// mức này. FE giữ cùng giá trị ở <c>features/orders/utils/orderValidation.ts</c>.
/// </summary>
public static class OrderInputCeiling
{
    public const int MaxQtyPerSize = 1_000_000;
    public const decimal MaxUnitPrice = 100_000_000m;
}

/// <summary>
/// DEV-ALL-252: trần số suất ăn và đơn giá suất ăn một ngày. Cột đếm là INT, giá DECIMAL(18,2) và tổng tiền = số suất × đơn giá nên
/// phải chặn từ đầu vào để phép nhân không tràn. FE giữ cùng giá trị ở <c>features/meal/constants.ts</c>.
/// </summary>
public static class MealInputLimits
{
    /// <summary>Số suất của một tổ / suất khách một ngày.</summary>
    public const int MaxCount = 100_000;

    /// <summary>Đơn giá một suất (đồng).</summary>
    public const decimal MaxPrice = 10_000_000m;
}

/// <summary>Giá trị lớn nhất cột số lưu được; vượt quá thì SQL báo tràn (500) nên validator chặn trước.</summary>
public static class NumericLimits
{
    /// <summary>Tiền: DECIMAL(18,2).</summary>
    public const decimal MaxMoney = 9_999_999_999_999_999.99m;

    /// <summary>Số lượng NVL: DECIMAL(18,3).</summary>
    public const decimal MaxQuantity = 999_999_999_999_999.999m;
}
