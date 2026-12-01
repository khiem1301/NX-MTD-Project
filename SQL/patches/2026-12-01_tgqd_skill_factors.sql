/* =====================================================================================
   DEV-ALL-213: hệ số quy đổi TGQĐ theo bậc, dùng khi Kế toán nhập công đoạn từ Excel (Admin đổi được trên web).
   Dạng "bậc=hệ số" cách nhau dấu ;. Giá trị ban đầu theo file quy trình công nghệ của phòng kỹ thuật (bậc 1–4).
   Chỉ thêm khi chưa có khóa nên chạy lại không ghi đè hệ số Admin đã đổi. DB dựng mới từ NX-MTD_Database.sql không cần chạy.
   Lệnh (PowerShell, tại thư mục gốc dự án):
     sqlcmd -S localhost -E -C -I -f 65001 -b -d NXMTD -i SQL\patches\2026-12-01_tgqd_skill_factors.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SystemSetting WHERE SettingKey = 'TGQD_SKILL_FACTORS')
    INSERT dbo.SystemSetting (SettingKey, SettingValue, Description)
    VALUES ('TGQD_SKILL_FACTORS', N'1=1;2=1.07;3=1.14;4=1.21',
            N'Hệ số quy đổi TGQĐ theo bậc thợ khi nhập công đoạn từ Excel');
GO
