using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Integration.Tests.Seed;

public sealed class B8Context
{
    public CustomerOrder O1 { get; set; } = null!;
    public OrderLine Ol1 { get; set; } = null!;
    public ProductComponentMaterial Pcm1 { get; set; } = null!;
    public Material M1 { get; set; } = null!;   // FABRIC V-0001
    public Material M2 { get; set; } = null!;   // TRIM PL-0001
    public Material M3 { get; set; } = null!;   // chưa có tồn
    public Material M9 { get; set; } = null!;   // SCRAP
    public WorkOrder Wo { get; set; } = null!;  // lệnh cắt của O1 (tổ TC)
    public Account TlS2 { get; set; } = null!;  // tl_s2 — T_SEW02
}

/// <summary>SEED-B8: đơn O1, dòng OL1, tồn M1=500 / M2=1000 / BTP(OL1,PCM1)=200 ghi qua usp_Stock_Post.</summary>
public sealed partial class TestDataSeeder
{
    private static string Rnd(string prefix) => prefix + Guid.NewGuid().ToString("N")[..10];

    public async Task<B8Context> SeedBatch8BaseAsync(B2Context b, S0Context s0, CancellationToken ct = default)
    {
        var k = new B8Context { M1 = b.Ma1, M2 = b.Ma3, M3 = b.Ma2, Pcm1 = b.Pr1Norm };
        k.TlS2 = await S0PersonAsync("tl_s2", "S0-B8-TLS2", "Tổ Trưởng May Hai", RoleCodes.TeamLeader, PayTypes.Monthly,
            s0.TSew02.TeamId, null, _hasher.Hash(S0Context.Password), ct);

        k.M9 = Mat(Rnd("PHE-"), "Vải vụn B8", MaterialTypes.Scrap, "", MaterialTypes.ScrapDecimalUnit, null, MaterialStatuses.Active);
        _db.Materials.Add(k.M9);

        k.O1 = new CustomerOrder
        {
            OrderCode = Rnd("DH-B8-"), CustomerId = b.Cu1.CustomerId, ReceivedDate = _t.AddDays(-10), DueDate = _t.AddDays(30),
            Status = OrderStatuses.InProduction, MaterialStatus = OrderMaterialStatuses.Partial, DeliveryAddress = "KCN B8", CreatedAt = _now,
        };
        _db.CustomerOrders.Add(k.O1);
        await _db.SaveChangesAsync(ct);

        k.Ol1 = new OrderLine { OrderId = k.O1.OrderId, ProductVariantId = b.Pr1VarM.ProductVariantId, ProductId = b.Pr1.ProductId, OrderedQty = 1000, CmtUnitPrice = 25_000m };
        _db.OrderLines.Add(k.Ol1);
        var om1 = new OrderMaterial { OrderId = k.O1.OrderId, MaterialId = k.M1.MaterialId, RequiredQty = 2000m, CustomerQty = 2000m };
        var om2 = new OrderMaterial { OrderId = k.O1.OrderId, MaterialId = k.M2.MaterialId, RequiredQty = 5000m, CustomerQty = 5000m };
        _db.OrderMaterials.AddRange(om1, om2);
        await _db.SaveChangesAsync(ct);
        _db.OrderLineTeams.Add(new OrderLineTeam { OrderLineId = k.Ol1.OrderLineId, SewingTeamId = s0.TSew01.TeamId, AssignedAt = _now });

        var op = await InsertOpAsync(b.Pr1.ProductId, Rnd("OP-"), 1, true, OperationStatuses.Active, null, ct);
        _db.OperationAssignments.Add(new OperationAssignment
        {
            SewingTeamId = s0.TSew01.TeamId, OrderId = k.O1.OrderId, OperationId = op.OperationId, WorkerId = s0.W1.EmployeeId, ValidFrom = _t.AddDays(-1), AssignedAt = _now,
        });
        k.Wo = new WorkOrder
        {
            WorkOrderCode = Rnd("LC-B8-"), OrderId = k.O1.OrderId, ProductId = b.Pr1.ProductId, CuttingTeamId = s0.TCut01.TeamId,
            DueDate = _t.AddDays(10), Status = WorkOrderStatuses.Cutting, CreatedAt = _now,
        };
        _db.WorkOrders.Add(k.Wo);

        var m1Have = await _db.StockBalances.AsNoTracking()
            .Where(x => x.WarehouseType == WarehouseTypes.Material && x.MaterialId == k.M1.MaterialId).Select(x => (decimal?)x.OnHandQty).SingleOrDefaultAsync(ct) ?? 0m;
        var receipt = new MaterialReceipt
        {
            ReceiptCode = Rnd("PN-B8-"), OrderId = k.O1.OrderId, Source = MaterialSources.Customer, ReceiptDate = _t.AddDays(-1),
            Status = ReceiptStatuses.Confirmed, SubmittedAt = _now.AddDays(-1), ConfirmedBy = s0.Wh.EmployeeId, ConfirmedAt = _now.AddDays(-1),
        };
        _db.MaterialReceipts.Add(receipt);
        await _db.SaveChangesAsync(ct);
        _db.MaterialReceiptLines.AddRange(
            new MaterialReceiptLine { MaterialReceiptId = receipt.MaterialReceiptId, OrderMaterialId = om1.OrderMaterialId, AcceptedQty = 500m - m1Have },
            new MaterialReceiptLine { MaterialReceiptId = receipt.MaterialReceiptId, OrderMaterialId = om2.OrderMaterialId, AcceptedQty = 1000m });
        await _db.SaveChangesAsync(ct);

        await PostAsync8(WarehouseTypes.Material, k.M1.MaterialId, null, null, StockDocTypes.MaterialReceipt, receipt.MaterialReceiptId, 500m - m1Have, _t.AddDays(-1), ct);
        await PostAsync8(WarehouseTypes.Material, k.M2.MaterialId, null, null, StockDocTypes.MaterialReceipt, receipt.MaterialReceiptId, 1000m, _t.AddDays(-1), ct);
        await PostAsync8(WarehouseTypes.SemiFinished, null, k.Ol1.OrderLineId, k.Pcm1.ProductComponentMaterialId, StockDocTypes.CutHandover, k.O1.OrderId, 200m, _t.AddDays(-1), ct);
        return k;
    }

    public Task PostAsync8(string warehouseType, int? materialId, int? orderLineId, int? pcmId, string docType, int docId, decimal qty, DateOnly date,
        CancellationToken ct = default) => _db.Database.ExecuteSqlInterpolatedAsync($"""
            EXEC dbo.usp_Stock_Post @WarehouseType = {warehouseType}, @MaterialId = {materialId}, @OrderLineId = {orderLineId},
                @ProductComponentMaterialId = {pcmId}, @StockBalanceId = {null}, @SourceDocType = {docType}, @SourceDocId = {docId},
                @SourceLineId = {null}, @QtyChange = {qty}, @TransactionDate = {date};
            """, ct);
}
