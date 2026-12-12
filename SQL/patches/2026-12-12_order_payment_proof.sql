/* =====================================================================================
   Patch 12/12/2026 — DEV-ALL-239: ảnh chứng từ cho lần thanh toán đơn hàng (Attachment.OwnerType = 'ORDER_PAYMENT').
   Chạy lại nhiều lần được.

   Chạy: sqlcmd -S localhost -E -C -I -f 65001 -b -d NXMTD -i SQL/patches/2026-12-12_order_payment_proof.sql
   ===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
ALTER TABLE dbo.Attachment DROP CONSTRAINT IF EXISTS CK_Attachment_Owner;
ALTER TABLE dbo.Attachment ADD CONSTRAINT CK_Attachment_Owner CHECK (OwnerType IN ('REQUEST','PURCHASE_ORDER','MATERIAL_RECEIPT',
    'MATERIAL_RETURN','DEFECT_RECORD','DISPATCH_NOTE','VEHICLE_TRIP','PAYROLL','ACCOUNTING_PERIOD','ATTENDANCE_IMPORT','ORDER_PAYMENT'));
COMMIT;
GO
