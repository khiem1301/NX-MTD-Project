using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NX_MTD.API.Common;
using NX_MTD.Application.Common;
using NX_MTD.Domain.Constants;

namespace NX_MTD.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next; _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try { await _next(context); }
        // Client bỏ request (đóng tab, tải lại trang): SqlClient hủy truy vấn đang chạy bằng SqlException thay vì OperationCanceledException.
        catch (Exception ex) when (context.RequestAborted.IsCancellationRequested && ex is OperationCanceledException or SqlException) { }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            // Tệp vượt giới hạn của API tải lên (RequestSizeLimit): báo như lỗi dung lượng ảnh thay vì lỗi hệ thống.
            _logger.LogWarning(ex, "Request body too large on {Method} {Path}", context.Request.Method, context.Request.Path);
            await Write(context, StatusCodes.Status413PayloadTooLarge, ApiResponses.Failure(ErrorCodes.AttachmentFileTooLarge,
                string.Format(Messages.AttachmentFileTooLarge,
                context.RequestServices.GetRequiredService<IOptions<AttachmentOptions>>().Value.MaxFileMb)));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict");
            await Write(context, StatusCodes.Status409Conflict,
                ApiResponses.Failure(ErrorCodes.CommonConcurrencyConflict, Messages.ConcurrencyConflict));
        }
        catch (DbUpdateException ex) when (MapSql(ex.InnerException as SqlException) is { } mapped)
        {
            _logger.LogWarning(ex, "Database rule violated: {Code}", mapped.Code);
            await Write(context, StatusCodes.Status409Conflict, ApiResponses.Failure(mapped.Code, mapped.Message));
        }
        catch (SqlException ex) when (MapSql(ex) is { } mapped)   // lỗi từ thủ tục (ExecuteSql)
        {
            _logger.LogWarning(ex, "Database rule violated: {Code}", mapped.Code);
            await Write(context, StatusCodes.Status409Conflict, ApiResponses.Failure(mapped.Code, mapped.Message));
        }
        catch (Exception ex) when (HasSqlError(ex, 8115, 2628, 8152))
        {
            // Lưới cuối: số tràn kiểu cột / chuỗi dài hơn cột mà validator chưa chặn là lỗi dữ liệu vào, không phải lỗi hệ thống.
            _logger.LogWarning(ex, "Value out of column range on {Method} {Path}", context.Request.Method, context.Request.Path);
            await Write(context, StatusCodes.Status400BadRequest,
                ApiResponses.Failure(ErrorCodes.CommonValidation, Messages.ValueOutOfRange));
        }
        catch (Exception ex) when (IsLockConflict(ex))
        {
            _logger.LogWarning(ex, "Lock conflict on {Method} {Path}", context.Request.Method, context.Request.Path);
            await Write(context, StatusCodes.Status409Conflict,
                ApiResponses.Failure(ErrorCodes.CommonConcurrencyConflict, Messages.ConcurrencyConflict));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
            await Write(context, StatusCodes.Status500InternalServerError,
                ApiResponses.Failure(ErrorCodes.CommonInternalError, Messages.InternalError));
        }
    }

    /// <summary>Trigger / thủ tục khai trong SQL/NX-MTD_Database.sql; thêm trigger mới có THROW thì bổ sung vào đây.</summary>
    private static readonly HashSet<string> SchemaRuleSources = new(StringComparer.OrdinalIgnoreCase)
    {
        "trg_AttendanceAdjustment_PeriodLock", "trg_AttendanceLog_Guard", "trg_CutHandoverLine_Check", "trg_CuttingLayLine_Check",
        "trg_DailyMeal_GuestCutoff", "trg_DefectRecord_Check", "trg_DefectRecord_PeriodLock", "trg_DispatchNoteLine_Check",
        "trg_Employee_TeamLeadership", "trg_FgHandoverLine_Check", "trg_MaterialIssueLine_Check", "trg_MaterialIssue_Check",
        "trg_MaterialReceiptLine_Check", "trg_MaterialReturnLine_Check", "trg_MealRegistration_Cutoff", "trg_MonthlyCost_PeriodLock",
        "trg_OperationAssignment_Check", "trg_OutputRecord_Check", "trg_OutputRecord_PeriodLock", "trg_PieceRate_Approved",
        "trg_ProductMarkerRatio_Check", "trg_ProductMarker_Check", "trg_PurchaseOrderLine_Check", "trg_QcBatch_PeriodLock",
        "trg_RequestLine_Check", "trg_StockBalance_Check", "trg_StockTransaction_AppendOnly", "trg_StockTransaction_PostOnly",
        "trg_StocktakeLine_Check", "trg_TeamMeal_Cutoff", "trg_WorkAllocation_Check", "trg_WorkOrderLine_Check",
        "usp_Attendance_ApplyAdjustment", "usp_Attendance_IngestBatch", "usp_Attendance_MapCode", "usp_Attendance_RebuildTimesheet",
        "usp_Stock_Post",
    };

    /// <summary>Deadlock (1205) hoặc hết hạn chờ khóa (1222); EF bọc lỗi tạm thời nhiều lớp nên phải dò cả InnerException.</summary>
    private static bool IsLockConflict(Exception ex) => HasSqlError(ex, 1205, 1222);

    private static bool HasSqlError(Exception? ex, params int[] numbers)
    {
        for (; ex is not null; ex = ex.InnerException)
            if (ex is SqlException sql && numbers.Contains(sql.Number)) return true;
        return false;
    }

    private static (string Code, string Message)? MapSql(SqlException? sql) => sql?.Number switch
    {
        2601 or 2627 => (ErrorCodes.CommonDuplicate, Messages.Duplicate),
        547 => (ErrorCodes.CommonConstraintViolation, Messages.ConstraintViolation),
        // THROW 5xxxx của trigger / thủ tục trong schema là câu tiếng Việt cho người dùng; lỗi từ nguồn khác không đưa nguyên văn ra ngoài.
        >= 50000 => (ErrorCodes.CommonDbRule, SchemaRuleSources.Contains(sql.Procedure.Split('.')[^1]) ? sql.Message : Messages.DbRule),
        _ => null,
    };

    private static Task Write(HttpContext context, int status, ApiFailure body)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(body);
    }
}
