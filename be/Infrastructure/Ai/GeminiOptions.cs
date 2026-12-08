namespace NX_MTD.Infrastructure.Ai;

/// <summary>
/// DEV-ALL-148: cấu hình gọi Gemini (mục <c>Gemini</c>). <c>ApiKey</c> là secret: đặt trong User Secrets /
/// <c>appsettings.Development.json</c> (gitignore) hoặc biến môi trường <c>Gemini__ApiKey</c>, không commit.
/// </summary>
public sealed class GeminiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-3.5-flash-lite";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/";
    public int TimeoutSeconds { get; set; } = 90;
    public double Temperature { get; set; } = 0.2;

    /// <summary>Số token suy luận của model; 0 = tắt suy luận (nhanh, rẻ).</summary>
    public int ThinkingBudget { get; set; } = 1024;

    /// <summary>Số công nhân tối đa mỗi lần gọi; tổ đông hơn thì chia nhiều lần để không vượt giới hạn token.</summary>
    /// <summary>Số lần thử lại khi Gemini quá tải hoặc lỗi máy chủ; lần sau chờ lâu hơn lần trước.</summary>
    public int RetryCount { get; set; } = 2;
    public int RetryDelaySeconds { get; set; } = 2;

    public int BatchSize { get; set; } = 20;

    /// <summary>Token đầu ra dành cho mỗi công nhân (lý do tối đa 250 ký tự), cộng với <see cref="ThinkingBudget"/>.</summary>
    public int OutputTokensPerWorker { get; set; } = 300;
}
