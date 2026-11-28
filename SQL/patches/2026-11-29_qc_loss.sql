/* =====================================================================================
   DEV-ALL-212: phiếu "QA/QC làm mất" (DefectRecord.DefectType = 'QC_LOSS') trừ sản phẩm hoàn thiện của tổ.
   - DefectRecord.OperationId cho phép NULL: phiếu QC_LOSS không có công đoạn (UI hiện mục cố định "Kiểm hoàn thiện (QA/QC)"),
     các loại khác vẫn bắt buộc công đoạn (CK_DR_Operation).
   - CK_DR_Type thêm 'QC_LOSS'; CK_DR_Rate: phiếu QC_LOSS không cần đơn giá (không trừ tiền).
   - QcBatch.DefectRecordId (có thể NULL): dòng QC âm do phiếu QC_LOSS sinh ra để trừ SP hoàn thiện của tổ; mỗi phiếu tối đa một
     dòng (UX_QC_Defect). CK_QC_Qty: số lượng khác 0, và chỉ dòng gắn phiếu mới được âm.
   - vw_KpiDailyResult: số hàng lỗi (DefectQty) không tính phiếu QC_LOSS (lỗi của QA/QC, không phải lỗi của tổ).
   Chạy lại không lỗi. DB dựng mới từ NX-MTD_Database.sql không cần chạy.
   Lệnh (PowerShell, tại thư mục gốc dự án):
     sqlcmd -S localhost -E -C -I -f 65001 -b -d NXMTD -i SQL\patches\2026-11-29_qc_loss.sql
   ===================================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- 1) DefectRecord: công đoạn không bắt buộc với QC_LOSS, loại mới, không cần đơn giá
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DefectRecord') AND name = N'OperationId' AND is_nullable = 0)
    ALTER TABLE dbo.DefectRecord ALTER COLUMN OperationId INT NULL;
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_DR_Type' AND parent_object_id = OBJECT_ID(N'dbo.DefectRecord'))
    ALTER TABLE dbo.DefectRecord DROP CONSTRAINT CK_DR_Type;
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_DR_Rate' AND parent_object_id = OBJECT_ID(N'dbo.DefectRecord'))
    ALTER TABLE dbo.DefectRecord DROP CONSTRAINT CK_DR_Rate;
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_DR_Operation' AND parent_object_id = OBJECT_ID(N'dbo.DefectRecord'))
    ALTER TABLE dbo.DefectRecord DROP CONSTRAINT CK_DR_Operation;
GO
ALTER TABLE dbo.DefectRecord ADD CONSTRAINT CK_DR_Type
    CHECK (DefectType IN ('REWORK','SCRAP','OUTPUT_ERR','QC_LOSS'));
ALTER TABLE dbo.DefectRecord ADD CONSTRAINT CK_DR_Rate
    CHECK (DefectType IN ('REWORK','QC_LOSS') OR PieceRateId IS NOT NULL);
ALTER TABLE dbo.DefectRecord ADD CONSTRAINT CK_DR_Operation
    CHECK ((DefectType = 'QC_LOSS' AND OperationId IS NULL) OR (DefectType <> 'QC_LOSS' AND OperationId IS NOT NULL));
GO

-- 2) QcBatch: dòng âm gắn với phiếu QC_LOSS
IF COL_LENGTH(N'dbo.QcBatch', N'DefectRecordId') IS NULL
    ALTER TABLE dbo.QcBatch ADD DefectRecordId INT NULL
        CONSTRAINT FK_QC_DefectRecord REFERENCES dbo.DefectRecord(DefectRecordId);
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_QC_Qty' AND parent_object_id = OBJECT_ID(N'dbo.QcBatch'))
    ALTER TABLE dbo.QcBatch DROP CONSTRAINT CK_QC_Qty;
GO
ALTER TABLE dbo.QcBatch ADD CONSTRAINT CK_QC_Qty
    CHECK (FinishedQty <> 0 AND (FinishedQty > 0 OR DefectRecordId IS NOT NULL));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_QC_Defect' AND object_id = OBJECT_ID(N'dbo.QcBatch'))
    CREATE UNIQUE INDEX UX_QC_Defect ON dbo.QcBatch(DefectRecordId) WHERE DefectRecordId IS NOT NULL;
GO

-- 3) vw_KpiDailyResult: bỏ phiếu QC_LOSS khỏi số hàng lỗi của tổ
CREATE OR ALTER VIEW dbo.vw_KpiDailyResult
AS
SELECT  k.KpiTargetId, k.SewingTeamId, k.OrderId, k.ProductId, dd.WorkDate,
        CAST(tg.DailyTarget AS DECIMAL(18,2)) AS DailyTarget,
        ISNULL(q.FinishedQty, 0) AS FinishedQty,
        ISNULL(d.DefectQty, 0) AS DefectQty,
        CASE WHEN ISNULL(q.FinishedQty, 0) + ISNULL(d.DefectQty, 0) = 0 THEN 0
             ELSE CAST(100.0 * ISNULL(d.DefectQty, 0) / (ISNULL(q.FinishedQty, 0) + ISNULL(d.DefectQty, 0)) AS DECIMAL(5,2)) END AS DefectRatePct,
        CASE WHEN ISNULL(tg.DailyTarget, 0) = 0 THEN NULL
             ELSE CAST(100.0 * ISNULL(q.FinishedQty, 0) / tg.DailyTarget AS DECIMAL(9,2)) END AS PercentAchieved
FROM dbo.KpiTarget k
CROSS APPLY (SELECT x.WorkDate FROM dbo.KpiDailyTarget x WHERE x.KpiTargetId = k.KpiTargetId
             UNION
             SELECT b.WorkDate
             FROM dbo.QcBatch b JOIN dbo.OrderLine ol ON ol.OrderLineId = b.OrderLineId
             WHERE b.SewingTeamId = k.SewingTeamId AND ol.OrderId = k.OrderId AND ol.ProductId = k.ProductId
               AND b.WorkDate BETWEEN k.StartDate AND k.EndDate) dd
LEFT JOIN dbo.KpiDailyTarget p ON p.KpiTargetId = k.KpiTargetId AND p.WorkDate = dd.WorkDate
CROSS APPLY (SELECT CASE WHEN p.TargetQty IS NOT NULL THEN 1.0 * p.TargetQty
                         WHEN EXISTS (SELECT 1 FROM dbo.KpiDailyTarget y WHERE y.KpiTargetId = k.KpiTargetId) THEN NULL
                         ELSE 1.0 * k.TargetFinishedQty / k.WorkingDays END AS DailyTarget) tg
OUTER APPLY (SELECT SUM(b.FinishedQty) AS FinishedQty
             FROM dbo.QcBatch b JOIN dbo.OrderLine ol ON ol.OrderLineId = b.OrderLineId
             WHERE b.SewingTeamId = k.SewingTeamId AND ol.OrderId = k.OrderId AND ol.ProductId = k.ProductId
               AND b.WorkDate = dd.WorkDate) q
OUTER APPLY (SELECT SUM(dr.Quantity) AS DefectQty
             FROM dbo.DefectRecord dr JOIN dbo.OrderLine ol ON ol.OrderLineId = dr.OrderLineId
             WHERE dr.SewingTeamId = k.SewingTeamId AND ol.OrderId = k.OrderId AND ol.ProductId = k.ProductId
               AND dr.WorkDate = dd.WorkDate AND dr.Status <> 'CANCELLED' AND dr.DefectType <> 'QC_LOSS') d;
GO

PRINT N'Đã thêm phiếu QC_LOSS: DefectRecord.OperationId NULL, QcBatch.DefectRecordId, cập nhật vw_KpiDailyResult.';
GO
