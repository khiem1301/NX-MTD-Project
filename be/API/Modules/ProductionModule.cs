using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Services;
using NX_MTD.Infrastructure.Excel;
using NX_MTD.Infrastructure.Jobs;

namespace NX_MTD.API.Modules;

/// <summary>
/// Luồng may + QC (KI-01…KI-11): công đoạn, đơn giá, phân công, sản lượng, QC, hàng hỏng. Minh làm hộ Kiều vì Kiều
/// chưa code — xem DEV-KI-xx trong docs/CODE_DEVIATIONS.md. Đăng ký bằng một dòng trong Program.cs.
/// </summary>
public static class ProductionModule
{
    public static IServiceCollection AddProductionModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IOutputQueryService, OutputQueryService>();   // KI-10
        services.AddScoped<ProductionGuard>();
        services.AddScoped<IPieceRateService, PieceRateService>();
        services.AddScoped<IProductRateService, ProductRateService>();
        services.AddScoped<IProductRateBudgetService, ProductRateBudgetService>();
        services.AddSingleton<IExcelOperationParser, ClosedXmlOperationParser>();
        services.AddScoped<IOperationService, OperationService>();
        services.AddScoped<ISkillFactorService, SkillFactorService>();
        services.AddScoped<IOperationGroupService, OperationGroupService>();
        services.AddScoped<IOperationAssignmentService, OperationAssignmentService>();
        services.AddScoped<IOrderLineTeamService, OrderLineTeamService>();
        services.AddScoped<IOutputService, OutputService>();
        services.AddScoped<IQcBatchService, QcBatchService>();
        services.AddScoped<IDefectService, DefectService>();
        services.AddScoped<IEndOfOrderService, EndOfOrderService>();
        services.AddScoped<IRequestTypeHandler, ReplacementCuttingRequestHandler>();   // KI-09
        services.AddScoped<IRequestTypeHandler, DefectiveMaterialRequestHandler>();    // NVL lỗi: duyệt → kiểm tồn → phiếu xin / đơn mua
        return services;
    }
}
