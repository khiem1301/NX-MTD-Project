/* =====================================================================================
   DEV-ALL-224: % tiền gia công của đơn cho mua NVL; % đơn giá CMT cho trả công (cả đơn). Chạy lại không lỗi.
   Lệnh (PowerShell, tại thư mục gốc dự án):
     sqlcmd -S localhost -E -C -I -f 65001 -b -d NXMTD -i SQL\patches\2026-12-03_order_budget_percent.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.CustomerOrder', 'MaterialBudgetPercent') IS NULL
    ALTER TABLE dbo.CustomerOrder ADD MaterialBudgetPercent DECIMAL(5,2) NULL
        CONSTRAINT CK_CustomerOrder_MaterialPct CHECK (MaterialBudgetPercent BETWEEN 0 AND 100);
GO

IF COL_LENGTH('dbo.CustomerOrder', 'LaborBudgetPercent') IS NULL
    ALTER TABLE dbo.CustomerOrder ADD LaborBudgetPercent DECIMAL(5,2) NULL
        CONSTRAINT CK_CustomerOrder_LaborPct CHECK (LaborBudgetPercent BETWEEN 0 AND 100);
GO
