using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-239: ảnh chứng từ một lần thanh toán đơn hàng (OwnerType = ORDER_PAYMENT, mục đích PAYMENT_PROOF). Admin, Kế toán
/// xem được; Kế toán thêm / gỡ trong thời hạn còn sửa được lần thanh toán đó.
/// </summary>
public sealed class OrderPaymentAttachmentAccess : IAttachmentOwnerAccess
{
    private const int MaxPhotos = 5;

    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public OrderPaymentAttachmentAccess(IUnitOfWork uow, ICurrentUser user, IClock clock)
    {
        _uow = uow; _user = user; _clock = clock;
    }

    public string OwnerType => AttachmentOwnerTypes.OrderPayment;

    public async Task<bool> CanReadAsync(int ownerId, CancellationToken ct) =>
        _user.Role is Roles.Admin or Roles.Accountant && await FindAsync(ownerId, ct) is not null;

    public async Task<bool> CanWriteAsync(int ownerId, CancellationToken ct) =>
        _user.Role == Roles.Accountant && await FindAsync(ownerId, ct) is { } payment
        && OrderPaymentService.IsEditable(payment, _clock.Now);

    public bool CanWritePurpose(string purpose) => purpose == AttachmentPurposes.PaymentProof;

    public Task<int> MaxFilesAsync(CancellationToken ct) => Task.FromResult(MaxPhotos);

    private Task<OrderPayment?> FindAsync(int orderPaymentId, CancellationToken ct) =>
        _uow.Repository<OrderPayment>().Query().AsNoTracking().FirstOrDefaultAsync(p => p.OrderPaymentId == orderPaymentId, ct);
}
