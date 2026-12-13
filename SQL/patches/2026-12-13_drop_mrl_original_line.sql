/* =====================================================================================
   Patch 13/12/2026 — DEV-ALL-241: bỏ MaterialReceiptLine.OriginalReceiptLineId (FK_MRL_OrigLine).
   Dòng phiếu bù truy về dòng gốc qua MaterialReceipt.ShortageRequestId -> RequestLine.MaterialReceiptLineId.
   Chạy lại nhiều lần được. DB dựng mới từ NX-MTD_Database.sql không cần chạy.

   Chạy: sqlcmd -S localhost -E -C -I -f 65001 -b -d NXMTD -i SQL/patches/2026-12-13_drop_mrl_original_line.sql
   ===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
ALTER TABLE dbo.MaterialReceiptLine DROP CONSTRAINT IF EXISTS FK_MRL_OrigLine;
ALTER TABLE dbo.MaterialReceiptLine DROP COLUMN IF EXISTS OriginalReceiptLineId;
COMMIT;
GO
