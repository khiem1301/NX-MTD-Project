# NX-MTD – Khác biệt giữa code và tài liệu

> Ghi theo Coding Rules mục 8. Chỉ thêm mục mới vào cuối file. Trạng thái: `Mở` · `Đã sửa tài liệu` · `Bỏ`.
> Tài liệu gốc: Report-3 SRS (16/10), NX-MTD_AI_Context.md (19/10), NX-MTD_Database.sql (65 bảng), NX-MTD_Tong_hop_Use_Case.md (20/10).
> Repo này gộp cả backend và frontend (`nxmtd-web`) trong một git repo nên dùng chung một file ở gốc repo thay vì mỗi repo một file như mục 8.1 giả định.

## Bảng tổng hợp

| Mã | Ngày | Người | UC / bảng | Tóm tắt | Trạng thái |
|---|---|---|---|---|---|
| DEV-MI-09-1 | 21/10/2026 | Minh (AI) | UC31, `Payroll.ImportedFileUrl`, `PayslipItem` | Tự chọn cấu trúc cột file Excel nhập bảng lương (SRS chưa chốt mẫu); không lưu lại file đã nhập | Mở |
| DEV-MI-09-2 | 21/10/2026 | Minh (AI) | UC32, `Payroll.Status`, `AccountingPeriod.Status` | "Mở lại" bảng lương đã duyệt về Nháp thì mở khóa luôn tháng kế toán | Mở |
| DEV-MI-09-3 | 21/10/2026 | Minh (AI) | UC31/UC32, GBR-15, bảng `AuditLog` | Thao tác bảng lương (nhập/gửi duyệt/duyệt/từ chối/mở lại) chưa ghi `AuditLog` | Bỏ |
| DEV-MI-04-1 | 21/10/2026 | Minh (AI) | UC30/UC62, `TeamMealConfirmation.RemindedAt` | JOB-02 không đẩy thông báo thật, chỉ ghi `RemindedAt` | Bỏ |
| DEV-MI-03-1 | 21/10/2026 | Minh (AI) | UC30, `TeamMealConfirmation` | Màn tổ trưởng là web nhập số tổng, không phải checklist từng người trên mobile | Mở |
| DEV-MI-09-4 | 21/10/2026 | Minh (AI) | UC31, `IExcelPayrollParser`, `PayslipItem` | Nhận được file bảng lương thật của xưởng (~40 cột, nhiều sheet) — khác hẳn mẫu 6 cột đã chọn ở DEV-MI-09-1; chờ người dùng chốt cách gộp cột trước khi sửa parser | Bỏ |
| DEV-MI-16-1 | 21/10/2026 | Minh (AI) | UC19 (KPI tổ may), `KpiTarget` | Không chặn lập/sửa KPI theo tồn kho BTP (bỏ rule "block nếu thiếu BTP" dù một số nguồn SRS có nhắc) | Mở |
| DEV-MI-16-2 | 21/10/2026 | Minh (AI) | `SystemSetting`, `KPI_AUTO_CLOSE_TIME` | Khóa giờ chạy KpiAutoCloseJob chưa được seed trong `NX-MTD_Database.sql` (bảng `SystemSetting` do Khiêm sở hữu); job chạy bằng giá trị mặc định 00:05 trong code | Mở |
| DEV-MI-16-3 | 21/10/2026 | Minh (AI) | UC19 (KPI tổ may), GBR-15, bảng `AuditLog` | `KpiService` (Create/Update/Cancel/CloseExpiredAsync) chưa ghi `AuditLog` — cùng một khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1 (chưa có `IAuditLogService` dùng chung), không lặp lại toàn bộ lý do ở đây | Bỏ |
| DEV-MI-12-1 | 21/10/2026 | Minh (AI) | UC12, bảng `MonthlyCost` | "Có lịch sử" khi import lại cùng tháng không được schema hỗ trợ; import lại = xóa hẳn dòng cũ của tháng rồi ghi lại, chỉ còn `ImportedAt` làm dấu vết yếu | Mở |
| DEV-MI-12-2 | 21/10/2026 | Minh (AI) | UC12/UC30, `MonthlyCost` (MEALS), `DailyMeal.TotalAmount` | Đối soát MEALS với Σ DailyMeal.TotalAmount chỉ là cảnh báo mềm (so khác tuyệt đối, không có ngưỡng %), không chặn import | Mở |
| DEV-MI-12-3 | 21/10/2026 | Minh (AI) | UC12, `IExcelMonthlyCostParser`, `ClosedXmlMonthlyCostParser`/`Writer` | Tự chọn cấu trúc cột file Excel chi phí tháng + file mẫu (SRS chỉ nói "tải file mẫu", chưa chốt cột); file đã nhập không được lưu lại (chưa có `IAttachmentService`) | Mở |
| DEV-MI-12-4 | 21/10/2026 | Minh (AI) | UC12, GBR-15, bảng `AuditLog` | `MonthlyCostService.ImportAsync` chưa ghi `AuditLog` — cùng khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3, không lặp lại lý do ở đây | Bỏ |
| DEV-MI-18-1 | 21/10/2026 | Minh (AI) | MI-18 "KPI theo ngày" (UC19), task sheet | Mô tả task MI-18 bị bỏ trống trong bảng phân công; tự diễn giải thành "lộ dữ liệu `vw_KpiDailyResult` theo từng `KpiTargetId`" dựa trên tên task + phụ thuộc MI-16, đã xác nhận với người yêu cầu trước khi code | Mở |
| DEV-MI-18-2 | 21/10/2026 | Minh (AI) | `KpiTarget.Status`/`.Result`, `KpiTargetDto`, Coding Rules mục 2.2 | `KpiTarget.Status`/`.Result` là cột `string` thường, API từng trả nguyên văn UPPER_SNAKE thay vì PascalCase như Coding Rules mục 2.2 yêu cầu; **đã sửa cùng ngày** (xem chi tiết) nên không còn là khác biệt | Bỏ |
| DEV-MI-13-1 | 21/10/2026 | Minh (AI) | UC11, `BreakEvenResult.AllocationBasis`, `OutputRecord`, `DailyTimesheet` | Chốt "chưa chốt" ở AI Context mục 12 (AllocationBasis) bằng cách cài đặt cả hai công thức, Admin chọn mỗi lần chạy; công thức LABOUR_HOURS tự đặt ra cách quy đổi giờ công theo mã hàng vì schema không có cột "giờ công theo mã hàng" | Mở |
| DEV-MI-13-2 | 21/10/2026 | Minh (AI) | UC27/UC11, GBR-15, bảng `AuditLog` | `FinanceService` (xuất Excel doanh thu, chạy tính hòa vốn) chưa ghi `AuditLog` — cùng khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3/DEV-MI-12-4 | Bỏ |
| DEV-MI-19-1 | 21/10/2026 | Minh (AI) | UC12 "Tổng hợp chi phí", `CostSummaryService` | Lương chỉ cộng vào tổng khi `Payroll.Status = APPROVED`; thiếu bảng lương đã duyệt không chặn cả màn hình (khác GBR-17/UC11) mà chỉ hiện `payrollTotal = null` | Mở |
| DEV-MI-19-2 | 21/10/2026 | Minh (AI) | UC36 "Báo cáo kế toán", bảng `Vehicle`/`VehicleTrip` | Báo cáo sổ xe gộp theo xe (không theo từng chuyến); km/xăng chỉ tính chuyến `COMPLETED`, nhưng đếm cảnh báo `KmGapWarning`/`FuelOverNormWarning` trên mọi chuyến trong kỳ kể cả `STARTED` | Mở |
| DEV-MI-19-3 | 21/10/2026 | Minh (AI) | bảng `VehicleTrip` (Thảo sở hữu), `Domain/Constants/VehicleCodes.cs` | Thêm hằng số `VehicleTripStatus` (STARTED/COMPLETED) vì chưa ai khai trước MI-19 — chỉ đọc, không đổi schema/entity của Thảo | Mở |
| DEV-MI-19-4 | 21/10/2026 | Minh (AI) | UC12/UC36, GBR-15, bảng `AuditLog` | `CostSummaryService`/`AccountingReportService` không ghi `AuditLog` — cả hai chỉ đọc (không ghi dữ liệu nghiệp vụ) nên không phát sinh khoảng trống mới, ghi chú cùng chuỗi DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3/DEV-MI-12-4/DEV-MI-13-2 để dễ tra cứu | Mở |
| DEV-MI-09-5 | 21/10/2026 | Minh (AI) | UC31/UC32, `Payroll.ImportedFileUrl`, bảng `Attachment` | File Excel Kế toán nhập được lưu nguyên bản vào thư mục cục bộ (không dùng `IAttachmentService`/bảng `Attachment`); giám đốc tải qua endpoint có phân quyền | Mở |
| DEV-MI-09-6 | 21/10/2026 | Minh (AI) | UC31/UC06, `PayslipItem`, `Employee.AttendanceCode` | Import theo file "Bảng thanh toán lương" thật (một sheet mỗi tổ): tra theo mã chấm công, danh mục cột đặt trong code, bậc thợ lưu thành dòng `INFO` dạng chữ, số tổng không lưu, nhân 1000 theo "ĐVT" | Mở |
| DEV-MI-07-1 | 21/10/2026 | Minh (AI) | UC14/UC23/UC34, `Supplier`, `PurchaseOrder`, `Attachment` | Chốt đặt hàng (đơn giá > 0, NCC ACTIVE, khóa số lượng), hủy = REJECTED, ảnh chứng từ không bắt buộc, trả lại → Quản đốc sửa đơn giá → gửi lại, thông báo theo vai trò | Mở |
| DEV-KI-00-1 | 21/10/2026 | Minh (AI) làm hộ Kiều | UC25/UC26/UC52/UC55/UC56/UC57/UC22 | Minh làm BE các task KI-01/03/04/06/08/10/11; chưa làm FE của Kiều, KI-07, KI-09 | Mở |
| DEV-KI-04-1 | 21/10/2026 | Minh (AI) làm hộ Kiều | UC55, `vw_WorkerOutputCap` | Trần sản lượng cấp tổ (BTP đã nhận) khi công nhân chưa có phiếu giao BTP (TH-19 chưa làm) | Mở |
| DEV-KI-06-1 | 21/10/2026 | Minh (AI) làm hộ Kiều | UC57, `QcBatch` | "Hàng trên chuyền" = BTP nhận − QC đạt − Scrap; hết ca lấy từ SystemSetting | Mở |
| DEV-KI-08-1 | 21/10/2026 | Minh (AI) làm hộ Kiều | UC56, `Request` | Phiếu Scrap chưa tự sinh đơn cắt bù (KI-09 chưa làm) | Mở |
| DEV-KI-11-1 | 21/10/2026 | Minh (AI) làm hộ Kiều | UC22, MSG20 | Cửa sổ sửa áp theo từng thao tác; Quản đốc sửa sau hạn kèm lý do + AuditLog, không có màn riêng | Mở |
| DEV-MI-10-1 | 21/10/2026 | Minh (AI) | UC59 | Chi tiết ngày đọc OutputRecord/DefectRecord trực tiếp (view không có mức công đoạn) | Mở |
| DEV-MI-17-1 | 21/10/2026 | Minh (AI) | UC19/UC21, `KpiTarget` | % đạt tính trên cả kỳ; Admin chỉ xem KPI | Mở |
| DEV-TH-12-1 | 21/10/2026 | Thái | `PurchaseOrder`, `PurchaseOrderLine`, `MaterialReceipt`, `MaterialReceiptLine` | Đơn mua NVL không bắt buộc gắn đơn hàng (mua dùng chung kim, chỉ...) | Mở |
| DEV-TH-12-2 | 21/10/2026 | Thái | `Material` | Quản đốc nhập tên NVL mới khi tạo đơn mua, NVL tự vào danh mục | Mở |
| DEV-KH-07-1 | 22/10/2026 | Khiêm | `Attachment.FileUrl` | Lưu khóa lưu trữ, file ở ổ đĩa (dev), tải qua API có kiểm quyền | Mở |
| DEV-KH-08-1 | 23/10/2026 | Khiêm | UC10, `Product` | Ảnh mẫu mã hàng nhập đường dẫn, chưa upload | Mở |
| DEV-KH-10-1 | 24/10/2026 | Khiêm | UC18, `Employee` | Chuyển tổ chỉ cho ngày hiệu lực ≤ hôm nay | Mở |
| DEV-KH-10-2 | 24/10/2026 | Khiêm | UC16, UC18 | Bổ nhiệm tổ trưởng / tổ phó hạ người cũ về Công nhân; Quản đốc đổi vai trò được qua bổ nhiệm | Mở |
| DEV-KH-10-3 | 24/11/2026 | Khiêm | UC18, UC53/UC60, `WorkAllocation` | Chuyển / loại khỏi tổ may: chốt sản lượng đã báo, tự thu hồi phần chưa làm xong | Mở |
| DEV-KH-06-1 | 22/10/2026 | Khiêm | UC07, `Request` | Tổ trưởng / tổ phó tổ may cũng tạo được đơn xin NVL | Mở |
| DEV-KH-06-2 | 22/10/2026 | Khiêm | UC07, UC08, R1 | Tổ phó luôn có quyền như tổ trưởng (chưa xét tổ trưởng vắng) | Mở |
| DEV-MI-09-7 | 21/10/2026 | Minh (AI) | UC31/UC12/UC29, `ClosedXmlPayrollParser`, `XlsxWorkbookLoader` | File Excel thật có logo ảnh hỏng và công thức tham chiếu file khác: gói được làm sạch (bỏ hình, bỏ công thức, giữ giá trị lưu sẵn) trước khi đọc; sheet có cột SLĐ nhưng không có Thực lĩnh bị bỏ qua thay vì làm lỗi cả file | Mở |
| DEV-KI-03-2 | 22/10/2026 | Minh (AI) | UC52/UC56, `OperationAssignmentsController` | Thêm endpoint `GET team-leader/operation-assignments/operations?orderId=` trả công đoạn may đang dùng của các mã hàng trong đơn (không kèm đơn giá) để tổ trưởng chọn khi phân công và ghi hàng hỏng; sheet KI-03 / KI-08 không nêu cách lấy danh sách này | Mở |
| DEV-KI-01-2 | 22/10/2026 | Minh (AI) | UC25, `Operation`, `ClosedXmlOperationParser` | Công đoạn của mã hàng nhập từ file Excel quy trình công nghệ (sheet "BƯỚC CÔNG VIỆC"), thay cho thêm tay từng công đoạn: mã tự sinh từ STT (OP + STT), bỏ dòng "Dự phòng", không đọc cột TGQĐ (cột TIỀN: xem DEV-KI-01-4), không có cột công đoạn cuối nên chọn khi nhập | Mở |
| DEV-KI-01-3 | 22/10/2026 | Minh (AI) | UC25/UC26, `OperationDto.NextRate`, màn "Công đoạn và đơn giá" | Gộp màn "Công đoạn may" và "Đơn giá công đoạn" của Kế toán làm một: đơn giá đặt ngay trên từng công đoạn, `OperationDto` thêm `NextRate` (đơn giá mới nhất chưa thành hiện hành); màn riêng chỉ còn lại cho Admin duyệt | Mở |
| DEV-KI-01-4 | 22/10/2026 | Minh (AI) | UC25/UC26, `PieceRate`, `OperationService.ImportAsync`, `PieceRateService.ApproveManyAsync` | Nhập công đoạn từ Excel đọc luôn cột TIỀN thành đơn giá công đoạn (Nháp, hoặc Chờ duyệt nếu gửi duyệt luôn) theo ngày hiệu lực Kế toán chọn; thêm Admin duyệt nhiều đơn giá một lần | Mở |
| DEV-MI-20-1 | 22/10/2026 | Minh (AI) | MI-05, MI-12, MI-13, MI-09, `XlsxWorkbookLoader`, `FinanceService` | Sửa lỗi phát hiện khi chạy thử toàn luồng trên DB riêng: thiếu màn FE chấm công hộ; gán mã chấm công phải gõ tay mã nhân viên; file mẫu chi phí tháng có dòng ví dụ bị nhập nhầm; tính hòa vốn hai lần trong cùng một giây báo 409; file không phải Excel báo lỗi tiếng Anh | Đã sửa |
| DEV-KI-09-1 | 22/10/2026 | Minh (AI) | UC56, UC07 (cắt bù), `ReplacementCuttingRequestHandler`, `DefectDto` | Làm đơn cắt bù (KI-09): bộ kiểm đơn REPLACEMENT_CUTTING gắn phiếu hàng hỏng Scrap của tổ mình, mỗi chi tiết một dòng, tối đa một đơn mỗi phiếu; phiếu hàng hỏng hiện đơn cắt bù; Quản đốc hoàn thành tay vì chưa có lệnh cắt bù tự hoàn thành | Mở |
| DEV-KI-14-1 | 22/10/2026 | Minh (AI) | UC55, UC56, UC57, màn xưởng | Làm gọn màn xưởng cho điện thoại (KI-14): lưới sản lượng dạng thẻ, ẩn cột phụ trên màn nhỏ, hộp thoại co theo màn hình; thêm dòng ngoài phân công vào lưới sản lượng (GBR-20) | Mở |
| DEV-MI-20-2 | 22/10/2026 | Minh (AI) | `SQL/CreateAndSeed.sql`, `ValidationFilter` | Sửa script (Khiêm, 21/10) thiếu thủ tục `usp_Attendance_ApplyAdjustment` nên chấm công hộ báo 500 trên DB dựng mới; `ValidationFilter` vỡ (500) khi rule mức đối tượng không có tên thuộc tính | Đã sửa |
| DEV-MI-20-3 | 22/10/2026 | Minh (AI) | `SQL/`, Coding Rules 3.12, AI Context | Gộp mọi script SQL thành MỘT file `SQL/NX-MTD_Database.sql` (schema + TH-12 + tài khoản mẫu + thủ tục chấm công hộ + dữ liệu demo mục 19); xóa `CreateAndSeed.sql`, `SeedAuth.sql`, thư mục `Migrations/`, `DemoData_KH-06-10_purchase-orders.sql` | Đã sửa |
| DEV-ALL-1 | 23/10/2026 | Claude (AI) | `MaterialReceiptService`, `ShortDeliveryService`, `MaterialSupplyUpdater` | Nhập NVL từ NCC theo đơn mua; nhận thiếu tự sinh đơn SHORT_DELIVERY, Quản đốc chọn giao bù / không bù; phiếu bổ sung; cập nhật GoodsStatus đơn mua và MaterialStatus đơn hàng | Đã làm |
| DEV-ALL-2 | 23/10/2026 | Claude (AI) | `FgHandoverService`, `DispatchNoteService` | Bàn giao thành phẩm QA/QC → Thủ kho; phiếu xuất hàng Quản đốc → Thủ kho → Kế toán, đơn hàng tự đổi trạng thái giao | Đã làm |
| DEV-ALL-3 | 23/10/2026 | Claude (AI) | `WorkOrderService.CreateReplacementAsync`, `CutHandoverService`, `MaterialReturnService`, `WorkerPieceMovementService` | Lệnh cắt bù từ đơn cắt bù đã duyệt, tổ cắt trả vải thừa, giao / thu hồi BTP với công nhân | Đã làm |
| DEV-ALL-4 | 23/10/2026 | Claude (AI) | `StocktakeService`, `VehicleService` | Kiểm kê kho và sổ xe + nhiên liệu | Đã làm |
| DEV-ALL-5 | 23/10/2026 | Claude (AI) | Thông báo, bậc thợ, trạng thái đơn, dashboard, AuditLog, import nhân viên, JOB-04 / JOB-05 | Chuông thông báo + thông báo nhanh, bậc thợ, chuyển đơn sang sản xuất, dashboard tiến độ đơn, nhật ký thay đổi, import nhân viên Excel, hai job nền | Đã làm |
| DEV-ALL-6 | 23/10/2026 | Claude (AI) | `WarehouseDocumentExportService`, `ClosedXmlWarehouseDocumentWriter` | In / xuất Excel từng phiếu nhập, phiếu cấp, phiếu xuất hàng (TH-16) | Đã làm |
| DEV-ALL-7 | 23/10/2026 | Claude (AI) | `EmployeeService.ManagerUpdateAsync`, `GradeService.SetGradeAsync`, UC15, UC16 | Quản đốc đổi tổ và vai trò nhân viên; Admin / Quản đốc đặt bậc thợ trực tiếp không qua đề xuất | Đã làm |
| DEV-ALL-8 | 24/10/2026 | Claude (AI) | Bảng mới `KpiDailyTarget`, `vw_KpiDailyResult`, `KpiService`, UC19 | Chỉ tiêu KPI lập theo tổng cả kỳ; từng ngày đặt riêng (không chia đều) | Đã làm |
| DEV-ALL-9 | 24/10/2026 | Claude (AI) | `KpiCalendarService`, `KpiCalendarDrawer`, `KpiMonthGrid` | Lịch KPI theo ngày (dạng tờ lịch): đặt KPI từng ngày, Tổng bán thành phẩm, số còn lại để đặt KPI | Đã làm |
| DEV-ALL-10 | 24/10/2026 | Claude (AI) | `OrderMaterialService`, `IncomingMaterialService`, `IncomingMaterialsPage`, `PendingMaterialOrdersTable` | Quản đốc thấy đơn chờ khai báo NVL và bấm thông báo mở đúng đơn; Thủ kho có màn NVL chờ nhận và được báo khi khách cấp / đơn mua đã đặt | Đã làm |
| DEV-ALL-11 | 25/10/2026 | Claude (AI) | `SQL/NX-MTD_Database.sql` (bản 24/10 của Morgan), toàn bộ entity / dịch vụ / giao diện | Chuyển code sang database mới: định mức theo mã hàng, dòng đơn trỏ biến thể, thiếu hàng tự tính, bỏ KPI theo ngày và dữ liệu demo 19.3–19.6 | Đã làm |
| DEV-ALL-16 | 29/10/2026 | Claude (AI) | UC10, UC15, UC19, UC40, UC45–UC47, UC51 | Chuyển code sang database 29/10: định mức không còn lượng vải / hao hụt / thứ tự, màu – size chỉ đọc từ đơn hàng (kèm kích thước), Kế toán cùng Admin sửa định mức, lệnh cắt thường không kiểm vải, lệnh cắt bù ước tính theo `vw_RecutFabricNeed`; hoàn lại bậc thợ A–D, xuất hàng 1 bước, bỏ loại đơn tăng ca; các mục "Doing" của sheet | Đã làm |
| DEV-ALL-17 | 31/10/2026 | Claude (AI) | UC50, `GradeLevelCode`, `GradeLevel`, `Employee`, `GradeEvaluation` | Khôi phục bậc thợ động theo yêu cầu của Minh: Admin thêm / sửa / ngừng dùng / xóa bậc (E, F…), bỏ CHECK cứng A–D; sửa / xóa mức tiền bậc chưa hiệu lực | Mở |
| DEV-ALL-18 | 31/10/2026 | Claude (AI) | Cấu trúc `Application/`, `Infrastructure/Data` | Chia `Services`, `Interfaces`, `DTOs`, `Validators` thành thư mục con theo module (Shared, Auth, Hr, Orders, Requests, Warehouse, Cutting, Purchasing, Production, Attendance, Finance); cấu hình EF tách thành `IEntityTypeConfiguration<T>` từng entity | Mở |
| DEV-ALL-20 | 31/10/2026 | Claude (AI) | UC39, `PurchaseOrder` | Màn "NVL chờ nhận" của Thủ kho hiện tình trạng đơn mua (còn nhận tiếp được) và danh sách đơn mua đã đóng do giao thiếu, không đổi DB | Mở |
| DEV-ALL-21 | 31/10/2026 | Claude (AI) | UC37, UC39 | Phiếu nhập: đính ảnh chứng từ trước khi lưu (không thêm ảnh ở màn chi tiết); không lập phiếu cho NVL khách cấp đã bị Quản đốc chốt không bù; điền sẵn nhiều NVL khi lập phiếu | Mở |
| DEV-ALL-22 | 31/10/2026 | Claude (AI) | UC24 | Tồn kho NVL: thêm lựa chọn "không thuộc đơn hàng nào" vào ô lọc đơn hàng; đổi nhãn bộ lọc đơn hàng cho rõ là đơn đặt của khách | Mở |
| DEV-ALL-23 | 31/10/2026 | Claude (AI) | UC19, UC21, `KpiTarget`, bảng mới `KpiDailyTarget`, `vw_KpiDailyResult` | Mỗi đơn + mã hàng + tổ một chỉ tiêu; chỉ tiêu chỉ so với số lượng đơn; khôi phục KPI theo ngày (lịch tháng), BTP khả dụng chỉ kiểm khi đặt KPI ngày | Mở |
| DEV-ALL-24 | 01/11/2026 | Claude (AI) | UC19, `KpiTarget`, `SystemSetting`, `EndOfOrderService` | Một đơn + mã hàng + tổ có nhiều chỉ tiêu theo các kỳ không trùng ngày (thay quy tắc một chỉ tiêu ở DEV-ALL-23); KPI ngày khóa sau 08:00 của chính ngày đó | Mở |
| DEV-ALL-25 | 01/11/2026 | Claude (AI) | UC19, `SystemSetting` | Kiểm ngày của kỳ KPI; cảnh báo kỳ kết thúc sau hoặc sát ngày giao hàng; form lập KPI hiện ngày giao | Mở |
| DEV-ALL-26 | 01/11/2026 | Claude (AI) | UC09 (phần NVL) | Màn "NVL của đơn" mở đầu bằng danh sách đơn chờ NVL có phân trang, lọc; bỏ ô chọn đơn | Mở |
| DEV-ALL-27 | 01/11/2026 | Claude (AI) | UC21, JOB-04 | Cảnh báo nguy cơ trễ quét cả đơn Đang giao và Giao một phần; đơn đã đóng được gỡ cờ | Mở |
| DEV-ALL-28 | 01/11/2026 | Claude (AI) | UC10, bảng mới `ProductImage` | Mã hàng có một ảnh chính và tối đa 10 ảnh phụ, job dọn ảnh mồ côi; giới hạn nhập mã hàng và định mức (kích thước, số chi tiết, số dòng mỗi lần lưu) | Mở |
| DEV-ALL-29 | 01/11/2026 | Claude (AI) | `Attachment`, `IFileStorage` | Ảnh chứng từ đã gỡ hoặc bị thay chỉ giữ 15 ngày rồi job dọn tệp xóa file và dòng; thêm `Attachment.RemovedAt` | Mở
| DEV-ALL-30 | 01/11/2026 | Claude (AI) | UC09, UC14 | Siết kiểm tra khách hàng và nhà cung cấp: email chỉ ASCII và có tên miền, độ dài tính sau khi cắt khoảng trắng, lỗi trùng tên hiện ngay dưới ô tên; danh sách khách hàng phân trang phía server | Mở
| DEV-ALL-31 | 01/11/2026 | Claude (AI) | UC09 (phần NVL), UC10 | NVL của đơn: giới hạn số lượng, số lần giao; chặn sửa, xóa khi đơn đã đóng. Bỏ kích thước ở màu – size | Mở
| DEV-ALL-32 | 01/11/2026 | Claude (AI) | UC10, UC19, `ProductVariant`, `WorkOrderLine` | Bỏ dài, rộng ở màu – size; lệnh cắt thường tính vải theo kích thước từng chi tiết và chỉ cảnh báo; lệnh cắt thường được cắt lẻ thêm thành phần | Mở
| DEV-ALL-33 | 01/11/2026 | Claude (AI) | UC48, UC49 | Kiểm kê kho: giới hạn số đếm, ghi chú, phạm vi, bộ lọc danh sách; form lập phiếu phân trang để kiểm kê được hơn 100 hàng hóa | Mở
| DEV-ALL-34 | 01/11/2026 | Claude (AI) | Ma trận vai trò, UC19, UC21, UC22 | Admin có toàn bộ chức năng của Quản đốc | Mở |
| DEV-ALL-35 | 01/11/2026 | Claude (AI) | UC19 (tổ cắt) | Lệnh cắt: giới hạn ghi chú, lý do cắt thiếu, số dòng; kiểm tra thêm cho lệnh cắt bù, báo cắt xong, bộ lọc danh sách; sửa lệnh cũ giữ nguyên hạn đã qua | Mở
| DEV-ALL-36 | 01/11/2026 | Claude (AI) | UC22 (KI-11), UC55 | Sửa sản lượng sau hạn: giới hạn số lượng, lý do, số dòng; chặn chọn ngày tương lai | Mở
| DEV-ALL-37 | 01/11/2026 | Claude (AI) | UC56 (KI-08), UC22 | Hàng hỏng của các tổ: tách bộ lọc, bảng gọn; công nhân phản đối thì Quản đốc / Admin chấp nhận phiếu hoặc hủy phiếu; giới hạn nhập | Mở
| DEV-ALL-38 | 01/11/2026 | Claude (AI) | UC57, UC22 | Sửa số hàng đạt QC: giới hạn nhập, chặn giảm dưới số đã bàn giao kho thành phẩm | Mở
| DEV-ALL-39 | 01/11/2026 | Claude (AI) | UC (KPI tổ may) | Chỉ tiêu KPI tổ may: giới hạn kỳ và số lượng, chặn sửa chỉ tiêu dưới số đã làm | Mở
| DEV-ALL-40 | 01/11/2026 | Claude (AI) | UC09, UC23 | Đơn mua NVL: tạo là đặt hàng luôn; NVL lỗi thiếu tồn tạo đơn từ Mua NVL thay vì đơn mua | Mở
| DEV-ALL-41 | 01/11/2026 | Claude (AI) | UC45–UC47 | Phiếu xuất hàng: giới hạn nhập, chặn ngày sai, chặn xuất đơn đã đóng, gửi phiên bản phiếu khi thao tác; sửa báo lỗi tải ảnh quá lớn | Mở
| DEV-ALL-42 | 01/11/2026 | Claude (AI) | UC10, UC19, `ProductMarker`, `ProductMarkerFabric` | Lệnh cắt cả bộ tính số mét vải theo bìa của mã hàng, thay cho kích thước từng chi tiết | Mở
| DEV-ALL-43 | 01/11/2026 | Claude (AI) | UC51, `CuttingLay` | Bàn cắt lưu chiều dài bàn cắt; tính vải đã cắt và vải còn lại khi nhập bàn | Mở
| DEV-ALL-44 | 02/11/2026 | Claude (AI) | UC08, UC39 | Thủ kho xem được mọi đơn thiếu NVL Quản đốc đã xử lý, không chỉ đơn đang chờ hàng bù | Mở
| DEV-ALL-45 | 02/11/2026 | Claude (AI) | UC08, UC39, `OrderMaterial` | Chốt không bù NVL khách cấp: số khách cấp giảm bằng số đã nhận, phần thiếu thành số phải mua | Mở
| DEV-ALL-46 | 02/11/2026 | Claude (AI) | UC24, `Material` | Vải cố định đơn vị mét; khổ vải nhập và báo bằng mét | Mở
| DEV-ALL-47 | 02/11/2026 | Claude (AI) | UC23, UC37 | Nút tạo đơn mua NVL chuyển từ màn NVL của đơn sang màn Phiếu nhập NVL | Mở
| DEV-ALL-48 | 02/11/2026 | Claude (AI) | UC52, GBR-20, UC42 | Tổ may phải phân công đủ công đoạn trước khi nhận BTP; màn phân công chọn công nhân ngay trên từng công đoạn | Mở
| DEV-ALL-49 | 02/11/2026 | Claude (AI) | UC52, UC42 | Quản đốc, Admin chia dòng đơn (mã hàng × màu × size) cho tổ may; tổ chỉ phân công mã có dòng được chia, chỉ xin và nhận BTP của dòng được chia | Mở |
| DEV-ALL-50 | 02/11/2026 | Claude (AI) | UC25, UC26 | Admin dùng được màn công đoạn trừ phần đơn giá; thêm quản lý nhóm công đoạn và xếp nhóm nhiều công đoạn | Mở |
| DEV-ALL-51 | 02/11/2026 | Claude (AI) | UC17, UC18 | Công nhân chưa bắt buộc thuộc tổ; màn Tổ thêm nhân viên vào tổ, loại khỏi tổ, thôi giữ chức tổ trưởng / tổ phó | Mở |
| DEV-ALL-52 | 02/11/2026 | Claude (AI) | UC19, UC43 | Lệnh cắt tự hoàn thành khi kho nhận đủ BTP theo kế hoạch; bỏ nút "Cắt xong" của tổ cắt; Quản đốc, Admin đóng lệnh cắt thiếu | Mở |
| DEV-ALL-53 | 02/11/2026 | Claude (AI) | UC51, UC42 | Form bàn cắt bỏ khối vải còn lại; phiếu trả vải thừa tự điền số vải còn lại sau cắt | Mở |
| DEV-ALL-54 | 02/11/2026 | Claude (AI) | UC05, UC20 | Hộp thư lọc Từ quản lý / Hệ thống, trả thêm `IsManual`; thông báo phân việc đổi nguồn từ WAREHOUSE sang PRODUCTION | Mở |
| DEV-ALL-55 | 02/11/2026 | Claude (AI) | UC52 | Phân công công đoạn thêm chế độ Theo công nhân: bảng công nhân, khung chọn công đoạn có nút Lưu | Mở |
| DEV-ALL-56 | 02/11/2026 | Claude (AI) | UC19 (KPI), UC21 | Tổ trưởng, tổ phó may xem KPI của tổ ở trang chủ; thêm API chỉ đọc `GET team-leader/kpi-targets` | Mở |
| DEV-ALL-57 | 02/11/2026 | Claude (AI) | UC55, GBR-20 | Tổ trưởng nhập sản lượng theo công nhân: bảng công nhân, khung nhập theo nhóm công đoạn, nhập nhóm tự điền từng công đoạn; lưới cũ chỉ còn cho Quản đốc | Mở |
| DEV-ALL-58 | 02/11/2026 | Claude (AI) | Dữ liệu demo, `Customer`, `Operation` | Dữ liệu demo 19.7, 19.8: thêm khách hàng ngoài công ty mẹ, đổi công đoạn cuối DEMO-QU02, đổi trạng thái có sẵn của tháng 2026-05 | Mở |
| DEV-ALL-59 | 02/11/2026 | Claude (AI) | UC09 (phần NVL) | NVL của đơn khai báo ở tab trong chi tiết đơn, sau khi đơn đã tạo; bỏ màn và API đơn chờ NVL; Quản đốc xem được đơn hàng (không có đơn giá, không sửa); thêm API `GET manager/customer-orders` | Mở |
| DEV-ALL-60 | 03/11/2026 | Claude (AI) | UC09 (phần NVL) | Thêm NVL của đơn theo hai cách: chọn mã hàng trong đơn rồi nhập số cho các NVL định mức, hoặc chọn NVL ngoài; thêm API `GET .../order-materials/product-materials`, `POST .../order-materials/batch` | Mở |
| DEV-ALL-61 | 03/11/2026 | Claude (AI) | UC10, UC38 | Ô chọn NVL ở tab Định mức NVL của Định mức mã hàng có nút Thêm NVL mới; thêm API `POST accountant/materials` | Mở |
| DEV-ALL-62 | 03/11/2026 | Claude (AI) | UC19 (KPI), UC21, bảng mới `KpiTargetLine` | Chỉ tiêu KPI tổ may nhập theo từng màu × size tổ được chia; các tổ cùng mã hàng chia nhau số đặt của từng màu × size; bảng KPI xem chỉ tiêu và QC đạt theo màu × size | Mở |
| DEV-ALL-63 | 03/11/2026 | Claude (AI) | UC53, UC54, UC60, `WorkAllocation` | Giao sản lượng công đoạn theo ngày, phiếu của tổ trưởng CONFIRMED ngay, thu hồi cuối ngày (phần thu hồi cuối ngày đã thay bằng DEV-ALL-64) | Mở |
| DEV-ALL-64 | 03/11/2026 | Claude (AI) | UC53, UC55, UC60, `WorkAllocation` | Không thu hồi cuối ngày: phần chưa làm hết chuyển sang hôm sau cho chính công nhân; "Giao như lần trước"; nhập sản lượng vượt số được giao thì chuyển phần vượt từ người cùng công đoạn / phần tổ chưa giao | Mở |
| DEV-ALL-65 | 03/11/2026 | Claude (AI) | UC38 | Quản đốc và Admin quản lý danh mục NVL như Thủ kho (xem, thêm, sửa, ngừng dùng / dùng lại); thêm API `GET`, `GET {id}`, `PUT {id}`, `PATCH {id}/status` ở `admin/materials`, `manager/materials` | Mở |
| DEV-ALL-66 | 03/11/2026 | Claude (AI) | UC45, UC47, GBR-24 | Kế toán xác nhận giao không nhập số khách nhận (nhận = xuất, phiếu luôn DELIVERED); xuất kho báo thêm Quản đốc (Admin nhận bản sao theo DEV-ALL-67) | Mở |
| DEV-ALL-67 | 03/11/2026 | Claude (AI) | Thông báo (`Notification`), mọi UC có thông báo | Thông báo gửi Quản đốc thì Admin nhận bản sao; việc do Quản đốc làm thì các Quản đốc khác nhận bản sao; người thao tác không nhận thông báo việc của chính mình | Mở |
| DEV-ALL-68 | 03/11/2026 | Claude (AI) | UC53, UC55 | Giao sản lượng theo ngày và Sản lượng cuối ca: bắt buộc chọn đơn hàng → mã hàng → màu - size trước khi giao / nhập (bỏ chế độ xem mọi dòng đơn ở màn giao việc); chỉ chọn được và BE chỉ nhận đơn / mã hàng / màu - size đã chia cho tổ | Mở |
| DEV-ALL-69 | 03/11/2026 | Claude (AI) | UC22, UC55 | Màn Sửa sản lượng sau hạn của Quản đốc dùng cùng bố cục với Sản lượng cuối ca của tổ trưởng (bảng công nhân → khung nhập theo công nhân), lý do sửa nhập trong khung của từng công nhân | Mở |
| DEV-ALL-70 | 03/11/2026 | Claude (AI) | UC47, GBR-23, GBR-24, `DispatchNote`, `DispatchNoteLine`, `vw_OrderLineProgress` | Phiếu xuất hàng bỏ trạng thái PARTIALLY_DELIVERED và cột ReceivedQty; số đã giao của đơn tính theo số xuất của phiếu đã giao | Mở |
| DEV-ALL-71 | 05/11/2026 | Claude (AI) | UC10, `ProductImage`, `ProductVariant`, `ProductMarkerFabric`, bảng mới `ProductColor`, `ProductColorImage` | Màu áo thành bảng `ProductColor` (biến thể, vải bìa, ảnh theo màu trỏ `ProductColorId`, bỏ cột `Color`); ảnh phụ giảm từ 10 còn 5; mỗi màu có 1-3 ảnh | Mở |
| DEV-ALL-72 | 05/11/2026 | Claude (AI) | `ChangePasswordDto`, mọi ô "Lý do", R2 (AI_Context) | Mật khẩu mới tối đa 50 ký tự; mọi ô "Lý do" tối đa 500 ký tự (hằng số `TextLimits` ở BE, `constants/limits.ts` ở FE); lý do của đơn từ giảm từ 1.000 xuống 500 | Mở |
| DEV-ALL-73 | 05/11/2026 | Claude (AI) | UC53, UC55, UC60 (giao việc, phân công) | Công đoạn phải có đơn giá được duyệt (hiệu lực đến ngày giao) mới giao / phân công được cho công nhân | Mở |
| DEV-ALL-74 | 05/11/2026 | Claude (AI) | UC15, UC16 (nhân viên), UC18 (tổ) | Họ tên nhân viên chỉ gồm chữ cái và khoảng trắng; các ô mã chặn ký tự không cho phép ngay khi gõ | Mở |
| DEV-ALL-75 | 05/11/2026 | Claude (AI) | UC09 (chi tiết đơn hàng) | Chi tiết đơn hàng hiện số đã giao và số còn phải giao theo màu, và tổng đã giao / tổng đặt | Mở |
| DEV-ALL-76 | 05/11/2026 | Claude (AI) | UC06, UC38 (khách hàng, nhà cung cấp) | Ngừng hợp tác với khách hàng / nhà cung cấp không bắt buộc ghi lý do | Mở |
| DEV-ALL-77 | 06/11/2026 | Claude (AI) | UC40 (cấp vải / BTP), UC53, UC55, UC56, UC57, đơn Xin NVL / Xin BTP | Ghi hàng hỏng, sản lượng, QC chỉ trong thời gian gia công của đơn (giao theo ngày: xem DEV-ALL-78); validate dòng và số lượng đơn Xin NVL / Xin BTP (vải lẻ 2 chữ số, NVL khác vải và BTP số nguyên); phiếu cấp vải / BTP có đề xuất theo mã hàng + màu (+ size) | Mở |
| DEV-ALL-78 | 06/11/2026 | Claude (AI) | UC53, UC60 (giao sản lượng theo ngày) | Chỉ giao và sửa trong ngày hôm nay; sang ngày hôm sau chỉ xem được | Mở |
| DEV-ALL-79 | 06/11/2026 | Claude (AI) | UC56 (phiếu lỗi), UC55, UC59, `DefectRecord`, 3 trigger, 3 view | Thêm loại phiếu OUTPUT_ERR "Nhập sai sản lượng": trừ sản lượng và tiền của công nhân, tính lại trần sản lượng và tiến độ; đổi tên màn Hàng hỏng thành Phiếu lỗi / điều chỉnh | Mở |
| DEV-ALL-80 | 06/11/2026 | Claude (AI) | UC10 (mã hàng), `ProductColorImage` | Bỏ ảnh theo màu của mã hàng (bỏ bảng `ProductColorImage`, API `colorImages`, mục "Ảnh theo màu" ở form); giữ bảng `ProductColor` và 5 ảnh phụ. Thay phần ảnh theo màu của DEV-ALL-71 | Mở |
| DEV-ALL-81 | 07/11/2026 | Claude (AI) | UC09, UC49, UC47, UC19, `CustomerOrder.Status`, `DispatchNote`, `WorkOrder`, `KpiTarget` | Chặn dừng đơn khi hàng đã xuất hết (`ORDER_FULLY_DISPATCHED`); hủy / dừng đơn tự hủy phiếu xuất PENDING, lệnh cắt OPEN chưa làm gì và KPI ACTIVE | Mở |
| DEV-ALL-82 | 07/11/2026 | Claude (AI) | UC41–UC46 (phiếu cấp, phiếu nhập, kiểm kê, trả vải thừa), UC09, `PurchaseOrder`, `OrderMaterial` | Quy tắc ngày chứng từ kho (không tương lai, không trước ngày nhận đơn, không quá 7 ngày trước); thêm `ExpectedDeliveryDate` cho đơn mua và NVL khách cấp; siết kiểm trả vải thừa (một phiếu chờ mỗi dòng, không vượt số thừa theo số đã cắt) | Mở |
| DEV-ALL-83 | 07/11/2026 | Claude (AI) | UC35 (xe, chuyến xe), đơn xin của Cơ điện (`SPARE_PARTS`, `MACHINE_SUPPLIES`, `NEW_MACHINE`) | Siết kiểm biển số, số xăng, tiền xăng, số km, định mức xăng; đơn xin linh kiện / vật tư / máy chỉ nhận số nguyên có trần (9.999 / 99) và bắt buộc có dòng | Mở |
| DEV-ALL-84 | 07/11/2026 | Claude (AI) | UC30 (suất ăn) | Số suất ăn tổ trưởng xác nhận không được vượt số người đang làm trong tổ | Mở |
| DEV-ALL-98 | 11/11/2026 | Claude (AI) | UC07, UC40, `Request` | Mọi đơn từ tạo tay đều cần duyệt (Vật tư máy, Xin NVL, Xin BTP thêm bước duyệt; cấp NVL / BTP chỉ theo đơn xin đã duyệt); thêm trạng thái `NOT_COMPLETED` (Không hoàn thành) cho đơn đã duyệt mà người xử lý không làm được, bắt buộc nêu lý do | Mở |
| DEV-ALL-99 | 11/11/2026 | Claude (AI) | UC40, `MaterialIssue` | Phiếu cấp NVL / BTP không bắt buộc thuộc lệnh cắt hay đơn xin; tổ may nhận cả NVL (chỉ, cúc…) và BTP; chọn đơn xin thì tự điền tổ, đơn hàng, lệnh cắt, số lượng; thêm kiểm biên số lượng và số dòng | Mở |
| DEV-ALL-100 | 11/11/2026 | Claude (AI) | UC53, UC54, UC60, `WorkAllocation` | Giao sản lượng công đoạn theo ngày: phần giao thêm chờ công nhân xác nhận (tổ trưởng xác nhận hộ có cảnh báo), chỉ phần đã xác nhận vào trần sản lượng; khung giao hiện thành phần (chi tiết vải) của công đoạn. Thay phần "phiếu của tổ trưởng CONFIRMED ngay" của DEV-ALL-63 | Mở |
| DEV-ALL-101 | 11/11/2026 | Claude (AI) | UC53, UC60, `WorkAllocation` | Phiếu giao việc chờ công nhân xác nhận quá 60 phút thì hệ thống tự xác nhận đủ số (job nền mỗi 5 phút, `ConfirmMode = SYSTEM`) | Mở |
| DEV-ALL-102 | 11/11/2026 | Claude (AI) | UC10 (bìa của đơn), UC24 (NVL), `Material`, `ProductMarker` | Thêm lại khổ vải (`Material.WidthM`) và khổ bìa (`ProductMarker.WidthM`), bắt buộc, > 0 và ≤ 3,5 m; dữ liệu cũ điền 1,5 m. Thay phần "bỏ khổ vải, khổ bìa" của DEV-ALL-85 | Mở |
| DEV-ALL-103 | 12/11/2026 | Claude (AI) | UC19, UC49–UC51 (ước vải lệnh cắt) | Ước vải lệnh cắt cảnh báo "Vải không đủ rộng để cắt" khi bìa nên dùng rộng hơn khổ vải; chỉ cảnh báo, không đổi số mét và cách chọn bìa | Bỏ (thay bằng DEV-ALL-104) |
| DEV-ALL-104 | 12/11/2026 | Claude (AI) | UC19, UC49–UC51 (ước vải lệnh cắt), UC10 (bìa của đơn) | Ghép bìa lệnh cắt bỏ bìa rộng hơn khổ vải (không còn bìa vừa thì báo chưa tính được, vải không đủ rộng); tab Bìa cắt cảnh báo ngay khi khổ bìa lớn hơn khổ vải của nhóm. Thay DEV-ALL-103 | Mở |
| DEV-ALL-105 | 12/11/2026 | Claude (AI) | UC19, UC49–UC51 (ước vải lệnh cắt) | Vải rộng gấp k lần bìa (k = ⌊khổ vải ÷ khổ bìa⌋, không trừ biên) thì một lớp trải k bìa song song (hoặc cắt khổ vải thành k phần): một lớp cắt ra k lần sản phẩm, số mét ước giảm theo; bìa nên dùng ghi "× k bìa song song" | Mở |
| DEV-ALL-106 | 12/11/2026 | Claude (AI) | UC56, UC22, `DefectRecord` | Phiếu lỗi: bỏ khiếu nại của công nhân (công nhân chỉ xem phiếu của mình); tổ trưởng sửa / hủy phiếu trong 24 giờ kể từ lúc lập (hủy bắt buộc lý do); tổ nào chỉ tổ trưởng tổ đó xem; Quản đốc sửa / hủy không giới hạn giờ nhưng bị chặn khi kỳ lương khóa, đơn đã đóng, đã có đơn cắt bù còn hiệu lực, hoặc hủy / sửa phiếu nhập sai làm sản lượng vượt trần | Mở |
| DEV-ALL-107 | 12/11/2026 | Claude (AI) | UC57–UC58 (kết thúc đơn của tổ), `DefectRecord`, `KpiTarget` | Kết thúc đơn không còn tự ghi phiếu hàng hủy (trừ lương) cho phần lệch kiểm cuối đơn (thay phần đó của DEV-ALL-15): so lệch ở MỌI công đoạn, chỉ cảnh báo trong màn kết thúc đơn và thông báo tóm tắt Quản đốc, tổ trưởng (bấm mở chi tiết: công đoạn, dòng đơn, những ai đã báo và sản lượng). Thêm: sửa tăng số lượng phiếu lỗi bị giới hạn bởi hàng trên chuyền (DEV-ALL-106) | Mở |
| DEV-ALL-108 | 13/11/2026 | Claude (AI) | UC19 (lệnh cắt), UC40 (cấp NVL / BTP), mọi ô nhập số | Ô số có hai loại trần: trần cố định tự về trần ngay khi gõ; trần nghiệp vụ (còn lại, đã giao, khả dụng…) không tự cắt mà báo lỗi và chặn lưu. Riêng màn cấp NVL / BTP của Thủ kho (vượt khả dụng / đơn xin) và màn tạo lệnh cắt (vượt số còn lên lệnh được) chỉ cảnh báo, vẫn lưu; BE bỏ chặn "cấp vượt đơn xin" và "tổng kế hoạch vượt số đặt" (thay phần đó của DEV-ALL-99). Màn lệnh cắt hiện cột "Còn lên lệnh được" | Mở |
| DEV-ALL-109 | 13/11/2026 | Claude (AI) | UC07, UC40, `Request`, `MaterialIssue` | Đơn Xin NVL / Xin BTP không còn tự Hoàn thành khi Thủ kho lập phiếu cấp: đơn giữ Đã duyệt tới khi tổ xác nhận nhận phiếu; tổ từ chối phiếu thì đơn vẫn Đã duyệt để Thủ kho cấp lại; đơn đang có phiếu chờ nhận thì không lập thêm phiếu theo đơn đó | Mở |
| DEV-ALL-110 | 13/11/2026 | Claude (AI) | UC07, UC40, `Request`, `RequestLine` | Đơn Xin BTP chọn đơn hàng + mã hàng – màu – size của đơn (bỏ gõ tên hàng tự do); Xin NVL của tổ may bắt buộc chọn đơn hàng, chỉ NVL của đơn; số xin mỗi dòng (Xin NVL / Xin BTP, cả tổ cắt và tổ may) không vượt khả dụng trong kho; form hiện cột Khả dụng | Mở |
| DEV-ALL-111 | 13/11/2026 | Claude (AI) | UC42, `MaterialReturn` | Tổ may cũng trả NVL thừa (chỉ, cúc…) về kho theo phiếu cấp đã nhận, như tổ cắt; đổi chữ "Trả vải thừa" thành "Trả NVL thừa". Thay phần "tổ may không trả" của UC42 (mở rộng thêm ở DEV-ALL-112) | Mở |
| DEV-ALL-112 | 13/11/2026 | Claude (AI) | UC42, UC24, `MaterialReturn`, `MaterialReturnLine`, `Material` | Phiếu trả không còn theo phiếu cấp: tổ cắt trả NVL theo lệnh cắt, tổ may trả NVL (tổng đã nhận, không theo đơn) và BTP theo đơn – mã hàng – màu – size (trần = đã nhận − đã QC đạt − đã trả); cả hai tổ trả thêm NVL phế phẩm (loại NVL mới SCRAP: vải vụn kg, kim gãy cái…, không trần). Đổi DB: patch `2026-11-13_material_return_scrap.sql` | Mở |
| DEV-ALL-113 | 13/11/2026 | Claude (AI) | UC10, UC37, UC39, `PurchaseOrder`, `CustomerOrder`, `Request`, `DeliveryScheduleDate` | Lịch giao NVL nhập đúng N ngày cho N lần giao (đơn mua, lịch khách giao, giao bù) thay cho khoảng "từ ngày – đến ngày"; thêm bảng ngày giao DeliveryScheduleDate (mỗi dòng đúng một chủ lịch, có khoá ngoại), cột ngày đầu / cuối cũ giữ làm tóm tắt | Mở |
| DEV-ALL-114 | 17/11/2026 | Claude (AI) | UC04, `Employee` | Hồ sơ của tôi không còn chỉ đọc: mọi vai trò tự sửa được ngày sinh và số điện thoại của mình (`PUT common/profile`); các trường còn lại vẫn do Admin / Quản đốc sửa ở UC16. Đổi mật khẩu (UC03) gộp vào cùng hộp thoại Sửa, bỏ card "Đổi mật khẩu" riêng và mục "Đổi mật khẩu" ở menu người dùng | Mở |
| DEV-ALL-115 | 17/11/2026 | Claude (AI) | UC10, `ProductSpecService`, `OrderMarkerService`, `SpecImportService` | Nhập Excel định mức mã hàng + bìa của đơn trong một hộp thoại (4 bảng, ở màn Mã hàng và tab Bìa cắt của đơn): chỉ gộp theo khóa, xem trước chạy đủ kiểm tra của nút Lưu, lưu định mức và bìa trong một giao dịch | Mở |
| DEV-ALL-116 | 17/11/2026 | Claude (AI) | UC25, `OperationService`, `OperationGroup`, `OperationComponent` | Nhập công đoạn từ Excel đọc thêm cột tùy chọn NHÓM CÔNG ĐOẠN, CHI TIẾT, CUỐI (tạo nhóm, gắn chi tiết PANEL, chọn sẵn công đoạn cuối) | Mở |
| DEV-ALL-117 | 17/11/2026 | Claude (AI) | UC10, UC25, UC26 | Đổi quyền: Kế toán chỉ xem định mức; Quản đốc nhập định mức qua Excel; Admin chỉ xem công đoạn và duyệt đơn giá (thay quyền ở DEV-ALL-16, 42, 50, 61) | Mở |
| DEV-ALL-118 | 17/11/2026 | Claude (AI) | UC09, `OrderImportService`, `OrderForm` | Nhập dòng hàng của đơn từ Excel (ma trận màu × size) ở form tạo / sửa đơn: xem trước ở máy chủ, áp dụng thì điền vào form, Lưu như tạo tay | Mở |
| DEV-ALL-119 | 18/11/2026 | Claude (AI) | UC09, `OrderMaterial`, `OrderMaterialService` | Nhập NVL của đơn từ Excel (Mã NVL, Số cần, Khách cấp, Ghi chú; gộp theo NVL, lưu một lần); bảng NVL của đơn tách Đã nhập thành Khách đã giao / Đã mua về và thêm Còn thiếu | Mở |
| DEV-ALL-120 | 18/11/2026 | Claude (AI) | UC10, `Product`, `ProductImportService` | Tạo nhiều mã hàng một lần từ Excel ở màn Mã hàng (Mã hàng, Tên mã hàng, Mô tả); mã đã có bỏ qua | Mở |
| DEV-ALL-181 | 25/11/2026 | AI theo yêu cầu của người dùng | UC10, UC09, `ExcelReviewStatusCell`, `MaterialService`, `Admin/MaterialsController` | Popup kiểm tra Excel: dòng lỗi vì NVL ngừng sử dụng (Định mức NVL, NVL của đơn) có nút "Mở lại NVL" (Admin), mở lại xong tự kiểm lại; API `POST admin/materials/reopen` | Mở |
| DEV-ALL-180 | 25/11/2026 | AI theo yêu cầu của người dùng | UC10, `ProductImportService`, popup kiểm tra Excel | Sheet Mã hàng của file chung chỉ nhận một mã hàng mỗi lần: dòng thứ hai trở đi báo lỗi từng dòng, nút Thêm dòng ở tab Mã hàng khóa khi đã có một dòng (bỏ nhập nhiều mã hàng cùng một file) | Mở |
| DEV-ALL-179 | 25/11/2026 | AI theo yêu cầu của người dùng | UC25, `OperationImportModal`, `OperationService`, `OperationsController` | Đợt 3: nhập công đoạn từ Excel cho sửa từng ô ở bảng xem trước (STT, tên, bậc, TGCT, thiết bị, nhóm, chi tiết, TIỀN, thêm / xóa dòng); máy chủ kiểm lại sau mỗi lần sửa (API `import/preview-data`, `import-data`) | Mở |
| DEV-ALL-178 | 25/11/2026 | AI theo yêu cầu của người dùng | UC09, `OrderImportModal`, `OrderImportService`, `CustomerOrdersController` | Đợt 2: nhập dòng hàng của đơn từ Excel mở popup kiểm tra sửa từng ô (mã hàng, màu, đơn giá CMT, số lượng từng size, thêm / xóa dòng, thêm cột size); máy chủ kiểm lại sau mỗi lần sửa (API `import/preview-data`) | Mở |
| DEV-ALL-177 | 25/11/2026 | AI theo yêu cầu của người dùng | UC09, UC10, `OrderForm`, `ProductFormModal` | Form đơn hàng / form mã hàng: tạo mã hàng mới báo ngay nếu mã đã có trong hệ thống (lúc rời ô và khi Lưu); khối mã hàng của đơn cảnh báo màu chưa có định mức NVL (màu mới thêm hoặc mã hàng chưa khai định mức); mã hàng mới khai trên đơn (chưa lưu) có nút xem / sửa lại (mã, mô tả, ảnh, file Excel) | Mở |
| DEV-ALL-176 | 25/11/2026 | AI theo yêu cầu của người dùng | UC10, UC09, `SpecImportModal`, `OrderMaterialImportModal`, `OrderMarkersController`, `OrderMaterialsController` | Đợt 1: nhập Excel Định mức + bìa của đơn và NVL của đơn mở popup kiểm tra sửa từng ô (như form mã hàng) thay vì chỉ xem trước; Quản đốc có API đọc / kiểm / nhập-từ-bảng-đã-sửa riêng; nhập NVL của đơn từ dòng đã sửa hỗ trợ thay thế | Mở |
| DEV-ALL-175 | 24/11/2026 | AI theo yêu cầu của người dùng | UC10, `SpecImportBuilder` | Nhập Excel định mức: dòng Định mức NVL báo lỗi ngay khi một chi tiết cắt (PANEL) ở một màu có từ hai vải trở lên, kể cả khi mã hàng / màu / NVL chưa tạo (trước đây chỉ báo khi bấm Lưu và mã hàng đã đủ màu, NVL); dòng Nhóm bìa báo lỗi khi các chi tiết trên nhóm dùng vải khác nhau ở một màu | Mở |
| DEV-ALL-174 | 24/11/2026 | AI theo yêu cầu của người dùng | UC10, form mã hàng, `ProductExcelImports` | Form Thêm mới / Sửa mã hàng: bỏ nút chọn file riêng ở ba mục Thành phần, Định mức NVL, Nhóm bìa (chỉ nhập bằng 1 file chung); ba ô thành thẻ trạng thái chỉ đọc | Mở |
| DEV-ALL-173 | 24/11/2026 | AI theo yêu cầu của người dùng | UC35, Sổ xe và nhiên liệu, `VehicleService.CompleteTripAsync` | Kết thúc chuyến: nhập tiền xăng thì bắt buộc có ít nhất một ảnh hóa đơn xăng (FuelReceipt); ảnh tải ngay trong popup, thiếu thì BE trả lỗi ở ô tiền xăng và không lưu | Mở |
| DEV-ALL-172 | 24/11/2026 | AI theo yêu cầu của người dùng | UC11, GBR-10, GBR-17, popup Tính hòa vốn | Tháng đã khóa sổ vẫn tính hòa vốn được (không chặn như GBR-10), popup chỉ cảnh báo; vì duyệt lương tự khóa tháng nên chặn sẽ làm hòa vốn không bao giờ tính được | Mở |
| DEV-ALL-171 | 24/11/2026 | AI theo yêu cầu của người dùng | UC11, GBR-17, `BreakEvenResult`, `FinanceService`, màn Hòa vốn | Mỗi lần tính hòa vốn chạy cả hai cách chia định phí (sản lượng, giờ công) và so sánh cạnh nhau; bỏ ô chọn cách; tỉ lệ giờ công chuẩn hóa về 100%; popup Tính có kiểm dữ liệu đầu vào (API `break-even/inputs`); bấm mã hàng xem chi tiết; `UQ_BER` thêm `AllocationBasis` (patch `2026-11-24_break_even_both_bases.sql`) | Mở |
| DEV-ALL-170 | 24/11/2026 | AI theo yêu cầu của người dùng | UC21, trang chủ, `HomeDashboardService`, `/api/v1/<role>/home` | Trang chủ theo vai trò cho cả 9 vai trò: ô số bấm được, biểu đồ tròn tiến độ từng đơn / lệnh cắt, danh sách chờ xử lý; mỗi role một API `home` trả đủ số liệu; bỏ bảng tiến độ đơn, khối doanh thu và khối KPI tổ cũ ở trang chủ | Mở |

| DEV-ALL-169 | 24/11/2026 | AI theo yêu cầu của người dùng | UC07 / UC08 (đơn từ), `RequestTypePolicies`, `MachineRepairRequestHandler`, `Request` | Thêm loại đơn từ thứ 13 MACHINE_REPAIR (Sửa máy): tổ trưởng / tổ phó tổ cắt và tổ may báo máy hỏng, Cơ điện xử lý, không qua duyệt, chỉ có tiêu đề, nội dung, ảnh; Cơ điện có thêm menu Đơn cần xử lý | Mở |
| DEV-ALL-167 | 24/11/2026 | AI theo yêu cầu của người dùng | UC35, màn Sổ xe và nhiên liệu, `CompleteVehicleTripDtoValidator` | Kết thúc chuyến chỉ nhập Km cuối và Tiền xăng; bỏ ô Xăng (lít) và quy tắc "có lít thì phải có tiền xăng"; tiền xăng nhập riêng được | Mở |
| DEV-ALL-166 | 24/11/2026 | AI theo yêu cầu của người dùng | UC05, thông báo, form Thêm khách / Nhà cung cấp, đăng nhập | Thông báo có nhãn màu theo loại (Từ quản lý xanh dương, Đơn từ tím, Kho cam, Sản xuất xanh lá, Hệ thống xanh ngọc, Khẩn đỏ), toast thông báo khẩn màu cam; các trường bắt buộc nhập (tên, địa chỉ, điện thoại, email của khách / NCC; đăng nhập) hiện dấu * đỏ | Mở |
| DEV-ALL-165 | 24/11/2026 | AI theo yêu cầu của người dùng | UC34 mở rộng, màn Công nợ đơn hàng, `OrderPaymentService`, GBR-02 | Màn "Thanh toán đơn hàng" đổi tên thành "Công nợ đơn hàng"; Kế toán thấy thêm Tổng tiền đơn (Σ số lượng × đơn giá CMT) ở danh sách và chi tiết; Quản đốc vẫn không thấy | Mở |
| DEV-ALL-164 | 24/11/2026 | AI theo yêu cầu của người dùng | Mọi màn, `HintTip`, `global.css`, `constants/messages.ts` | Hint (chữ hướng dẫn) chỉ hiện khi di chuột: dưới ô nhập (Form.Item extra) hiện khi trỏ vào ô, ở đầu modal / tab thành biểu tượng (i); rút gọn chữ hint; giảm cỡ chữ, chiều cao ô, khoảng cách dòng, modal sát mép trên hơn | Mở |
| DEV-ALL-163 | 23/11/2026 | AI theo yêu cầu của Khiêm | UC09, form đơn, `OrderImportModal` | Hộp Nhập dòng hàng từ Excel nhận luôn mã hàng đã khai trên form đơn (chờ Lưu đơn), không hiện nút "Tạo mã hàng" cho mã đó | Mở |
| DEV-ALL-162 | 23/11/2026 | AI theo yêu cầu của Khiêm | UC10, `ProductColor`, `SpecImportService`, `ProductSpecService` | Nhập Excel định mức tự tạo màu áo có trong file (Định mức NVL, Nhóm bìa) mà mã hàng chưa có; định mức / nhóm bìa dùng được màu chưa có size. Lưu mã hàng ở màn Mã hàng là nhập được định mức ngay, không phải chờ đơn | Mở |
| DEV-ALL-161 | 23/11/2026 | AI theo yêu cầu của Khiêm | UC10, UC09, danh mục NVL, popup kiểm tra Excel | Bỏ hộp hỏi "Thêm NVL vào danh mục?" (sửa DEV-ALL-123): Xác nhận là NVL chưa có tự được thêm vào danh mục khi lưu; thiếu Tên / Khổ thì không cho Xác nhận | Mở |
| DEV-ALL-160 | 23/11/2026 | AI theo yêu cầu của Khiêm | UC10, UC09, popup kiểm tra Excel, form mã hàng | Popup kiểm tra Excel báo ngay dòng thiếu trường bắt buộc; còn dòng lỗi thì không cho Xác nhận (sửa DEV-ALL-122: dòng lỗi bỏ qua khi lưu). Thêm mới mã hàng kiểm lại file trước khi Lưu, còn lỗi thì không lưu gì | Mở |
| DEV-ALL-156 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC52, màn Phân công công đoạn, `EmployeeLookupDto` | Ô chọn công nhân ở màn Phân công công đoạn hiện thêm bậc thợ hiện tại ("mã - tên (bậc X)"); API lookup team-members trả thêm `currentGradeCode` | Mở |
| DEV-ALL-155 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC10, form sửa mã hàng, `ExcelReviewModal`, `SpecImport` JSON | Form sửa mã hàng (popup kiểm tra Excel) có ô "Thay thế dữ liệu cũ" như các chỗ nhập Excel khác; API preview/import-data và excel/check nhận `replace` | Mở |
| DEV-ALL-154 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC09, form đơn, `OrderExcelImports`, `ExcelReviewModal` | Nhập Bìa / NVL Excel ở form đơn mở popup kiểm tra để xem và sửa (ô lỗi viền cam + tooltip mô tả); Xác nhận mới giữ trên form, Lưu đơn mới ghi | Mở |
| DEV-ALL-153 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC09, `ImportTemplateService` | File mẫu bìa cắt ở form đơn (`order-markers` → `Mau_Bia_Cua_Don.xlsx`) chỉ còn sheet Bìa của đơn, không kèm Thành phần / Định mức NVL / Nhóm bìa | Mở |
| DEV-ALL-152 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC09, form đơn / chi tiết đơn | Bỏ cảnh báo "Đơn chưa có thông tin cho đơn" (bìa cắt / NVL của đơn thiếu); vẫn giữ khung nhập Excel Bìa / NVL ở form đơn | Mở |
| DEV-ALL-151 | 20/11/2026 | AI theo yêu cầu của Khiêm | UC09, UC10, `Product`, `CustomerOrder`, form đơn hàng | Mã hàng tạo trong form đơn (nút thêm mã hoặc từ Excel dòng hàng) chưa ghi danh mục; chỉ ghi khi Lưu đơn, cùng giao dịch với đơn. Hủy / đóng form đơn thì mã không được tạo | Mở |
| DEV-ALL-150 | 20/11/2026 | Claude (AI) | UC09, `OrderMaterial`, `ProductMarker`, form tạo / sửa đơn, chi tiết đơn | Form tạo / sửa đơn có khung nhập Excel Bìa của đơn, NVL của đơn (không bắt buộc): chọn file chỉ đọc, bấm Lưu đơn mới nhập vào đơn; form và chi tiết đơn cảnh báo khi đơn chưa có bìa cắt hoặc NVL của đơn | Mở |
| DEV-ALL-149 | 20/11/2026 | Claude (AI) | UC10, UC37–UC39, UC13–UC16, `Material`, `Team`, `GradeLevelCode`, mọi màn hiển thị NVL / tổ / bậc | Có lại Mã NVL (`Material.MaterialCode`, bỏ phần Mã NVL của DEV-ALL-144): mã chỉ chữ không dấu, số, . _ -, lưu chữ hoa, kiểm trùng; Tên NVL lại là tên tiếng Việt (trùng khi cùng tên + loại + màu). Bỏ Tên tổ (`Team.TeamName`) và Tên bậc (`GradeLevelCode.GradeName`): tổ / bậc chỉ có mã, mọi nơi hiện mã | Mở |
| DEV-ALL-148 | 20/11/2026 | Claude (AI) | UC50, `GradeEvaluation`, màn Bậc thợ (tab Đề xuất bậc), Gemini 3.1 Flash Lite | Tổ trưởng / tổ phó có nút "AI gợi ý bậc cả tổ": tổ trưởng chọn số ngày lấy dữ liệu (7–90 ngày, mặc định 90), hệ thống tổng hợp số liệu (ngày công, giờ làm, tăng ca, sản lượng công đoạn, số công đoạn, độ khó, hiệu suất theo thời gian chuẩn, Rework / Scrap, thâm niên) đã ẩn danh gửi Gemini; bản gợi ý lưu tạm 24 giờ theo tổ (file JSON `App_Data/grade-suggestions`), modal là bản xem trước sửa trực tiếp (đổi bậc / gõ lý do là tự lưu, không cần bấm nút), bỏ được từng dòng gợi ý, lọc, tạo lại; xác nhận chỉ gửi dòng đổi bậc, đề xuất đang chờ của công nhân được thay bằng bản mới | Mở |
| DEV-ALL-147 | 20/11/2026 | Claude (AI) | UC09, UC45, `CustomerOrder`, form đơn hàng, phiếu xuất | Đơn hàng có địa chỉ giao hàng (`CustomerOrder.DeliveryAddress`, bắt buộc khi tạo / sửa đơn, ≤ 500 ký tự), điền sẵn theo địa chỉ khách khi chọn khách; hiện ở chi tiết đơn; Quản đốc lập phiếu xuất chọn đơn thì địa chỉ giao của phiếu được điền sẵn từ đơn (vẫn sửa được) | Mở |
| DEV-ALL-146 | 19/11/2026 | Claude (AI) | UC25, `OperationService`, hộp thoại nhập công đoạn | Cột CHI TIẾT của file nhập công đoạn: tên chi tiết chưa có ở mã hàng hoặc là phụ liệu không còn là lỗi chặn dòng mà là cảnh báo (bỏ qua chi tiết đó, vẫn nhập phần còn lại); xem trước có dòng cảnh báo chung và chi tiết từng dòng ở cột Kết quả | Mở |
| DEV-ALL-145 | 19/11/2026 | Claude (AI) | UC10, UC09, form Thêm mới mã hàng trong form đơn hàng, `ProductExcelImports`, file mẫu `Mau_Form_Ma_Hang` | Form Thêm mới mã hàng (cả khi mở từ form đơn hàng) chỉ còn 3 mục Excel: Thành phần, Định mức NVL, Nhóm bìa; bỏ nhóm "Theo đơn hàng" (Bìa cắt, NVL của đơn); sheet Bìa của đơn / NVL của đơn trong file chung bị bỏ khi đọc file; file mẫu form mã hàng chỉ còn 4 sheet (bỏ bản "Theo_Don", bỏ tham số `withOrder`) | Mở |
| DEV-ALL-144 | 19/11/2026 | Claude (AI) | UC10, UC09, UC37–UC39, `Product`, `Material`, mọi màn hiển thị mã hàng / NVL, nhập Excel | Bỏ cột Tên mã hàng (`Product.ProductName`) và Mã NVL (`Material.MaterialCode`): mã hàng chỉ còn mã; NVL chỉ còn Tên NVL (`MaterialName`, dữ liệu cũ thay bằng mã NVL cũ), tên NVL là định danh duy nhất (`UQ_Material_Name`, thay UQ tên + loại + màu); Excel nhập đổi cột "Mã NVL" thành "Tên NVL", bỏ cột Tên mã hàng | Mở |
| DEV-ALL-143 | 19/11/2026 | Claude (AI) | UC21, `OrderProgressPanel` | Bảng Tiến độ đơn hàng tách hai cảnh báo: đơn đã quá ngày giao mà chưa đóng là "Trễ hạn" (đỏ), đơn còn hạn mà hệ thống dự báo không kịp là "Nguy cơ trễ" (cam); dòng cảnh báo phía trên cũng tách hai dòng | Mở |
| DEV-ALL-142 | 19/11/2026 | Claude (AI) | UC10, UC09, UC25, UC37–UC39, `SpecImportBuilder`, `OperationService`, `OrderMaterialService`, popup kiểm tra Excel | Thay thế khi nhập Excel chỉ xóa dòng chưa được dùng ở bảng khác; dòng đã dùng giữ nguyên, không xóa, không ngừng dùng (sửa DEV-ALL-140); bảng Bìa của đơn ở xem trước / popup kiểm tra chỉ hiện cột size của đơn, mỗi size một cột | Mở |
| DEV-ALL-141 | 19/11/2026 | Claude (AI) | UC10, form Sửa mã hàng, `ProductExcelImports` | Form Sửa mã hàng bỏ ô chọn đơn và hai ô Bìa cắt, NVL của đơn: chỉ còn Thành phần, Định mức NVL, Nhóm bìa; Bìa cắt và NVL của đơn nhập ở chi tiết đơn (hoặc form đơn hàng) | Mở |
| DEV-ALL-140 | 19/11/2026 | Claude (AI) | UC10, UC09, UC25, UC37–UC39, `SpecImportBuilder`, `OrderMaterialService`, `OperationService` | Hộp thoại nhập Excel có ô "Thay thế dữ liệu cũ" (mặc định tắt) cho 6 bảng: Thành phần, Định mức NVL, Nhóm bìa, Bìa của đơn, NVL của đơn, Công đoạn: dòng cũ không có trong file bị bỏ (xóa; đang dùng thì ngừng dùng), bảng không có trong file không bị đụng tới | Mở |
| DEV-ALL-139 | 19/11/2026 | Claude (AI) | UC10, `ProductImportService`, màn Mã hàng | Bỏ chức năng tạo nhiều mã hàng từ Excel ở màn Mã hàng (nút Nhập từ Excel, hộp thoại, API `import-products`, file mẫu `Mau_Ma_Hang.xlsx`). Sheet Mã hàng của file chung ở form mã hàng vẫn dùng để điền Mã hàng, Tên, Mô tả của form | Mở |
| DEV-ALL-138 | 19/11/2026 | Claude (AI) | UC10, UC09, UC25, UC37–UC39, `ImportTemplateService`, `ImportTemplatesController` | Mỗi chức năng nhập Excel có file mẫu riêng (5 loại), do server dựng khi bấm Tải file mẫu: bảng nào mã hàng / đơn hàng đang mở đã có dữ liệu thì ghi dữ liệu đó, bảng chưa có thì ghi dòng ví dụ chữ xám nghiêng; thêm nút Tải file mẫu cho hộp thoại nhập công đoạn; đổi chữ nút "Tải lên 1 file" thành "Chọn 1 file chung cho tất cả" | Mở |
| DEV-ALL-137 | 18/11/2026 | Claude (AI) | UC34 mở rộng, `CustomerOrder`, `OrderPayment` | Đơn hàng khách có giá trị chốt do Kế toán nhập (cho phép âm khi mình phải đền hợp đồng) và sổ thanh toán nhiều lần hai chiều (dương: khách trả, âm: mình trả); màn mới "Thanh toán đơn hàng" của Kế toán | Mở |
| DEV-ALL-136 | 18/11/2026 | Claude (AI) | UC34, `PurchaseOrder`, `PurchasePayment` | Đơn mua thanh toán nhiều lần (bảng `PurchasePayment`, sửa trong 24 giờ kèm lý do, không xóa); đơn Chốt không bù tính theo Tổng giá trị thực tế Kế toán nhập khi thanh toán (DEV-ALL-129); tổng các lần trả không vượt mốc trả đủ | Mở |
| DEV-ALL-135 | 17/11/2026 | Claude (AI) | UC định mức mã hàng, `ProductComponentMaterial` | Xóa dòng định mức NVL: chưa có chứng từ dùng thì xóa hẳn, đã dùng thì ngừng dùng (ẩn, cột `Status`) thay vì báo lỗi; dòng ẩn không hiện ở form định mức và không chọn được cho chứng từ mới | Mở |
| DEV-ALL-134 | 17/11/2026 | Claude (AI) | UC38 (danh mục NVL), `Material`, `vw_MaterialStock` | Bỏ nhóm NVL (`Material.Category`); loại NVL (`MaterialType`: FABRIC / TRIM / SCRAP) từ cột tính thành cột thật người dùng chọn trực tiếp, bỏ ô "Nhóm" ở form và bảng NVL | Mở |
| DEV-ALL-133 | 17/11/2026 | Claude (AI) | UC khách hàng, UC nhà cung cấp, `Customer`, `Supplier` | Chỉ thêm 4 unique index có điều kiện cho `Phone` / `Email` của `Customer`, `Supplier` làm lớp chặn ở DB; kiểm trùng ở tầng ứng dụng (kiểm chéo hai bảng) do DEV-ALL-125 đảm nhiệm | Mở |
| DEV-ALL-132 | 18/11/2026 | Claude (AI) | UC09, `ColorAutoComplete`, `order-lookups/product-colors` | Ô màu ở lưới đơn hàng chỉ gợi ý màu đã có của đúng mã hàng đang chọn; mã chưa chọn / mã mới chưa có màu thì không gợi ý (trước đây gợi ý màu của mọi mã) | Mở |
| DEV-ALL-131 | 18/11/2026 | Claude (AI) | UC34, `PurchaseOrderFlowService.PayRemainingAsync` | Đơn mua Thanh toán một phần có nút "Thanh toán nốt": Kế toán trả thêm (mặc định = còn phải trả, không vượt), cộng dồn vào số đã trả; đủ thì Đã thanh toán | Mở |
| DEV-ALL-130 | 18/11/2026 | Claude (AI) | UC35, `TripCompleteModal`, `VehicleService.CompleteTripAsync` | Kết thúc chuyến: Km cuối ≤ km đầu thì báo lỗi ngay dưới ô (kèm số km đầu) và không lưu | Mở |
| DEV-ALL-129 | 18/11/2026 | Claude (AI) | UC34, `PurchaseOrder.ActualAmount`, `PurchaseOrderFlowService`, `MaterialSupplyUpdater` | Đơn mua "Chốt không bù": Kế toán nhập Tổng giá trị thực tế khi thanh toán (bắt buộc, ≤ tổng đơn, gợi ý theo số đã nhận); trả ≥ thực tế → Đã thanh toán, ít hơn → Thanh toán một phần (thay quy tắc "luôn Đã thanh toán") | Mở |
| DEV-ALL-128 | 18/11/2026 | Claude (AI) | UC46, UC47, `AttachmentService`, ảnh phiếu xuất | Giới hạn 5 ảnh tính theo từng nhóm ảnh (Purpose), không theo cả phiếu; Thủ kho chỉ tải ảnh phiếu xuất đã ký, Kế toán chỉ tải biên bản giao | Mở |
| DEV-ALL-127 | 18/11/2026 | Claude (AI) | UC46, UC35, `DispatchNote.DeliveryMethod`, `VehicleTrip` | Thủ kho chọn cách giao khi xuất kho (khách tự lấy / xe công ty); xe công ty thì chọn xe, tài xế, km lúc đi và hệ thống tạo luôn chuyến xe đang chạy gắn phiếu | Mở |
| DEV-ALL-126 | 18/11/2026 | Claude (AI) | UC60, `WorkAllocationService` | Công nhân chọn nhiều phiếu giao việc đang chờ để xác nhận một lần (tối đa 100), sửa số và nhập lý do lệch từng phiếu hoặc lý do chung; một phiếu lỗi thì không lưu phiếu nào | Mở |
| DEV-ALL-125 | 18/11/2026 | Claude (AI) | UC14, UC09 (khách hàng), `PartnerContactChecker` | Không cho thêm / sửa khách hàng, nhà cung cấp trùng số điện thoại hoặc email với bất kỳ khách hàng / nhà cung cấp nào (kiểm chéo hai bảng, kể cả bản ghi đã ngừng) | Mở |
| DEV-ALL-124 | 18/11/2026 | Claude (AI) | UC10, form mã hàng | Thêm mới mã hàng bắt buộc có dữ liệu Excel: form trong màn đơn đủ 5 mục (Thành phần, Định mức NVL, Nhóm bìa, Bìa cắt, NVL của đơn), màn Mã hàng 3 mục định mức; thiếu thì không cho Lưu | Mở |
| DEV-ALL-123 | 18/11/2026 | Claude (AI) | UC10, UC09, danh mục NVL, popup kiểm tra Excel | NVL trong file chưa có trong danh mục: cảnh báo (không chặn), khi Xác nhận hỏi admin có thêm vào danh mục khi lưu không | Mở |
| DEV-ALL-122 | 18/11/2026 | Claude (AI) | UC10, UC09, `ExcelBundleService`, `SpecImportService`, popup kiểm tra Excel | Tải file Excel nhiều sheet ở form mã hàng thì mở popup kiểm tra: mỗi sheet một tab sửa trực tiếp, báo dòng lỗi / chờ kiểm, Xác nhận rồi mới Lưu; API nhập nhận dữ liệu JSON đã sửa | Mở |
| DEV-ALL-121 | 18/11/2026 | Claude (AI) | UC10, `SpecImportService`, form mã hàng | Form Thêm mới / Sửa mã hàng chọn sẵn file Excel cho Thành phần, Định mức NVL, Nhóm bìa, Bìa cắt, NVL của đơn; Lưu xong nhập lần lượt từng bảng (API nhập định mức nhận `parts`) | Mở |
| DEV-ALL-97 | 11/11/2026 | Claude (AI) | UC37–UC39, UC08 (thiếu NVL), màn NVL chờ nhận | Thủ kho nhận hàng bù và xem đơn thiếu NVL ngay trong màn NVL chờ nhận (tab "Giao bù"), bỏ mục menu "Thiếu NVL khi nhập" của Thủ kho; chi tiết đơn mua xem bằng nút Xem; mỗi tab có bộ lọc riêng | Mở |
| DEV-ALL-96 | 11/11/2026 | Claude (AI) | UC24 (tồn kho), báo cáo nhập xuất tồn | Báo cáo nhập xuất tồn không còn là màn riêng (bỏ menu + đường dẫn `/warehouse/nxt-report`), thành một tab của màn Tồn kho | Mở |
| DEV-ALL-95 | 11/11/2026 | Claude (AI) | UC09, UC37–UC39, UC08, `CustomerOrder`, `OrderMaterial`, `RequestLine` | Số lần + ngày giao dùng chung cho cả đơn: lịch khách giao NVL chuyển lên đơn hàng (bỏ ở từng NVL), đơn mua đếm theo cả đơn mua; đơn đủ số lần mà còn thiếu thì mọi NVL còn thiếu (kể cả NVL chưa về lần nào) vào đơn thiếu NVL; phiếu bổ sung theo dòng đơn thiếu. Thay phần "theo từng NVL / từng dòng" của DEV-ALL-94 | Mở |
| DEV-ALL-94 | 11/11/2026 | Claude (AI) | UC09 (NVL của đơn), UC23 (đơn mua), UC37–UC39, UC08 (thiếu NVL), `OrderMaterial`, `PurchaseOrder`, `Request` | Thêm NVL ngoài nhiều dòng cùng lúc; giao từ 2 lần có khoảng ngày giao (khách cấp, đơn mua, giao bù); phiếu nhập đã xác nhận không vượt số lần giao khi Quản đốc chưa quyết định giao thêm; chọn giao bù khai số lần + ngày giao bù, giao bù đủ số lần mà còn thiếu thì đơn thiếu NVL trả về Quản đốc | Mở |
| DEV-ALL-93 | 11/11/2026 | Claude (AI) | UC51 (bàn cắt), `CuttingLay`, `CuttingLayFabric` | Bàn cắt nhập số mét riêng từng vải: cắt cả bộ thì bắt buộc đủ mọi vải chi tiết của màu áo, cắt bù / cắt lẻ thì vải của chi tiết; mỗi vải không vượt vải còn lại của tổ. Bỏ một vải + một số mét của bàn và kiểm 50049 | Mở |
| DEV-ALL-92 | 11/11/2026 | Claude (AI) | UC19 (lệnh cắt), UC07 (đơn xin NVL), `WorkOrder` | Lệnh cắt thêm tỉ lệ sai lệch vải; đơn xin NVL của tổ cắt chọn được lệnh cắt (không bắt buộc) để tự điền vải và số mét hệ thống tính; tổng các đơn xin NVL của lệnh không vượt số mét hệ thống tính × (1 + tỉ lệ) | Mở |
| DEV-ALL-91 | 11/11/2026 | Claude (AI) | UC07, UC08 (đơn từ), `Request` | Thêm loại đơn Khác: mọi người dùng tạo, người tạo chọn vai trò xử lý (Admin, Quản đốc, Kế toán, Thủ kho, Tổ trưởng; tổ trưởng = tổ của người tạo), có duyệt, không có dòng. Tổ trưởng / tổ phó có hộp "Đơn cần xử lý". Form, danh sách, chi tiết đơn từ dễ dùng hơn | Mở |
| DEV-ALL-90 | 11/11/2026 | Claude (AI) | UC51 (bàn cắt), `CuttingLay`, `CuttingLayLine` | Bàn cắt không nhập số lớp, tỉ lệ size, chiều dài bàn cắt nữa: nhập số lượng sau cắt từng màu - size và một số mét vải đã dùng của cả bàn; form hiện vải còn lại của tổ trên đơn, chặn số mét vượt số còn lại; bỏ số tính và lý do sửa số | Mở |
| DEV-ALL-89 | 10/11/2026 | Claude (AI) | UC10 (định mức, tab "Nhóm bìa"), bìa cắt của đơn, UC49–UC51 (ước vải lệnh cắt), `ProductMarkerFabric` | Dạng bìa theo màu áo: các màu dùng chung một bộ nhóm bìa là một dạng; ở mỗi màu các chi tiết trong nhóm cùng vải, màu có nhóm mà chi tiết khác vải thì sang dạng riêng; vải của nhóm không còn do người dùng chọn mà lấy từ định mức; bìa của đơn theo nhóm nên dùng cho đúng các màu của dạng; khóa chi tiết của nhóm đang có bìa của đơn chưa xong | Mở |
| DEV-ALL-88 | 10/11/2026 | Claude (AI) | UC49–UC51 (lệnh cắt, cắt bù), `MarkerFabricEstimator`, `WorkOrderFabricChecker` | Ước vải lệnh cắt ghép nhiều bìa của đơn cho ít mét nhất (quy hoạch nguyên, Google.OrTools CP-SAT); luôn hiện số mét cần và bìa nên dùng (ước tính); bỏ cảnh báo lệch tỉ lệ; lệnh cắt bù thiếu vải không chặn, chỉ cảnh báo | Đã làm |
| DEV-ALL-87 | 09/11/2026 | Claude (AI) | UC10 (định mức), UC40–UC56 (lệnh cắt, cắt bù, bàn cắt, kho BTP, phiếu cấp), `ProductComponentMaterial` | Định mức NVL theo màu áo, không theo size: `ProductVariantId` thay bằng `ProductColorId`; size của chứng từ lấy từ dòng đơn. Sửa kèm entity còn sót `Material.WidthCm`, `ProductComponentMaterial.LengthCm`/`WidthCm` của DEV-ALL-85 | Đã làm |
| DEV-ALL-86 | 09/11/2026 | Claude (AI) | UC25 (công đoạn), UC10, `OperationComponent` | Công đoạn chỉ gắn chi tiết vải (PANEL); mỗi chi tiết cắt chỉ một vải ở một màu áo (vải lót, mex, bo là chi tiết riêng) nên gắn chi tiết là biết vải; phụ liệu không còn gắn công đoạn | Đã làm |
| DEV-ALL-85 | 09/11/2026 | Claude (AI) | UC10, UC49–UC51 (lệnh cắt, bàn cắt), `ProductMarker`, `ProductMarkerRatio`, `ProductMarkerComponent`, `ProductComponentMaterial` | Bìa cắt theo đơn: ước mét vải = số lớp × chiều dài bìa; bỏ kích thước chi tiết, khổ vải, khổ bìa (khổ cố định 1,5 m) và 2 view; bàn cắt không gắn bìa. Đã sửa DB, backend, frontend (tab "Bìa cắt" ở chi tiết đơn, tab "Nhóm bìa" ở định mức). Thay cách tính của DEV-ALL-42 | Mở |
| DEV-ALL-15 | 28/10/2026 | Claude (AI) | UC10, UC15–UC17, UC19, UC26, UC27, UC41–UC43, UC52–UC56 | Sửa theo sheet ghi chú: UI theo vai trò và loại tổ, tìm kiếm tức thì, KPI theo BTP khả dụng và chỉ chốt cuối đơn, tăng ca, phiếu lỗi lệch kiểm cuối đơn, bậc thợ động, Quản đốc quản lý tài khoản (trừ Admin, Kế toán); đối chiếu swimlane: xuất hàng có Quản đốc duyệt, ảnh phiếu ký / biên bản giao bắt buộc, lệnh cắt hoàn thành sau trả vải thừa + so vải, NVL lỗi tự tạo phiếu xin / đơn mua, nhận thành phẩm báo KPI, "không bù" NCC giữ PARTIAL; thông báo hệ thống cho luồng cắt, kho, KPI | Đã làm |
| DEV-ALL-14 | 27/10/2026 | Claude (AI) | UC24, UC38, UC40–UC44, UC47, UC52–UC55, UC60 | Chuyển code sang database bản 26/10: màu NVL nằm trong `Material.Color`, giao việc không còn BTP giao kèm, bỏ `vw_TeamPieceHolding`; thêm validate và dữ liệu demo 19.3 | Đã làm |
| DEV-ALL-13 | 26/10/2026 | Claude (AI) | UC24, UC40–UC44, UC47, UC52–UC55, UC60 | Chuyển code sang database bản 25/10: ghi kho qua usp_Stock_Post, cắt bù theo chi tiết × vải, giao việc theo công đoạn (WorkAllocation), công đoạn to / chi tiết | Đã làm |
| DEV-ALL-12 | 25/10/2026 | Claude (AI) | UC37, UC45–UC47, swimlane III.1–III.5 | Đối chiếu màn hình luồng chính với swimlane; còn lệch: Thủ kho không nhập thiếu / lỗi, chưa có bước Quản đốc duyệt phiếu xuất (database chưa có trạng thái) | Mở |
| DEV-ALL-168 | 23/11/2026 | Claude (AI) | Bộ UC v26 (73 UC), UC21 / UC33 / UC35 / UC39 / UC45 / UC61 | Bộ Use Case v26 đổi từ 67 lên 73 UC và đánh số lại; thêm 6 UC cho các chức năng code đã có (nhật ký thay đổi, bìa cắt theo đơn, thanh toán đơn hàng khách, giờ suất ăn, xem xe, AI gợi ý bậc). Số UC trong các mục cũ của file này không đổi | Mở |
| DEV-ALL-191 | 27/11/2026 | AI theo yêu cầu của người dùng | UC19 (lệnh cắt), `WorkOrderService.CreateAsync` | Lập lệnh cắt thường khi thiếu vải chỉ cảnh báo, không chặn lưu | Mở |
| DEV-ALL-192 | 27/11/2026 | AI theo yêu cầu của người dùng | UC09, UC10, `ExcelBundleService`, `MaterialSheetChecker`, `ImportTemplateService`, form đơn hàng | File Excel có thêm sheet NVL (đủ thông tin NVL) nhập cùng; mã trùng hệ thống mà khác thông tin thì báo lỗi; form đơn đổi thứ tự NVL của đơn lên trước Bìa của đơn, NVL của đơn bắt buộc khi tạo đơn mới | Mở |
| DEV-ALL-193 | 27/11/2026 | AI theo yêu cầu của người dùng | UC09, UC10, form đơn hàng, `ExcelBundleService`, `MaterialSheetChecker` | Tạo mã hàng trên form đơn kiểm cả NVL đã nhập ở NVL của đơn (chưa lưu); khi Lưu đơn tạo NVL mới trước rồi mới nhập định mức | Mở |
| DEV-ALL-194 | 28/11/2026 | AI theo yêu cầu của người dùng | UC xuất hàng (phiếu xuất), sổ xe | Km lúc đi (xuất hàng) và km đầu (ghi chuyến mới) không điền sẵn nữa, km cuối chuyến trước hiện thành gợi ý dưới ô | Mở |
| DEV-ALL-195 | 28/11/2026 | AI theo yêu cầu của người dùng | Màn của công nhân, tổ trưởng / tổ phó, QA/QC, cơ điện | Giao diện điện thoại: thanh lối tắt đáy màn, bảng dạng thẻ, hộp thoại toàn màn hình, nút và ô nhập to | Mở |
| DEV-ALL-196 | 28/11/2026 | AI theo yêu cầu của người dùng | UC53, UC42, bàn giao BTP / thành phẩm, phiếu cấp | Xác nhận số nhận thấp hơn số gửi (kèm lý do) thì báo người gửi, thông báo mở thẳng phiếu | Mở |
| DEV-ALL-197 | 28/11/2026 | AI theo yêu cầu của người dùng | Mọi danh sách phân trang | Bấm tiêu đề cột để sắp xếp: danh sách phân trang ở máy chủ sắp phía máy chủ trên toàn bộ dữ liệu (`sortBy`, `sortDir`) | Mở |
| DEV-ALL-198 | 29/11/2026 | AI theo yêu cầu của người dùng | UC60, UC54, `WorkAllocation` | Công nhân chỉ xác nhận số tổ trưởng giao là đúng (không nhập lại số nhận); không đúng thì từ chối kèm lý do. Lỗi nhập hiện ngay dưới ô khi gõ | Mở |
| DEV-ALL-199 | 29/11/2026 | AI theo yêu cầu của người dùng | UC36, báo cáo kế toán | Sheet CongTangCa và bảng công trên web: bỏ giờ tăng ca, thêm bậc thợ, sản lượng, số lượng lỗi (xem thêm DEV-ALL-200) | Mở |
| DEV-ALL-200 | 29/11/2026 | AI theo yêu cầu của người dùng | UC36, báo cáo kế toán, `OutputRecord`, `PieceRate` | Báo cáo công: sản lượng chia theo công đoạn nhân đơn giá theo thời điểm; file Excel mỗi tổ một sheet | Mở |
| DEV-ALL-201 | 29/11/2026 | AI theo yêu cầu của người dùng | Mọi danh sách phân trang | Thứ tự mặc định của các bảng là mới tạo nhất lên đầu (Id giảm dần) | Mở |
| DEV-ALL-202 | 29/11/2026 | AI theo yêu cầu của người dùng | Thông báo, mọi màn | Cập nhật thời gian thực: máy chủ đẩy sự kiện qua Server-Sent Events sau mỗi lần lưu dữ liệu, màn của người khác tự nạp lại tại chỗ; thông báo mới tới ngay (trước đây nạp lại mỗi 30 giây) | Mở |
| DEV-ALL-203 | 29/11/2026 | AI theo yêu cầu của người dùng | Kho, Cắt, Mua hàng, Lương | Thêm thông báo cho các bước trước đây không báo ai: Quản đốc xác nhận phiếu nhập NVL; gửi duyệt/duyệt/từ chối bảng lương; hủy phiếu bàn giao BTP, bàn giao thành phẩm, phiếu trả, phiếu xuất, đơn mua | Mở |
| DEV-ALL-204 | 29/11/2026 | AI theo yêu cầu của người dùng | Đơn xin, Kho, Trả hàng | Đơn Xin NVL theo lệnh cắt: tự tạo dòng cho mọi vải còn xin được, đổi lệnh thì xóa lỗi số lượng cũ; các ô chọn trong danh sách dòng ẩn mục đã chọn ở dòng khác | Mở |
| DEV-ALL-205 | 29/11/2026 | AI theo yêu cầu của người dùng | Đơn xin NVL, Cấp phát | Số vải "Đã xin / Có thể lấy" của lệnh cắt tính theo số tổ thực nhận khi đơn xin đã hoàn thành (tổ nhận ít hơn đã xin thì phần chưa nhận được xin lại) | Mở |
| DEV-ALL-206 | 29/11/2026 | AI theo yêu cầu của người dùng | Lệnh cắt, Xin NVL, Cấp vải | Lệnh cắt đã Hoàn thành vẫn nhập thêm bàn cắt, bàn giao BTP, xin và cấp vải được; chỉ lệnh Hủy bị khóa | Mở |
| DEV-ALL-207 | 29/11/2026 | AI theo yêu cầu của người dùng | Bàn cắt, Lệnh cắt | Trần số mét vải của bàn cắt và "vải còn lại" của lệnh tính riêng từng lệnh (đã nhận theo lệnh − đã trả theo lệnh − các bàn khác của lệnh), không gộp vải của lệnh khác cùng đơn | Mở |
| DEV-ALL-208 | 29/11/2026 | AI theo yêu cầu của người dùng | Cấp BTP, Đơn xin | Cấp BTP theo đơn xin không được vượt số xin (cộng cả các phiếu cấp trước của đơn xin và các dòng cùng mã hàng); thay DEV-ALL-108 cho BTP | Mở |
| DEV-ALL-209 | 29/11/2026 | AI theo yêu cầu của người dùng | Mọi form nhập | Form đang hiện lỗi không lưu được thì nút Lưu / Xác nhận mờ đi và không bấm được, hết lỗi bấm lại được | Mở |
| DEV-ALL-210 | 29/11/2026 | AI theo yêu cầu của người dùng | Kiểm kê kho | Dòng kiểm kê đếm lệch số sổ bắt buộc ghi lý do lệch (cột Ghi chú thành Lý do lệch); bỏ ô Phạm vi khỏi form, danh sách và chi tiết phiếu | Mở |
| DEV-ALL-211 | 29/11/2026 | AI theo yêu cầu của người dùng | Hòa vốn | Bỏ cách chia định phí theo giờ công: chỉ chia theo sản lượng; bỏ dữ liệu giờ công khỏi popup tính và kết quả; các lần tính cũ còn dòng giờ công bị ẩn | Mở |
| DEV-ALL-212 | 29/11/2026 | AI theo yêu cầu của người dùng | Phiếu lỗi / điều chỉnh, QC | Loại phiếu mới "QA/QC làm mất" (QC_LOSS): tổ trưởng ghi lỗi cho QA/QC làm mất SP hoàn thiện của tổ, trừ SP hoàn thiện bằng dòng QcBatch âm, chặn khi vượt số tổ đang giữ, chỉ báo QA/QC | Mở |
| DEV-ALL-213 | 01/12/2026 | AI theo yêu cầu của người dùng | UC25, UC26, `OperationService`, `ClosedXmlOperationParser`, `SystemSetting`, hộp thoại nhập công đoạn, menu Hệ thống (Admin) | Nhập công đoạn từ Excel không đọc cột TIỀN; Kế toán nhập giá tổng, hệ thống chia đơn giá theo TGQĐ = TGCT × hệ số bậc; Admin cấu hình hệ số | Mở |
| DEV-ALL-214 | 01/12/2026 | AI theo yêu cầu của người dùng | UC16, cấu hình suất ăn, DEV-ALL-213, menu thanh bên | Mọi màn cấu hình hệ số, thông số nằm ở menu Hệ thống: Hệ số TGQĐ, Bậc & mức tiền (tách khỏi tab của màn Bậc thợ), Giờ chốt suất ăn | Mở |
| DEV-ALL-215 | 01/12/2026 | AI theo yêu cầu của người dùng | UC25, UC26, `PieceRate`, màn Công đoạn và đơn giá, màn Duyệt đơn giá | Không đặt, gửi, duyệt đơn giá từng công đoạn: Kế toán đặt giá tổng cả mã hàng, Admin duyệt / từ chối cả mã hàng | Mở |
| DEV-ALL-216 | 01/12/2026 | AI theo yêu cầu của người dùng | UC25, `OperationService.UpdateAsync`, form công đoạn, hộp thoại nhập công đoạn | Sửa công đoạn không đổi được mã, thứ tự, bậc, thời gian chuẩn (chỉ đổi bằng nhập Excel); gọn hộp thoại nhập công đoạn | Mở |
| DEV-ALL-217 | 01/12/2026 | AI theo yêu cầu của người dùng | DEV-ALL-213, màn Hệ số TGQĐ, `SkillFactorsDtoValidator` | Hệ số TGQĐ thêm / xóa được bậc; bậc luôn đánh số liên tiếp từ 1, xóa thì các bậc sau lùi số | Mở |
| DEV-ALL-218 | 02/12/2026 | AI theo yêu cầu của người dùng | UC51, hộp thoại nhập bàn cắt | Cảnh báo (không chặn lưu) khi mét vải / sản phẩm đã cắt vượt định mức của lệnh | Mở |
| DEV-ALL-219 | 02/12/2026 | AI theo yêu cầu của người dùng | UC25 / UC26, màn Công đoạn và đơn giá, Duyệt đơn giá mã hàng | Gộp màn Duyệt đơn giá mã hàng (Admin) vào màn Công đoạn và đơn giá; màn đầu là bảng giá các mã hàng, chọn mã hàng mới vào chi tiết | Mở |
| DEV-ALL-220 | 02/12/2026 | AI theo yêu cầu của người dùng | UC09, màn chi tiết đơn hàng | Thêm cột NVL đã sử dụng, trạng thái công đoạn / đơn giá cạnh mã hàng, thanh tiến độ đơn (mua NVL, cắt, vào may, hoàn thiện, giao) | Mở |
| DEV-ALL-221 | 02/12/2026 | AI theo yêu cầu của người dùng | Các popup nhập Excel (đơn hàng, định mức mã hàng, công đoạn) | Ô đã sửa khác với file Excel được đánh dấu màu tím kèm giá trị gốc | Mở |
| DEV-ALL-222 | 03/12/2026 | AI theo yêu cầu của người dùng | UC16 / UC17, GBR-22, tạo công nhân từ RJ, form sửa nhân viên | Admin / Quản đốc đặt bậc cho công nhân ngay khi tạo từ RJ và đổi bậc ngay trên form sửa nhân viên | Mở |
| DEV-ALL-223 | 03/12/2026 | AI theo yêu cầu của người dùng | UC25, UC26, màn Công đoạn và đơn giá | Danh sách bảng giá của mọi mã hàng không hiện bảng bị từ chối | Mở |
| DEV-ALL-224 | 03/12/2026 | AI | UC09, UC mua NVL, `CustomerOrder` | % tiền gia công cho NVL / trả công, cảnh báo giá khi mua NVL | Mở |
| DEV-ALL-225 | 03/12/2026 | AI | UC nhập Excel | Báo dòng thêm / xóa trong popup Excel, hoàn tác xóa | Mở |
| DEV-ALL-226 | 03/12/2026 | AI | UC08/UC39 | Chốt không bù bắt buộc nhập lý do | Mở |
| DEV-ALL-227 | 03/12/2026 | AI | UC14 | Xem đơn mua đã đặt với nhà cung cấp | Mở |
| DEV-ALL-228 | 03/12/2026 | AI | UC09, UC25, `SystemSetting` | Trần nhập liệu đơn hàng; giá công phải nhỏ hơn đơn giá CMT | Mở |
| DEV-ALL-229 | 04/12/2026 | AI | UC50, `SystemSetting` | AI gợi ý bậc theo mốc % do Admin đặt, không so với trung bình tổ | Mở |
| DEV-ALL-230 | 05/12/2026 | AI | Màn cấu hình của Admin | Gộp trần nhập liệu, giờ chốt suất ăn, hệ số TGQĐ vào màn "Thông số hệ thống" | Mở |
| DEV-ALL-231 | 05/12/2026 | AI | UC09 | Đơn giá CMT khi tạo / sửa đơn hàng phải lớn hơn 0 | Mở |
| DEV-ALL-232 | 05/12/2026 | AI | UC09, đơn mua NVL | Form tạo đơn mua hiện đơn vị, số đơn cần, số còn cần mua; điền sẵn NVL còn phải mua | Mở |
| DEV-ALL-233 | 05/12/2026 | AI | UC08 / UC39 | Chốt giao bù hoặc không bù NVL thiếu thì báo Quản đốc và Admin | Mở |
| DEV-ALL-234 | 05/12/2026 | AI | UC40, UC51 | Vải "thực dùng" của lệnh cắt = tổng số mét nhập ở bàn cắt | Mở |
| DEV-ALL-235 | 12/12/2026 | AI | Phiếu nhập NVL, phiếu bổ sung | Tạo phiếu nhập và phiếu bổ sung bắt buộc có ít nhất 1 ảnh chứng từ | Mở |
| DEV-ALL-236 | 12/12/2026 | AI | Màn NVL chờ nhận | Thêm cột Trạng thái (tab Khách cấp) và nhãn Chờ xác nhận / Chờ giao bù ở hai tab chờ nhận | Mở |
| DEV-ALL-237 | 12/12/2026 | AI | UC25, nhập công đoạn từ Excel | Lưu bắt buộc xác định được công đoạn cuối | Mở |
| DEV-ALL-239 | 12/12/2026 | AI | Thanh toán đơn hàng, `Attachment` | Ghi nhận thanh toán bắt buộc có ảnh chứng từ | Mở |
| DEV-ALL-240 | 12/12/2026 | AI | UC09, UC25, trần nhập liệu đơn hàng | Chưa cấu hình thì áp trần hệ thống (không còn "không giới hạn"); Admin chỉ đặt được số > 0 và không quá mức hệ thống | Mở |
| DEV-ALL-238 | 12/12/2026 | AI | UC25, nhập công đoạn từ Excel | Luôn xem và đổi được công đoạn cuối khi nhập, cảnh báo khi file không đánh dấu | Mở |
| DEV-ALL-241 | 13/12/2026 | AI | `MaterialReceiptLine`, phiếu bổ sung | Bỏ cột `OriginalReceiptLineId` (liên kết dòng bù với dòng gốc) | Mở |
| DEV-ALL-242 | 14/12/2026 | AI | NFR, MSG28, toàn bộ màn hình | Thêm cảnh báo mất mạng và màn lỗi tải trang; mất mạng thì thao tác ghi báo lỗi ngay | Mở |
| DEV-ALL-243 | 18/12/2026 | AI theo yêu cầu của người dùng | UC25 / UC26, form thêm công đoạn, hộp thoại nhập công đoạn | Thêm công đoạn bằng tay hoặc đổi bậc / TGCT (nhập Excel) thì cảnh báo phải nhập lại giá tổng và gửi Admin duyệt; thêm xong tự mở ô nhập giá | Mở |
| DEV-ALL-244 | 18/12/2026 | AI theo yêu cầu của người dùng | UC25, `OperationService`, thông báo | Kế toán đổi bậc, TGCT hoặc công đoạn cuối của công đoạn đã có thì Admin nhận thông báo | Mở |
| DEV-ALL-245 | 18/12/2026 | AI theo yêu cầu của người dùng | UC08, `RequestAccess`, hộp đơn cần xử lý | Admin xem được mọi đơn (kể cả đơn vai trò khác xử lý), chỉ xử lý được đơn gửi Quản đốc | Mở |
| DEV-ALL-246 | 18/12/2026 | AI theo yêu cầu của người dùng | UC09, form đơn hàng (tạo / sửa), DEV-ALL-221 | Ô màu / số lượng sau khi Áp dụng file Excel vào form đơn mà sửa tiếp ngoài popup vẫn được đánh dấu tím so với Excel | Mở |
| DEV-ALL-247 | 19/12/2026 | AI theo yêu cầu của người dùng | UC giao sản lượng theo ngày, khung giao việc một công nhân, DEV-ALL-108 | Hạ số giao xuống dưới số công nhân đã làm thì ô báo lỗi và khóa nút Lưu, không tự nhảy về số đã làm | Mở |
| DEV-ALL-248 | 19/12/2026 | AI theo yêu cầu của người dùng | UC57 / UC22, GBR-09, `QcBatchService`, màn Hàng hoàn thiện (QC) | QA/QC sửa / xóa đợt kiểm trong 24 giờ kể từ lúc tạo đợt (thay cho hết ca); sửa số hàng đạt luôn bắt buộc lý do | Mở |
| DEV-ALL-249 | 19/12/2026 | AI theo yêu cầu của người dùng | UC07, UC29, GBR-25, `AttendanceService`, màn Đơn từ của tổ trưởng, tab Chấm công hộ | Đơn Chấm công bù có form riêng chọn nhiều nhân viên (mã lưu trong nội dung đơn), Kế toán chấm hộ nhiều người một lần và tự điền từ đơn | Mở |
| DEV-ALL-250 | 19/12/2026 | AI theo yêu cầu của người dùng | UC56, UC07 "cắt bù" (KI-09), `ReplacementCuttingModal`, `LookupService`, form đơn Sửa máy | Đơn cắt bù không còn ngày cần, tự điền chi tiết thuộc công đoạn bị lỗi; đơn Sửa máy bỏ ô chọn người xử lý | Mở |
| DEV-ALL-251 | 19/12/2026 | AI theo yêu cầu của người dùng | Mọi nơi nhập Excel cho sửa trước khi lưu (popup kiểm tra Excel mã hàng / định mức / NVL, nhập công đoạn, nhập chi phí tháng, form đơn hàng), DEV-ALL-221 | Dữ liệu đã sửa khác file Excel thì cảnh báo nêu số ô / dòng khác và phải xác nhận khi bấm lưu | Mở |
| DEV-ALL-252 | 19/12/2026 | AI theo yêu cầu của người dùng | Hộp đơn từ của Admin (UC08), phiếu nhập NVL (UC37), thanh toán đơn hàng, suất ăn (UC30) | Admin lọc đơn mình xử lý / đơn vai trò khác xử lý; dòng phiếu nhập tách cột NVL – cần nhận – số đạt – đơn vị và cảnh báo vượt số còn phải nhận; chặn số quá lớn ở thanh toán đơn hàng và suất ăn | Mở |
| DEV-ALL-253 | 19/12/2026 | AI theo yêu cầu của người dùng | UC09, UC19 (lệnh cắt), `WorkOrderService`, `OrderProductionStart` | Lập được lệnh cắt cho đơn Mới (trừ đơn Chờ NVL); lưu lệnh thì đơn tự chuyển sang Đang sản xuất | Mở |

---

### DEV-MI-04-1 · JOB-02 chưa đẩy thông báo thật, chỉ ghi mốc đã nhắc

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-04 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC30, UC62 (JOB-02 — nhắc tổ chưa xác nhận suất ăn lúc 08:15), bảng `TeamMealConfirmation` (cột `RemindedAt`)
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 4.6: "JOB-02 08:15 nhắc tổ chưa xác nhận". `NX-MTD_AI_Context.md` mục 0.5 quy định luồng khác cần dữ liệu của luồng khác phải gọi qua interface dùng chung (`INotificationService`...).
- **Code đang làm:** `be/Application/Services/MealService.cs` (`RunReminderJobAsync`, gọi bởi `be/Infrastructure/Jobs/MealReminderJob.cs` lúc 08:15) không tạo thông báo trong app/push cho tổ trưởng. Với mỗi tổ chưa xác nhận, job chỉ tạo/cập nhật dòng `TeamMealConfirmation` (`Source = 'ATTENDANCE'`, `MealCount`/`AttendanceCount` = số đã quẹt) và ghi `RemindedAt = now`. Tổ trưởng chỉ biết "đã được nhắc" khi tự mở màn hình suất ăn và thấy số gợi ý; không có banner/notification/push chủ động.
- **Lý do:** Bảng `Notification` (và `Announcement`) thuộc sở hữu Khiêm (`NX-MTD_AI_Context.md` mục 6.2, mục 8). Tại thời điểm code, `be/Application/Interfaces/` chưa có `INotificationService` hay interface dùng chung tương đương để gọi (đã grep xác nhận). Theo luật 0.5/0.6 của AI Context, không được ghi thẳng vào bảng của người khác và không tự ý tạo bảng/luồng mới ngoài phạm vi task. Vì vậy chọn phương án tối thiểu: chỉ lưu vết "đã nhắc" trên bảng mình sở hữu (`TeamMealConfirmation.RemindedAt`), đủ để JOB-03 và các job sau biết tổ nào đã được nhắc, và để không chặn tiến độ MI-04.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `Notification`) — khi `INotificationService` (hoặc tương đương) có sẵn, cần sửa `MealReminderJob`/`MealService.RunReminderJobAsync` để gọi thêm bước tạo `Announcement`/`Notification` cho tổ trưởng/tổ phó của tổ chưa xác nhận. Đã không tag PR vì chưa mở PR.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mô tả UC62/JOB-02 nêu rõ "nhắc" hiện tại = tự xem trên màn hình, chưa phải push/in-app notification
  - [ ] `NX-MTD_AI_Context.md` mục 4.6: ghi chú tạm thời cho tới khi nối với `INotificationService`
- **Trạng thái:** Bỏ — đã xử lý ngày 21/10/2026 sau khi Khiêm có sẵn dịch vụ dùng chung (KH-07, `IAuditLogService` / `INotificationService`), xem test tương ứng trong `tests/Application.Tests`.

---

### DEV-MI-03-1 · Màn tổ trưởng xác nhận suất ăn là web nhập số tổng, không phải checklist từng người trên mobile

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-03 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC30 (FR 5.1), bảng `TeamMealConfirmation`
- **Tài liệu gốc ghi:** Mockup báo cáo (mục III.5, màn 5.1 "Team meal") mô tả màn hình **mobile app** cho tổ trưởng: danh sách từng công nhân trong tổ (mặc định tick sẵn người đã quẹt vân tay), tổ trưởng tick/bỏ tick từng người, xem tổng chạy, bấm "Xác nhận".
- **Code đang làm:** `fe/src/features/meal/pages/TeamMealPage.tsx` + `TeamMealConfirmForm.tsx` là màn **web** (đúng stack dự án theo Coding Rules: chỉ có `nxmtd-web`, không có app mobile riêng — xem Phụ lục A/mục 11.4 `NX-MTD_AI_Context.md`), hiển thị **một số tổng gợi ý** (số người đã quẹt vân tay hôm đó) và một ô nhập **số suất ăn của cả tổ** (`ConfirmTeamMealDto.MealCount`), không có checklist theo từng công nhân.
- **Lý do:** Schema `TeamMealConfirmation` (đã có sẵn, không được đổi theo yêu cầu task) chỉ lưu `MealCount`/`AttendanceCount` là **số tổng của cả tổ** theo ngày, không có bảng con lưu trạng thái theo từng nhân viên. Thêm bảng/cột mới để lưu chi tiết từng người là đổi schema, ngoài phạm vi MI-03/MI-04 (task yêu cầu không đổi schema). Đồng thời dự án chỉ build một web app React (không có app di động), nên không thể dựng đúng màn hình mobile trong mockup.
- **Ảnh hưởng người khác:** Không ảnh hưởng luồng của thành viên khác (bảng `TeamMealConfirmation` do Minh sở hữu).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / mockup: cập nhật màn 5.1 "Team meal" thành web, nhập một số tổng thay vì checklist từng người
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: ghi rõ `TeamMealConfirmation.MealCount` là số tổng, không phải theo từng nhân viên (nếu sau này cần theo từng người thì phải thêm bảng mới, ví dụ `TeamMealConfirmationLine`)
- **Trạng thái:** Mở

---

### DEV-MI-09-1 · Tự chọn mẫu file Excel nhập bảng lương; không lưu lại file đã nhập

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31, bảng `Payroll` (cột `ImportedFileUrl`), `Payslip`/`PayslipItem`, MSG24, MSG27
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 12 "còn chưa chốt" ghi rõ: "mẫu Excel bảng lương (nên `PayslipItem` để dạng dòng)" — chưa chốt cấu trúc cột cụ thể. Report-3 UC31 chỉ mô tả bước "Kế toán xuất dữ liệu → tính trong Excel → import lại", không nêu tên cột.
- **Code đang làm:** `be/Application/Interfaces/IExcelPayrollParser.cs` + `be/Infrastructure/Services/ClosedXmlPayrollParser.cs` tự chọn cấu trúc file nhập: mỗi dòng là một khoản của một nhân viên (cột mã nhân viên, số công, thực lĩnh, loại khoản `ADDITION`/`DEDUCTION`/`INSURANCE`/`INFO`, tên khoản, số tiền), khớp `PayslipItemGroup` đã có sẵn trong DB. File Excel đã nhập **không được lưu lại**: `Payroll.ImportedFileUrl` luôn `null` (`PayrollService.ImportAsync`) vì MI-09 chưa có `IAttachmentService`/kho file cho loại file này. `IPayrollRepository.GetDaysWithoutOutputAsync` (cảnh báo "ngày có giờ công nhưng chưa nhập sản lượng") tính xấp xỉ theo ngày, không theo ca, vì `DailyTimesheet` không lưu cột ca.
- **Lý do:** SRS đánh dấu rõ là "chưa chốt"; chọn cấu trúc cột đơn giản nhất ánh xạ thẳng vào `PayslipItemGroup`/`PayslipItem` sẵn có, để Kế toán tính xong lương trên Excel ngoài hệ thống (GBR-12) rồi dán kết quả vào đúng cột, không cần theo một mẫu kế toán thật nào (chưa tồn tại tại thời điểm code).
- **Ảnh hưởng người khác:** Không ảnh hưởng trực tiếp luồng người khác hiện tại; nếu sau này có mẫu Excel chính thức từ phòng kế toán thật thì phải sửa `IExcelPayrollParser`/`ClosedXmlPayrollParser`/`ClosedXmlPayrollWriter` cho khớp cột, và cần `IAttachmentService` (Khiêm) nếu muốn lưu lại file gốc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC31 bổ sung mô tả cột của file Excel nhập mẫu
  - [ ] `NX-MTD_AI_Context.md` mục 12: đánh dấu mẫu Excel bảng lương đã có bản tạm (không còn "chưa chốt" nhưng chưa phải bản chính thức)
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: ghi chú `Payroll.ImportedFileUrl` hiện luôn `NULL` cho tới khi có lưu file
- **Trạng thái:** Mở

---

### DEV-MI-09-2 · "Mở lại" bảng lương đã duyệt cũng mở khóa luôn tháng kế toán

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC32, bảng `Payroll.Status`, `AccountingPeriod.Status`, GBR-10
- **Tài liệu gốc ghi:** Report-3 UC32 chỉ ghi "Admin mở lại bảng lương đã duyệt về Nháp (bắt buộc lý do)", không nói rõ việc mở lại có mở khóa `AccountingPeriod` hay không. `NX-MTD_AI_Context.md` R7/GBR-10 chỉ ghi "tháng đã khóa: không sửa/import/tính lại", không nói chiều ngược lại (mở khóa khi nào).
- **Code đang làm:** `PayrollService.ApproveAsync` khóa `AccountingPeriod` cùng lúc duyệt bảng lương (duyệt = chốt tháng). Theo đó, `PayrollService.ReopenAsync` suy luận ngược: mở lại bảng lương về Nháp thì mở khóa luôn tháng đó (`AccountingPeriod.Status = OPEN`, `LockedAt = null`), giữ quan hệ 1-1 giữa `Payroll.Status = APPROVED` và `AccountingPeriod.Status = LOCKED`.
- **Lý do:** Nếu không mở khóa tháng thì thao tác "mở lại về Nháp" vô nghĩa trên thực tế — Kế toán vẫn không nhập lại được Excel vì `ImportAsync` chặn tháng khóa (`ErrorCodes.PayrollPeriodLocked`, MSG21). Chọn phương án nhất quán nhất với cách `ApproveAsync` đã làm.
- **Ảnh hưởng người khác:** `AccountingPeriod` do Minh sở hữu, nhưng mở khóa tháng cũng mở lại khả năng sửa dữ liệu các module khác bị chặn bởi tháng khóa (`OutputRecord`, `DefectRecord`, `QcBatch`, `AttendanceAdjustment`, `MonthlyCost` — trigger khóa tháng dùng chung `fn_IsPeriodLocked`). Kiều/Thái nên biết nếu có luồng phụ thuộc trạng thái khóa tháng khi Admin mở lại bảng lương.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC32 bổ sung bước "mở khóa tháng kế toán" khi Admin mở lại bảng lương
  - [ ] `NX-MTD_AI_Context.md` mục 4.7: ghi rõ quan hệ 1-1 giữa `Payroll.Status = Approved` và khóa `AccountingPeriod`
- **Trạng thái:** Mở

---

### DEV-MI-09-3 · Thao tác bảng lương chưa ghi `AuditLog`

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31/UC32, GBR-15 (quy tắc R6), bảng `AuditLog`
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 5, quy tắc R6: "Mọi thay đổi chứng từ kho, sản lượng, chấm công, đơn giá, bảng lương, tài khoản → `AuditLog` (người, lúc, giá trị cũ/mới JSON, lý do) trong cùng transaction (GBR-15)."
- **Code đang làm:** `be/Application/Services/PayrollService.cs` (import, gửi duyệt, duyệt, từ chối, mở lại) không ghi bất kỳ dòng `AuditLog` nào cho các thay đổi trạng thái `Payroll`/`AccountingPeriod`.
- **Lý do:** Tại thời điểm code, toàn bộ `be/Application` (không riêng MI-09) chưa có `IAuditLogService` hay interface dùng chung tương đương, và cũng chưa module nào khác trong repo gọi ghi `AuditLog` (đã grep xác nhận). Bảng `AuditLog` do Khiêm sở hữu (`NX-MTD_AI_Context.md` mục 6.2); theo luật 0.5/0.6, không tự ghi thẳng vào bảng người khác hay tự dựng luồng audit riêng ngoài phạm vi MI-09. Chọn bỏ qua audit logging cho bảng lương cho tới khi interface dùng chung sẵn sàng.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `AuditLog`) — khi `IAuditLogService` có sẵn, cần bổ sung lời gọi ghi audit trong `PayrollService.SubmitAsync`/`ApproveAsync`/`RejectAsync`/`ReopenAsync`/`ImportAsync` (cùng transaction với `SaveChangesAsync`).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: lưu ý luồng duyệt bảng lương hiện chưa có audit trail đầy đủ theo GBR-15
  - [ ] `NX-MTD_AI_Context.md` mục 5 (R6): ghi chú tạm thời cho bảng lương cho tới khi nối `IAuditLogService`
- **Trạng thái:** Bỏ — đã xử lý ngày 21/10/2026 sau khi Khiêm có sẵn dịch vụ dùng chung (KH-07, `IAuditLogService` / `INotificationService`), xem test tương ứng trong `tests/Application.Tests`.

---

### DEV-MI-09-4 · Mẫu Excel bảng lương thật của xưởng khác hẳn mẫu đã chọn ở DEV-MI-09-1

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31, `be/Application/Interfaces/IExcelPayrollParser.cs`, `be/Infrastructure/Services/ClosedXmlPayrollParser.cs`/`ClosedXmlPayrollWriter.cs`, `PayslipItem` (`ItemGroup`/`ItemName`)
- **Tài liệu gốc ghi:** Chưa có tài liệu gốc ghi cột cụ thể (xem DEV-MI-09-1) — mục này ghi lại dữ liệu thật vừa nhận được để không bị thất lạc trước khi chốt.
- **Phát hiện:** Người dùng (Minh) gửi ảnh chụp file thật đang dùng ở xưởng: "BẢNG THANH TOÁN LƯƠNG THÁNG 7 NĂM 2026" (Công ty TNHH NX May Tiến Dũng, đơn vị Tổ may 3). File thật có ~40 cột chia nhiều nhóm (ngày công/giờ công, lương sản phẩm theo nhiều mã hàng, lương tăng giờ, lương thời gian, phụ cấp/phúc lợi/hỗ trợ, tiền thưởng, khoản trừ BHXH 10,5%, thực lĩnh) trải trên nhiều vùng cột và kèm một sheet phụ "Bảng phụ" chỉ dùng để Excel tự tính bù lương tối thiểu vùng, hoàn toàn khác cấu trúc 6-cột-một-dòng-một-khoản đã chọn ở DEV-MI-09-1. Cột mã nhân viên trong file thật là "SLĐ" (VD `25119`, `25121`), đã xác nhận với người dùng: đây là **mã chấm công** (`Employee.AttendanceCode`), không phải `EmployeeCode` dạng chữ.
- **Quyết định tạm thời:** Người dùng yêu cầu **tạm dừng, chưa sửa code/parser** — sẽ chốt với team (cách gộp ~40 cột vào các dòng `PayslipItem` loại `ADDITION`/`DEDUCTION`/`INSURANCE`, cột nào bỏ qua vì chỉ phục vụ tính toán nội bộ trong Excel) rồi quay lại. Hai việc đã chốt sẵn để làm khi quay lại: (1) import phải tra nhân viên theo `AttendanceCode` thay vì `EmployeeCode`; (2) giữ nguyên quy tắc "hệ thống không tính lương" — chỉ lưu số đã tính sẵn trong file, không tính lại.
- **Ảnh hưởng người khác:** Không ảnh hưởng luồng người khác; chỉ ảnh hưởng tới chính `IExcelPayrollParser`/`ClosedXmlPayrollParser`/`ClosedXmlPayrollWriter` (Minh sở hữu) khi quay lại sửa.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 12: cập nhật "mẫu Excel bảng lương" bằng cấu trúc thật thay vì bản tạm ở DEV-MI-09-1
  - [ ] Report-3 UC31: mô tả đúng các nhóm cột thật thay vì mẫu giả định
- **Trạng thái:** Bỏ — đã chốt với Minh (21/10/2026) và làm trong code theo file thật; cách gộp cột và các quyết định kèm theo ghi ở DEV-MI-09-5, DEV-MI-09-6

---

### DEV-MI-16-1 · KPI tổ may không chặn theo tồn kho BTP

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-16 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC19 (KPI tổ may — theo bảng phân công, khác "UC19" đã dùng cho lệnh cắt ở `WorkOrderService`), bảng `KpiTarget`
- **Tài liệu gốc ghi:** Một số nguồn SRS gốc cho UC19 (KPI tổ may) có nhắc quy tắc "chặn lập/sửa chỉ tiêu nếu tồn kho BTP không đủ".
- **Code đang làm:** `be/Application/Services/KpiService.cs` (`CreateAsync`/`UpdateAsync`) không kiểm tra tồn BTP (`vw_TeamPieceHolding`/`IStockService`) trước khi lưu chỉ tiêu KPI.
- **Lý do:** Đã trao đổi trực tiếp với người dùng (Minh) trước khi code: chốt bỏ hẳn rule chặn theo tồn kho cho MI-16, không triển khai. Quyết định của người dùng, không phải AI tự suy diễn.
- **Ảnh hưởng người khác:** Không ảnh hưởng bảng/luồng người khác (chỉ đọc `vw_KpiDailyResult`, không đọc/ghi tồn kho của Thái).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC19 (KPI tổ may): bỏ mô tả "chặn nếu tồn BTP không đủ"
  - [ ] `NX-MTD_AI_Context.md` mục 4.8: ghi rõ KPI tổ may không có cổng kiểm tra tồn kho
- **Trạng thái:** Mở

---

### DEV-MI-16-2 · Khóa SystemSetting cho KpiAutoCloseJob chưa được seed

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-16 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** `SystemSetting`, khóa `KPI_AUTO_CLOSE_TIME`, `be/Infrastructure/Jobs/KpiAutoCloseJob.cs`
- **Tài liệu gốc ghi:** `NX-MTD_Database.sql` chỉ seed sẵn các khóa `SystemSetting` đã có từ trước (`MEAL_REMINDER_TIME`, `MEAL_CUTOFF_TIME`...); không có khóa nào cho job tự đóng KPI vì job này mới phát sinh ở MI-16.
- **Code đang làm:** Thêm hằng `SettingKeys.KpiAutoCloseTime = "KPI_AUTO_CLOSE_TIME"` (`be/Domain/Constants/AttendanceCodes.cs`) và dùng trong `KpiAutoCloseJob` qua `ISystemSettingReader.GetTimeAsync(key, new TimeOnly(0,5), ct)`. Vì không được tự thêm migrate/seed vào bảng `SystemSetting` (bảng do Khiêm sở hữu, task yêu cầu không đổi schema), khóa này **chưa có dòng seed** trong `NX-MTD_Database.sql`; job chạy hoàn toàn bằng giá trị fallback mặc định `00:05` cho tới khi có dòng seed thật.
- **Lý do:** `ISystemSettingReader` đã có sẵn cơ chế fallback khi thiếu khóa trong DB (đọc không ra thì dùng `DefaultScheduleTime` truyền vào), nên job vẫn chạy đúng ngay cả khi chưa seed; thêm seed là việc của Khiêm (chủ bảng `SystemSetting`).
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `SystemSetting`) — cần thêm dòng seed `KPI_AUTO_CLOSE_TIME` (gợi ý giá trị `00:05`) vào `NX-MTD_Database.sql`/`CreateAndSeed.sql` khi tiện, để Quản đốc chỉnh được giờ chạy job mà không cần sửa code.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 6.4: thêm `KPI_AUTO_CLOSE_TIME` 00:05 vào danh sách khóa `SystemSetting` quan trọng
  - [ ] `NX-MTD_Database.sql`: thêm dòng seed khi Khiêm cập nhật bảng `SystemSetting`
- **Trạng thái:** Mở

---

### DEV-MI-16-3 · `KpiService` chưa ghi `AuditLog` (cùng khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-16 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC19 (KPI tổ may), GBR-15, bảng `AuditLog`
- **Ghi chú:** Lý do và hướng xử lý giống hệt DEV-MI-09-3 (và DEV-MI-04-1) — chưa có `IAuditLogService`/interface dùng chung để ghi vào bảng `AuditLog` (Khiêm sở hữu) tại thời điểm code. `KpiService.CreateAsync`/`UpdateAsync`/`CancelAsync`/`CloseExpiredAsync` cũng không ghi `AuditLog`. Không lặp lại toàn bộ lý do/tài liệu cần sửa ở đây — xem chi tiết tại mục DEV-MI-09-3 ở trên.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `AuditLog`) — khi `IAuditLogService` có sẵn, bổ sung ghi audit cho cả `PayrollService` (đã ghi ở DEV-MI-09-3) lẫn `KpiService` (mục này) trong cùng một đợt.
- **Trạng thái:** Bỏ — đã xử lý ngày 21/10/2026 sau khi Khiêm có sẵn dịch vụ dùng chung (KH-07, `IAuditLogService` / `INotificationService`), xem test tương ứng trong `tests/Application.Tests`.

---

### DEV-MI-12-1 · Import lại chi phí tháng không giữ được "lịch sử" như SRS mô tả

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-12 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12, bảng `MonthlyCost`
- **Tài liệu gốc ghi:** Report SRS (mục chi phí tháng): "Import lại cùng tháng thì thay bản cũ, **có lịch sử**; không import vào tháng đã khóa." `NX-MTD_AI_Context.md` mục 4.7 chỉ ghi "import lại thay số tháng đó", không nhắc lịch sử.
- **Code đang làm:** `be/Application/Services/MonthlyCostService.cs` (`ImportAsync`) khi nhập lại một tháng đã có dữ liệu: gọi `IMonthlyCostRepository.RemoveItemsByPeriodIdAsync` xóa **toàn bộ** dòng `MonthlyCost` cũ của `PeriodId` đó rồi `AddItems` ghi lại các dòng hợp lệ mới, trong cùng một `SaveChangesAsync`. Không có bảng/cột nào lưu phiên bản trước đó; mỗi dòng chỉ còn `ImportedAt` (giờ nhập lần gần nhất) làm dấu vết yếu, không phải lịch sử đầy đủ (không biết ai đã nhập, không xem lại được số liệu phiên bản trước).
- **Lý do:** Schema `MonthlyCost` (đã có sẵn, không được đổi theo yêu cầu task — không migration) không có cột versioning/supersede (không giống `OperationAssignment.ValidTo` hay `GradeLevel` lưu lịch sử theo dòng). "Thay bản cũ" là cách diễn giải đơn giản nhất khớp schema thật; thêm bảng lịch sử mới là đổi schema, ngoài phạm vi MI-12. Cùng kiểu khoảng trống đã ghi ở `DEV-MI-09-2` (Payroll reopen) cho mảng kế toán.
- **Ảnh hưởng người khác:** Không ảnh hưởng bảng/luồng người khác (`MonthlyCost` do Minh sở hữu).
- **Cần sửa trong tài liệu:**
  - [ ] Report SRS: bỏ chữ "có lịch sử" ở mô tả UC12, hoặc ghi rõ "lịch sử" ở đây chỉ là `ImportedAt` của lần nhập gần nhất
  - [ ] `NX-MTD_AI_Context.md` mục 4.7: ghi rõ import lại = xóa và ghi lại, không giữ phiên bản cũ
- **Trạng thái:** Mở

---

### DEV-MI-12-2 · Đối soát MEALS chỉ là cảnh báo mềm, không có ngưỡng chênh lệch

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-12 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12, UC30, bảng `MonthlyCost` (CostCategoryCode = MEALS), `DailyMeal.TotalAmount`
- **Tài liệu gốc ghi:** `NX-MTD_Database.sql` (comment trên bảng `MonthlyCost`): "Hóa đơn bếp cuối tháng (UC30) là một dòng CostCategoryCode = 'MEALS'; đối soát với Σ DailyMeal.TotalAmount." Không nói rõ cách tính "chênh lệch đáng kể" hay có chặn hay không.
- **Code đang làm:** `MonthlyCostService.BuildMealsReconciliationAsync` so sánh `Amount` của dòng MEALS (nếu có trong file/đã lưu) với `Σ DailyMeal.TotalAmount` trong khoảng ngày của tháng (`IMonthlyCostRepository.GetMealsTotalAmountAsync`), trả về `MealsReconciliationDto.HasDiscrepancy = true` khi **hai số khác nhau bất kỳ mức nào** (so sánh tuyệt đối `!=`, không có ngưỡng %). Đây chỉ là thông tin tham khảo trả về trong preview/import/GetByPeriodMonth — **không chặn** import khi lệch (đúng tinh thần "đối soát", không phải "khớp bắt buộc").
- **Lý do:** SRS/AI Context không định nghĩa ngưỡng "chênh lệch đáng kể"; không có khóa `SystemSetting` nào cho việc này (khác `FUEL_NORM_TOLERANCE_PERCENT` 15% đã có cho sổ xe). Thêm khóa `SystemSetting` mới là đổi dữ liệu seed của bảng người khác (Khiêm sở hữu `SystemSetting`), ngoài phạm vi MI-12 nếu không bàn trước. Chọn so sánh tuyệt đối đơn giản nhất, an toàn hơn (không bỏ sót chênh lệch nhỏ) cho tới khi có ngưỡng chính thức.
- **Ảnh hưởng người khác:** Không ảnh hưởng bảng người khác (chỉ đọc `DailyMeal`, bảng Minh sở hữu).
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 4.7/12: thêm mục "chưa chốt" về ngưỡng chênh lệch MEALS cần cảnh báo (hiện dùng so sánh tuyệt đối)
- **Trạng thái:** Mở

---

### DEV-MI-12-3 · Tự chọn mẫu file Excel chi phí tháng; file đã nhập không được lưu lại

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-12 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12, `be/Application/Interfaces/IExcelMonthlyCostParser.cs`, `be/Infrastructure/Services/ClosedXmlMonthlyCostParser.cs`/`ClosedXmlMonthlyCostWriter.cs`, MSG24, MSG27
- **Tài liệu gốc ghi:** Report SRS chỉ ghi "Tải file mẫu, điền chi phí tháng... xem trước dòng hợp lệ/lỗi/trùng rồi import", không nêu tên cột cụ thể của file mẫu (cùng tình huống đã ghi ở `DEV-MI-09-1` cho bảng lương).
- **Code đang làm:** Tự chọn 6 cột theo thứ tự `Loại chi phí (CostCategoryCode) | Kiểu (FIXED/VARIABLE) | Mã hàng (ProductCode, chỉ bắt buộc khi VARIABLE) | Số tiền (Amount) | Số lượng (Quantity, tùy chọn) | Ghi chú (Note, tùy chọn)`, ánh xạ thẳng vào các cột đã có của `MonthlyCost`. `GET /api/v1/accountant/monthly-costs/template` dựng sẵn file mẫu có 2 dòng ví dụ (một khoản FIXED, một khoản VARIABLE) để Kế toán biết cách điền (MSG27). File chi phí đã nhập **không được lưu lại** — không có trường tương đương `Payroll.ImportedFileUrl` trên `MonthlyCost` và cũng chưa có `IAttachmentService` (đã grep xác nhận `be/Application/Interfaces/` chưa có), giống khoảng trống đã ghi ở `DEV-MI-09-1`.
- **Lý do:** SRS chưa chốt mẫu cột; chọn cấu trúc đơn giản nhất khớp 1-1 với các cột của bảng `MonthlyCost` (không cần gộp nhiều dòng thành 1 bản ghi như Payroll/PayslipItem), để không phải đoán mẫu kế toán thật chưa tồn tại tại thời điểm code.
- **Ảnh hưởng người khác:** Không ảnh hưởng luồng người khác hiện tại; nếu sau này có mẫu Excel chi phí tháng chính thức từ phòng kế toán thì phải sửa `IExcelMonthlyCostParser`/`ClosedXmlMonthlyCostParser`/`ClosedXmlMonthlyCostWriter` cho khớp cột, và cần `IAttachmentService` (Khiêm) nếu muốn lưu lại file gốc (`Attachment.OwnerType = 'ACCOUNTING_PERIOD'` theo comment DB).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC12 bổ sung mô tả cột của file Excel mẫu chi phí tháng
  - [ ] `NX-MTD_AI_Context.md` mục 12: thêm "mẫu Excel chi phí tháng" vào danh sách chưa chốt cùng "mẫu Excel bảng lương"
- **Trạng thái:** Mở

---

### DEV-MI-12-4 · `MonthlyCostService` chưa ghi `AuditLog` (cùng khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-12 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12, GBR-15, bảng `AuditLog`
- **Ghi chú:** Lý do và hướng xử lý giống hệt DEV-MI-09-3 (và DEV-MI-04-1, DEV-MI-16-3) — chưa có `IAuditLogService`/interface dùng chung để ghi vào bảng `AuditLog` (Khiêm sở hữu) tại thời điểm code. `MonthlyCostService.ImportAsync` (xóa + ghi lại chi phí tháng) cũng không ghi `AuditLog`. Không lặp lại toàn bộ lý do/tài liệu cần sửa ở đây — xem chi tiết tại mục DEV-MI-09-3 ở trên.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `AuditLog`) — khi `IAuditLogService` có sẵn, bổ sung ghi audit cho `MonthlyCostService` cùng đợt với `PayrollService`/`KpiService`.
- **Trạng thái:** Bỏ — đã xử lý ngày 21/10/2026 sau khi Khiêm có sẵn dịch vụ dùng chung (KH-07, `IAuditLogService` / `INotificationService`), xem test tương ứng trong `tests/Application.Tests`.

---

### DEV-MI-18-1 · Mô tả task MI-18 bị bỏ trống — tự diễn giải thành "KPI theo ngày"

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-18 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** MI-18 "KPI theo ngày" (UC19 — KPI tổ may, cùng UC đã dùng ở MI-16), `be/Application/Interfaces/IKpiService.cs`, `KpiService.cs`, `KpiTargetsController.cs`, `fe/src/features/kpi/`
- **Tài liệu gốc ghi:** `NX-MTD_Phan_cong_cong_viec.xlsx` có dòng task MI-18 tên "KPI theo ngày", phụ thuộc duy nhất là MI-16, nhưng **ô mô tả bị để trống** — không có đặc tả UC/FR nào khác nhắc riêng đến "KPI theo ngày" (chỉ có UC19 KPI tổ may chung, đã làm ở MI-16).
- **Code đang làm:** Dựa vào tên task + view sẵn có `vw_KpiDailyResult` (đã scaffold ở MI-16, dùng trong `KpiService.CloseExpiredAsync`), diễn giải MI-18 là: thêm `GET /api/v1/manager/kpi-targets/{id}/daily-results` chiếu thẳng (thin pass-through) các dòng của view theo một `KpiTargetId`, cho Quản đốc xem tiến độ từng ngày thay vì chỉ xem tổng kết ở `GetByIdAsync`. Không thêm nghiệp vụ gộp/tính toán nào khác ngoài việc này.
- **Lý do:** Đã trao đổi với người yêu cầu (Minh) trước khi code: xác nhận đây là cách diễn giải hợp lý nhất, bám sát schema, rủi ro thấp nhất cho một task mô tả trống, thay vì đoán thêm tính năng không có trong task sheet.
- **Ảnh hưởng người khác:** Không ảnh hưởng luồng người khác (chỉ đọc view đã có, không đổi schema, không đụng bảng của ai khác).
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_Phan_cong_cong_viec.xlsx`: điền mô tả task MI-18 theo diễn giải đã chốt ở trên
- **Trạng thái:** Mở

---

### DEV-MI-18-2 · `KpiTarget.Status`/`.Result` trả UPPER_SNAKE thay vì PascalCase

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-18 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** `KpiTarget.Status`/`.Result`, `Application/DTOs/KpiDtos.cs` (`KpiTargetDto`), `NX-MTD_Coding_Rules.md` mục 2.2, `fe/src/features/kpi/types.ts`
- **Tài liệu gốc ghi:** Coding Rules mục 2.2: "Enum (trạng thái, role) trả về dạng chuỗi PascalCase (`"Pending"`, `"Approved"`) bằng `JsonStringEnumConverter`". Một số luồng khác đã làm trước MI-18 (`Payroll.Status`, `DailyMeal.Status`...) đúng theo quy tắc này (FE khai báo `'PendingApproval'`, `'Open'`...).
- **Code đang làm:** `be/Domain/Entities/KpiTarget.cs` khai báo `Status`/`Result` là `string` thường (đã có sẵn từ MI-16, không đổi ở MI-18); `KpiStatuses`/`KpiResults` (`be/Domain/Constants/KpiConstants.cs`) là hằng chuỗi UPPER_SNAKE (`"ACTIVE"`, `"NOT_ACHIEVED"`...) gán thẳng, không qua C# enum + `JsonStringEnumConverter`. Do đó API hiện trả nguyên văn `"ACTIVE"`/`"CLOSED"`/`"CANCELLED"`/`"ACHIEVED"`/`"NOT_ACHIEVED"`, không phải `"Active"`/`"NotAchieved"`. Khi viết FE cho MI-18 (`fe/src/features/kpi/types.ts`), đã khai báo `KpiTargetStatus`/`KpiTargetResult` khớp đúng giá trị UPPER_SNAKE thật BE trả, không theo PascalCase như các feature khác, để không bị lệch runtime.
- **Lý do:** Phát hiện khi đọc lại `KpiTarget.cs`/`KpiTargetDto` lúc viết FE cho MI-18; đây là lựa chọn đã có sẵn từ MI-16 (ngoài phạm vi sửa của MI-18 — đổi sang enum + converter sẽ đụng lại `KpiService`/`KpiServiceTests` đã merge/đang dùng, rủi ro ngoài phạm vi task đọc dữ liệu này). Ghi lại để FE/BE không bị lệch giả định khi ai đó động vào field này sau.
- **Ảnh hưởng người khác:** Không ảnh hưởng bảng người khác; nếu sau này chuẩn hóa `KpiTarget.Status`/`.Result` thành C# enum + `JsonStringEnumConverter` cho đúng Coding Rules, cần sửa đồng thời `KpiService`, `KpiServiceTests`, và `fe/src/features/kpi/types.ts`/`constants.ts` (map key).
- **Cần sửa trong tài liệu:**
  - [x] Không cần sửa tài liệu — đã sửa code cho khớp Coding Rules mục 2.2 thay vì ghi ngoại lệ
- **Đã sửa (21/10/2026, cùng ngày):** `KpiService.GetPagedAsync`/`GetByIdAsync` giờ gọi `CodeText.ToPascal` trên `Status`/`Result` trước khi trả DTO (mirror `PayrollService.ToSummary`/`MealService`), và lọc `query.Status` qua `ToRawStatus` (mirror `PayrollService.ToRawStatus`) để FE gửi PascalCase vẫn khớp cột UPPER_SNAKE trong DB. Đã sửa `KpiServiceTests.CreateAsync_Valid_CreatesActiveTargetAndReturnsDto` (assert cũ so sánh với hằng UPPER_SNAKE) và `fe/src/features/kpi/types.ts`/`constants.ts` sang đúng PascalCase (`'Active'`, `'NotAchieved'`...). `KpiTarget.Status`/`.Result` vẫn là `string` thường ở tầng Domain/DB (không đổi sang C# enum — không cần thiết, các service khác trong repo cũng chỉ dùng hằng chuỗi + `CodeText.ToPascal` ở biên DTO, không dùng `JsonStringEnumConverter`). `dotnet test`: 176/176 pass.
- **Trạng thái:** Bỏ

---

### DEV-MI-13-1 · Công thức LABOUR_HOURS (giờ công quy đổi theo mã hàng) là engineering judgment call cho khoảng trống "chưa chốt"

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-13 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC11 (Hòa vốn + giá trị thặng dư), bảng `BreakEvenResult.AllocationBasis`, đọc chéo `OutputRecord`/`OrderLine` (Kiều/Thái, chỉ đọc) và `DailyTimesheet` (Minh)
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 12 "Còn chưa chốt": "phân bổ chi phí cố định khi tính hòa vốn (`AllocationBasis` LABOUR_HOURS / OUTPUT)" — liệt kê là một điểm chưa quyết định, không nói cách tính LABOUR_HOURS. Schema `BreakEvenResult.AllocationBasis` đã có sẵn CHECK `IN ('LABOUR_HOURS','OUTPUT')` từ trước nhưng không có bảng nào lưu "giờ công theo mã hàng" trực tiếp.
- **Code đang làm:** `be/Application/Services/FinanceService.cs` (`CalculateAsync`/`ComputeLaborHoursByProductAsync`) cài đặt **cả hai** công thức, Admin chọn `AllocationBasis` mỗi lần bấm "Tính toán" (không có giá trị mặc định cố định rồi bỏ công thức kia). Với LABOUR_HOURS: với mỗi cặp (công nhân, ngày) có `OutputRecord` trong kỳ, lấy `DailyTimesheet.WorkedHours` của công nhân đó đúng ngày đó, rồi chia giờ công này cho các `ProductId` công nhân đã ghi sản lượng hôm đó theo tỉ lệ `Quantity` (vd: công nhân làm 8 giờ, ghi 60 sản phẩm mã A và 40 sản phẩm mã B trong ngày → gán 4,8 giờ cho A và 3,2 giờ cho B). Cộng dồn giờ quy đổi theo mã hàng trên toàn kỳ, tỉ lệ phân bổ = giờ quy đổi mã hàng / tổng giờ quy đổi của mọi mã hàng trong phạm vi tính (đã hoàn thiện trong tháng). Nếu một mã hàng không quy đổi được giờ công hợp lệ nào trong kỳ (không có `OutputRecord`, hoặc công nhân không có `DailyTimesheet` khớp đúng ngày) thì **fallback sang tỉ lệ OUTPUT riêng cho mã hàng đó** (chỉ mã hàng đó, các mã khác vẫn theo LABOUR_HOURS) — ghi chú trực tiếp trong code, không log một dòng `CODE_DEVIATIONS` mới cho từng lần fallback.
- **Lý do:** Đây là một khoảng trống đã được chính dự án đánh dấu "chưa chốt" (không phải AI tự ý đoán khác tài liệu đã chốt). Vì không có cột/bảng "giờ công theo mã hàng" sẵn có và không được tự thêm bảng mới (luật 0.2 AI Context), phải suy ra giờ công từ hai nguồn đã có sẵn (`OutputRecord` của Kiều, `DailyTimesheet` của chính Minh) theo tỉ lệ sản lượng trong ngày — đây là cách suy diễn đơn giản, hợp lý nhất nhưng là lựa chọn của AI, cần đội ngũ xác nhận lại sau. Không chuẩn hoá tổng tỉ lệ phân bổ về đúng 100% khi có mã hàng fallback (tổng có thể lệch 100% một chút) — chấp nhận theo đúng mô tả yêu cầu gốc của task, không tự ý thêm bước chuẩn hoá ngoài phạm vi.
- **Ảnh hưởng người khác:** Kiều (chủ `OutputRecord`) — chỉ đọc, không ghi; Thái (chủ `OrderLine`, dùng để suy ra `ProductId` từ `OutputRecord.OrderLineId`) — chỉ đọc. Không đổi dữ liệu của hai người này.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 12: xoá "AllocationBasis LABOUR_HOURS/OUTPUT" khỏi danh sách chưa chốt, thay bằng mô tả công thức quy đổi giờ công ở trên (hoặc công thức chính thức khác nếu đội ngũ chốt lại)
  - [ ] Report-3 SRS UC11: bổ sung mô tả cách tính LABOUR_HOURS nếu Report có nhắc tới UC11 chi tiết
- **Trạng thái:** Mở

---

### DEV-MI-13-2 · `FinanceService` chưa ghi `AuditLog` (cùng khoảng trống đã ghi ở DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3/DEV-MI-12-4)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-13 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC27 (Doanh thu), UC11 (Hòa vốn), GBR-15, bảng `AuditLog`
- **Ghi chú:** Lý do và hướng xử lý giống hệt DEV-MI-09-3 (và DEV-MI-04-1, DEV-MI-16-3, DEV-MI-12-4) — chưa có `IAuditLogService`/interface dùng chung để ghi vào bảng `AuditLog` (Khiêm sở hữu) tại thời điểm code. `FinanceService.CalculateAsync` (ghi thêm bộ `BreakEvenResult` mới mỗi lần tính — dữ liệu "mật" theo GBR-02, càng nên có audit trail khi có `IAuditLogService`) và `ExportRevenueAsync`/`ExportBreakEvenAsync` (xuất file có thể chứa dữ liệu mật) cũng không ghi `AuditLog`. Không lặp lại toàn bộ lý do/tài liệu cần sửa ở đây — xem chi tiết tại mục DEV-MI-09-3 ở trên.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `AuditLog`) — khi `IAuditLogService` có sẵn, bổ sung ghi audit cho `FinanceService` cùng đợt với `PayrollService`/`KpiService`/`MonthlyCostService`.
- **Ghi chú xử lý:** `CalculateAsync` đã ghi `AuditLog` (chỉ số mã hàng và cách tính, không ghi doanh thu / đơn giá CMT — D26). `ExportRevenueAsync` / `ExportBreakEvenAsync` vẫn không ghi log vì chỉ đọc dữ liệu và `CK_AuditLog_Action` không có hành động xuất file.
- **Trạng thái:** Bỏ — đã xử lý ngày 21/10/2026 sau khi Khiêm có sẵn dịch vụ dùng chung (KH-07, `IAuditLogService` / `INotificationService`), xem test tương ứng trong `tests/Application.Tests`.

---

### DEV-MI-19-1 · UC12 "Tổng hợp chi phí": thiếu bảng lương đã duyệt không chặn cả màn hình

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-19 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12 (Tổng hợp chi phí, CHỈ Admin, GBR-02), `CostSummaryService.GetAsync`
- **Tài liệu gốc ghi:** Report-3 SRS (mục cho màn báo cáo, đã lấy nguyên văn trong brief task MI-19): "the Admin views monthly costs ... based on the Accountant's import and the approved payroll". GBR-17 (UC11 hòa vốn) chặn hẳn khi một trong hai điều kiện (bảng lương duyệt / chi phí đã nhập) chưa đủ, trả MSG25.
- **Code đang làm:** `CostSummaryService.GetAsync` vẫn trả thành công (200) khi chưa có bảng lương `APPROVED` cho tháng — chỉ đặt `payrollApproved = false`, `payrollTotal = null` và `grandTotal` không cộng phần lương; FE hiện ghi chú "Chưa có bảng lương đã duyệt cho tháng này" ngay trên ô Lương thay vì chặn cả màn hình. Màn hình vẫn tiếp tục hiện chi phí vật tư (MonthlyCost) đã nhập.
- **Lý do:** UC12 là một màn **xem báo cáo tổng hợp**, không phải một phép tính ràng buộc chặt như hòa vốn (UC11, GBR-17) — chặn cả màn hình vì thiếu một trong hai nguồn sẽ khiến Admin không xem được chi phí vật tư đã có sẵn chỉ vì Kế toán chưa duyệt lương xong, không hợp lý cho một màn hình "xem", trong khi hòa vốn là một phép tính cần cả hai số đúng để ra kết quả đúng.
- **Ảnh hưởng người khác:** Không — `CostSummaryService` là module mới, không có luồng khác phụ thuộc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 SRS: mục UC12, ghi rõ "chưa có bảng lương đã duyệt" chỉ ẩn/để trống phần lương, không chặn xem chi phí vật tư
- **Trạng thái:** Mở

---

### DEV-MI-19-2 · UC36 "Báo cáo kế toán": sổ xe gộp theo xe, phạm vi đếm cảnh báo khác phạm vi tính km/xăng

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-19 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC36 (Báo cáo kế toán, CHỈ Kế toán), bảng `Vehicle`/`VehicleTrip` (Thảo sở hữu, chỉ đọc), `AccountingReportService.GetVehicleReportAsync`
- **Tài liệu gốc ghi:** Task brief MI-19 nêu rõ đây là một lựa chọn mở: "per-vehicle (or per-trip, your call on granularity)"; schema `VehicleTrip` không quy định báo cáo gộp theo chiều nào. `NX-MTD_AI_Context.md` mục 4.8 chỉ nói "cảnh báo km không liền chuyến trước hoặc xăng vượt định mức 15% (MSG30)", không nói báo cáo tổng hợp gộp ra sao.
- **Code đang làm:** `AccountingReportService.GetVehicleReportAsync` gộp theo xe (`VehicleId`), không liệt kê từng chuyến. Trong một xe: `TotalKm`/`TotalFuelLiters`/`TotalFuelCost` chỉ cộng các chuyến `Status = COMPLETED` trong kỳ; còn `KmGapWarningCount`/`FuelOverNormWarningCount` đếm trên **mọi** chuyến có `TripDate` trong kỳ bất kể `Status` (kể cả `STARTED`, vì `KmGapWarning` có thể được đánh dấu ngay khi ghi chuyến, trước khi hoàn thành).
- **Lý do:** "Period summary per vehicle is more 'report'-like" (gợi ý trong task brief) — phù hợp với UC36 là báo cáo tổng hợp tháng, không phải danh sách chuyến (đã có thể xem chi tiết ở màn sổ xe khác, ngoài phạm vi MI-19). Km/xăng cần `OdometerEnd`/đã khóa `FuelLiters` nên chỉ đáng tin với chuyến đã `COMPLETED`; cảnh báo thì cần hiện ngay cả khi chuyến chưa xong để Kế toán không bỏ sót.
- **Ảnh hưởng người khác:** Thảo (chủ bảng `Vehicle`/`VehicleTrip`, vào từ Phase 3) — khi Thảo xây màn sổ xe chi tiết theo chuyến (UC35), có thể cần đối chiếu lại quy ước gộp này nếu muốn hai màn hình nhất quán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 SRS / `NX-MTD_Tong_hop_Use_Case.md`: UC36, ghi rõ báo cáo sổ xe là tổng hợp theo xe, không phải theo từng chuyến
- **Trạng thái:** Mở

---

### DEV-MI-19-3 · Thêm hằng số `VehicleTripStatus` cho bảng `VehicleTrip` (Thảo sở hữu)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-19 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** Bảng `VehicleTrip.Status` (Thảo sở hữu, phân công Phase 3), `Domain/Constants/VehicleCodes.cs`
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 0.5: "Không đụng code của luồng người khác... cần dữ liệu luồng khác thì gọi qua interface dùng chung". Mục 6.2: `Vehicle`/`VehicleTrip` thuộc Thảo.
- **Code đang làm:** Thêm file `Domain/Constants/VehicleCodes.cs` khai hai hằng số `VehicleTripStatus.Started`/`.Completed` ("STARTED"/"COMPLETED", đúng giá trị `CHECK` của schema) để `AccountingReportService` so sánh `VehicleTrip.Status` khi gộp báo cáo — không có entity/interface nào khác khai hằng số này trước MI-19 (đã grep xác nhận).
- **Lý do:** `Domain/Constants` không phải code nghiệp vụ của Thảo (không có `IVehicleService`/repository nào bị đụng tới) — chỉ là hằng số mã trạng thái đọc từ CHECK constraint có sẵn trong schema, cần thiết để tránh hard-code chuỗi "COMPLETED" theo đúng Coding Rules mục 1 (cấm magic string). Đọc `VehicleTrip`/`Vehicle` hoàn toàn read-only qua `AccountingReportRepository` riêng, không chạm bảng ghi/transaction nào của Thảo.
- **Ảnh hưởng người khác:** Thảo — khi xây UC35 (kiểm kê, sổ xe), nên dùng lại `VehicleCodes.cs` thay vì khai hằng số trùng; nếu Thảo cần thêm giá trị khác hoặc đổi quy ước, có thể sửa trực tiếp file này (không phải bảng/entity).
- **Trạng thái:** Mở

---

### DEV-MI-19-4 · `CostSummaryService`/`AccountingReportService` không ghi `AuditLog` (chỉ đọc, không phát sinh khoảng trống mới)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-19 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC12/UC36, GBR-15, bảng `AuditLog`
- **Ghi chú:** Hai service của MI-19 chỉ đọc dữ liệu (xem báo cáo + xuất Excel), không ghi/sửa bản ghi nghiệp vụ nào, nên về nguyên tắc không bắt buộc `AuditLog` theo GBR-15 (chỉ áp dụng cho "thay đổi" dữ liệu). Ghi chú ở đây để nối vào cùng chuỗi DEV-MI-09-3/DEV-MI-04-1/DEV-MI-16-3/DEV-MI-12-4/DEV-MI-13-2 cho dễ tra cứu khi `IAuditLogService` dùng chung sẵn sàng — nếu về sau có yêu cầu audit cả hành vi "xem dữ liệu mật" (UC12), sẽ cần bổ sung ở đây.
- **Ảnh hưởng người khác:** Khiêm (chủ bảng `AuditLog`).
- **Trạng thái:** Mở

---

### DEV-MI-09-5 · File Excel bảng lương gốc lưu cục bộ, không qua `IAttachmentService`

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31, UC32, `Payroll.ImportedFileUrl`, bảng `Attachment` (Khiêm), `IPayrollFileStore`/`LocalPayrollFileStore`
- **Tài liệu gốc ghi:** Chưa có tài liệu ghi việc Kế toán nhập lại file thì file gốc được giữ và giám đốc xem được. Report-3 UC31/UC32 chỉ mô tả import và duyệt; `DEV-MI-09-1` từng ghi `ImportedFileUrl` luôn `NULL`.
- **Code đang làm:** `PayrollService.ImportAsync` lưu nguyên byte file Kế toán tải lên qua `IPayrollFileStore` (`LocalPayrollFileStore`: thư mục `PayrollFiles:RootPath`, mặc định `App_Data/payroll-files/<yyyy-MM>/<guid>.xlsx`), ghi đường dẫn tương đối vào `Payroll.ImportedFileUrl`. Nhập lại thì file mới thay file cũ (file cũ bị xóa sau khi ghi DB thành công; ghi DB lỗi thì xóa file mới). API không bao giờ trả đường dẫn đó: `PayrollSummaryDto`/`PayrollDetailDto` chỉ có `HasImportedFile`; tải qua `GET /api/v1/{accountant|admin}/payrolls/{id}/file`. Mỗi tháng một file cho cả xưởng (nhiều sheet = nhiều tổ), nên một `ImportedFileUrl` mỗi `Payroll` là đủ.
- **Lý do:** Giám đốc cần xem đúng file Kế toán đã lập; `IAttachmentService` (Khiêm, KH-07) chưa có và bảng `Attachment` do Khiêm sở hữu (luật 0.5/0.6). File chứa lương toàn xưởng nên không đặt ở thư mục tĩnh, chỉ tải qua endpoint phân quyền.
- **Ảnh hưởng người khác:** Khiêm: `IAttachmentService` / `IFileStorage` (KH-07) đã có nhưng `IAttachmentService` chỉ nhận ảnh JPG/PNG/WEBP và `IFileStorage` chưa có thao tác xóa file, nên bảng lương chưa chuyển sang dùng. Khi `IFileStorage` có `DeleteAsync` chỉ cần đổi `LocalPayrollFileStore` (`IPayrollFileStore` giữ nguyên). Khi triển khai nhiều máy chủ/container cần trỏ `PayrollFiles:RootPath` tới ổ đĩa chia sẻ và sao lưu thư mục này cùng DB. Thư mục `App_Data` nên nằm trong `.gitignore`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC31 bổ sung "file Excel gốc được lưu lại"; UC32 bổ sung "Admin tải file gốc để xem trước khi duyệt"
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: `Payroll.ImportedFileUrl` là đường dẫn tương đối trong kho file cục bộ, không phải URL
- **Trạng thái:** Mở

---

### DEV-MI-09-6 · Import theo file "Bảng thanh toán lương" thật của xưởng

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31, UC06, `IExcelPayrollParser`/`ClosedXmlPayrollParser`, `PayslipLayout`, `PayslipItem`, `Employee.AttendanceCode`
- **Tài liệu gốc ghi:** Chưa có tài liệu ghi cấu trúc file (xem `DEV-MI-09-1`, `DEV-MI-09-4`); `NX-MTD_AI_Context.md` mục 12 vẫn ghi mẫu Excel bảng lương "chưa chốt". Thay thế mẫu 6 cột của `DEV-MI-09-1`.
- **Code đang làm:** Theo file mẫu tháng 7/2026 (Tổ may 1, Cắt) và đã chốt với Minh:
  - **Cấu trúc:** mỗi tổ một sheet; sheet nào có ô "SLĐ" ở 25 dòng đầu là sheet lương, sheet khác bỏ qua. Tiêu đề 2 dòng; cột nhận theo TÊN (mỗi tổ bộ cột khác nhau), chỉ đọc các cột bên trái "Thực lĩnh"/"Còn lĩnh" (vùng "Bảng phụ" bên phải bị bỏ). Cột mã hàng (giữa "Thưởng PL" và "Tổng các mã") nhận động, mỗi mã một dòng `ADDITION`. Dừng ở dòng "Tổng cộng" nên bảng nhỏ bên dưới (thời vụ, VD "Huỳnh Triệu Vi") không bị đọc — người thời vụ không tính vào hệ thống.
  - **Mã nhân viên:** cột SLĐ là mã chấm công, tra theo `Employee.AttendanceCode` (không phải `EmployeeCode`).
  - **Đơn vị:** dòng "ĐVT: 1000 Đ" → cột tiền nhân 1000 sang đồng; số ngày/giờ công không nhân.
  - **Số tổng không lưu:** "Tổng các mã", "Tổng lương sản phẩm", "Tổng cộng" và "Trả BHXH 21.5%" (phần công ty đóng, hiện chỉ tính thực lĩnh) bị bỏ qua để không cộng hai lần. Thực lĩnh = tổng khoản cộng − BHXH 10,5% − thuế, lấy đúng số trong file (hệ thống không tính lương, GBR-12).
  - **Danh mục cột đặt trong code** (`be/Application/Common/PayslipLayout.cs`): tên cột → `ItemGroup` (cộng/trừ/BHXH/INFO) + nhóm hiển thị theo mẫu phiếu giấy. `PayslipItem` chỉ có 4 giá trị `ItemGroup` và không có cột nhóm hiển thị (schema không đổi). Cột lạ ngoài vùng mã hàng bị bỏ qua và chỉ lộ ra qua cảnh báo đối chiếu tổng.
  - **Bậc thợ (cột Phân loại):** `Payslip`/`PayslipItem` không có chỗ lưu chữ, nên lưu thành dòng `INFO` có `ItemName = "Phân loại: A"`, `Amount = 0`; BE tách lại thành tên + `TextValue` khi trả cho FE. Lấy từ file (không lấy `Employee.CurrentGradeCode`) vì bảng lương đã duyệt là chứng từ; khác bậc hiện tại thì cảnh báo.
  - **Cảnh báo không chặn:** tổng các khoản lệch Thực lĩnh quá 1.000 đ (Excel làm tròn từng ô) hoặc khác bậc thợ hệ thống — dòng vẫn `Valid`, ghi chú hiển thị ở bảng xem trước.
  - **Xem trước theo nhân viên:** mỗi dòng xem trước là một nhân viên (không còn mỗi dòng một khoản như `DEV-MI-09-1`); "Trùng" = cùng SLĐ xuất hiện lần hai trong file. Ô công thức lỗi (#REF!...) làm riêng dòng đó lỗi.
  - **Phạm vi nhập lại:** vẫn thay toàn bộ phiếu lương của tháng (`RemovePayslipsAsync`) vì một file/tháng cho cả xưởng; không có import cộng dồn theo tổ.
- **Lý do:** Mẫu 6 cột của `DEV-MI-09-1` không dùng được với file thật (~40 cột, nhiều sheet, bộ cột khác nhau theo tổ). Ép Kế toán đổi sang mẫu giả định là thêm việc thủ công và dễ sai.
- **Ảnh hưởng người khác:** Kiều/Thái: không. Phiếu lương công nhân (UC06) đổi cách hiển thị: nhóm theo mẫu phiếu giấy thay vì 4 nhóm cộng/trừ/BH/thông tin (FE `PayslipItemsView`; DTO `PayslipItemDto` thêm `Section`/`Unit`/`TextValue`). Khi xưởng thêm cột mới vào file (ngoài vùng mã hàng) phải bổ sung vào `PayslipLayout`. File mẫu đã kiểm tra chỉ là bản Google Sheets toàn ô `#ERROR!/#REF!`; parser đã test bằng workbook dựng tay, **chưa chạy thử trên file .xlsx thật có số** — cần Kế toán đưa một file xuất từ Excel để kiểm lần cuối.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC31: mô tả đúng file "Bảng thanh toán lương" (một sheet mỗi tổ, cột SLĐ, ĐVT nghìn đồng, các nhóm cột thật)
  - [ ] `NX-MTD_AI_Context.md` mục 12: bỏ "mẫu Excel bảng lương chưa chốt", ghi cấu trúc thật và quy tắc bỏ qua số tổng
  - [ ] Report-3 UC06: phiếu lương công nhân hiển thị theo nhóm của mẫu phiếu giấy
- **Trạng thái:** Mở

---

### DEV-TH-12-1 · Đơn mua NVL không bắt buộc gắn đơn hàng

- **Ngày / Người / Task / PR:** 21/10/2026 · Thái · TH-12 · (chưa mở PR)
- **Ảnh hưởng tới:** bảng `PurchaseOrder` (`OrderId`), `PurchaseOrderLine` (`OrderMaterialId`, thêm `MaterialId`, `MaterialColor`), `MaterialReceipt` (`OrderId`), `MaterialReceiptLine` (`OrderMaterialId`, thêm `MaterialId`, `MaterialColor`); unique `UQ_POL`, `UQ_MRL`; AI Context mục 5 (luồng NVL), phân công Minh (đơn mua)
- **Tài liệu gốc ghi:** `PurchaseOrder.OrderId` bắt buộc, mỗi dòng đơn mua trỏ vào `OrderMaterial` của một đơn hàng; thiếu NVL thì xin khách trước, khách không cấp mới mua và Quản đốc tạo `PurchaseOrder` cho đơn đó.
- **Code đang làm:** `OrderId` và `OrderMaterialId` cho phép NULL. Đơn mua không có `OrderId` là đơn mua NVL dùng chung nhiều đơn (kim, chỉ...); dòng của đơn này xác định NVL bằng `MaterialId` + `MaterialColor`. Có CHECK `CK_POL_Target` / `CK_MRL_Target` (một dòng chỉ theo một trong hai cách) và unique dạng filtered (`UQ_POL`, `UQ_POL_Stock`, `UQ_MRL`, `UQ_MRL_Stock`). Đơn mua có `OrderId` vẫn như tài liệu (dòng phải khớp NVL đã khai báo của đơn). Kho NVL tính theo (NVL, màu) nên không phải sửa `IStockService`. API: `GET/POST /api/v1/manager/purchase-orders`, đơn tạo xong ở `PENDING_FINALISATION` / `UNPAID`. FE: màn "NVL của đơn", khi chưa chọn đơn thì nút Tạo mở form đơn mua dùng chung (chỉ Quản đốc).
- **Lý do:** Quản đốc cần mua kim, chỉ dùng cho nhiều đơn mà không thể chờ Admin tạo mã đơn hàng cho từng lần mua (yêu cầu của Thái ngày 21/10/2026).
- **Ảnh hưởng người khác:** Minh (sở hữu `PurchaseOrder`, NCC, thanh toán): service đơn mua đã có phần tạo/xem, Minh nối tiếp bước chọn NCC, chốt đặt hàng và thanh toán; `OrderId` của đơn có thể NULL nên mọi màn/báo cáo theo đơn phải xử lý đơn không có đơn hàng. Thái (TH-12): phiếu nhập từ NCC cho đơn mua dùng chung chưa làm (hiện chỉ nhận nguồn khách cấp, vẫn bắt buộc `OrderId`).
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: các cột trên, CHECK và unique mới
  - [ ] `NX-MTD_AI_Context.md` mục 5 (luồng NVL): thêm trường hợp đơn mua dùng chung; mục 6.2 nếu đổi người sở hữu
  - [ ] Report-3: UC đơn mua / thiếu NVL (luồng thay thế mua dùng chung), mockup màn "NVL của đơn"
  - [ ] `NX-MTD_Tong_hop_Use_Case.md`: UC liên quan đơn mua
- **File migrate:** đã gộp vào `SQL/NX-MTD_Database.sql` (xem DEV-MI-20-3); file `SQL/Migrations/20261021_01_TH-12_stock-purchase-order.sql` đã xóa
- **Trạng thái:** Mở

### DEV-TH-12-2 · Quản đốc nhập tên NVL mới khi tạo đơn mua

- **Ngày / Người / Task / PR:** 21/10/2026 · Thái · TH-12 · (chưa mở PR)
- **Ảnh hưởng tới:** bảng `Material`; AI Context mục 2 (vai trò), màn Danh mục NVL
- **Tài liệu gốc ghi:** Danh mục NVL do Thủ kho quản lý (menu "Danh mục NVL" chỉ role Thủ kho); đơn mua chỉ chọn NVL đã có.
- **Code đang làm:** Trong form đơn mua dùng chung, Quản đốc chọn NVL có sẵn hoặc gõ tên NVL chưa có kèm đơn vị. Khi lưu đơn, hệ thống dùng lại NVL phụ liệu trùng tên (không phân biệt hoa thường), nếu chưa có thì tạo `Material` mới: `MaterialType = TRIM`, `Category = OTHER`, mã tự sinh `PL-xxxx`. NVL được tạo trước khi đơn mua lưu; nếu lưu đơn lỗi thì NVL mới vẫn còn trong danh mục.
- **Lý do:** Kim, chỉ... mua lần đầu thường chưa có trong danh mục; bắt Quản đốc chờ Thủ kho thêm danh mục rồi mới tạo được đơn làm chậm việc mua.
- **Ảnh hưởng người khác:** Thủ kho thấy NVL mới trong Danh mục NVL, có thể sửa nhóm/đơn vị.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 2: Quản đốc được thêm NVL phụ liệu (nhóm OTHER) khi tạo đơn mua
  - [ ] Report-3: UC quản lý danh mục NVL / UC đơn mua
- **Trạng thái:** Mở

---

### DEV-KH-07-1 · Ảnh lưu khóa lưu trữ, tải qua API

- **Ngày / Người / Task / PR:** 22/10/2026 · Khiêm (Thái làm hộ) · KH-07 · (chưa mở PR)
- **Ảnh hưởng tới:** bảng `Attachment` (cột `FileUrl`)
- **Tài liệu gốc ghi:** `NX-MTD_Database.sql`: `FileUrl -- đường dẫn S3`.
- **Code đang làm:** `FileUrl` lưu khóa lưu trữ dạng `REQUEST/2026/10/<guid>.jpg`; môi trường dev lưu trên ổ đĩa server (`App_Data/uploads`); ảnh chỉ tải qua `GET /api/v1/common/attachments/{id}/content` có kiểm quyền theo loại chứng từ. Chỉ nhận JPG / PNG / WEBP ≤ 5 MB. Gỡ ảnh = `IsCurrent = 0`.
- **Lý do:** Ảnh chứng từ (thanh toán, phiếu ký) không được có link công khai; S3 làm ở KH-25 qua cùng `IFileStorage`.
- **Ảnh hưởng người khác:** Minh (MI-07), Thái (TH-14), Kiều – dùng `IAttachmentService`, đăng ký `IAttachmentOwnerAccess` cho loại chứng từ của mình.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: comment cột `FileUrl`
- **Trạng thái:** Mở

---

### DEV-KH-06-1 · Tổ may cũng tạo được đơn xin NVL

- **Ngày / Người / Task / PR:** 22/10/2026 · Khiêm (Thái làm hộ) · KH-06 · (chưa mở PR)
- **Ảnh hưởng tới:** UC07, bảng `Request` (`RequestTypeCode = MATERIAL_REQUISITION`)
- **Tài liệu gốc ghi:** Report-3 UC07 và `NX-MTD_Tong_hop_Use_Case.md` UC07: phiếu xin NVL do tổ trưởng **tổ cắt** lập.
- **Code đang làm:** Tổ trưởng / tổ phó tổ **cắt và tổ may** đều tạo được `MATERIAL_REQUISITION` (tổ may xin phụ liệu: chỉ, khóa, nhãn…), Thủ kho xử lý.
- **Lý do:** `NX-MTD_AI_Context.md` 4.8 (19/10) đã chốt NVL gồm cả phụ liệu và tổ may cần xin phụ liệu; AI Context thắng Report-3.
- **Ảnh hưởng người khác:** Thái (TH-05: phiếu cấp phải nhận đơn của tổ may).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC07 (tác nhân của loại đơn xin NVL), Permission Matrix
  - [ ] `NX-MTD_Tong_hop_Use_Case.md` UC07
- **Trạng thái:** Mở

### DEV-KH-06-2 · Tổ phó luôn có quyền như tổ trưởng

- **Ngày / Người / Task / PR:** 22/10/2026 · Khiêm (Thái làm hộ) · KH-06 · (chưa mở PR)
- **Ảnh hưởng tới:** UC07, UC08, R1, view `vw_TeamActingLeader`
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục vai trò: tổ phó có quyền tổ trưởng **khi tổ trưởng vắng** (`vw_TeamActingLeader`).
- **Code đang làm:** Tổ phó luôn có quyền như tổ trưởng trong tổ mình (tạo / xem / sửa / hủy đơn của tổ), không đọc `vw_TeamActingLeader`.
- **Lý do:** Giữ thống nhất với runbook đăng nhập (D2); giới hạn theo giờ vào cần dữ liệu chấm công thật (MI-06). Sẽ làm ở KH-24.
- **Ảnh hưởng người khác:** Thái, Minh, Kiều (mọi màn tổ trưởng) – cùng cách kiểm `Roles.IsTeamRole`.
- **Cần sửa trong tài liệu:** không (tạm thời); đổi trạng thái `Bỏ` khi KH-24 xong.
- **Trạng thái:** Mở

---

### DEV-KH-08-1 · Ảnh mẫu mã hàng nhập đường dẫn

- **Ngày / Người / Task / PR:** 23/10/2026 · Khiêm (Thái làm hộ) · KH-08 · (chưa mở PR)
- **Ảnh hưởng tới:** UC10, bảng `Product` (`SampleImageUrl`), `Attachment` (`OwnerType`)
- **Tài liệu gốc ghi:** UC10: thêm / sửa mã hàng gồm "ảnh mẫu".
- **Code đang làm:** Ô "Ảnh mẫu" là đường dẫn ảnh (http/https) người dùng dán vào; chưa có upload.
- **Lý do:** `CK_Attachment_OwnerType` không có `PRODUCT`; không đổi schema trong Phase 1.
- **Ảnh hưởng người khác:** không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC10 / màn 6 (ghi rõ ảnh mẫu là đường dẫn) – hoặc thêm `PRODUCT` vào `OwnerType` ở Phase sau rồi đổi trạng thái `Bỏ`
- **Trạng thái:** Mở

---

### DEV-KH-10-1 · Chuyển tổ chỉ cho ngày hiệu lực ≤ hôm nay

- **Ngày / Người / Task / PR:** 24/10/2026 · Khiêm (Thái làm hộ) · KH-10 · (chưa mở PR)
- **Ảnh hưởng tới:** UC18, bảng `Employee` (`TeamId`), `AuditLog`
- **Tài liệu gốc ghi:** UC18: "chuyển CN giữa các tổ có ngày hiệu lực".
- **Code đang làm:** Ngày hiệu lực chọn được nhưng không được sau hôm nay; `Employee.TeamId` đổi ngay khi lưu; ngày hiệu lực ghi trong `AuditLog.Reason`. Không hẹn chuyển tổ trong tương lai.
- **Lý do:** Schema chỉ có tổ hiện tại (`Employee.TeamId`), không có bảng lịch sử / hẹn lịch chuyển tổ; không đổi schema trong Phase 1.
- **Ảnh hưởng người khác:** Minh (chấm công, lương theo tổ), Kiều (phân công công đoạn) – tổ đổi ngay lúc lưu.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 + `NX-MTD_Tong_hop_Use_Case.md` UC18: ghi rõ ngày hiệu lực ≤ hôm nay
- **Trạng thái:** Mở

### DEV-KH-10-3 · Chuyển / loại khỏi tổ may: chốt sản lượng đã báo, thu hồi phần chưa làm xong

- **Ngày / Người / Task / PR:** 24/11/2026 · Khiêm · KH-10 · (chưa mở PR)
- **Ảnh hưởng tới:** UC18, UC53/UC60, `WorkAllocation`, `OperationAssignment`, `DailyWorkAllocationService.SettleOnTeamLeaveAsync`, `TeamService.TransferInAsync` / `RemoveMembersAsync`, `EmployeeService` đổi tổ
- **Tài liệu gốc ghi:** UC18 chuyển tổ không nêu xử lý sản lượng / giao việc đã giao ở tổ cũ.
- **Code đang làm:** Trước khi đổi `Employee.TeamId`, với tổ may cũ: giữ nguyên `OutputRecord` đã báo; rút phiếu giao PENDING; xác nhận luôn phiếu thu hồi PENDING; ghi thu hồi `ADJUSTED` **CONFIRMED** (`ConfirmMode = SYSTEM`) đúng `Remaining` (đã giao − đã báo, gồm tồn mang sang); đóng phân công (`ValidTo = hôm nay`). Tổ cắt / văn phòng bỏ qua.
- **Lý do:** Sau chuyển tổ, tổ trưởng cũ không còn hạ số giao cho công nhân (`WorkerNotInTeam`); nếu không thu hồi thì phần giao chưa làm chiếm quota tổ cũ.
- **Ảnh hưởng người khác:** Kiều (giao việc / sản lượng), Minh (trần sản lượng / lương theo tổ).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 + UC18: ghi rõ bước chốt sản lượng + tự thu hồi khi chuyển / loại khỏi tổ may
- **Trạng thái:** Mở

### DEV-KH-10-2 · Bổ nhiệm tổ trưởng / tổ phó

- **Ngày / Người / Task / PR:** 24/10/2026 · Khiêm (Thái làm hộ) · KH-10 · (chưa mở PR)
- **Ảnh hưởng tới:** UC16, UC18, bảng `Employee` (`RoleId`), trigger `trg_Employee_TeamLeadership`
- **Tài liệu gốc ghi:** UC18: Quản đốc / Admin "bổ nhiệm tổ trưởng"; UC16: Quản đốc "không đổi vai trò".
- **Code đang làm:** Màn Tổ có "Bổ nhiệm tổ trưởng / tổ phó" cho Admin và Quản đốc. Người được bổ nhiệm phải là Công nhân / Tổ trưởng / Tổ phó đang ở tổ đó. Người đang giữ chức (nếu có) tự chuyển về vai trò Công nhân, giữ kiểu lương và bậc. Đây là cách duy nhất Quản đốc đổi vai trò; form nhân viên của Quản đốc không có ô vai trò. Mọi người bị đổi vai trò phải đăng nhập lại.
- **Lý do:** Gộp UC16 + UC18 cho nhất quán; trigger cho phép tối đa 1 tổ trưởng + 1 tổ phó nên phải hạ người cũ trước. **Chờ Morgan xác nhận** trước khi merge.
- **Ảnh hưởng người khác:** Minh (lương của người bị hạ vẫn theo `PayType` cũ), Kiều (màn tổ trưởng của người mới sau khi đăng nhập lại).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC16 (ngoại lệ bổ nhiệm), UC18 (luồng bổ nhiệm, có tổ phó)
  - [ ] `NX-MTD_AI_Context.md` mục vai trò
- **Trạng thái:** Mở

---

### DEV-MI-07-1 · Nhà cung cấp, chốt đặt hàng, thanh toán đơn mua: các quyết định ngoài tài liệu

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-07 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC14, UC23, UC34, GBR-18, bảng `Supplier`, `PurchaseOrder` (`GoodsStatus`, `PaymentStatus`, các cột thanh toán), `PurchaseOrderLine`, `Attachment` (`OwnerType = PURCHASE_ORDER`, `Purpose = PAYMENT_PROOF`)
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 4.1 (4): "Quản đốc tạo `PurchaseOrder`, chọn NCC ACTIVE, đặt hàng; Kế toán xác nhận thanh toán ngay trên PO (`PaymentDate`, `PaidAmount`, `PaymentMethod`, ảnh chứng từ trong `Attachment`), không sửa NCC/số lượng (GBR-18)." Schema có `PaymentStatus = RETURNED` + `PaymentReturnReason` ("Kế toán trả lại Quản đốc") nhưng tài liệu không mô tả Quản đốc làm gì sau khi bị trả lại. Bảng phân công MI-07: "Kế toán xác nhận thanh toán + ảnh chứng từ".
- **Code đang làm:** (`be/Application/Services/Purchasing/`, API `manager/purchase-order-tracking`, `accountant/purchase-payments`, `admin/suppliers`, `manager/suppliers`; FE `features/purchase`)
  - **Đặt hàng (Quản đốc):** `PENDING_FINALISATION → ORDERED`, phải gửi đủ mọi dòng của đơn (không thêm / bớt), số lượng > 0, đơn giá > 0, ngày đặt ≤ hôm nay, ngày giao ≥ ngày đặt, nhà cung cấp phải `ACTIVE`. Đơn mua do Thái tạo có đơn giá mặc định 0 nên đơn giá chốt ở bước này. Sau khi đặt hàng, số lượng và nhà cung cấp bị khóa (GBR-18).
  - **Hủy đơn mua:** chỉ khi chưa đặt hàng, dùng `GoodsStatus = REJECTED` + `RejectReason` (bắt buộc lý do) vì schema không có trạng thái "hủy" riêng.
  - **Ảnh chứng từ thanh toán không bắt buộc** (Minh chốt ngày 21/10/2026, vd. trả tiền mặt): Kế toán xác nhận được khi không có ảnh; ảnh tối đa 5, chỉ Kế toán thêm / gỡ khi đơn đang chờ thanh toán, Admin / Quản đốc / Kế toán xem được.
  - **Trả lại → sửa đơn giá → gửi lại:** Kế toán trả lại (`UNPAID → RETURNED`, bắt buộc lý do); Quản đốc chỉ sửa được **đơn giá và ghi chú** (số lượng, nhà cung cấp vẫn khóa) rồi gửi lại (`RETURNED → UNPAID`). Đây là bước tự thêm để luồng không bế tắc sau khi bị trả lại.
  - **Thanh toán:** chỉ xác nhận khi đơn đã đặt hàng (`ORDERED / PARTIALLY_RECEIVED / RECEIVED / CLOSED_SHORT`) và đang `UNPAID`; một lần, không hoàn tác `PAID`. Ngày thanh toán ≤ hôm nay; số tiền nhập tay, có thể khác giá trị đơn (FE chỉ cảnh báo), vì schema chỉ lưu một lần thanh toán. *Cập nhật 18/11/2026:* trả ít hơn giá trị đơn → `PARTIALLY_PAID`, không được vượt giá trị đơn; đơn Chốt không bù xét theo Tổng giá trị thực tế Kế toán nhập — xem DEV-ALL-129.
  - **Thông báo theo vai trò (`INotificationService`):** đặt hàng / gửi lại → Kế toán; thanh toán / trả lại → Quản đốc. Gửi cho mọi người cùng vai trò vì `PurchaseOrder` không lưu người tạo.
  - **AuditLog** (`IAuditLogService`) cho đặt hàng, hủy, sửa đơn giá, thanh toán, trả lại và mọi thay đổi nhà cung cấp, cùng transaction với dữ liệu (GBR-15).
  - Admin chỉ quản lý danh mục nhà cung cấp (thêm / sửa / ngừng hợp tác), không thao tác trên đơn mua.
- **Lý do:** Tài liệu dừng ở mức "Quản đốc đặt hàng, Kế toán thanh toán"; các điều kiện trên là phần tối thiểu để các ràng buộc DB (`CK_PO_Ordered`, `CK_PO_Paid`, `CK_PO_PayReturn`, `CK_PO_Reject`) và GBR-18 luôn đúng và luồng không bế tắc.
- **Ảnh hưởng người khác:** Thái (TH-12/TH-13): phiếu nhập từ NCC chỉ nên nhận đơn mua đã đặt hàng (`GoodsStatus` trong nhóm `Placed` ở `PurchaseGoodsStatuses`); các trạng thái `PARTIALLY_RECEIVED / RECEIVED / CLOSED_SHORT` vẫn do luồng nhập kho của Thái cập nhật, MI-07 chỉ đọc. Khiêm: thêm `IAttachmentOwnerAccess` cho `PURCHASE_ORDER`, thêm khối mới vào `Messages` / `ErrorCodes`, không sửa code có sẵn.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC23 / UC34: bổ sung bước Kế toán trả lại, Quản đốc sửa đơn giá và gửi lại; ghi rõ ảnh chứng từ không bắt buộc
  - [ ] `NX-MTD_AI_Context.md` mục 4.1 (4): thêm điều kiện đặt hàng (đơn giá > 0, NCC `ACTIVE`) và luồng RETURNED
  - [ ] `NX-MTD_Database_Giai_thich.md`: `PurchaseOrder.PaymentStatus = RETURNED` → Quản đốc chỉ sửa đơn giá; `Attachment` `PAYMENT_PROOF` không bắt buộc
- **Trạng thái:** Mở

---

### DEV-KI-00-1 · Minh làm hộ phần BE của Kiều (KI-01, 03, 04, 06, 08, 10, 11)

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) làm hộ Kiều · KI-01, KI-03, KI-04, KI-06, KI-08, KI-10, KI-11 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC25, UC26, UC52, UC55, UC56, UC57, UC22; bảng `Operation`, `PieceRate`, `OperationAssignment`, `OutputRecord`, `DefectRecord`, `QcBatch`; `be/Application/Services/Production/`, `IOutputQueryService`
- **Tài liệu gốc ghi:** Bảng phân công: các task trên do Kiều làm (Phase 1–2); MI-10 và MI-17 của Minh phụ thuộc KI-10.
- **Code đang làm:** Kiều chưa đẩy nhánh nào lên GitHub, Minh (có Claude) làm phần **BE** của các task cấp dữ liệu cho lương tạm tính, KPI, tiến độ: công đoạn + đơn giá có duyệt, phân công, sản lượng cuối ca, QC, hàng hỏng, `IOutputQueryService`, hạn sửa (KI-11). Đăng ký ở `ProductionModule` (một dòng trong `Program.cs`). **Chưa làm:** toàn bộ FE của Kiều (KI-02, KI-05, FE của KI-06/KI-08, KI-14), KI-07 (nối trần với BTP thật), KI-09 (đơn cắt bù), test của Kiều (KI-18/19).
- **Lý do:** Chặn tiến độ MI-10 / MI-17 và các luồng UC21, UC44 của người khác nếu không có dữ liệu sản lượng; được chủ dự án yêu cầu coi các task liên quan là của Minh.
- **Ảnh hưởng người khác:** Kiều: khi bắt đầu code phải đọc phần đã có, không viết lại; phần FE còn nguyên của Kiều. Thái (TH-11): lấy số QC đạt qua `IOutputQueryService.GetQcFinishedByOrderLineAsync`. Khiêm (KH-16): tiến độ đơn lấy qua `GetOrderLineProgressAsync`.
- **Cần sửa trong tài liệu:**
  - [ ] Bảng phân công: ghi rõ Minh đã làm hộ BE các task KI-01/03/04/06/08/10/11
- **Trạng thái:** Mở

### DEV-KI-04-1 · Trần sản lượng cấp tổ khi công nhân chưa có phiếu giao BTP

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) làm hộ Kiều · KI-04 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC55, MSG16, `vw_WorkerOutputCap`, `vw_TeamPieceHolding`, `WorkerPieceMovement` (TH-19, Thái)
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 4.3 (5): "Trần theo `vw_WorkerOutputCap` (MSG16)". Sheet KI-04: "trần ≤ BTP đã nhận (tạm dùng tồn seed)".
- **Code đang làm:** `OutputService` áp **hai** trần: (1) cấp tổ — Σ sản lượng của một công đoạn trên một dòng đơn ≤ BTP tổ đã nhận (`vw_TeamPieceHolding.ReceivedFromWarehouse`); (2) cấp công nhân — chỉ khi công nhân đã có phiếu giao BTP (`vw_WorkerOutputCap` có dòng): ≤ số BTP công nhân đang giữ. Tổ chưa nhận BTP nào thì chặn mọi sản lượng của dòng đơn đó.
- **Lý do:** Luồng giao / thu hồi BTP với công nhân (`WorkerPieceMovement`, TH-19) là Phase 3 nên `vw_WorkerOutputCap` đang rỗng; chỉ dùng trần công nhân thì không có trần nào, còn bỏ qua trần thì sản lượng vượt BTP thật.
- **Ảnh hưởng người khác:** Thái (TH-19): khi có phiếu giao BTP, trần theo công nhân tự có hiệu lực, không phải sửa thêm ở đây. Thái (TH-08): tổ chỉ nhập được sản lượng sau khi Thủ kho cấp BTP và tổ xác nhận.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 4.3 (5): ghi thêm trần cấp tổ khi công nhân chưa có phiếu giao
- **Trạng thái:** Mở (đổi `Bỏ` khi TH-19 xong và muốn chỉ dùng trần công nhân)

### DEV-KI-06-1 · "Hàng trên chuyền" của QC và hạn sửa theo ca

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) làm hộ Kiều · KI-06 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC57, MSG19, `QcBatch.EditDeadline`, `SystemSetting` (`LUNCH_START_TIME`, `WORK_END_TIME`)
- **Tài liệu gốc ghi:** AI Context 4.3 (7): "trần ≤ hàng trên chuyền (MSG19)"; "`QcBatch` đến hết ca". Không định nghĩa "hàng trên chuyền" và "hết ca".
- **Code đang làm:** Hàng trên chuyền (theo tổ + dòng đơn) = BTP tổ đã nhận − Σ số QC đạt − Σ Scrap chưa hủy (Rework không trừ vì sẽ được sửa rồi QC lại). Hết ca: sáng = đầu nghỉ trưa (`LUNCH_START_TIME`, mặc định 11:30), chiều = hết giờ làm (`WORK_END_TIME`, mặc định 16:30), tăng ca = hết ngày làm việc đó.
- **Lý do:** Cần một định nghĩa nhất quán với `vw_OrderLineProgress`; giờ ca đặt trong `SystemSetting` như quy tắc 0.8 (không hard-code).
- **Ảnh hưởng người khác:** Thái (TH-11): tổng bàn giao thành phẩm ≤ số QC đạt, lấy qua `IOutputQueryService`.
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_AI_Context.md` mục 4.3 (7): định nghĩa "hàng trên chuyền" và giờ hết ca
- **Trạng thái:** Mở

### DEV-KI-08-1 · Phiếu Scrap chưa sinh đơn cắt bù

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) làm hộ Kiều · KI-08, KI-09 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC56, UC07 (cắt bù), bảng `Request` (`REPLACEMENT_CUTTING`), `DefectRecord.RequestId`
- **Tài liệu gốc ghi:** AI Context 4.3 (6): Scrap "sinh yêu cầu cắt bù `REPLACEMENT_CUTTING` → Quản đốc → lệnh cắt bù".
- **Code đang làm:** `DefectService` ghi phiếu Rework / Scrap, khóa `ScrapUnitRate`, báo công nhân, cho hủy / phản hồi; **không** tạo `Request` cắt bù (KI-09 chưa làm theo thỏa thuận). Tổ trưởng muốn cắt bù hiện tạo đơn tay ở màn Đơn từ.
- **Lý do:** KI-09 đụng khung đơn từ (Khiêm) và lệnh cắt bù (Thái, TH-10); làm sau để thống nhất `IRequestTypeHandler` cho `REPLACEMENT_CUTTING` với họ.
- **Ảnh hưởng người khác:** Thái (TH-10: lệnh cắt bù có `SourceRequestId`), Khiêm (`RequestTypePolicies`).
- **Cần sửa trong tài liệu:** không (tạm thời); đổi `Bỏ` khi KI-09 xong.
- **Trạng thái:** Mở

### DEV-KI-11-1 · Cửa sổ sửa (UC22) làm theo từng thao tác, không có màn riêng

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) làm hộ Kiều · KI-11 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC22, GBR-09, MSG20, `OutputRecord`, `DefectRecord`, `QcBatch`, `AuditLog`
- **Tài liệu gốc ghi:** AI Context 4.3 (9): sửa đến hết ngày làm việc kế tiếp (tổ trưởng), hết ca (QA/QC); sau hạn chỉ Quản đốc sửa, bắt buộc lý do, ghi `AuditLog` (UC22).
- **Code đang làm:** Cùng một quy tắc (`ProductionGuard.CheckEditWindow`) áp trong từng service: trong hạn người nhập sửa; quá hạn → tổ trưởng / QA-QC nhận lỗi 403 `PRODUCTION_EDIT_DEADLINE_PASSED` (MSG20); Quản đốc sửa được kèm lý do bắt buộc (400 nếu thiếu), mọi thay đổi ghi `AuditLog` (cả lý do). Quản đốc dùng các endpoint `manager/output-records`, `manager/qc-batches`, `manager/defect-records` (sửa sản lượng, sửa / xóa đợt QC, hủy phiếu lỗi). Hạn của sản lượng / phiếu lỗi tính bằng cách port `fn_NextWorkingDayEnd` sang C# (bỏ Chủ nhật).
- **Lý do:** Quy tắc chung nên đặt một chỗ; không làm màn "sửa quá hạn" riêng vì các màn nhập của Kiều (FE) chưa có.
- **Ảnh hưởng người khác:** Kiều (FE): màn nhập cần hiển thị `canEdit` / `editDeadline` server trả về; màn của Quản đốc cần ô lý do khi `canEdit` do quá hạn.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC22: ghi cách Quản đốc sửa sau hạn theo từng loại chứng từ
- **Trạng thái:** Mở

### DEV-MI-10-1 · Chi tiết lương tạm tính theo ngày đọc trực tiếp OutputRecord / DefectRecord

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-10 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC59, `IOutputQueryService`, `OutputRecord`, `DefectRecord`
- **Tài liệu gốc ghi:** Sheet MI-10: "SL × đơn giá khóa − scrap, chỉ tổ may". `IOutputQueryService` (KI-10) là nguồn dùng chung cho UC59.
- **Code đang làm:** Tổng theo ngày lấy từ `IOutputQueryService.GetWorkerDailyPayAsync` (`vw_WorkerDailyEstimatedPay`). Màn mở rộng một ngày (từng công đoạn / ca / từng dòng Scrap) vẫn đọc thẳng `OutputRecord` / `DefectRecord` của chính công nhân trong `WorkerPayService.GetMyDayDetailAsync` vì view không có mức chi tiết đó. Người không phải công nhân khoán sản phẩm nhận danh sách rỗng (view đã lọc `PIECE_RATE`).
- **Lý do:** Không đổi view / schema; chi tiết theo công đoạn là phần riêng của màn này.
- **Ảnh hưởng người khác:** Kiều: nếu đổi cột `OutputRecord` / `DefectRecord` thì cập nhật hàm này.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-MI-17-1 · Màn KPI: % đạt tính trên cả kỳ; Admin xem thêm

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-17 · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC19 (KPI tổ may), UC21, `KpiTarget`, `vw_KpiDailyResult`, phân quyền `admin/kpi-targets`
- **Tài liệu gốc ghi:** Sheet MI-17: "Chỉ tiêu vs thực tế theo tổ (đọc IOutputQueryService)", vai trò "Quản đốc, Admin". Không nói "thực tế" tính trên khoảng nào.
- **Code đang làm:** Thực tế = Σ hàng hoàn thiện của cả kỳ (`vw_KpiDailyResult`, đọc qua `IOutputQueryService.GetKpiFinishedTotalsAsync`); % đạt = thực tế / chỉ tiêu cả kỳ × 100 (không so với số ngày đã trôi qua; theo từng ngày xem ở bảng MI-18). Admin chỉ **xem** (`admin/kpi-targets`), không lập / sửa / hủy.
- **Lý do:** Cùng cách `KpiService.CloseExpiredAsync` đã dùng để suy ra Đạt / Không đạt; tránh hai định nghĩa "đạt" khác nhau.
- **Ảnh hưởng người khác:** Khiêm (KH-16 dashboard UC21): dùng chung `IOutputQueryService`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC19 / UC21: ghi định nghĩa thực tế và % đạt của màn KPI, và Admin chỉ xem
- **Trạng thái:** Mở

### DEV-MI-09-7 · Đọc file Excel thật: bỏ hình và công thức trước khi nạp

- **Ngày / Người / Task / PR:** 21/10/2026 · Minh (AI) · MI-09 (cũng áp cho MI-12, MI-01) · (chưa có PR, đang ở working tree)
- **Ảnh hưởng tới:** UC31 (nhập bảng lương), UC12 (nhập chi phí tháng), UC29 (nhập chấm công dự phòng), `ClosedXmlPayrollParser`, `ClosedXmlMonthlyCostParser`, `ClosedXmlAttendanceParser`
- **Tài liệu gốc ghi:** Không nói gì về chất lượng file Excel đầu vào.
- **Code đang làm:** Thử trên 40 file lương thật (`LUONG 2026`): phần lớn file `LƯƠNG THÁNG N.xlsx` làm ClosedXML 0.102.3 ném lỗi ngay khi mở (logo trỏ ảnh `Target="NULL"` → `ArgumentOutOfRangeException`) và khi đọc ô (công thức tham chiếu file khác → `NotImplementedException`). `XlsxWorkbookLoader` sửa gói trong bộ nhớ trước khi nạp: bỏ hình / ghi chú của sheet, bỏ công thức và giữ giá trị Excel đã lưu sẵn. Ô công thức chưa từng được Excel tính sẽ đọc ra trống. Ngoài ra sheet có cột "SLĐ" nhưng không có "Thực lĩnh" (vd bảng công "Công AB") bị bỏ qua, chỉ báo "sai mẫu" khi không còn sheet lương nào.
- **Lý do:** Hệ thống không tính lương (GBR-12), chỉ đọc số đã tính; giữ nguyên file gốc cho giám đốc ở `IPayrollFileStore`.
- **Ảnh hưởng người khác:** Khiêm / Thái: nếu thêm importer Excel mới nên dùng `XlsxWorkbookLoader.Open`.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-KI-03-2 · Endpoint danh sách công đoạn theo đơn cho tổ trưởng

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-03, KI-08 (FE) · (chưa có PR)
- **Ảnh hưởng tới:** UC52 (phân công công đoạn), UC56 (ghi hàng hỏng), `OperationAssignmentsController`, `IOperationAssignmentService`
- **Tài liệu gốc ghi:** Không nêu API nào cho tổ trưởng lấy danh sách công đoạn của đơn. API công đoạn hiện có (`accountant/operations`) chỉ mở cho Kế toán và kèm đơn giá hiện hành.
- **Code đang làm:** `ListOperationsAsync(orderId)`: công đoạn đang dùng, thuộc tổ may, của các mã hàng có trong đơn, sắp theo mã hàng + thứ tự; **đã kèm đơn giá hiệu lực hôm nay** (`UnitRate` / `RateApproved`) để tổ trưởng xem khi phân công; công nhân xem đơn giá trên phiếu giao việc.
- **Lý do:** Màn phân công và màn ghi hàng hỏng cần ô chọn công đoạn theo đơn; sau này bổ sung hiện đơn giá theo yêu cầu nghiệp vụ.
- **Ảnh hưởng người khác:** Kiều: cùng endpoint dùng cho các màn FE của KI-03 / KI-08.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở (đã bổ sung đơn giá)

### DEV-KI-01-2 · Nhập công đoạn từ file Excel quy trình công nghệ

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-01 · (chưa có PR)
- **Ảnh hưởng tới:** UC25 (công đoạn của mã hàng), `Operation`, `OperationsController`, màn "Công đoạn may"
- **Tài liệu gốc ghi:** Kế toán lập công đoạn của mã hàng; không nói cách nhập.
- **Code đang làm:** Theo yêu cầu của Minh (22/10/2026) màn công đoạn nhập từ file Excel quy trình công nghệ của phòng kỹ thuật (thử với "LUNA tổ HT áo dạ ngắn 1 lớp nẹp cúc.xlsx", 85 công đoạn, tổng TGCT 4.007 giây khớp tổng trong file). Đọc sheet đang hiển thị có cột STT, BƯỚC CÔNG VIỆC, BẬC, TGCT, THIẾT BỊ. Mã công đoạn = "OP" + STT, nên nhập lại file là cập nhật đúng công đoạn cũ, không xóa công đoạn nào. Bỏ qua tiêu đề nhóm, chỗ trống đã đánh số và dòng "Dự phòng" (file không tính vào tổng TGCT). `StandardTimeSec` = TGCT; `SkillLevel` = BẬC; cột THIẾT BỊ chỉ hiện ở bản xem trước vì `Operation` không có cột này. File không đánh dấu công đoạn cuối nên chọn ở bước nhập (không bắt buộc). Cột TIỀN được đọc thành đơn giá công đoạn, xem DEV-KI-01-4; đơn giá vẫn phải qua Admin duyệt (UC26).
- **Lý do:** Quy trình công nghệ có hàng chục công đoạn mỗi mã hàng, nhập tay từng dòng không thực tế.
- **Ảnh hưởng người khác:** Kiều: màn KI-01 FE dùng cách nhập này; nút thêm công đoạn bằng tay đã bỏ khỏi màn (API `POST accountant/operations` vẫn còn).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25: mô tả nhập công đoạn từ Excel (cột đọc, quy tắc mã công đoạn)
- **Trạng thái:** Mở

### DEV-KI-01-3 · Gộp màn công đoạn và đơn giá công đoạn của Kế toán

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-01 · (chưa có PR)
- **Ảnh hưởng tới:** UC25, UC26, `OperationDto`, `OperationService.ListAsync`, FE `features/production`
- **Tài liệu gốc ghi:** Hai chức năng riêng: lập công đoạn (UC25) và lập đơn giá có duyệt (UC26).
- **Code đang làm:** Theo yêu cầu của Minh (22/10/2026) Kế toán dùng một màn "Công đoạn và đơn giá": nhập công đoạn từ Excel, đặt đơn giá ngay trên từng công đoạn (sửa bản Nháp / bị từ chối, hoặc lập bản mới theo ngày hiệu lực), gửi duyệt, mở rộng dòng để xem lịch sử đơn giá. `OperationDto` thêm `NextRate` = đơn giá mới nhất (theo ngày hiệu lực) nếu chưa là đơn giá hiện hành (Nháp, Chờ duyệt, Bị từ chối, hoặc đã duyệt nhưng chưa tới ngày hiệu lực). `ListAsync` lấy đơn giá của cả mã hàng bằng một truy vấn thay vì mỗi công đoạn một truy vấn. Quy trình duyệt không đổi: Admin vẫn duyệt / từ chối ở màn riêng "Duyệt đơn giá công đoạn"; API `accountant/piece-rates` giữ nguyên.
- **Lý do:** Công đoạn và đơn giá luôn đi cùng nhau; tách hai màn buộc Kế toán chọn lại mã hàng và công đoạn.
- **Ảnh hưởng người khác:** Kiều: màn FE KI-01 là màn gộp này; `OperationService` không còn phụ thuộc `IPieceRateService`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25 / UC26: mô tả một màn chung cho công đoạn và đơn giá
- **Trạng thái:** Mở

### DEV-KI-01-4 · Nhập đơn giá công đoạn từ cột TIỀN và duyệt nhiều đơn giá

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-01 · (chưa có PR)
- **Ảnh hưởng tới:** UC25, UC26, `PieceRate`, `OperationService`, `PieceRateService`, `PieceRatesController` (Admin)
- **Tài liệu gốc ghi:** Kế toán lập đơn giá từng công đoạn (UC25) rồi Admin duyệt từng đơn giá (UC26).
- **Code đang làm:** Theo yêu cầu của Minh (22/10/2026), khi nhập công đoạn từ Excel thì đọc luôn cột TIỀN (đồng/sản phẩm, làm tròn 2 số) thành đơn giá của công đoạn đó, hiệu lực từ ngày Kế toán chọn khi nhập (mặc định hôm nay). Mỗi công đoạn: chưa có đơn giá ngày đó → thêm bản mới; đã có bản Nháp / bị từ chối cùng ngày → cập nhật; đã chờ duyệt / đã duyệt cùng ngày với giá khác → bỏ qua; giá bằng đơn giá hiện hành hoặc bản cùng ngày → không đổi; công đoạn đã ngừng dùng → bỏ qua. Đơn giá tạo ra ở trạng thái Nháp, hoặc Chờ duyệt (Admin nhận một thông báo chung) nếu chọn "Gửi Admin duyệt luôn". File LUNA: 85 đơn giá, tổng 17.887,48 đồng (file ghi 18.000 vì cộng cả dòng "Dự phòng" bị bỏ qua). Admin có thêm `POST admin/piece-rates/approve-many` để duyệt nhiều đơn giá chờ duyệt trong một giao dịch, ghi nhật ký từng đơn giá, gửi Kế toán một thông báo; dòng không ở trạng thái chờ duyệt bị bỏ qua. Từ chối vẫn từng đơn giá, bắt buộc lý do.
- **Lý do:** Mỗi mã hàng có hàng chục công đoạn, nhập và duyệt từng đơn giá không thực tế.
- **Ảnh hưởng người khác:** Kiều: màn FE KI-01 dùng cách nhập và duyệt này.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25 / UC26: nhập đơn giá hàng loạt từ Excel và Admin duyệt nhiều đơn giá cùng lúc
- **Trạng thái:** Mở

### DEV-MI-20-1 · Lỗi phát hiện khi chạy thử toàn luồng (đã sửa)

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) · MI-05, MI-12, MI-13, MI-09 · (chưa có PR)
- **Ảnh hưởng tới:** màn Chấm công (FE), `ClosedXmlMonthlyCostWriter`, `FinanceService.CalculateAsync`, `XlsxWorkbookLoader`
- **Cách phát hiện:** dựng DB riêng từ `CreateAndSeed.sql` + migration dữ liệu chung, chạy backend thứ hai và gọi ~110 endpoint GET cùng các luồng ghi qua HTTP thật (nhập công đoạn + đơn giá bằng file, duyệt nhiều, sản lượng, QC, hàng hỏng, mua hàng, KPI, suất ăn, chi phí, lương, hòa vốn).
- **Lỗi và cách sửa:**
  - **MI-05** Thiếu FE "Chấm công hộ": API `accountant/attendance/adjustments` có nhưng không có màn. Thêm tab "Chấm công hộ" (danh sách, form, danh sách đơn xin chấm bù đã duyệt kèm nút chấm hộ điền sẵn).
  - **MI-02** `MapCodeForm` bắt gõ tay `EmployeeId` (TODO chờ API nhân sự của Khiêm, API đã có). Đổi thành chọn tổ rồi nhân viên (`EmployeePicker`).
  - **MI-12** File mẫu chi phí tháng có dòng ví dụ `MEALS` số tiền 0 hợp lệ, quên xóa là nhập thành khoản chi 0 đồng. Ví dụ chuyển sang sheet `HuongDan`; sheet nhập chỉ còn tiêu đề.
  - **MI-13** Tính hòa vốn lần hai trong cùng một giây với lần trước (hoặc bấm đúp) bị 409 vì khóa UNIQUE `(PeriodId, CalculatedAt, ProductId)` chỉ chính xác đến giây. `CalculatedAt` luôn lấy mốc lớn hơn lần tính gần nhất.
  - **MI-09 / MI-12 / MI-08** File không phải .xlsx hiện thông báo kỹ thuật tiếng Anh ("End of Central Directory record could not be found"). `XlsxWorkbookLoader` đổi thành thông báo tiếng Việt.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Đã sửa

### DEV-KI-09-1 · Đơn cắt bù từ phiếu hàng hỏng Scrap

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-09 · (chưa có PR)
- **Ảnh hưởng tới:** UC56, UC07 (loại đơn cắt bù), `IRequestTypeHandler`, `DefectDto`, `DefectRecordsPage`
- **Tài liệu gốc ghi:** Sheet KI-09 "Loại đơn cắt bù". Khung đơn từ (Khiêm) đã có chính sách `REPLACEMENT_CUTTING` (tổ trưởng / tổ phó tổ may tạo, Quản đốc duyệt) nhưng chưa có bộ kiểm riêng và chưa có form.
- **Code đang làm:** `ReplacementCuttingRequestHandler` kiểm: bắt buộc `DefectRecordId`; phiếu phải là Scrap chưa hủy; tổ trưởng / tổ phó chỉ tạo cho phiếu của tổ mình; `OrderId` của đơn khớp đơn hàng của phiếu; mỗi dòng có tên chi tiết (không trùng nhau), đúng dòng đơn của phiếu, số lượng nguyên từ 1 đến số hàng đã hủy; mỗi phiếu tối đa một đơn (khớp `UX_Request_Defect`, kể cả đơn đã bị từ chối / hủy). FE: nút "Đơn cắt bù" trên phiếu Scrap trong màn Hàng hỏng; phiếu hiện mã và trạng thái đơn. `AllowManualComplete = true` vì chưa có lệnh cắt bù của tổ cắt tự hoàn thành đơn (WorkOrder có `SourceRequestId` là việc của Thái); sau khi có thì đổi thành `false`.
- **Lý do:** Khung đơn từ để mỗi luồng tự thêm bộ kiểm cho loại đơn của mình.
- **Ảnh hưởng người khác:** Thái: lệnh cắt bù nên gắn `SourceRequestId` và hoàn thành đơn qua `IRequestService`. Khiêm: `CreateRequestBody` (FE) thêm `orderId`, `defectRecordId`.
- **Cần sửa trong tài liệu:** không.
- **Cập nhật 23/10/2026:** lệnh cắt bù đã có (TH-10, xem DEV-ALL-3); đơn cắt bù tự hoàn thành khi BTP bù vào kho đủ số, nên đơn này vẫn cho hoàn thành tay chỉ để xử lý ngoại lệ.
- **Trạng thái:** Mở

### DEV-KI-14-1 · Màn xưởng trên điện thoại và nhập ngoài phân công

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) làm hộ Kiều · KI-14, KI-05 · (chưa có PR)
- **Ảnh hưởng tới:** UC55, UC56, UC57, `OutputEntryPage`, các hộp thoại của feature `production`
- **Code đang làm:** Trên màn nhỏ (dưới breakpoint `md`): lưới sản lượng đổi thành thẻ (mỗi công nhân một thẻ, ô nhập số lớn); ẩn cột phụ (đơn giá, hạn sửa, đơn hàng, người kiểm...) ở các bảng sản lượng, hàng hỏng, QC, phân công; hộp thoại có bề rộng `min(Npx, 100vw - 16px)`. Lưới sản lượng thêm "Thêm dòng ngoài phân công" cho tổ trưởng (BE vốn đã hỗ trợ `IsOutsideAssignment`, GBR-20).
- **Chưa làm:** chưa thử trên thiết bị thật / trình duyệt; chưa có bài kiểm tự động cho bố cục.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-MI-20-2 · Hai lỗi nền tảng phát hiện khi chạy thử

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) · MI-05 · (chưa có PR)
- **Ảnh hưởng tới:** `SQL/NX-MTD_Database.sql` (trước đó là `CreateAndSeed.sql` của Khiêm, 21/10), `API/Filters/ValidationFilter.cs` (Khiêm)
- **Lỗi và cách sửa:**
  - Script `CreateAndSeed.sql` 21/10 thiếu `usp_Attendance_ApplyAdjustment` (bản `NX-MTD_Database.sql` cũ có): chấm công hộ báo 500 trên DB dựng từ script này. Thủ tục (nguyên văn) nay nằm trong `NX-MTD_Database.sql` duy nhất (DEV-MI-20-3). Đã đối chiếu mọi đối tượng giữa hai script: chỉ thiếu đúng thủ tục này.
  - `ValidationFilter` đọc `PropertyName[0]` nên ném `IndexOutOfRangeException` (500) khi rule mức đối tượng `RuleFor(x => x).Must(...)` báo lỗi (vd. chấm hộ không có giờ vào / ra). Nay trả 400 kèm thông báo của rule.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Đã sửa

### DEV-MI-20-3 · Một file database duy nhất

- **Ngày / Người / Task / PR:** 22/10/2026 · Minh (AI) · MI-20 · (chưa có PR)
- **Ảnh hưởng tới:** toàn bộ thư mục `SQL/`; Coding Rules 3.12 và AI Context vẫn nhắc `CreateAndSeed.sql` và `SQL/Migrations/`
- **Thay đổi:** nhóm đã bỏ `CreateAndSeed.sql` và chỉ dùng `NX-MTD_Database.sql`, nhưng bản 16/10 đã cũ nên người mới phải chạy 4 file đúng thứ tự. Nay `NX-MTD_Database.sql` (bản 22/10) là file duy nhất, chạy một lần: `sqlcmd -S localhost -E -C -I -f 65001 -b -i SQL/NX-MTD_Database.sql`. Gồm schema, TH-12 (đơn mua dùng chung), tài khoản mẫu (mục 17b), thủ tục `usp_Attendance_ApplyAdjustment` và mục 19 dữ liệu demo (188 công đoạn + 110 đơn giá, đơn hàng, sản lượng, QC, hàng hỏng, KPI, suất ăn, bảng lương demo, và tháng 08/2026 có sẵn doanh thu + chi phí để xem hòa vốn ngay; không có họ tên thật, lương thật hay hash mật khẩu). Muốn DB sạch thì xóa mục 19. Mục 19 chạy lại không nhân đôi dữ liệu.
- **File đã xóa:** `CreateAndSeed.sql`, `SeedAuth.sql`, `Migrations/20261021_01_TH-12_stock-purchase-order.sql`, `Migrations/20261022_01_MI_shared-data.sql`, `DemoData_KH-06-10_purchase-orders.sql` (cần mã hàng `TEST-MH01` không script nào tạo nên không chạy được trên DB sạch; đơn mua mẫu đã có trong mục 19).
- **Kiểm chứng:** dựng DB mới chỉ từ file này: 65 bảng, 4 thủ tục `usp_Attendance_*` (QUOTED_IDENTIFIER = 1), 188 công đoạn, 110 đơn giá, 14 nhân viên / 14 tài khoản (đủ 9 role); backend chạy được, đăng nhập các role và chấm công hộ trả 200.
- **Cần sửa trong tài liệu:**
  - [ ] Coding Rules 3.12 và AI Context: thay `CreateAndSeed.sql` + `SQL/Migrations/` bằng một file `NX-MTD_Database.sql`
- **Trạng thái:** Đã sửa

### DEV-ALL-1 · TH-12, TH-13

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · TH-12, TH-13 · (chưa có PR)
- **Ảnh hưởng tới:** `MaterialReceiptService`, `ShortDeliveryService`, `MaterialSupplyUpdater`
- **Code đang làm:**
  - Phiếu nguồn SUPPLIER lập theo đơn mua đã đặt (ORDERED / PARTIALLY_RECEIVED), số nhập ≤ số còn phải nhận; dòng phiếu nhập hai nhóm (NVL của đơn / dòng đơn mua).
  - Thủ kho xem đơn thiếu NVL chỉ khi Quản đốc đã chọn "giao bù" (controller riêng). Đơn SHORT_DELIVERY không cho hoàn thành tay (`AllowManualComplete = false`): chỉ đóng khi nhận đủ hàng bù hoặc Quản đốc chốt không bù.
  - `NotReplenishedQty` chỉ tăng tối đa bằng phần còn lại trên dòng đơn mua (đặt − đã nhận − đã chốt) để không vi phạm `CK_POL_Qty`. Phiếu khách cấp không có đơn mua nên "không bù" chỉ ghi nhận, không đổi số liệu.
  - MaterialStatus = COMPLETE khi mọi NVL của đơn có (đã nhận + đã chốt không bù) ≥ cần; AWAITING khi chưa nhận gì; còn lại PARTIAL.
- **Cần sửa trong tài liệu:** AI Context mục 4.1 bước 5: ghi rõ phiếu bổ sung phải ≤ số Quản đốc chọn giao bù và số đã nhận bù được cộng dồn theo từng dòng.
- **Trạng thái:** Mở

### DEV-ALL-2 · TH-11, TH-14

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · TH-11, TH-14 · (chưa có PR)
- **Ảnh hưởng tới:** `FgHandoverService`, `DispatchNoteService`
- **Code đang làm:**
  - QA/QC chỉ thấy và rút phiếu của mình; số còn giao được = Σ QC đạt − số đã giao (phiếu chờ + đã nhận). QA/QC không được xem tỉ lệ lỗi nên màn này không hiện lỗi.
  - Phiếu xuất giữ chỗ thành phẩm bằng `EnsureAvailableAsync` ngay khi lập (vw_StockBalance tính phiếu PENDING là đã giữ). Đơn → IN_DELIVERY khi Thủ kho xuất, → DELIVERED / PARTIALLY_DELIVERED theo tổng khách đã nhận so với số đặt (GBR-23). Không có trạng thái giao thất bại (GBR-24).
  - Ảnh phiếu xuất (Thủ kho) và biên bản giao (Kế toán) đều gắn `DISPATCH_NOTE` nhưng khác mục đích (SIGNED_ISSUE_SLIP / SIGNED_DELIVERY_NOTE).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-3 · TH-10, TH-19

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · TH-10, TH-19 · (chưa có PR)
- **Ảnh hưởng tới:** `WorkOrderService.CreateReplacementAsync`, `CutHandoverService`, `MaterialReturnService`, `WorkerPieceMovementService`
- **Code đang làm:**
  - Lệnh cắt bù không tính vào trần kế hoạch của dòng đơn (đã có sẵn trong `CheckPlanCapAsync`); vải cần tính theo chi tiết (`PanelName`) của đơn cắt bù. Đơn cắt bù tự hoàn thành khi BTP của lệnh đã vào kho đủ số kế hoạch.
  - Trả vải thừa: chỉ tổ cắt, theo phiếu cấp đã nhận, số trả ≤ đã nhận − đã trả (phiếu chờ tính số tổ trả, phiếu đã nhận tính số kho đếm).
  - Giao / thu hồi BTP: giao ≤ BTP tổ đang giữ trừ số đang chờ công nhân nhận; thu hồi ≤ công nhân đang giữ trừ số đang chờ trả; kiểm lại lúc xác nhận. Xác nhận hộ (ON_BEHALF) bắt buộc lý do. Số xác nhận làm đổi `vw_WorkerOutputCap` nên trần sản lượng (MSG16) bám BTP thật.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-4 · TA-02, TA-03

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · TA-02, TA-03 · (chưa có PR)
- **Ảnh hưởng tới:** `StocktakeService`, `VehicleService`
- **Code đang làm:**
  - Kiểm kê: số sổ chụp lúc lập phiếu (và chụp lại khi sửa phiếu bị trả); duyệt ghi điều chỉnh qua `IStockService` (chênh lệch = số đếm − số sổ), nên tồn thực lúc duyệt không âm. Số đếm để trống = khớp sổ.
  - Sổ xe: biển số chuẩn hóa chữ hoa, không xóa cứng xe. Cảnh báo lệch km so với km cuối chuyến HOÀN THÀNH gần nhất; xăng vượt định mức × (1 + `FUEL_NORM_TOLERANCE_PERCENT`). Cảnh báo chỉ báo, vẫn lưu (MSG30). Mỗi xe tối đa một chuyến chưa kết thúc.
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-5 · KH-12, KH-14, KH-15, KH-16, KH-22, KH-23

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · KH-12, KH-14, KH-15, KH-16, KH-22, KH-23 · (chưa có PR)
- **Ảnh hưởng tới:** Thông báo, bậc thợ, trạng thái đơn, dashboard, AuditLog, import nhân viên, JOB-04 / JOB-05
- **Code đang làm:**
  - Thông báo: chưa push FCM (PushStatus luôn SKIPPED); chuông tự nạp lại mỗi phút thay cho push thời gian thực. Người gửi không nhận thông báo của chính mình.
  - Bậc thợ: số lỗi gần đây tính trong 30 ngày (Rework + Scrap chưa hủy). Mỗi công nhân chỉ một đề xuất chờ quyết định; đề xuất đã quyết định không đổi được (GBR-22).
  - JOB-04: chưa hoàn thiện cái nào trong N ngày thì chỉ gắn cờ khi đã quá hạn giao (tránh gắn cờ mọi đơn mới). Tính theo ngày lịch, không bỏ Chủ nhật. JOB-05 01:00: khóa giờ chạy `NOTIFICATION_CLEANUP_TIME` chưa seed nên dùng mặc định trong code.
  - Import nhân viên: cột cố định (Mã NV, Họ tên, Giới tính, Ngày sinh, SĐT, Vai trò, Mã tổ, Hình thức lương, Ngày vào làm, Mã chấm công), tối đa 500 dòng; mật khẩu tạm chỉ trả một lần ngay khi nhập.
- **Cần sửa trong tài liệu:** Report-3 UC17 (định dạng file import nhân viên), UC21 (công thức nguy cơ trễ), UC05 (không push FCM).
- **Trạng thái:** Mở

### DEV-ALL-6 · TH-16 In / xuất Excel chứng từ kho

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) · TH-16 · (chưa có PR)
- **Ảnh hưởng tới:** UC13 (phiếu nhập), UC40 (phiếu cấp), UC43 (phiếu xuất hàng); `GET .../{id}/excel` ở các controller Quản đốc, Thủ kho, Tổ trưởng, Kế toán
- **Code đang làm:**
  - Xuất theo từng phiếu (một trang A4 dọc: tiêu đề, thông tin chung, bảng dòng hàng, hàng chữ ký), không xuất cả danh sách. Danh sách vẫn xem trên màn hình.
  - Dữ liệu lấy qua dịch vụ chi tiết hiện có nên giữ nguyên quyền xem: tổ trưởng chỉ in được phiếu cấp của tổ mình (khác tổ → 403 / 404 như xem chi tiết).
  - Quản đốc in được phiếu nhập; Thủ kho in được cả ba loại; Kế toán in được phiếu xuất hàng.
- **Cần sửa trong tài liệu:** Report-3 UC13: ghi rõ "in" là tải file Excel để tự in, chưa có bản PDF.
- **Trạng thái:** Mở

### DEV-ALL-7 · Quản đốc sửa tổ / vai trò nhân viên và đặt bậc thợ trực tiếp

- **Ngày / Người / Task / PR:** 23/10/2026 · Claude (AI) theo yêu cầu của Minh · UC15, UC16 · (chưa có PR)
- **Ảnh hưởng tới:** `PUT manager/employees/{id}` (`ManagerUpdateEmployeeDto` thêm `Role`, `TeamId`); `POST admin|manager/grade-evaluations/set`, `GET .../workers`; form nhân viên và màn Bậc thợ ở FE
- **Tài liệu gốc ghi:** UC16: Quản đốc chỉ sửa hồ sơ cá nhân và mã chấm công, không đổi vai trò, tổ, kiểu lương. UC15 / UC50: bậc thợ chỉ đổi qua đề xuất của tổ trưởng rồi Admin / Quản đốc duyệt.
- **Code đang làm:**
  - Quản đốc sửa thêm tổ và vai trò: không gán được Admin / Quản đốc / Kế toán (403), vẫn không xem hay sửa được nhân viên có các vai trò đó (GBR-01), không đổi kiểu lương. Đổi tổ ghi nhật ký "Chuyển tổ"; đổi tổ hoặc vai trò làm token cũ hết hiệu lực. Các kiểm tra tổ trưởng / tổ phó (đúng loại tổ, không trùng người) dùng chung với Admin.
  - Đặt bậc trực tiếp (Admin và Quản đốc): tạo ngay một dòng lịch sử `APPLIED` (người đặt = người đăng nhập, lý do bắt buộc, hiệu lực mặc định hôm nay), cập nhật `CurrentGradeCode`, ghi AuditLog, báo công nhân. Đề xuất đang chờ của công nhân đó bị đóng thành `NOT_APPLIED` với ghi chú, báo người đề xuất. Mỗi người đặt tối đa một lần mỗi công nhân mỗi ngày (ràng buộc `UQ_GradeEval`); sai thì phải đợi sang ngày hoặc nhờ Admin.
  - Quản đốc vẫn không sửa mức tiền bậc A–D (chỉ Admin).
- **Cần sửa trong tài liệu:** Report-3 UC16 (quyền sửa của Quản đốc), UC15 / UC50 (đặt bậc trực tiếp).
- **Trạng thái:** Mở

### DEV-ALL-8 · Chỉ tiêu KPI theo từng ngày

- **Ngày / Người / Task / PR:** 24/10/2026 · Claude (AI) theo yêu cầu của Minh · UC19, FR 3.14 · (chưa có PR)
- **Ảnh hưởng tới:** schema (bảng mới `KpiDailyTarget`, viết lại `vw_KpiDailyResult`), `SaveKpiTargetDto` (vẫn nhập tổng cả kỳ; `WorkingDays` do BE tự tính), form lập KPI ở FE
- **Tài liệu gốc ghi:** Chỉ tiêu ngày = chỉ tiêu cả kỳ ÷ số ngày làm việc (chia đều).
- **Lý do:** Mấy ngày đầu vào đơn tổ may làm chậm hơn (công nhân chưa thạo), chia đều làm KPI ngày đầu luôn "không đạt".
- **Code đang làm:**
  - Lập / sửa KPI chỉ nhập đơn, mã hàng, tổ, kỳ và **tổng cả kỳ**. Chỉ tiêu từng ngày đặt sau, trên lịch KPI (DEV-ALL-9). `WorkingDays` = số ngày đã đặt KPI, chưa đặt thì = số ngày trong kỳ trừ Chủ nhật.
  - Đổi kỳ thì bỏ các ngày nằm ngoài kỳ mới; tổng cả kỳ mới không được nhỏ hơn tổng KPI các ngày còn lại (409).
  - `vw_KpiDailyResult`: có dòng cho mọi ngày có chỉ tiêu (chưa có hàng = 0) và ngày QC ngoài kế hoạch (chỉ tiêu, % đạt = NULL). KPI chưa đặt ngày giữ cách chia đều cũ. Cột "chỉ tiêu ngày" ở danh sách / chi tiết là trung bình.
  - DB đang chạy cần chạy thêm: CREATE TABLE `KpiDailyTarget` + CREATE OR ALTER VIEW `vw_KpiDailyResult` (lấy đúng khối trong `SQL/NX-MTD_Database.sql`).
- **Cần sửa trong tài liệu:** Report-3 UC19 (form lập KPI), FR 3.14 (công thức chỉ tiêu ngày), ERD (bảng mới).
- **Trạng thái:** Mở

### DEV-ALL-9 · Lịch KPI theo ngày (Tổng BTP và số còn lại để đặt KPI)

- **Ngày / Người / Task / PR:** 24/10/2026 · Claude (AI) theo yêu cầu của Minh · UC19, UC21, FR 3.14 · (chưa có PR)
- **Ảnh hưởng tới:** `GET manager|admin/kpi-targets/{id}/calendar`, `PUT manager/kpi-targets/{id}/daily-plan`; nút "Xem theo ngày" ở màn KPI mở lịch; không đổi schema
- **Tài liệu gốc ghi:** không có (yêu cầu bổ sung). Màn "So sánh BTP – KPI" làm trước đó (`/kpi/btp-compare`, Thủ kho và tổ trưởng xem được) đã bỏ, gộp vào lịch này.
- **Code đang làm:**
  - Lịch tháng kiểu tờ lịch (Thứ hai → Chủ nhật, Thứ bảy xanh, Chủ nhật cam). Quản đốc gõ KPI vào từng ô ngày, hoặc "Chia tăng dần" (3 ngày đầu 50% → 70% → 90% mức ổn định), "Chia đều", "Xóa các ngày chưa tới". Ngày đã qua không sửa được. Admin và KPI đã đóng chỉ xem.
  - **Tổng bán thành phẩm** = BTP đã cắt vào kho (giao dịch kho BTP `CUT_HANDOVER`) − hàng QA/QC đã nhập ra chuyền, tính theo (đơn, mã hàng) cho mọi tổ. **Số lượng còn lại để đặt KPI** = Tổng BTP − KPI đã đặt chưa ra chuyền (các ngày sau hôm nay + phần còn thiếu của hôm nay, của mọi KPI đang chạy cùng đơn và mã hàng). Giảm khi QA/QC nhập hàng ra chuyền.
  - Lưu bị chặn (409) khi Σ KPI các ngày > tổng cả kỳ, hoặc KPI chưa ra chuyền vượt số BTP còn lại (báo "tối đa N"). Đang giảm thì vẫn lưu được dù BTP đã thiếu từ trước.
  - Mỗi ô: KPI, thực tế của tổ (QA/QC), BTP còn sau ngày (ngày tương lai là dự báo theo KPI đã đặt), cờ "Sắp thiếu BTP" và "Chậm KPI".
  - Hạn chế: BTP là kho chung theo (đơn, mã hàng), không tách theo tổ may; Thủ kho và tổ trưởng không còn màn xem riêng.
  - Dữ liệu demo mục 19.6 (BTP): DEMO-DH001 cắt đủ 5 dòng trước ngày tổ may nhận (PC-DEMO-001) nên kho BTP về 0; DEMO-DH002 cắt 800 chưa cấp tổ may; DEMO-DH000 (đã hoàn thành) cắt rồi cấp hết cho tổ may. Thẻ kho chỉ thêm mới (trigger append-only), nên DB demo đang chạy chỉ được bổ sung, không sửa các đợt cắt cũ.
- **Cần sửa trong tài liệu:** thêm lịch KPI vào Report-3 (UC19 / UC21) và ma trận quyền.
- **Trạng thái:** Mở

### DEV-ALL-10 · Đơn chờ khai báo NVL (Quản đốc) và màn NVL chờ nhận (Thủ kho)

- **Ngày / Người / Task / PR:** 24/10/2026 · Claude (AI) theo yêu cầu của Minh · UC09 (phần NVL), UC37, UC38 · (chưa có PR)
- **Ảnh hưởng tới:** `GET admin|manager/order-materials/pending-orders`, `GET warehouse-keeper/incoming-materials`; màn "NVL của đơn" và màn mới "NVL chờ nhận"; thông báo; không đổi schema
- **Tài liệu gốc ghi:** Admin tạo đơn → Quản đốc nhận thông báo "Có đơn hàng mới" rồi tự vào NVL của đơn chọn đơn. Thủ kho lập phiếu nhập bằng cách tự chọn đơn / đơn mua; không có danh sách việc chờ.
- **Lý do:** Quản đốc không thấy đơn mới ở đâu để khai báo NVL; Thủ kho không biết khách sẽ cấp hoặc đơn mua đã đặt.
- **Code đang làm:**
  - Màn "NVL của đơn" có bảng **Đơn hàng chờ khai báo / mua NVL** (đơn NEW / IN_PRODUCTION có NVL chưa về đủ, đơn chưa khai báo NVL lên đầu). Bấm Mở đơn thì chọn đơn; đơn đang xem nằm trên đường dẫn `?orderId=`.
  - Thông báo "Có đơn hàng mới" (gửi Quản đốc khi Admin tạo đơn) giờ có liên kết tới `/warehouse/order-materials?orderId=…`.
  - Màn **NVL chờ nhận** (chỉ Thủ kho): (1) NVL khách cấp = số khách cấp đã khai báo − số đã nhận (phiếu nhập đã xác nhận), kèm ngày hẹn, quá hẹn tô đỏ; (2) dòng đơn mua đã đặt hàng (ORDERED / PARTIALLY_RECEIVED) = đặt − đã nhận − đã chốt không bù. Nút Lập phiếu nhập mở form phiếu nhập điền sẵn nguồn, đơn / đơn mua, dòng NVL và số còn phải nhận.
  - Thông báo cho Thủ kho: khi Quản đốc khai báo NVL khách cấp (hoặc đổi số khách cấp / ngày hẹn); khi Quản đốc đặt hàng đơn mua với nhà cung cấp.
  - Lưu ý: đơn mua chỉ vào danh sách chờ nhận sau khi Quản đốc bấm Đặt hàng (trạng thái ORDERED); đơn mua mới tạo (chờ chốt) chưa hiện. Phiếu nhập đang chờ xác nhận chưa trừ vào số còn phải nhận.
- **Cần sửa trong tài liệu:** Report-3 UC09 / UC37 (thêm màn NVL chờ nhận và danh sách đơn chờ khai báo), ma trận quyền (Thủ kho: NVL chờ nhận).
- **Trạng thái:** Mở

### DEV-ALL-11 · Chuyển code sang database mới của Morgan (24/10/2026)

- **Ngày / Người / Task / PR:** 25/10/2026 · Claude (AI) theo yêu cầu của Minh · toàn hệ thống · (chưa có PR)
- **Ảnh hưởng tới:** `SQL/NX-MTD_Database.sql` (thay nguyên file), `be/Domain/Entities/*` (scaffold lại), hầu hết dịch vụ / DTO / validator, giao diện kho – cắt – đơn hàng – mã hàng, test.
- **Tài liệu gốc ghi:** script cũ: định mức nhập theo từng đơn (`OrderMaterialNorm`), dòng đơn lưu màu / size, phiếu nhập có số thiếu / lỗi, NVL khách cấp có ngày hẹn, `KpiDailyTarget` cho lịch KPI theo ngày.
- **Code đang làm (khác tài liệu cũ):**
  - **Mã hàng có biến thể, thành phần và định mức** (`ProductVariant`, `ProductComponent`, `ProductComponentMaterial`). Admin khai ở màn Mã hàng → nút "Định mức" (`GET|PUT admin/products/{id}/spec`). Dòng đơn trỏ `ProductVariantId`; Admin lưu đơn với màu × size chưa khai báo thì hệ thống **tự tạo biến thể** (ACTIVE), định mức khai bổ sung sau. Vải cần của lệnh cắt tính từ `ProductComponentMaterial` (chi tiết PANEL, NVL loại vải); NVL của đơn so "cần theo định mức" với số Quản đốc khai.
  - **Số lần giao dự kiến** thay ngày hẹn: `OrderMaterial.ExpectedDeliveryCount` (bắt buộc ≥ 1 khi khách cấp), `PurchaseOrder.ExpectedDeliveryCount` (nhập khi đặt hàng). Màn NVL chờ nhận hiện "đã nhận / dự kiến".
  - **Thiếu hàng tự tính, Thủ kho không nhập số thiếu / số lỗi** (cột đã bỏ). Khi phiếu nhập được xác nhận mà số phiếu đã xác nhận ≥ số lần giao dự kiến (mặc định 1) và dòng còn thiếu (đặt hoặc khách cấp − đã nhận − đã chốt không bù > 0) thì hệ thống sinh đơn SHORT_DELIVERY cho Quản đốc, số thiếu = phần còn thiếu. Dòng đã có đơn thiếu đang chờ không sinh thêm. Phiếu bổ sung = phiếu có `ShortageRequestId`.
  - **Cắt bù theo chi tiết**: `WorkOrderLine/RequestLine/CuttingLayLine/CutHandoverLine/MaterialIssueLine/StocktakeLine/StockTransaction.ProductComponentId`. Tổ may chọn chi tiết PANEL của mã hàng (không gõ tên); kho BTP tách tồn "cả bộ" và "chi tiết lẻ"; tồn tổ may đang giữ chỉ tính bộ đủ. Vải cắt bù = số lượng × định mức ÷ số chi tiết trên một sản phẩm.
  - **Đăng nhập bằng `Employee.EmployeeCode`** (`Account.Username` đã bỏ). **Thông báo**: `RefTable/RefId` + `ReadAt` (`IsRead`, `Source`, `MaterialType`, `IsDelayRisk` là cột tính, code không ghi). **Đơn giá** luôn qua `PieceRate` (`OutputRecord`, `DefectRecord.PieceRateId`). **Bảng lương**: file Excel ở `Attachment` (PAYROLL / IMPORT_FILE), tổng = Σ NetPay, lý do mở lại đọc từ `AuditLog` (UNLOCK). **Suất ăn** tổng qua `vw_DailyMealTotal`. **Xe**: `DriverName` chỉ có khi tài xế không phải nhân viên. **Tổ cắt** của phiếu bàn giao / trả vải lấy từ lệnh cắt / phiếu cấp.
  - **Gỡ KPI theo ngày** (script mới không có bảng `KpiDailyTarget`) và **tạm bỏ dữ liệu demo 19.3–19.6** (BTP, KPI, xe, suất ăn do Claude thêm); script mới chỉ có 19.1–19.2. Code lịch KPI (`KpiCalendarService`, `KpiCalendarDrawer`, `KpiMonthGrid`, endpoint `calendar` / `daily-plan`) còn trong git: commit `2e047a2` và các commit trước đó. Khôi phục = thêm lại bảng `KpiDailyTarget` + `vw_KpiDailyResult` vào script (xin Morgan) rồi lấy lại các file đó. Nút "Xem theo ngày" quay về bảng kết quả từng ngày của `vw_KpiDailyResult`.
  - Dữ liệu demo mới nhất phải dựng lại từ script; không có lệnh nâng cấp database cũ.
- **Cần sửa trong tài liệu:** Report-3 (UC09, UC10 thêm định mức / biến thể, UC37 bỏ số thiếu / lỗi và thêm số lần giao dự kiến, UC19, UC24 chi tiết lẻ, lương, suất ăn); ERD.
- **Trạng thái:** Đã làm

### DEV-ALL-16 · Chuyển code sang database 29/10 và các mục "Doing" của sheet (29/10/2026)

- **Ngày / Người / Task / PR:** 29/10/2026 · Claude (AI) theo yêu cầu của Minh · nhiều luồng · cùng nhánh `feature/ALL-missing-features`
- **Đổi schema:** script chính `SQL/NX-MTD_Database.sql` khớp bản 29/10 của nhóm (đã áp patch `SQL/patches/2026-10-29_db_29_10.sql` lên `NXMTD_demo5`; chạy lại không lỗi). Bản này **không có** 3 patch 28/10 của nhánh này nên đã xóa `2026-10-28_grade_level_code.sql`, `end_of_order.sql`, `dispatch_approval.sql`.
  - `ProductComponent` bỏ `SortOrder`; `ProductComponentMaterial` bỏ `QtyPerGarment`, `WastagePercent`; `ProductVariant`, `Material` thêm `LengthCm`, `WidthCm`; bỏ `vw_OrderMaterialNorm`, `vw_WorkOrderFabricNeed`; thêm `vw_RecutFabricNeed`.
  - Hoàn lại về bản gốc: bậc thợ `CHAR(1)` A–D (bỏ `GradeLevelCode`), `CK_DN_Status` và giữ chỗ `vw_StockBalance` chỉ `PENDING`, `CK_DR_Reason` bỏ `END_OF_ORDER_MISMATCH`, `CK_Request_Type` bỏ `OVERTIME`, bỏ khóa `KPI_OT_AUTO_THRESHOLD_PCT`.
- **Chức năng bị gỡ / thu nhỏ so với DEV-ALL-15 (code còn trong git, khôi phục được khi DB có lại các cột / bảng này):**
  - Bậc thợ động (bậc E, F… do Admin thêm): về 4 bậc cố định; vẫn sửa tiền bậc theo ngày hiệu lực.
  - Đề xuất tăng ca khi KPI không đạt: "Kết thúc đơn" chỉ gửi thông báo cho Quản đốc và tổ trưởng của tổ kèm % thiếu và gợi ý (thiếu không quá ngưỡng thì nên tăng ca, thiếu nhiều thì tổ trưởng quyết định); phiếu hàng hỏng lệch ghi lý do `OTHER`, ghi chú "Lệch kiểm cuối đơn".
  - Xuất hàng 2 bước duyệt: về `PENDING → IN_DELIVERY`; vẫn bắt buộc ảnh phiếu xuất có Quản đốc ký (Thủ kho chụp ở trạng thái chờ xuất) và ảnh biên bản giao có khách ký.
  - Lượng vải theo định mức: lệnh cắt thường **không** kiểm đủ vải khi lập, không còn "xem trước vải", tab "Vải theo đơn", so sánh thực dùng với định mức, cột "Cần theo định mức" ở NVL của đơn. Chi tiết lệnh cắt chỉ còn đã cấp / khả dụng / đã nhận / đã trả / thực dùng; Thủ kho tự nhập số cấp. Lệnh cắt bù ước tính số mét từ dài × rộng chi tiết và khổ vải (`RecutFabricEstimator`, cùng công thức `vw_RecutFabricNeed`) so với kho khả dụng + vải tổ cắt đang giữ; thiếu kích thước thì bỏ qua kiểm.
- **Code đang làm theo sheet (tab "Doing"):**
  - Thành phần và định mức NVL do **Kế toán và Admin** nhập (`/accountant/products`: danh sách + định mức, không sửa mã hàng, không đơn giá); tab Màu – size chỉ đọc (màu – size do đơn hàng tạo), chỉ nhập kích thước thành phẩm; bỏ cột Thứ tự, Định mức / SP, % hao hụt.
  - Tồn kho: nhãn "Đang giữ chỗ" → "Đã lên phiếu". Hộp "Đơn cần xử lý": trạng thái có "Tất cả" (`status=All`). Đơn hàng: một mã hàng chỉ khai một khối / một đơn giá (FE loại mã đã chọn, validator chặn). NVL có thêm dài / rộng (khổ vải).
  - "NVL của đơn": chỉ hiện bảng chi tiết khi đã chọn đơn. Dòng "Nhật ký thay đổi" của sheet để trống nên không làm.
- **Cần sửa trong tài liệu:** `docs/NX-MTD_Database.dbml`, `NX-MTD_Database_Mo_ta.md` (Morgan cập nhật theo script 29/10), Report-3 (định mức không lượng vải, lệnh cắt không kiểm vải).
- **Trạng thái:** Đã làm

### DEV-ALL-15 · Sửa theo sheet ghi chú của Minh (28/10/2026)

> **Cập nhật 29/10 (DEV-ALL-16):** bậc thợ động, đơn tăng ca, xuất hàng 2 bước duyệt và so vải thực dùng với định mức bên dưới đã bị gỡ / thu nhỏ khi theo database 29/10.

- **Ngày / Người / Task / PR:** 28/10/2026 · Claude (AI) theo yêu cầu của Minh · nhiều luồng · PR #21
- **Đổi schema (có patch riêng, đã áp lên `NXMTD_demo5`; script chính `SQL/NX-MTD_Database.sql` đã cập nhật):**
  - `SQL/patches/2026-10-28_grade_level_code.sql`: bảng `GradeLevelCode` (danh mục bậc thợ), mã bậc `VARCHAR(5)` ở `GradeLevel` / `Employee` / `GradeEvaluation`, bỏ 3 CHECK cứng A–D, thay bằng khóa ngoại.
  - `SQL/patches/2026-10-28_end_of_order.sql`: lý do `END_OF_ORDER_MISMATCH` ở `CK_DR_Reason`, loại đơn `OVERTIME` ở `CK_Request_Type`, khóa `KPI_OT_AUTO_THRESHOLD_PCT` (mặc định 10) ở `SystemSetting`.
  - **Cần Morgan cập nhật** `docs/NX-MTD_Database.dbml` và `NX-MTD_Database_Mo_ta.md` (còn là bản 25/10).
- **Code đang làm (khác tài liệu / bản trước):**
  - **Menu và route theo loại tổ**: Tổ trưởng / Tổ phó / Công nhân của tổ cắt chỉ thấy Lệnh cắt, Bàn cắt, Bàn giao BTP; tổ may chỉ thấy giao việc, sản lượng, hàng hỏng, BTP của tổ. BE trả 403 (`CuttingTeamOnlyAttribute`) nếu tổ may gọi API của tổ cắt. Admin không có "Ngày công của tôi".
  - **Lệnh cắt theo đúng swimlane (BTP vào kho → trả vải thừa → so sánh → Quản đốc xem kết quả)**: OPEN → CUTTING (bàn cắt đầu tiên) → **COMPLETED khi tổ cắt bấm "Cắt xong"** (`WorkOrderService.FinishCuttingAsync`): không còn phiếu bàn giao / phiếu trả vải chờ kho, mọi BTP đã cắt được kho xác nhận, cắt thiếu kế hoạch thì nêu lý do. Lúc đó hệ thống so vải thực dùng (nhận − trả đã xác nhận) với định mức cho số đã cắt, báo Quản đốc; chi tiết lệnh hiện cột Đã trả / Thực dùng / Định mức theo đã cắt / Chênh lệch. Kho nhận BTP đủ KHÔNG còn tự hoàn thành lệnh. Bỏ `CompleteAsync` của Quản đốc và nút "Đóng lệnh". Kiểm tra vải khi lập lệnh trừ phần vải các lệnh cắt khác đã giữ chỗ, chặn dòng đơn chưa có định mức vải thân, xem trước vải ngay trong form, tab "Vải theo đơn".
  - **KPI**: chỉ tiêu tối đa = BTP còn trong kho + BTP tổ đã nhận chưa làm xong − phần còn phải làm của KPI khác (form hiện số này). **Chỉ đánh giá cuối đơn**: bỏ tự đóng theo ngày hết kỳ và xem theo ngày; Quản đốc bấm "Kết thúc đơn" → so sản lượng báo ở công đoạn cuối với QC đạt + hàng hủy, phần lệch ghi `DefectRecord` (SCRAP, lý do "Lệch kiểm cuối đơn") theo tỉ lệ sản lượng từng công nhân, chốt Đạt / Không đạt và đóng KPI. KPI không đạt: thiếu ≤ ngưỡng (10%) tự duyệt đơn tăng ca; thiếu hơn do tổ trưởng của tổ duyệt / từ chối (loại đơn `OVERTIME`, hiện ở "Đơn của tôi" của tổ). Đơn tăng ca chỉ là quyết định; giờ OT tính lương vẫn từ máy chấm công.
  - **Bậc thợ động**: Admin thêm / sửa / ngừng dùng / xóa (bậc chưa ai dùng) trong "Danh mục bậc"; sửa / xóa mức tiền bậc chưa có hiệu lực; mọi ô chọn bậc lấy từ API. Đặt bậc trực tiếp: chọn tổ → công nhân, hiện bậc hiện tại.
  - **Tài khoản**: Quản đốc quản lý mọi người trừ Admin và Kế toán (thêm, sửa kể cả kiểu lương, nhập Excel, nghỉ việc, khóa / mở khóa / đặt lại mật khẩu).
  - **Khác**: Khách hàng và Nhà cung cấp bắt buộc SĐT, email, địa chỉ (chỉ ở FE + validator, cột DB vẫn NULL); duyệt đơn giá công đoạn có tab "Tất cả", Admin không thấy Nháp; nút "Thêm công đoạn"; trang chủ có thông báo mới và (Admin) doanh thu; tìm kiếm tức thì ở các danh sách; bộ lọc mặc định "Tất cả"; "Tay áo" giữ một chi tiết × 2 (màn cắt bù ghi chú gồm tay trái + tay phải).
  - **Thông báo hệ thống (chỉ báo người phải xử lý tiếp; chuông tự nạp 30 giây và bật toast khi có mới):** lệnh cắt mới → tổ trưởng cắt + Thủ kho (cấp vải), sửa / hủy → tổ cắt; phiếu cấp vải / BTP chờ nhận → tổ nhận, bị từ chối → Thủ kho lập phiếu; bàn giao BTP chờ → Thủ kho, được xác nhận / từ chối → tổ cắt, lệnh cắt đủ kế hoạch → Quản đốc; phiếu nhập chờ xác nhận → Quản đốc, bị trả lại → Thủ kho; phiếu trả vải xác nhận / từ chối → tổ cắt; KPI giao / hủy → tổ trưởng tổ may. Thêm `INotificationService.NotifyTeamLeadersAsync`. Các luồng đã có sẵn (đơn mua, kiểm kê, xuất hàng, thành phẩm, giao việc, hàng hỏng, đơn từ) giữ nguyên.
  - **Xuất hàng có bước duyệt** (đổi DB: `CK_DN_Status` thêm PENDING_APPROVAL, APPROVED; `vw_StockBalance` giữ chỗ cả hai; patch `SQL/patches/2026-10-28_dispatch_approval.sql`): Quản đốc lập (PENDING) → Thủ kho lập phiếu xuất chốt số xuất thực tế ≤ số đặt (PENDING_APPROVAL) → Quản đốc duyệt (APPROVED) hoặc trả lại có lý do (về PENDING) → Thủ kho in, chụp ảnh phiếu có Quản đốc ký, xuất (IN_DELIVERY). Thủ kho vẫn từ chối được ở PENDING; Quản đốc hủy được đến khi hàng rời kho. **Ảnh phiếu xuất đã ký bắt buộc khi xuất và ảnh biên bản giao có khách ký bắt buộc khi Kế toán xác nhận khách nhận.** Số xuất sau khi Thủ kho giảm là trần mới nếu bị trả lại (không lưu riêng số Quản đốc đặt ban đầu).
  - **NVL lỗi** (`DefectiveMaterialRequestHandler`): Quản đốc duyệt → kiểm tồn từng NVL; đủ thì tự tạo đơn Xin NVL cho tổ cắt (Thủ kho cấp bù), thiếu thì tự tạo đơn mua chờ chốt cho phần thiếu (gắn `SourceRequestId`); kết quả ghi ở `ResultNote` và báo Quản đốc / Thủ kho.
  - **Nhận thành phẩm → KPI**: Thủ kho xác nhận phiếu bàn giao thành phẩm thì so số thành phẩm kho đã nhận của đơn + mã hàng với KPI đang hoạt động và báo Quản đốc đạt / chưa đạt (chỉ báo, đóng KPI vẫn qua "Kết thúc đơn").
  - **MaterialStatus**: chốt "không bù" NVL mua từ NCC không còn làm đơn hàng COMPLETE (giữ PARTIAL, đơn mua vẫn CLOSED_SHORT); NVL khách cấp giữ như cũ.
  - **Giờ chốt suất ăn cấu hình được**: Admin đổi giờ nhắc (mặc định 08:15) và giờ chốt (mặc định 08:30) ở "Giờ chốt suất ăn" (`SystemSetting` MEAL_REMINDER_TIME / MEAL_CUTOFF_TIME, giờ chốt trong khoảng 05:00–11:00, nhắc sớm hơn chốt, ghi nhật ký, có hiệu lực ngay vì xóa cache đọc). Job JOB-02 / JOB-03 và kiểm tra khóa của `MealService` đã đọc khóa này sẵn; thông báo và chữ trên giao diện không còn ghi cứng 08:30. Trigger DB chỉ dựa trạng thái ngày (OPEN) nên không phụ thuộc giờ; chỉ câu thông báo lỗi trong trigger còn ghi "08:30".
  - **Khách hàng có trạng thái** (đổi DB: `Customer.Status` ACTIVE / DISCONTINUED như Supplier; patch `SQL/patches/2026-10-29_customer_status.sql`): Admin "Ngừng hợp tác" / "Hợp tác lại" (`CustomerService.DiscontinueAsync/ReactivateAsync`, ghi nhật ký), lọc theo trạng thái; tạo đơn hoặc đổi sang khách ngừng hợp tác bị chặn (`CUSTOMER_NOT_ACTIVE`), đơn cũ giữ khách cũ vẫn sửa được.
  - **Nhập liệu**: ô Màu (tạo đơn, tab Màu – size của định mức) gợi ý màu đã khai ở các mã hàng (`GET common/order-lookups/product-colors`, gõ không dấu "đ" ra "Đen", vẫn nhập được màu mới); NCC bắt buộc "Loại NVL cung cấp" (chỉ ở ứng dụng, cột DB vẫn NULL được); mã hàng gọi là "Ngừng sản xuất" / "Sản xuất lại"; tab Định mức NVL có tìm kiếm, lọc theo thành phần / NVL / màu / size và phân trang.
  - **Doanh thu** vẫn theo SL hoàn thiện đã nhập kho thành phẩm × đơn giá CMT (không theo SL đã giao).
- **Cần sửa trong tài liệu:** Report-3 (KPI cuối đơn, đơn tăng ca, danh mục bậc, phạm vi tài khoản Quản đốc), `.dbml` / mô tả DB.
- **Trạng thái:** Đã làm

### DEV-ALL-14 · Chuyển code sang database bản 26/10 (27/10/2026)

- **Ngày / Người / Task / PR:** 27/10/2026 · Claude (AI) theo yêu cầu của Minh · kho, mua hàng, cắt, may · PR #20
- **Ảnh hưởng tới:** `SQL/NX-MTD_Database.sql` (bản 26/10 + mục demo 19.3 do Claude viết thêm), `StockKey` / `StockRepository` (bỏ `@MaterialColor` của `usp_Stock_Post`), `MaterialService`, `OrderMaterialService`, `PurchaseOrderService`, `MaterialReceiptService`, `MaterialIssueService`, `StocktakeService`, `CuttingLayService`, `FabricPlanner`, `ProductSpecService`, `WorkAllocationService`, `OutputService`, `QcBatchService`, `InventoryService` và các màn NVL / định mức / đơn mua / phiếu / bàn cắt / kiểm kê / giao việc / BTP của tổ.
- **Tài liệu gốc ghi:** bản 25/10: mỗi dòng NVL có `MaterialColor` riêng (định mức, NVL của đơn, đơn mua, phiếu nhập / cấp, tồn kho, bàn cắt); `WorkAllocation` có `PieceQty` / `ConfirmedPieceQty`; view `vw_TeamPieceHolding`.
- **Code đang làm (khác bản cũ):**
  - **Màu NVL là một phần của NVL** (`Material.Color`, `''` = không phân màu): cùng loại vải khác màu là hai NVL (`UQ_Material_NameType` = tên + loại + màu). Chọn NVL là đã chọn màu nên các form bỏ ô màu; dòng đơn mua tồn kho dùng chung chỉ nhập màu khi thêm NVL mới. Danh mục NVL thêm cột / ô Màu; đổi màu NVL đã dùng (định mức, NVL của đơn, chứng từ, tồn kho) bị chặn. Thẻ kho, tồn, tính vải cần và vải tổ cắt giữ khớp theo `MaterialId`.
  - **Bàn cắt chỉ chọn vải** (bỏ `FabricColor`): vải phải là vải chi tiết PANEL trong định mức của các dòng đơn trên bàn; dòng cắt bù phải dùng đúng vải của bàn (kiểm trước, báo rõ, trigger 50049 là chốt chặn).
  - **Giao việc không còn đếm BTP giao kèm** (DB: mỗi công đoạn nhận riêng từng thành phần nên không đếm được BTP theo bộ đủ): chỉ còn số lần làm. Trần giao = số bộ BTP tổ đã nhận (phiếu cấp BTP đã nhận, dòng bộ đủ) qua `TeamPieceQueries.ReceivedSets`, đúng công thức trigger 50050. `Operation.UsesSemiFinished` chỉ để tham khảo (hiện thẻ "Dùng BTP").
  - **Trang "BTP của tổ" đổi nghĩa**: `vw_TeamPieceHolding` đã bỏ nên trang hiện số bộ đã nhận từ kho, QC đạt, hàng hủy và còn trên chuyền (không còn "tổ đang giữ" trừ số giao công nhân). Trần số lượng QC / báo sản lượng đọc số bộ đã nhận từ phiếu cấp BTP.
  - **Validate thêm trước khi tới trigger:** NVL trùng theo màu (nêu rõ NVL và màu); NVL của đơn phải có số cần hoặc số khách cấp > 0; dòng phiếu cấp NVL không lẫn dòng BTP và ngược lại; chi tiết cấp BTP / kiểm kê BTP phải là dòng định mức vải của đúng màu × size (50041); giao việc chỉ công đoạn may đang dùng, tổ phải đã nhận BTP, phiếu giao không mang lý do thu hồi; xác nhận giao việc từ 1 đến số trên phiếu, lệch phải có lý do.
  - **Dữ liệu demo 19.3** (chạy lại không nhân đôi): bù thẻ kho cho dữ liệu 19.1 qua `usp_Stock_Post` (phiếu nhập, cấp BTP, bàn giao thành phẩm…), tồn đầu kỳ, đơn **DEMO-DH003** với mỗi bước xác nhận có sẵn một phiếu đang chờ (xem `docs/DEMO_SCRIPT.md`).
- **Cần sửa trong tài liệu:** Report-3 (UC24 trang BTP của tổ, UC53–UC55 / UC60 không còn BTP giao kèm, UC38 màu NVL); `docs/NX-MTD_Database.dbml` và `NX-MTD_Database_Mo_ta.md` còn là bản 25/10 (Minh chưa gửi bản 26/10) — mô tả `vw_TeamPieceHolding` và các cột màu đã lỗi thời.
- **Trạng thái:** Đã làm

### DEV-ALL-13 · Chuyển code sang database bản 25/10 (26/10/2026)

- **Ngày / Người / Task / PR:** 26/10/2026 · Claude (AI) theo yêu cầu của Minh · kho, cắt, may, công đoạn · PR #19
- **Ảnh hưởng tới:** `SQL/NX-MTD_Database.sql` (thay bằng bản 25/10; thêm `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md`), `StockService`, `StockRepository`, `StocktakeService`, `WorkAllocationService` (thay `WorkerPieceMovementService`), `OutputService`, `OperationService`, `ProductSpecService`, các dịch vụ cắt / cấp BTP, giao diện Giao việc, Công đoạn, Sản lượng, Kiểm kê.
- **Tài liệu gốc ghi:** bản 24/10: thẻ kho tự ghi từng dòng, tồn tính lại từ thẻ kho; BTP giao / thu hồi cho công nhân theo dòng đơn (`WorkerPieceMovement`); trần sản lượng theo dòng đơn.
- **Code đang làm (khác bản cũ):**
  - **Ghi kho chỉ qua `dbo.usp_Stock_Post`** (trigger chặn ghi thẳng, 50047): `StockService.PostAsync` vẫn kiểm trước cả lô bằng `StockBalance` để báo đủ mọi mặt hàng thiếu, rồi gọi thủ tục cho từng dòng chứng từ trong transaction của caller; thủ tục khóa dòng tồn, chặn tồn âm (50048) và điền `BalanceAfter`. `sp_getapplock` còn dùng cho bước giữ chỗ (`EnsureAvailableAsync`). **Kiểm kê** lưu `StockBalanceId`; mặt hàng chưa có dòng tồn thì tạo dòng tồn 0.
  - **Cắt bù theo dòng định mức (chi tiết × NVL × màu của đúng màu × size)**: `ProductComponentId` → `ProductComponentMaterialId` ở dòng đơn từ, lệnh cắt, bàn cắt, bàn giao BTP, phiếu cấp BTP và `StockBalance`. Tổ may chọn "Tay áo – Vải gió Đen"; bàn cắt bù phải cắt đúng vải của dòng định mức (50049); kho BTP tách tồn theo dòng đó. Mã hàng: lưu định mức theo kiểu **cập nhật / thêm / xóa** (giữ `ProductComponentMaterialId`), không xóa rồi tạo lại; dòng định mức đã được dùng không xóa được, thành phần đã dùng thì ngừng dùng.
  - **Giao việc thay giao / thu hồi BTP** (`WorkAllocation`): mỗi lần giao là số lần làm một công đoạn × màu × size cho một công nhân, kèm BTP nếu công đoạn dùng BTP (`Operation.UsesSemiFinished`). Tổng số lần giao của công đoạn ≤ số bộ BTP tổ đã nhận (50050); BTP giao kèm ≤ BTP tổ giữ (50053); BTP của tổ chỉ giảm theo BTP giao kèm, không giảm theo số lần. **Trần sản lượng theo từng công nhân × công đoạn** (`vw_WorkerOutputCap`): chưa được giao thì không báo được, DB chặn cứng (50052); `OutputService` bỏ trần cấp tổ cũ. Màn Giao việc hiện bảng chia việc (`vw_OperationAllocationProgress`) kèm số đã làm; tìm được theo tên công đoạn to.
  - **Công đoạn to** (`OperationGroup`), **công đoạn ↔ chi tiết** (`OperationComponent`), **cờ giao kèm BTP** (đã bỏ ở DEV-ALL-50): sửa ở màn Công đoạn và đơn giá; nhập Excel không đổi các trường này. `OperationAssignment.CopiedFromAssignmentId` đã bỏ (sao chép phân công vẫn chạy, chỉ không lưu nguồn).
  - Đã thay một phần ở DEV-ALL-14 (bản 26/10 bỏ BTP giao kèm và `vw_TeamPieceHolding`).
- **Cần sửa trong tài liệu:** Report-3 (UC24, UC40–UC44, UC52–UC55, UC60: giao việc theo công đoạn, trần sản lượng theo công đoạn, kho BTP theo chi tiết × vải); ERD.
- **Trạng thái:** Đã làm

### DEV-ALL-12 · Đối chiếu màn hình luồng chính với swimlane (25/10/2026)

- **Ngày / Người / Task / PR:** 25/10/2026 · Claude (AI) theo yêu cầu của Minh · UC37, UC39, UC43, UC44, UC45–UC47, UC51–UC57 · (chưa có PR)
- **Ảnh hưởng tới:** nhập kho, cắt, may, xuất hàng; chi tiết xem `docs/SO_SANH_SWIMLANE.md`.
- **Tài liệu gốc ghi:** swimlane và UC37 (bản v25) cho Thủ kho nhập số đạt, thiếu, lỗi; luồng xuất hàng "Thủ kho lập → Quản đốc xác nhận → Thủ kho xuất" (UC45–UC46) và "Quản đốc lập → Thủ kho chuẩn bị → Quản đốc duyệt → Thủ kho xuất" (III.4).
- **Code đang làm:**
  - Đã sửa theo swimlane: tổ may xác nhận nhận BTP thì đơn tự sang IN_PRODUCTION (nút của Admin vẫn dùng); tổ cắt rút phiếu bàn giao BTP khi Thủ kho chưa nhận; Quản đốc chỉ xác nhận phiếu nhập khi có ảnh chứng từ; ghi hàng hủy (Scrap) thì mở luôn form đơn cắt bù; tổ cắt có form đơn "NVL lỗi"; đặt KPI bị chặn khi tổng KPI vượt BTP đã vào kho; Quản đốc đóng lệnh cắt (kèm lý do khi BTP vào kho chưa đủ kế hoạch).
  - **Còn lệch (cần quyết định):** (1) Thủ kho không nhập thiếu / lỗi — quyết định của Minh, theo script mới; swimlane và UC37 v25 cần Morgan cập nhật. (2) **Chưa có bước Quản đốc duyệt phiếu xuất**: `DispatchNote.Status` chỉ có PENDING / REJECTED / CANCELLED / IN_DELIVERY / DELIVERED / PARTIALLY_DELIVERED và bảng không có cột người duyệt, nên không làm được nếu không sửa script của Morgan. Đề xuất cho Morgan: thêm trạng thái `APPROVED` vào `CK_DN_Status` và hai cột `ApprovedBy INT NULL`, `ApprovedAt DATETIME2(0) NULL` (kèm ràng buộc `Status IN ('APPROVED','IN_DELIVERY',...) → ApprovedBy NOT NULL`); khi có, code đổi: Quản đốc lập (PENDING) → Thủ kho gửi duyệt → Quản đốc duyệt / trả lại có lý do → Thủ kho in và xuất. (3) In phiếu xuất là Excel (swimlane ghi PDF), ảnh phiếu ký chưa bắt buộc, Kế toán chưa có ô ghi chú khi xác nhận giao.
- **Cần sửa trong tài liệu:** swimlane III.1 (Thủ kho không nhập thiếu / lỗi), III.4 (bước duyệt phiếu xuất, nếu Morgan thêm trạng thái).
- **Trạng thái:** Mở

### DEV-ALL-17 · Khôi phục bậc thợ động (31/10/2026)

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) theo yêu cầu của Minh · UC50 · cùng nhánh `feature/ALL-missing-features`
- **Tài liệu gốc ghi:** Report-3 / AI_Context: bậc thợ A–D cố định. DEV-ALL-16 đã hoàn lại về `CHAR(1)` A–D khi theo database 29/10.
- **Code đang làm:** khôi phục phần của DEV-ALL-15 (commit `e8e66e0`): bảng `GradeLevelCode` (danh mục bậc), mã bậc `VARCHAR(5)` ở `GradeLevel` / `Employee` / `GradeEvaluation`, khóa ngoại thay cho CHECK A–D; Admin thêm / sửa tên và thứ tự / ngừng dùng / xóa bậc chưa dùng; sửa / xóa mức tiền bậc chưa hiệu lực. FE: tab "Danh mục bậc" ở màn Bậc thợ, các ô chọn bậc lấy từ danh mục.
- **Đổi schema:** `SQL/NX-MTD_Database.sql` sửa lại theo bản có `GradeLevelCode` (khác bản 29/10 của nhóm ở 3 chỗ này); DB đã dựng cần chạy `SQL/patches/2026-10-28_grade_level_code.sql` (chạy lại không lỗi). Cần nhóm DB xác nhận trước khi hợp nhất với bản 29/10.
- **Cần sửa trong tài liệu:** Report-3 UC50, AI_Context mục 56 (bậc A–D), NX-MTD_Database.dbml / Mo_ta (`GradeLevelCode`, kiểu cột mã bậc).
- **Trạng thái:** Mở

### DEV-ALL-18 · Tổ chức lại thư mục backend theo module (31/10/2026)

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) theo yêu cầu của Minh · tổ chức code · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Tài liệu gốc ghi:** Coding Rules 3.1: `Application/Services`, `Interfaces`, `DTOs`, `Validators` là thư mục phẳng; 3.7: cấu hình EF bằng `IEntityTypeConfiguration<T>`.
- **Code đang làm:**
  - Mỗi thư mục trên chia thư mục con theo module: Shared, Auth, Hr, Orders, Requests, Warehouse, Cutting, Purchasing, Production, Attendance, Finance. `IUnitOfWork`, `IGenericRepository` giữ ở gốc `Interfaces/`. **Namespace giữ theo tầng** (VD `NX_MTD.Application.Services`, không có đoạn module), nên không phải sửa `using` ở nơi dùng; các service từng nằm trong `Services/Hr|Orders|Production|Purchasing|Requests` đã đổi từ namespace lồng về namespace phẳng.
  - `NxMtdDbContext.OnModelCreating` (2651 dòng) tách thành 88 file `Infrastructure/Data/Configurations/<Entity>Configuration.cs`, nạp bằng `ApplyConfigurationsFromAssembly`; mô hình EF so sánh trước / sau giống hệt. Lưu ý: nếu scaffold lại bằng `--force` thì các file này sẽ bị ghi đè, cần chuyển cấu hình mới vào đây.
  - Tách các method quá 40 dòng (mới làm `FinanceService.CalculateAsync`, `OutputService.SaveAsync`; còn 37 method).
- **Cần sửa trong tài liệu:** Coding Rules 3.1 (ghi cấu trúc thư mục con theo module).
- **Trạng thái:** Mở

### DEV-ALL-19 · AuditLog có thêm cột Summary (câu mô tả tiếng Việt) (01/11/2026)

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) theo yêu cầu của Minh · nhật ký thay đổi · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Tài liệu gốc ghi:** schema `AuditLog` chỉ có `OldValues` / `NewValues` (JSON) và `Reason`; người đọc phải đọc JSON.
- **Code đang làm:**
  - Thêm cột `AuditLog.Summary NVARCHAR(500) NULL` (patch `SQL/patches/2026-11-01_all_changes.sql`, script chính đã cập nhật, đã áp lên `NXMTD`).
  - `AuditLogService.Add` tự dựng câu mô tả bằng `AuditText.Summary` (hành động + đối tượng + mã bản ghi + các field đổi, dịch tiếng Việt, kèm lý do), nên mọi chỗ gọi `_audit.Add` đều có câu mô tả mà không phải sửa. `AuditEntry` có thêm tham số `Summary` để chỗ gọi tự viết câu riêng khi cần (đã dùng ở bậc thợ và tài khoản).
  - Dòng log cũ để `Summary = NULL`; giao diện tự ghép "{hành động} {đối tượng} #{Id}". Danh sách nhãn đối tượng / trường / giá trị nằm ở `AuditText` (BE) và `fe/src/utils/auditLabels.ts` (FE): thêm bảng / trường mới thì cập nhật cả hai.
- **Cần sửa trong tài liệu:** Report-3 / script DB (mô tả bảng `AuditLog`).
- **Trạng thái:** Mở

### DEV-ALL-20 · Thủ kho xem tình trạng đơn mua NVL: còn nhận tiếp hay đã đóng do giao thiếu (31/10/2026)

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) theo yêu cầu của Minh · UC39 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** UC39 (nhận NVL), màn "NVL chờ nhận", `PurchaseOrder.GoodsStatus`
- **Tài liệu gốc ghi:** màn chỉ liệt kê dòng đơn mua còn phải nhận; đơn đã đóng thiếu (CLOSED_SHORT) biến mất khỏi màn.
- **Code đang làm:** `GET .../incoming-materials` trả thêm `goodsStatus` cho từng dòng chờ nhận (ORDERED / PARTIALLY_RECEIVED, hiện "Còn nhận tiếp được") và mảng `closedShort` (dòng đơn mua CLOSED_SHORT kèm đã đặt, đã nhận, thiếu đã chốt không bù). Không đổi schema, không thêm trạng thái mới.
- **Cần sửa trong tài liệu:** Report-3 UC39 (màn NVL chờ nhận).
- **Trạng thái:** Mở

### DEV-ALL-21 · Phiếu nhập: ảnh trước khi lưu, chặn NVL đã chốt không bù, điền sẵn nhiều NVL (31/10/2026)

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) theo yêu cầu của Minh · UC37, UC39 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** UC37 (lập phiếu nhập), UC39 (xử lý thiếu NVL), `MaterialReceipt`, `Request` (SHORT_DELIVERY)
- **Tài liệu gốc ghi:** Thủ kho thêm ảnh chứng từ ở màn chi tiết phiếu sau khi lưu; phiếu khách cấp không có bước chặn sau khi Quản đốc chốt "không bù".
- **Code đang làm:**
  - Form lập phiếu nhập có ô chọn ảnh chứng từ (tối đa 5), ảnh tải lên ngay sau khi lưu phiếu mới; màn chi tiết phiếu chỉ xem ảnh, không thêm / gỡ. Khi sửa phiếu (chờ xác nhận / bị trả) ảnh thêm / gỡ ngay trong form sửa.
  - NVL khách cấp mà Quản đốc đã chốt "không bù" ở đơn thiếu NVL: BE từ chối lập phiếu (`RECEIPT_SHORTAGE_CLOSED`, 409) và màn NVL chờ nhận không liệt kê dòng đó. Đơn mua nhà cung cấp đã chặn sẵn qua `NotReplenishedQty`.
  - Chọn đơn mua / đơn hàng thì form điền sẵn mọi dòng NVL còn phải nhận; thêm dòng bằng ô chọn các NVL còn lại.
- **Cần sửa trong tài liệu:** Report-3 UC37 (luồng ảnh chứng từ), UC39 (hậu quả của chốt không bù với phiếu khách cấp).
- **Trạng thái:** Mở

### DEV-ALL-22 · Tồn kho NVL: lọc NVL không thuộc đơn hàng nào (31/10/2026)

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) theo yêu cầu của Minh · UC24 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Tài liệu gốc ghi:** màn tồn kho chỉ lọc theo đơn hàng.
- **Code đang làm:** `GET .../inventories?warehouseType=MATERIAL` nhận thêm `orderScope=NO_ORDER` (NVL không thuộc đơn nào, như hàng mua dự trữ dùng chung). FE gộp vào ô lọc đơn hàng ở tab Kho NVL: chọn một đơn hoặc "Không thuộc đơn hàng nào". Không đổi schema.
- **Cần sửa trong tài liệu:** Report-3 UC24 (bộ lọc màn tồn kho).
- **Trạng thái:** Mở

### DEV-ALL-23 · KPI tổ may: không trùng đơn + mã hàng + tổ, KPI theo ngày trên lịch tháng

- **Ngày / Người / Task / PR:** 31/10/2026 · Claude (AI) · UC19, UC21, FR 3.14 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** schema (patch `SQL/patches/2026-11-01_all_changes.sql`, script chính đã cập nhật): `UQ_Kpi`, bảng `KpiDailyTarget`, `vw_KpiDailyResult`. API: `GET manager/kpi-targets/order-capacity` thay `available-btp`; thêm `GET manager|admin/kpi-targets/{id}/calendar`, `PUT manager/kpi-targets/{id}/daily-plan`; `SaveKpiTargetDto` bỏ `WorkingDays`.
- **Tài liệu gốc ghi:** `UQ_Kpi` gồm cả `StartDate`, nên một tổ lập được nhiều chỉ tiêu cho cùng đơn + mã hàng. Swimlane III.3.1: đặt KPI thì kiểm BTP khả dụng. Chỉ tiêu ngày = tổng ÷ `WorkingDays` nhập tay. DEV-ALL-11 đã gỡ KPI theo ngày.
- **Lý do:** yêu cầu của người dùng: chỉ tiêu cả kỳ chỉ so với số lượng đơn đặt, BTP chỉ kiểm khi đặt KPI theo ngày; một đơn + mã hàng có thể nhiều tổ làm, một tổ làm nhiều đơn + mã hàng.
- **Code đang làm:**
  - **Không trùng:** `UQ_Kpi` thành filtered index (`OrderId, ProductId, SewingTeamId`, `Status <> 'CANCELLED'`). Chỉ tiêu đã hủy thì lập lại được; chỉ tiêu đã đóng vẫn tính là trùng. Patch chuyển các chỉ tiêu trùng sẵn có sang `CANCELLED` (giữ chỉ tiêu ACTIVE, không có thì giữ chỉ tiêu mới nhất). Dữ liệu demo: chỉ tiêu tháng 9 của DEMO-DH001 đổi từ `CLOSED` sang `CANCELLED`, nên demo không còn dòng KPI đã đóng.
  - **Chỉ tiêu cả kỳ:** tổng chỉ tiêu các tổ của một đơn + mã hàng không vượt Σ `OrderLine.OrderedQty` (409 `KPI_EXCEEDS_ORDER_QTY`). Chỉ tiêu đang chạy tính cả chỉ tiêu, chỉ tiêu đã đóng tính số thực tế làm được, đã hủy không tính. Không kiểm BTP ở bước này.
  - **KPI theo ngày:** nút "KPI theo ngày" ở bảng KPI mở modal lịch tháng (`KpiCalendarModal`, dùng `Calendar` của Ant Design). Quản đốc gõ KPI từng ô; ngày đã qua không sửa được (BE chặn); Admin và chỉ tiêu đã đóng / hủy chỉ xem. Mỗi ô hiện KPI và thực tế QA/QC. Tổng các ngày không vượt chỉ tiêu cả kỳ. `WorkingDays` = số ngày đã đặt, chưa đặt thì = số ngày trong kỳ trừ Chủ nhật. Đổi kỳ thì bỏ các ngày ngoài kỳ mới; chỉ tiêu cả kỳ không được nhỏ hơn tổng KPI các ngày còn lại.
  - **BTP khả dụng khi đặt KPI ngày** = BTP bộ đủ trong kho + BTP tổ đang giữ − phần các tổ khác phải lấy từ kho (KPI đã đặt chưa hoàn thiện của tổ đó trừ BTP tổ đó đang giữ, chỉ tính KPI đang chạy). Lưu bị chặn (409 `KPI_EXCEEDS_STOCK`) khi KPI đã đặt chưa hoàn thiện vượt số này; đang giảm thì vẫn lưu được. Kiểm theo BTP hiện có, chưa tính BTP sẽ cắt thêm, nên đơn chưa cắt đủ thì chỉ đặt được phần đã có BTP.
  - **Thông báo sau khi kho nhận thành phẩm** (khác DEV-ALL-15): phiếu bàn giao không ghi tổ, nên trước đây tổng kho nhận của đơn + mã hàng bị so với chỉ tiêu của từng tổ, báo "đã đạt" sai khi nhiều tổ cùng làm. Nay mỗi đơn + mã hàng một thông báo: kho nhận so với tổng chỉ tiêu các tổ đang chạy; từng tổ đạt hay chưa tính theo QA/QC trong kỳ của tổ, chỉ tổ đạt mới được gợi ý Kết thúc đơn.
  - Khác DEV-ALL-9 (bản cũ đã gỡ): không có "Chia tăng dần" / "Chia đều", không dự báo BTP từng ngày; BTP tính theo kho + tổ giữ của DB mới thay vì giao dịch cắt − QC.
- **Ảnh hưởng người khác:** Morgan (schema), DB đang chạy phải chạy patch trước khi chạy backend mới.
- **Cần sửa trong tài liệu:** Report-3 UC19, UC21, FR 3.14 (ràng buộc, kiểm số lượng đơn, KPI theo ngày, BTP); `NX-MTD_AI_Context.md` phần KPI tổ may; `NX-MTD_Database.dbml`, `NX-MTD_Database_Mo_ta.md`, ERD.
- **Trạng thái:** Mở

### DEV-ALL-24 · KPI tổ may: nhiều chỉ tiêu không trùng kỳ, khóa KPI ngày sau 08:00

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC19, FR 3.14 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** schema (patch `SQL/patches/2026-11-01_all_changes.sql`, script chính đã cập nhật): `UQ_Kpi` thêm lại `StartDate`, khóa `KPI_EDIT_CUTOFF_TIME`. API lịch KPI thêm `firstEditableDate`, `editCutoff`. Mã lỗi `KPI_PERIOD_OVERLAP` thay `KPI_DUPLICATE_TARGET`.
- **Tài liệu gốc ghi:** DEV-ALL-23: mỗi đơn + mã hàng + tổ chỉ một chỉ tiêu; ngày đã qua không sửa được.
- **Lý do:** yêu cầu của người dùng.
- **Code đang làm:**
  - **Nhiều chỉ tiêu:** cùng đơn + mã hàng + tổ được lập nhiều chỉ tiêu, nhưng các kỳ không được có chung ngày nào, kể cả ngày kết thúc kỳ này trùng ngày bắt đầu kỳ kia (409 `KPI_PERIOD_OVERLAP`). Tính cả chỉ tiêu đã đóng, không tính chỉ tiêu đã hủy. Trùng kỳ kiểm ở `KpiService`; `UQ_Kpi` (lọc `Status <> 'CANCELLED'`) chỉ chặn trùng ngày bắt đầu. Bỏ quy tắc "một chỉ tiêu" của DEV-ALL-23.
  - **Số lượng đơn:** tổng các chỉ tiêu không vượt số lượng đơn đặt, tính cả các chỉ tiêu khác của cùng tổ.
  - **BTP khả dụng:** chỉ tiêu kỳ khác của cùng tổ trừ thẳng phần còn phải làm vì dùng chung BTP tổ đang giữ; tổ khác vẫn chỉ trừ phần phải lấy từ kho.
  - **Kết thúc đơn:** thực tế = QC cả đơn của tổ − QC nằm trong kỳ của các chỉ tiêu khác cùng đơn + mã hàng + tổ, để không tính lặp. Một chỉ tiêu thì không đổi.
  - **Patch:** các patch chưa đẩy lên remote gộp vào `SQL/patches/2026-11-01_all_changes.sql` (audit log, lý do ngừng hợp tác, bỏ `Material.LengthCm`, KPI). File gộp bỏ bước chuyển chỉ tiêu trùng sang `CANCELLED` của DEV-ALL-23, vì nhiều kỳ giờ hợp lệ và `UQ_Kpi` cũ đã gồm `StartDate` nên không có dòng trùng.
  - **Khóa KPI ngày:** KPI của một ngày không sửa được từ 08:00 của chính ngày đó (khóa `KPI_EDIT_CUTOFF_TIME`, giờ Việt Nam, thiếu khóa thì mặc định 08:00). BE chặn cả lưu lịch lẫn đổi kỳ làm mất ngày đã khóa. Chỉ tiêu cả kỳ vẫn sửa được.
- **Ảnh hưởng người khác:** Morgan (schema), DB đang chạy phải chạy patch.
- **Cần sửa trong tài liệu:** Report-3 UC19 (ràng buộc kỳ, giờ khóa); `NX-MTD_AI_Context.md` mục 6.4 (thêm khóa `KPI_EDIT_CUTOFF_TIME`); `NX-MTD_Database.dbml`, `NX-MTD_Database_Mo_ta.md`.
- **Trạng thái:** Mở

### DEV-ALL-25 · KPI tổ may: kiểm ngày của kỳ và cảnh báo theo ngày giao hàng

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC19 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** khóa mới `KPI_DUE_WARNING_DAYS` (patch `SQL/patches/2026-11-01_all_changes.sql`, script chính đã cập nhật); `GET manager/kpi-targets/order-capacity` thêm `dueDate`, `dueWarningDays`; mã lỗi `KPI_PERIOD_INVALID`; bố cục form lập KPI.
- **Tài liệu gốc ghi:** chỉ yêu cầu ngày kết thúc không trước ngày bắt đầu; không nhắc tới ngày giao hàng khi lập KPI.
- **Lý do:** yêu cầu của người dùng, để Quản đốc kiểm soát kỳ KPI theo ngày giao.
- **Code đang làm:**
  - **Chặn (409 `KPI_PERIOD_INVALID`):** ngày bắt đầu trước ngày nhận đơn hoặc ở quá khứ; ngày kết thúc ở quá khứ. Khi sửa chỉ kiểm mốc ngày bị đổi, để chỉ tiêu đang chạy vẫn sửa được số lượng.
  - **Chỉ cảnh báo, vẫn lưu được:** kỳ kết thúc sau ngày giao, hoặc cách ngày giao không quá `KPI_DUE_WARNING_DAYS` ngày (mặc định 3). Cảnh báo tính ở form, BE không chặn.
  - **Trạng thái đơn:** đơn đã dừng, hủy, đã giao hoặc hoàn tất thì không lập, không sửa chỉ tiêu và không đặt KPI theo ngày (lịch chỉ xem, trước đây đặt KPI ngày chưa kiểm). Đơn đang giao hoặc giao một phần vẫn đặt được, form cảnh báo. Hủy chỉ tiêu và Kết thúc đơn vẫn làm được để đóng KPI của đơn đã dừng.
  - **Lịch KPI theo ngày:** API lịch thêm `dueDate`. Modal hiện ngày giao hàng, đánh dấu ô ngày giao, tô nền các ô sau ngày giao và cảnh báo khi có KPI đặt sau ngày giao; vẫn lưu được.
  - **Form:** bố cục hai cột; sau khi chọn đơn và mã hàng hiện ngày giao hàng, số ngày còn lại, số lượng đơn, phần đã giao và số tối đa. Danh sách đơn hiện kèm ngày giao. Lập mới không chọn được ngày đã qua.
- **Cần sửa trong tài liệu:** Report-3 UC19; `NX-MTD_AI_Context.md` mục 6.4 (thêm khóa `KPI_DUE_WARNING_DAYS`).
- **Trạng thái:** Mở

### DEV-ALL-26 · Màn NVL của đơn: danh sách đơn chờ là màn chính

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC09 (phần NVL) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `GET admin|manager/order-materials/pending-orders` nhận `page, pageSize, keyword, materialState` và trả dạng phân trang; không đổi schema.
- **Tài liệu gốc ghi:** DEV-ALL-10: màn NVL của đơn có ô chọn đơn, phía dưới là bảng đơn chờ không phân trang.
- **Lý do:** yêu cầu của người dùng.
- **Code đang làm:** Màn chính là bảng "Đơn hàng chờ khai báo / mua NVL" (phân trang server, tìm mã đơn / khách hàng, lọc tình trạng NVL); đơn chưa khai báo lên đầu. Bấm Mở đơn mới sang NVL của đơn, có nút quay lại; `?orderId=` trong thông báo vẫn mở thẳng. Bỏ ô chọn đơn; đơn đã đủ NVL mở qua lựa chọn lọc "Đã đủ NVL". Chỉ gồm đơn Mới và Đang sản xuất, nên đơn đang giao chỉ mở được qua đường dẫn. Quản đốc tạo đơn mua dùng chung bằng nút "Tạo đơn mua dùng chung" ở danh sách.
- **Bảng NVL của một đơn:** thêm `GET admin|manager/order-materials/paged` (`orderId, page, pageSize, keyword, supply, receiptState`). Tìm mã, tên, màu NVL; lọc nguồn cấp (khách cấp, phải mua) và tình trạng nhập kho (đã nhận đủ khi số nhận ≥ số cần). `GET order-materials` giữ nguyên cho các form cần đủ dòng.
- **Cần sửa trong tài liệu:** Report-3 UC09 (màn NVL của đơn).
- **Trạng thái:** Mở

### DEV-ALL-27 · JOB-04: cảnh báo nguy cơ trễ cho đơn đã bắt đầu giao

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC21, JOB-04 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OrderProgressService.RunDelayCheckAsync`, cờ `IsDelayRisk` / `DelayRiskSince`; không đổi schema.
- **Tài liệu gốc ghi:** JOB-04 đặt cờ theo số lượng còn lại; code chỉ quét đơn `IN_PRODUCTION`.
- **Lý do:** yêu cầu của người dùng. Đơn giao từng đợt rời `IN_PRODUCTION` khi xuất kho đợt đầu dù phần còn lại vẫn đang sản xuất, nên bị bỏ sót cảnh báo.
- **Code đang làm:**
  - Quét `IN_PRODUCTION`, `IN_DELIVERY`, `PARTIALLY_DELIVERED` (`OrderStatuses.DelayTracked`). Công thức giữ nguyên, số còn lại vẫn tính theo số hoàn thiện (QC đạt) so với số đặt, không theo số đã giao.
  - Đơn ngoài nhóm này mà còn cờ cũ (đã giao, dừng, hủy...) được gỡ cờ ở lần chạy kế tiếp, không gửi thông báo. Trước đây cờ cũ không bao giờ được gỡ.
- **Cần sửa trong tài liệu:** Report-3 UC21, mô tả JOB-04.
- **Trạng thái:** Mở

### DEV-ALL-28 · Mã hàng: ảnh chính + 10 ảnh phụ, giới hạn nhập mã hàng và định mức

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `Product`, bảng mới `ProductImage`, `GET admin|accountant/products`, `POST / PUT admin/products`, `PUT .../{id}/spec`
- **Tài liệu gốc ghi:** mã hàng có một ảnh mẫu (`Product.SampleImageUrl`); định mức không ghi giới hạn kích thước, số chi tiết hay số dòng mỗi lần lưu.
- **Lý do:** yêu cầu của người dùng (mã hàng có 1 ảnh chính và 10 ảnh phụ, dọn ảnh mồ côi); các giới hạn còn lại chặn lỗi hệ thống khi nhập số quá cột database và yêu cầu quá lớn.
- **Code đang làm:**
  - **Ảnh:** ảnh chính vẫn là `Product.SampleImageUrl` (giữ dữ liệu cũ, nhãn đổi thành "Ảnh chính"). Ảnh phụ lưu ở bảng `ProductImage` (`SortOrder` 1-10, mỗi vị trí một ảnh, database tự chặn ảnh thứ 11). `SaveProductDto.ExtraImages`: null = giữ nguyên, danh sách rỗng = xóa hết; chỉ nhận khóa ảnh tải từ máy, không lặp, tối đa 10. Danh sách mã hàng và chi tiết trả thêm `extraImages`. Ảnh bị gỡ hoặc bị thay không xóa ngay mà để job dọn ảnh mồ côi xử lý (xem bên dưới). Bảng `Attachment` không dùng vì ảnh mã hàng cần thứ tự và lưu nguyên danh sách trong một lần, còn `Attachment` chỉ ẩn ảnh gỡ (`IsCurrent = 0`) và cần `OwnerType` mới cùng quyền riêng.
  - **Dọn ảnh mồ côi:** job hằng ngày lúc 02:00 (`PRODUCT_IMAGE_CLEANUP_TIME`, chưa seed nên mặc định 02:00) xóa file trong thư mục `PRODUCT` mà không còn `Product.SampleImageUrl` hay `ProductImage.ImageKey` nào trỏ tới. Chỉ xóa file cũ hơn 24 giờ (ảnh được tải lên ngay khi chọn, trước khi bấm Lưu) và chỉ file đúng dạng khóa ảnh mã hàng. Ảnh còn nằm trong lịch sử nhật ký không được giữ lại. `IFileStorage` thêm `ListAsync` và `DeleteAsync`.
  - **Mã hàng:** mã tối đa 30 ký tự tính sau khi cắt khoảng trắng đầu cuối, chỉ chữ không dấu, số và `. _ -`.
  - **Định mức:** kích thước chi tiết từ 0,01 đến 99.999,99 cm, tối đa 2 số lẻ (cột DECIMAL(7,2); trước đây vượt thì lỗi hệ thống 500); số chi tiết trên một sản phẩm từ 1 đến 99; tối đa 200 thành phần, 200 màu – size và 5.000 dòng định mức (tính sau khi nở theo màu – size) mỗi lần lưu. Dòng định mức trỏ vào thành phần bằng khóa dòng trên màn hình nên đổi tên thành phần thì dòng định mức đi theo; xóa thành phần thì xóa luôn các dòng định mức dùng nó.
  - **Sửa lỗi:** form sửa mã hàng nạp mô tả từ chi tiết (trước đây lưu lại là xóa mất mô tả).
- **Database:** `SQL/NX-MTD_Database.sql` thêm `ProductImage`; patch `SQL/patches/2026-11-01_all_changes.sql` cho database đã dựng (chạy lại không lỗi).
- **Cần sửa trong tài liệu:** Report-3 UC10 (ảnh mã hàng, giới hạn định mức); ERD (bảng `ProductImage`).
- **Trạng thái:** Mở

### DEV-ALL-29 · Dọn tệp chứng từ: ảnh đã gỡ giữ 15 ngày rồi xóa

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · `Attachment` · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** bảng `Attachment` (thêm `RemovedAt`), `IFileStorage`, `AttachmentService.RemoveAsync`
- **Tài liệu gốc ghi:** gỡ ảnh chỉ đặt `IsCurrent = 0`, không xóa file, không xóa dòng (ảnh cũ giữ lại mãi).
- **Lý do:** yêu cầu của người dùng: ảnh chứng từ bị thay đổi mà thành mồ côi thì sau 15 ngày sẽ xóa.
- **Code đang làm:**
  - Gỡ ảnh ghi thêm `Attachment.RemovedAt`. Job hằng ngày lúc 02:30 (`ATTACHMENT_CLEANUP_TIME`, chưa seed nên mặc định 02:30) xóa file rồi xóa dòng của ảnh có `IsCurrent = 0` và `RemovedAt` quá 15 ngày. File không xóa được thì giữ dòng để thử lại lần sau.
  - Cùng job: file trong kho không còn dòng `Attachment` nào trỏ tới (vd. tải lên xong nhưng chưa ghi được dòng) và cũ hơn 15 ngày cũng bị xóa. Ảnh đã gỡ còn trong hạn giữ vẫn được bảo vệ vì dòng của nó còn.
  - Chỉ áp dụng loại chứng từ có tệp ở `IFileStorage` (`AttachmentOwnerTypes.InFileStorage`) và file đúng dạng khóa ảnh. Tệp bảng lương và file chấm công nhập có kho riêng nên không bị đụng. Ảnh đang dùng (`IsCurrent = 1`) không bao giờ bị xóa.
  - Ảnh đã gỡ trước khi có cột `RemovedAt` được gán mốc là lúc chạy patch (giữ thêm 15 ngày); dòng gỡ mà không có `RemovedAt` không bị xóa.
- **Database:** `SQL/NX-MTD_Database.sql` thêm cột; patch `SQL/patches/2026-11-01_all_changes.sql` cho database đã dựng (chạy lại không lỗi).
- **Cần sửa trong tài liệu:** Report-3 phần đính kèm; ERD (cột `RemovedAt`).
- **Trạng thái:** Mở

### DEV-ALL-30 · Khách hàng, nhà cung cấp: siết kiểm tra giá trị nhập

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC09 (khách hàng), UC14 (nhà cung cấp) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `SaveCustomerDto`, `SaveSupplierDto`, lý do ngừng hợp tác, `GET admin/customers?keyword`, `PhoneRule`; không đổi schema.
- **Tài liệu gốc ghi:** email phải hợp lệ, số điện thoại 10 số; không nêu giới hạn độ dài hay ký tự được phép.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate và giá trị biên). Trước đây email "nguyễn@b.vn" được nhận rồi lưu thành "nguy?n@b.vn" (cột `Email` là VARCHAR); "a@b" và "a b@c.vn" cũng lọt; từ khóa tìm khách hàng dài 5.000 ký tự gây lỗi hệ thống; tên đúng 200 ký tự kèm khoảng trắng đầu cuối bị từ chối dù bản lưu chỉ 200 ký tự.
- **Code đang làm:**
  - **Email:** dạng `ten@mien.com`, chỉ ký tự ASCII, tên miền có ít nhất một dấu chấm, không có khoảng trắng (`EmailRule` ở BE, `utils/email.ts` ở FE). Email có chữ có dấu bị từ chối thay vì lưu sai.
  - **Số điện thoại:** `PhoneRule` dùng `[0-9]` và `z` thay vì `d` và `$` (`d` của .NET khớp cả chữ số Ả Rập – Ấn Độ, `$` cho phép xuống dòng ở cuối).
  - **Độ dài:** tên 200, email 100, địa chỉ 500, loại NVL 200, ghi chú 500, lý do ngừng hợp tác 500, từ khóa tìm khách hàng 100; tính sau khi cắt khoảng trắng đầu cuối, thông báo bằng tiếng Việt (`MaxTrimmedLength`). Số trang và số dòng mỗi trang cũng báo bằng tiếng Việt.
  - **Giao diện:** quy tắc nhập dùng Zod (`utils/partnerRules.ts`) khớp BE; lỗi trùng tên và lỗi từng trường hiện ngay dưới ô (form nhà cung cấp trước đây chỉ có thông báo chung).
  - **Phân trang:** `GET admin/customers` phân trang phía server (`page`, `pageSize`, `keyword`, `status`) và trả `PagedResult`, đổi so với trước là trả cả danh sách. Các ô chọn khách hàng (form đơn hàng, bộ lọc đơn hàng) dùng `GET admin/customers/options`: mọi khách hàng ở dạng rút gọn (mã, tên, trạng thái), không phân trang.
- **Giữ nguyên:** hai khách hàng khác nhau chỉ ở dấu ("Công ty A" và "Cong ty A") vẫn được phép vì collation `Vietnamese_100_CI_AS` phân biệt dấu.
- **Cần sửa trong tài liệu:** Report-3 UC09, UC14 (quy tắc nhập).
- **Trạng thái:** Mở

### DEV-ALL-31 · NVL của đơn: giới hạn nhập, chặn sửa khi đơn đã đóng

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC09 (phần NVL), UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `POST / PUT / DELETE admin|manager/order-materials`; không đổi schema.
- **Tài liệu gốc ghi:** NVL của đơn chỉ yêu cầu số không âm và có số cần hoặc số khách cấp; thêm NVL cho đơn đã đóng bị chặn, sửa và xóa thì không nêu.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate và giá trị biên NVL của đơn).
- **Code đang làm:**
  - **Số cần, số khách cấp:** không âm, tối đa 100.000.000, tối đa 3 số lẻ (cột `DECIMAL(18,3)`). Trước đây từ 10^15 trở lên gây lỗi hệ thống, quá 3 số lẻ bị làm tròn âm thầm (1,2345 thành 1,235) và 0,0004 lưu thành 0.
  - **Số lần giao dự kiến:** số nguyên từ 1 đến 99 (trước đây backend nhận tới 32767 trong khi giao diện chặn ở 99). Ghi chú tối đa 500 ký tự tính sau khi cắt khoảng trắng. Thông báo lỗi bằng tiếng Việt, mỗi ô một thông báo.
  - **Đơn đã đóng:** sửa và xóa NVL của đơn bị chặn như thêm mới (409 `WAREHOUSE_ORDER_CLOSED`); trước đây sửa và xóa vẫn được dù đơn đã hủy hoặc đã giao.
  - **Giao diện:** form từng dòng và bảng sửa cả đơn dùng chung bộ kiểm tra (`utils/orderMaterialRules.ts`); ô số bỏ `min / max / precision` để báo lỗi rõ thay vì tự đổi giá trị.
- **Chưa làm:** giảm số cần hoặc số khách cấp xuống thấp hơn số đã nhận vẫn được lưu; chưa chốt có chặn hay không.
- **Cần sửa trong tài liệu:** Report-3 UC09.
- **Trạng thái:** Mở

### DEV-ALL-32 · Lệnh cắt thường: kiểm vải theo từng chi tiết, cắt lẻ thêm thành phần

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC10, UC19 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** bỏ `ProductVariant.LengthCm, WidthCm, CK_PV_Size`; `GET .../products/{id}/spec` và `PUT` bỏ hai trường này ở màu – size; `POST / PUT manager/work-orders` nhận `productComponentMaterialId` theo dòng; `GET .../work-orders/{id}` thêm `fabricChecks`; endpoint mới `POST manager/work-orders/fabric-check`.
- **Tài liệu gốc ghi:** DEV-ALL-16: lệnh cắt thường không kiểm đủ vải khi lập, màu – size có kích thước thành phẩm; dòng lệnh chọn chi tiết chỉ dùng cho lệnh cắt bù.
- **Lý do:** yêu cầu của người dùng.
- **Code đang làm:**
  - **Tính vải:** cùng công thức cắt bù (`PieceFabricEstimator`, `vw_RecutFabricNeed`): mỗi chi tiết là hình chữ nhật dài × rộng trong định mức; số miếng một hàng = làm tròn xuống (khổ vải ÷ rộng); số hàng = làm tròn lên (số miếng ÷ số miếng một hàng); số mét = số hàng × dài. Cả bộ: số miếng = số bộ × `PiecesPerGarment`; cắt lẻ: số miếng do người lập nhập. Tính riêng từng NVL vải, từng màu – size, từng thành phần vải đang dùng. Không tính hao phí, không lồng chi tiết nên thường dư.
  - **Cảnh báo:** so với kho khả dụng + vải tổ cắt đang giữ của đơn. Hiện ở form lập lệnh và chi tiết lệnh đang mở, không chặn lưu, không gửi thông báo: không đủ vải (nêu số mét thiếu), chi tiết rộng hơn khổ vải (nêu chi tiết), chưa tính được (thiếu kích thước chi tiết, thiếu khổ vải, NVL không tính theo mét, màu – size chưa có định mức vải). Lệnh cắt bù giữ cách kiểm cũ.
  - **Cắt lẻ thêm thành phần:** lệnh cắt thường có thêm dòng màu – size × chi tiết vải × số chi tiết, cùng một dòng đơn vừa cắt cả bộ vừa cắt lẻ được. Dòng cắt lẻ không tính vào trần số đặt; tối đa 1.000.000 chi tiết mỗi dòng.
- **Chưa xử lý:** kho tính tổng mét theo NVL, không theo từng cuộn, nên nhiều đầu vải ngắn cộng lại vẫn được coi là đủ.
- **Database:** `SQL/NX-MTD_Database.sql`; phần 7 của patch `SQL/patches/2026-11-01_all_changes.sql` cho database đã dựng (chạy lại không lỗi).
- **Cần sửa trong tài liệu:** Report-3 UC10, UC19; ERD (`ProductVariant`).
- **Trạng thái:** Mở

### DEV-ALL-33 · Kiểm kê kho: giới hạn nhập, form lập phiếu phân trang

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC48, UC49 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `SaveStocktakeDtoValidator`, `StocktakeQueryValidator` (mới), `ReasonDtoValidator`, `StocktakeStatuses.All`, form lập phiếu kiểm kê ở FE; không đổi schema.
- **Tài liệu gốc ghi:** số đếm không âm, để trống = khớp sổ; không nêu giới hạn trên hay số lẻ.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate và giá trị biên). Số đếm 1e15 làm database báo tràn số (lỗi hệ thống 500), 0,0001 bị làm tròn thành 0 âm thầm, kho BTP / thành phẩm nhận được 5,5 cái. Form chỉ nạp 100 dòng tồn đầu tiên nên kho nhiều hơn 100 hàng hóa không kiểm kê được phần còn lại.
- **Code đang làm:**
  - **Số đếm:** từ 0 đến 100.000.000 (khớp số lượng NVL của đơn); kho NVL tối đa 3 số lẻ, kho BTP / thành phẩm phải là số nguyên. Ô nhập ở FE chặn cùng giới hạn.
  - **Chữ:** phạm vi và ghi chú dòng tối đa 300 ký tự, lý do trả lại tối đa 500, tính sau khi cắt khoảng trắng, thông báo tiếng Việt. Mã NVL, dòng đơn, chi tiết phải lớn hơn 0.
  - **Danh sách phiếu:** trạng thái và loại kho lọc phải hợp lệ; số trang, số dòng mỗi trang, từ khóa dùng luật chung.
  - **Form lập phiếu:** danh sách tồn phân trang phía server, có ô tìm kiếm; số đã nhập giữ nguyên khi chuyển trang hoặc tìm kiếm. Không nhập gì thì báo ngay thay vì chờ máy chủ; tối đa 1.000 dòng mỗi phiếu. Hàng hóa tồn sổ 0 nhưng còn hàng giữ cho đơn cũng hiện để đếm.
- **Chưa xử lý:** hàng hóa chưa từng có tồn (số sổ 0, chưa có giao dịch) chưa chọn được ở form dù máy chủ nhận.
- **Màn duyệt:** phiếu chờ duyệt có thêm cột "Tồn hiện tại" và cảnh báo khi tồn đã đổi so với số sổ lúc lập. Duyệt vẫn điều chỉnh theo (số đếm − số sổ lúc lập) để không mất các lần nhập xuất xảy ra trong lúc chờ duyệt; tồn không đủ để trừ thì báo lỗi và phiếu giữ nguyên.
- **Cần sửa trong tài liệu:** Report-3 UC48, UC49 (quy tắc nhập).
- **Trạng thái:** Mở

### DEV-ALL-34 · Admin có toàn bộ chức năng của Quản đốc

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · ma trận vai trò, UC19, UC21, UC22 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `ManagerBaseController`, `ProductionGuard.IsManager`, `PurchaseOrderFlowService`, `RequestAccess`, menu, route và nút ở FE; không đổi schema.
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` mục 3 tách việc của `ADMIN` và `MANAGER`; MI-17 / UC21 ghi Admin chỉ xem KPI.
- **Lý do:** yêu cầu của người dùng.
- **Code đang làm:**
  - **API:** mọi API `api/v1/manager/...` mở cho cả Admin. Chức năng chỉ có ở API Quản đốc thì Admin gọi chung API đó (`useManagerRolePath` ở FE).
  - **Chức năng Admin có thêm:** lệnh cắt, phiếu nhập NVL, thiếu NVL khi nhập, đơn mua, phiếu xuất hàng, lập và sửa KPI, sản lượng, hàng hỏng, đợt QC (gồm sửa quá hạn UC22), xử lý các loại đơn của Quản đốc (bổ sung NVL, NVL lỗi, cắt bù, thiếu hàng khi nhập).
  - **KPI:** bỏ màn "KPI tổ may (xem)" ở `/admin/kpi-targets` và `Admin/KpiTargetsController`; Admin dùng chung màn `/kpi/targets`.
- **Giữ nguyên:**
  - Quản đốc không có thêm quyền của Admin. Admin vẫn dùng màn và API nhân viên, nhà cung cấp riêng, rộng hơn của Quản đốc.
  - Admin vẫn không có trang "Ngày công của tôi", vì Giám đốc không chấm công theo ngày.
  - Thông báo gửi cho Quản đốc không gửi thêm cho Admin, trừ các thông báo vốn đã gửi cả hai. Admin xem việc cần làm ở các màn tương ứng.
- **Cần sửa trong tài liệu:** `NX-MTD_AI_Context.md` mục 3, Report-3 ma trận phân quyền, UC21.
- **Trạng thái:** Mở

### DEV-ALL-35 · Lệnh cắt: giá trị biên

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC19 (tổ cắt) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `SaveWorkOrderDtoValidator`, `CheckWorkOrderFabricDtoValidator`, `CreateReplacementWorkOrderDtoValidator`, `FinishCuttingDtoValidator`, `WorkOrderQueryValidator` (mới), `WorkOrderService.FinishCuttingAsync`, form lập lệnh cắt ở FE; không đổi schema.
- **Tài liệu gốc ghi:** không nêu giới hạn độ dài ghi chú hay lý do cắt thiếu.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate và giá trị biên). Báo cắt xong nối "Cắt thiếu: <lý do>" vào ghi chú của lệnh (cột 1.000 ký tự) mà lý do không có giới hạn: ghi chú 900 ký tự cộng lý do 200 ký tự làm database báo cắt chuỗi (lỗi hệ thống 500) đúng lúc tổ cắt báo xong. Lệnh cắt bù, báo cắt xong và bộ lọc danh sách không có validator nào.
- **Code đang làm:**
  - **Ghi chú tối đa 600, lý do cắt thiếu tối đa 300:** cộng lại luôn vừa cột. Ghi chú cũ dài hơn 600 vẫn đọc được; nếu cộng lý do vào mà vượt 1.000 thì báo lỗi rõ thay vì lỗi hệ thống.
  - **Số dòng:** tối đa 1.000 dòng mỗi lệnh (200 màu – size cộng các dòng cắt lẻ); trước đây lưu lệnh không giới hạn, còn kiểm vải giới hạn 200 nên lệnh có nhiều dòng cắt lẻ không kiểm vải được.
  - **Thêm validator:** lệnh cắt bù (đơn cắt bù, tổ, hạn, ghi chú), báo cắt xong (lý do), bộ lọc danh sách (trạng thái, đơn hàng, số trang, từ khóa). Hạn cắt để trống báo bằng tiếng Việt.
  - **Form:** báo ngay khi chưa nhập dòng nào hoặc khai trùng chi tiết cắt lẻ; ghi chú có đếm ký tự. Sửa lệnh cũ mà giữ nguyên hạn đã qua thì lưu được, khớp với BE (trước đây form chặn dù BE cho qua).
  - **Giờ hoàn thành:** dùng đồng hồ hệ thống (IClock) thay vì giờ máy.
- **Cần sửa trong tài liệu:** Report-3 UC19 (quy tắc nhập).
- **Trạng thái:** Mở

### DEV-ALL-36 · Sửa sản lượng sau hạn: giá trị biên

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC22 (KI-11), UC55 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `SaveOutputDtoValidator`, `OutputLimits` (mới), `OutputService.ValidateRows`, lưới sản lượng ở FE; không đổi schema.
- **Tài liệu gốc ghi:** số lượng là số nguyên không âm; sau hạn chỉ Quản đốc sửa và bắt buộc lý do (MSG20).
- **Lý do:** yêu cầu của người dùng (kiểm tra validate và giá trị biên). Số lượng không có giới hạn trên: khi so với trần, phép cộng số đã nhập với số lượng mới tràn số int nên một dòng 2.147.483.647 có thể lọt qua kiểm tra trần và chỉ bị trigger của database chặn bằng lỗi hệ thống. Lý do dài quá 500 ký tự (kể cả khoảng trắng đầu cuối) và số dòng mỗi lần lưu không bị chặn bằng thông báo rõ ràng.
- **Code đang làm:**
  - **Số lượng:** từ 0 đến 1.000.000 mỗi dòng (0 = xóa dòng đã nhập); ô nhập ở FE chặn cùng giới hạn. Vẫn phải nằm trong trần số lần được giao (MSG16).
  - **Lý do:** tối đa 500 ký tự tính sau khi cắt khoảng trắng, thông báo tiếng Việt; vẫn bắt buộc khi sửa sau hạn (kiểm ở service).
  - **Số dòng:** tối đa 2.000 dòng mỗi lần lưu. Ngày làm việc để trống, mã dòng đơn, tổ, công đoạn, công nhân không hợp lệ đều báo bằng tiếng Việt.
  - **Ngày:** ô chọn ngày ở FE không cho chọn ngày chưa tới (BE vẫn chặn như cũ).
- **Chưa xử lý:** đợt QC (`UpdateQcBatchDtoValidator`, `CreateQcBatchDtoValidator`) và phiếu hàng hỏng (`CreateDefectDtoValidator`) cùng nhóm UC22 vẫn chưa có giới hạn trên cho số lượng và còn thông báo lý do bằng tiếng Anh.
- **Cần sửa trong tài liệu:** Report-3 UC22, UC55 (quy tắc nhập).
- **Trạng thái:** Mở

### DEV-ALL-37 · Hàng hỏng của các tổ: chấp nhận hoặc hủy phiếu sau phản đối, tách bộ lọc, giá trị biên

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC56 (KI-08), UC22 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** ràng buộc `CK_DR_Status` của `DefectRecord` (thêm giá trị `CONFIRMED`, không thêm cột), `DefectService`, `Manager/DefectRecordsController`, `DefectQuery`, `DefectDto` (thêm `UpdatedAt`), các validator hàng hỏng, màn Hàng hỏng của các tổ và Hàng hỏng của tôi ở FE.
- **Tài liệu gốc ghi:** phiếu hàng hỏng chỉ có ghi, hủy và công nhân phản hồi; không nêu ai quyết định khi công nhân phản đối.
- **Lý do:** yêu cầu của người dùng. Công nhân phản đối nhưng Quản đốc chỉ có cách hủy phiếu, không có cách giữ phiếu; bộ lọc và bảng khó dùng (15 cột, cuộn ngang); một số giá trị nhập chưa có giới hạn.
- **Code đang làm:**
  - **Quyết định sau phản đối (Quản đốc, Admin):** chỉ có hai kết quả và kết quả nằm ở cột `Status`: chấp nhận phiếu → `CONFIRMED` (phiếu được giữ, công nhân không phản đối lại được, không hủy được nữa), hoặc hủy phiếu → `CANCELLED` (chức năng hủy có sẵn, hủy sau hạn vẫn bắt buộc lý do). Chấp nhận chỉ áp dụng cho phiếu đã bị công nhân phản đối; ghi chú không bắt buộc. Công nhân và tổ trưởng, tổ phó được báo khi phiếu được chấp nhận.
  - **Giờ và người thao tác:** giờ chấp nhận hoặc hủy chỉ nằm ở `UpdatedAt` (cả hai thao tác đều cập nhật cột này, màn hình hiện ở dòng mở rộng); người thao tác và ghi chú nằm ở nhật ký thay đổi (AuditLog). Không có cột người / giờ / ghi chú riêng.
  - **Database:** không thêm cột; `CK_DR_Status` thêm `CONFIRMED`. Patch `SQL/patches/2026-11-01_all_changes.sql` (có dọn 7 cột của bản đầu đã chạy trên máy dev, nên chạy lại không lỗi); `SQL/NX-MTD_Database.sql` đã cập nhật. Chấp nhận phiếu thuộc tháng đã khóa thì báo lỗi rõ (database chặn sửa phiếu của tháng đã khóa).
  - **Bộ lọc tách riêng:** tìm kiếm, khoảng ngày (tối đa 366 ngày), tổ (chỉ Quản đốc), loại hỏng, tình trạng phiếu (gồm Đã chấp nhận), phản đối (không phản đối, chờ quyết định, đã quyết định); lọc phía máy chủ. Tổ trưởng không mở rộng được sang tổ khác bằng bộ lọc tổ.
  - **Bảng gọn:** từ 15 cột còn 7 (phiếu, đơn / mã hàng, công đoạn / công nhân, hỏng, lý do, tình trạng, thao tác); thông tin phụ ở dòng mở rộng.
  - **Giá trị biên:** số lượng 1 đến 1.000.000; ghi chú, lý do hủy, phản hồi, ghi chú khi chấp nhận tối đa 500 ký tự sau khi cắt khoảng trắng; lý do Khác bắt buộc ghi chú; ca, loại, lý do, ngày làm việc kiểm bằng thông báo tiếng Việt; thiếu phiên bản dữ liệu báo rõ.
  - **Hạn phản đối 48 giờ:** công nhân chỉ phản đối được trong 48 giờ kể từ lúc phiếu được ghi (`RecordedAt`; đúng 48 giờ vẫn được), quá hạn thì backend từ chối với thông báo tiếng Việt và màn Hàng hỏng của tôi ẩn nút phản đối. Phiếu quá 48 giờ không bị phản đối thì job nền `DefectAutoConfirmJob` (15 phút quét một lần, `DefectAutoConfirmService`) tự chuyển `RECORDED` sang `CONFIRMED`, giờ chuyển nằm ở `UpdatedAt`; phiếu đã bị phản đối vẫn chờ Quản đốc quyết định. Hệ quả: phiếu đã tự chốt không hủy được nữa (hủy chỉ áp dụng cho phiếu `RECORDED`).
  - **Bỏ trạng thái "Đã khóa" ở ứng dụng:** ứng dụng chưa có chỗ nào chuyển phiếu sang `LOCKED` (khi duyệt bảng lương chỉ kỳ kế toán bị khóa, phiếu giữ nguyên trạng thái, việc chặn sửa do trigger `trg_DefectRecord_PeriodLock` lo). Vì vậy `LOCKED` bị bỏ khỏi `DefectStatuses.All` (lọc `status=Locked` trả 400), ô lọc, nhãn và kiểu `DefectStatus` ở giao diện. Database giữ nguyên `LOCKED` trong `CK_DR_Status` và trigger; hằng `DefectStatuses.Locked` còn lại cho test điểm hạng.
  - **Dữ liệu demo:** `SQL/NX-MTD_Database.sql` mục 11 có đủ các tình huống (đã hủy, tự chốt, chờ quyết định, đã chấp nhận sau phản đối, phiếu mới còn trong hạn phản đối).
- **Giữ nguyên:** việc ghi phiếu vẫn chỉ do tổ trưởng, tổ phó tổ may; hủy phiếu vẫn theo hạn sửa (Quản đốc sau hạn phải nhập lý do).
- **Chưa xử lý:** không còn (giới hạn của đợt QC xử lý ở DEV-ALL-38).
- **Cần sửa trong tài liệu:** Report-3 UC56, UC22; ERD (`DefectRecord.Status`).
- **Trạng thái:** Mở

### DEV-ALL-38 · Sửa số hàng đạt QC: giới hạn nhập, chặn giảm dưới số đã bàn giao
- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC57, UC22 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `QcBatchService` (sửa, xóa), `CreateQcBatchDtoValidator`, `UpdateQcBatchDtoValidator`, `DeleteQcBatchDtoValidator`, mã lỗi `QC_BELOW_HANDED_OVER`, hai form thêm và sửa đợt QC ở FE.
- **Tài liệu gốc ghi:** số đạt không vượt hàng đang có trên chuyền (MSG19); hạn sửa hết ca, sau hạn chỉ Quản đốc sửa kèm lý do (MSG20); không nêu giới hạn trên của số nhập và không nêu quan hệ với số đã bàn giao kho thành phẩm.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate, giá trị biên). Số QC đạt là nguồn của "còn bàn giao được" (QC đạt − đã bàn giao), nên sửa giảm hoặc xóa đợt có thể làm số này âm; số nhập cũng chưa có trần.
- **Code đang làm:**
  - **Chặn giảm dưới số đã bàn giao:** sau khi sửa hoặc xóa, tổng QC đạt của dòng đơn (mọi tổ) không được thấp hơn tổng số đã bàn giao cho kho thành phẩm (phiếu chờ nhận và đã nhận; phiếu bị từ chối hoặc đã hủy không tính). Đúng bằng thì được. Thông báo nêu số QC còn lại và số đã bàn giao.
  - **Giá trị biên:** số hàng đạt 1 đến 1.000.000 (thêm và sửa); lý do tối đa 500 ký tự sau khi cắt khoảng trắng; thiếu phiên bản dữ liệu báo rõ; thông báo "không âm" sai cho giá trị 0 đổi thành "lớn hơn 0".
- **Giữ nguyên:** sửa hoặc xóa đợt QC của đơn đã đóng vẫn được phép (chủ ý: Quản đốc cần chỉnh số liệu sau khi đóng đơn; có kỳ lương khóa, lý do bắt buộc sau hạn và nhật ký kiểm soát). Thêm mới cho đơn đã đóng vẫn bị chặn.
- **Chưa xử lý:** không.
- **Cần sửa trong tài liệu:** Report-3 UC57, UC22.
- **Trạng thái:** Mở

### DEV-ALL-39 · Chỉ tiêu KPI tổ may: giới hạn kỳ và số lượng, chặn sửa dưới số đã làm
- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · KPI tổ may · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `KpiService.UpdateAsync`, `SaveKpiTargetDtoValidator`, `SaveKpiDailyPlanDtoValidator`, `KpiTargetQueryValidator`, `KpiLimits`, form lập chỉ tiêu và lịch KPI ở FE (`KpiTargetFormModal`, `KpiCalendarBody`, `useKpiDailyPlan`, `periodRule`).
- **Tài liệu gốc ghi:** chỉ tiêu KPI theo kỳ, số lượng lớn hơn 0; không nêu độ dài tối đa của kỳ, trần số lượng, hay quan hệ giữa chỉ tiêu sửa lại và số tổ đã làm.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate, giá trị biên). Kỳ không giới hạn làm vòng lặp theo ngày chạy rất lâu và tràn cột `WorkingDays` (SMALLINT); số KPI từng ngày không có trần làm phép cộng tổng tràn int (lỗi 500); sửa chỉ tiêu thấp hơn số đã làm cho % đạt vô lý (vd. 500%).
- **Code đang làm:**
  - **Kỳ:** tối đa 366 ngày (gồm hai đầu), FE báo lỗi tại ô chọn kỳ.
  - **Số lượng:** chỉ tiêu cả kỳ và KPI từng ngày từ 1 đến 1.000.000 (bằng trần số lượng đơn); một lần lưu KPI ngày tối đa 366 dòng; dòng rỗng báo lỗi thay vì ném lỗi; ô nhập FE có trần tương ứng.
  - **Bộ lọc danh sách:** trạng thái chỉ nhận Active, Closed, Cancelled; từ khóa tối đa 100 ký tự sau khi cắt khoảng trắng.
  - **Chặn sửa dưới số đã làm:** khi sửa, chỉ tiêu cả kỳ không được nhỏ hơn tổng hàng hoàn thiện của tổ trong kỳ (đúng bằng thì được), thông báo nêu số đã làm. Lập mới không áp dụng.
- **Giữ nguyên:** các kiểm tra nghiệp vụ có sẵn (không trùng ngày giữa các kỳ, tổng không vượt số lượng đơn, kỳ không ở quá khứ, đơn đã đóng, khóa KPI ngày đã qua).
- **Chưa xử lý:** ô nhập FE chưa tự đặt mức tối thiểu bằng số đã làm (chỉ báo lỗi từ BE khi lưu).
- **Cần sửa trong tài liệu:** Report-3 phần KPI tổ may.
- **Trạng thái:** Mở

### DEV-ALL-40 · Đơn mua NVL: tạo là đặt hàng luôn, NVL lỗi thiếu tồn tạo đơn từ Mua NVL
- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC09, UC23 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `PurchaseOrderService.CreateAsync`, `CreatePurchaseOrderDto` và validator, `PlaceOrderModal`, `PurchaseOrderFormModal`, `DefectiveMaterialRequestHandler`, `RequestTypes` / `RequestTypePolicies` (loại `MATERIAL_PURCHASE`), `RequestRepository.GetMaxCodeAsync`, ràng buộc `CK_Request_Type`.
- **Tài liệu gốc ghi:** Quản đốc tạo đơn mua ở trạng thái chờ chốt rồi mở chi tiết để đặt hàng; duyệt đơn NVL lỗi thiếu tồn thì hệ thống tự tạo đơn mua chờ chốt.
- **Lý do:** yêu cầu của người dùng. Quản đốc phải nhập nhà cung cấp, số lượng hai lần (lúc tạo và lúc đặt hàng); đơn mua tự tạo thiếu nhà cung cấp và đơn giá nên không có giá trị, Quản đốc muốn tự tạo đơn mua.
- **Code đang làm:**
  - **Tạo là đặt hàng:** form tạo thêm ngày đặt (không sau hôm nay) và số lần giao dự kiến (1 đến 99), đơn giá lớn hơn 0; đơn vào thẳng trạng thái đã đặt, ghi nhật ký và báo Kế toán, Thủ kho như bước Đặt hàng cũ. Form Đặt hàng (cho đơn chờ chốt có sẵn) điền sẵn nhà cung cấp của đơn.
  - **NVL lỗi thiếu tồn:** không tự tạo đơn mua. Phần đủ tồn vẫn tạo đơn Xin NVL cho Thủ kho; phần thiếu tạo đơn từ loại `MATERIAL_PURCHASE` ("Mua NVL", hệ thống tạo, Quản đốc xử lý, không cần duyệt) kèm NVL và số thiếu để Quản đốc tự tạo đơn mua.
  - **Database:** `CK_Request_Type` thêm `MATERIAL_PURCHASE` (patch `SQL/patches/2026-11-01_all_changes.sql` phần 9, script chính và dbml đã cập nhật).
  - **Sửa lỗi kèm theo:** một lần duyệt tạo hai đơn từ hệ thống thì trùng mã đơn (409); hàm sinh mã nay tính cả đơn vừa thêm chưa lưu.
- **Giữ nguyên:** đơn chờ chốt đã có trong database vẫn đặt hàng và hủy được ở form cũ.
- **Chưa xử lý:** đơn tạo tay không còn trạng thái chờ chốt nên không có bước hủy trước khi đặt; đơn Mua NVL chưa liên kết với đơn mua Quản đốc tạo ra nên phải bấm Hoàn thành thủ công.
- **Cần sửa trong tài liệu:** Report-3 UC09, UC23; ERD (`Request.RequestTypeCode`).
- **Trạng thái:** Mở

### DEV-ALL-41 · Phiếu xuất hàng: giá trị biên, phiên bản phiếu; báo lỗi tải ảnh quá lớn

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC45–UC47 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `DispatchNoteService`, `DispatchNoteDtoValidators`, ba `DispatchNotesController`, `DispatchNoteDto` (thêm `RowVer`), màn phiếu xuất ở FE; `ApiServiceExtensions`, `ExceptionHandlingMiddleware`; `imageFile`, `useRequestForm`, `useReceiptForm` ở FE.
- **Tài liệu gốc ghi:** không nêu giới hạn ngày giao, ngày khách nhận, số lượng; không nêu xuất kho khi đơn đã đóng.
- **Lý do:** yêu cầu của người dùng (kiểm tra validate, giá trị biên; kiểm tra các chỗ tải ảnh).
- **Code đang làm:**
  - **Ngày:** ngày giao từ hôm nay đến 366 ngày sau; ngày khách nhận không sau hôm nay.
  - **Trạng thái đơn:** Thủ kho không xuất được phiếu của đơn đã hủy, dừng hoặc hoàn tất sau khi phiếu được lập.
  - **Giá trị biên:** số xuất và số khách nhận tối đa 1.000.000 mỗi dòng, tối đa 2.000 dòng; địa chỉ 500, ghi chú 1.000 ký tự sau khi cắt khoảng trắng; có validator cho bộ lọc danh sách.
  - **Phiên bản phiếu:** hủy, xuất kho, từ chối, xác nhận khách nhận gửi kèm `rowVer` của phiếu đang xem; lệch thì 409 `COMMON_CONCURRENCY_CONFLICT`. Hai API hủy và xuất kho trước đây không có body nay bắt buộc body `{ rowVer }`.
  - **Tải ảnh:** tệp vượt giới hạn dung lượng trước đây trả 500, nay trả 413 với câu báo dung lượng ảnh; ảnh mã hàng ở FE chỉ nhận JPG, PNG, WebP ngay lúc chọn; cảnh báo ảnh chưa tải được kèm lý do từ máy chủ.
- **Giữ nguyên:** số xuất không vượt số còn phải giao và thành phẩm khả dụng; ảnh phiếu có ký là bắt buộc trước khi xuất.
- **Chưa xử lý:** ảnh HEIC từ iPhone bị từ chối, chưa tự chuyển đổi định dạng.
- **Cần sửa trong tài liệu:** Report-3 UC45, UC46, UC47.
- **Trạng thái:** Mở

### DEV-ALL-42 · Lệnh cắt cả bộ tính số mét vải theo bìa của mã hàng

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC10, UC19 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** bảng mới `ProductMarker`, `ProductMarkerFabric` (patch `SQL/patches/2026-11-02_all_changes.sql`, `SQL/NX-MTD_Database.sql` đã cập nhật); `GET`, `PUT .../products/{id}/spec` thêm `markers`, `markerFabrics` (`PUT` bắt buộc gửi hai danh sách); `WorkOrderFabricChecker`, `ProductSpecService`; tab "Bìa" ở màn định mức.
- **Tài liệu gốc ghi:** DEV-ALL-32: lệnh cắt thường tính vải theo kích thước từng chi tiết trong `ProductComponentMaterial`.
- **Lý do:** yêu cầu của người dùng. Xưởng có sẵn bìa theo mã hàng, nhập kích thước từng chi tiết cho từng màu × size tốn công và kém chính xác hơn bìa.
- **Code đang làm:**
  - **Lưu dữ liệu:** `ProductMarker`: mỗi dòng là một bìa (`MarkerNo`) ở một size, có dài, rộng; một bìa tính cho một sản phẩm. `ProductMarkerFabric`: bìa nào, màu áo nào, dùng vải nào; vải không đổi theo size. Bìa không gắn với chi tiết, nên một chi tiết dùng nhiều vải vẫn khai được; mỗi vải dùng trên sản phẩm cần một bìa.
  - **Tính số mét cả bộ:** với mỗi dòng lệnh, tra các bìa có vải cho màu áo đó; gộp số sản phẩm theo (vải, bìa, size); số bìa ngang khổ = khổ vải ÷ rộng bìa, làm tròn xuống; số hàng = số sản phẩm ÷ số bìa ngang khổ, làm tròn lên; số mét = số hàng × dài bìa. Cộng theo vải rồi so với kho khả dụng + vải tổ cắt đang giữ, nêu đúng vải thiếu.
  - **Chưa tính được:** bìa chưa có kích thước của size, vải thiếu khổ hoặc không tính theo mét, hoặc vải có trong định mức chi tiết cắt của màu đó mà chưa nằm trên bìa nào (báo để không bị bỏ sót vải thiếu).
  - **Quyền:** Kế toán và Admin sửa được bìa, cùng quyền với định mức; vai trò khác bị từ chối (403).
  - **Kiểm tra khi lưu:** không trùng; size và màu phải có trong màu – size của mã hàng; mỗi số bìa có đủ kích thước và vải; vải phải là NVL loại vải đang dùng và có trong định mức chi tiết cắt của màu đó. Vì `MarkerNo` không có FK nên backend kiểm việc khớp số bìa giữa hai bảng.
- **Giữ nguyên:** vẫn chỉ cảnh báo, không chặn lập lệnh, không lưu kết quả kiểm vải. Cắt lẻ và lệnh cắt bù vẫn tính theo kích thước chi tiết. `ProductComponentMaterial` không đổi.
- **Chưa xử lý:** mã hàng cũ chưa có bìa báo "chưa tính được" cho đến khi nhập bìa. Số mét là ước tính theo hình chữ nhật của bìa, có thể dư so với sơ đồ giác thực tế. Kho tính tổng mét, không theo từng cuộn.
- **Cần sửa trong tài liệu:** Report-3 UC10, UC19; ERD (thêm `ProductMarker`, `ProductMarkerFabric`); `NX-MTD_AI_Context.md` mục 4.2.
- **Trạng thái:** Mở

### DEV-ALL-43 · Bàn cắt: chiều dài bàn cắt, vải đã cắt và vải còn lại

- **Ngày / Người / Task / PR:** 01/11/2026 · Claude (AI) · UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** cột mới `CuttingLay.LayLengthM` (patch `SQL/patches/2026-11-02_all_changes.sql`, `SQL/NX-MTD_Database.sql` đã cập nhật); `POST`, `PUT` bàn cắt bắt buộc thêm `layLengthM`; `CuttingLayDto` thêm `layLengthM`, `fabricUsedM`; `FabricRequirementDto` thêm `heldQty`, `cutQty`, `remainingQty`, `unmeasuredLayCount`; form, chi tiết và danh sách bàn cắt ở FE.
- **Tài liệu gốc ghi:** bàn cắt chỉ có số lớp và tỉ lệ size, không lưu số mét vải. Vải thực dùng chỉ suy ra khi kết thúc lệnh (đã nhận − đã trả).
- **Lý do:** yêu cầu của người dùng: biết vải đã cắt và vải còn lại ngay khi nhập sản lượng bàn cắt.
- **Code đang làm:**
  - **Vải đã cắt của bàn** = số lớp × chiều dài bàn cắt; tính, không lưu. Vải đã cắt và vải còn lại chỉ dựa vào chiều dài bàn cắt do tổ cắt nhập, không dùng bìa của mã hàng (bìa ở DEV-ALL-42 chỉ để ước tính khi lập lệnh).
  - **Vải còn lại** = vải tổ đang giữ của đơn (đã nhận − đã trả về kho) − tổng vải đã cắt của tổ trên đơn, tính riêng từng vải. Dùng cùng cách tính "tổ đang giữ" với kiểm vải lệnh cắt, nên nhiều lệnh của một đơn dùng chung số dư.
  - **Form nhập bàn:** hiện đang giữ, đã cắt, còn lại, bàn này dùng, sau bàn này còn; tính lại ngay khi đổi vải, số lớp, chiều dài. Khi sửa bàn cũ không tính trùng phần bàn đó.
  - **Giá trị biên:** chiều dài bàn cắt bắt buộc, lớn hơn 0, tối đa 1.000 m, tối đa 2 số lẻ.
- **Giữ nguyên:** vượt vải còn lại chỉ cảnh báo, không chặn lưu, vì số liệu phiếu nhận vải có thể chưa cập nhật kịp. Số cắt vẫn theo số lớp × tỉ lệ size.
- **Chưa xử lý:** bàn nhập trước khi có cột để trống chiều dài, không cộng vào số đã cắt (màn hình báo số bàn thiếu); sửa bàn đó thì phải nhập. Vải không tính theo mét không hiện số dư.
- **Cần sửa trong tài liệu:** Report-3 UC51; ERD (`CuttingLay`).
- **Trạng thái:** Mở

### DEV-ALL-44 · Thủ kho xem đơn thiếu NVL đã xử lý

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC08, UC39 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `WarehouseKeeper/ShortDeliveriesController`, `ShortDeliveryQuery`, `ShortDeliveryService`.
- **Tài liệu gốc ghi:** Thủ kho chỉ xem đơn thiếu NVL khi Quản đốc đã chọn giao bù và còn chờ nhận bù.
- **Lý do:** yêu cầu của người dùng. Đơn Quản đốc chốt không bù hoặc đã nhận đủ biến mất khỏi màn của Thủ kho.
- **Code đang làm:** Thủ kho thấy mọi đơn Quản đốc đã xử lý (giao bù hoặc chốt không bù), kể cả đơn đã hoàn thành; đơn chưa xử lý vẫn không hiện. Lọc "Đang chờ nhận hàng bù" vẫn dùng được. Thủ kho chỉ lập phiếu bổ sung ở đơn đang chờ hàng bù.
- **Cần sửa trong tài liệu:** Report-3 UC39.
- **Trạng thái:** Mở

### DEV-ALL-45 · Chốt không bù NVL khách cấp: phần thiếu chuyển thành số phải mua

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC08, UC39 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `ShortDeliveryService`; `OrderMaterial.CustomerQty`, `ExpectedDeliveryCount`.
- **Tài liệu gốc ghi:** AI Context 4.1.4: thiếu NVL thì xin khách trước, khách không cấp được mới mua. DEV-ALL-21: chốt không bù phiếu khách cấp chỉ chặn lập thêm phiếu, không đổi số khách cấp, nên số phải mua không tăng.
- **Lý do:** yêu cầu của người dùng. Trước đây khách hứa 100, giao 70, chốt không bù thì số phải mua vẫn bằng 0, không mua được 30 còn thiếu.
- **Code đang làm:** khi Quản đốc chốt không bù đơn thiếu của phiếu khách cấp, `CustomerQty` giảm xuống bằng số đã nhận thật (phiếu đã xác nhận), `PurchaseQty` là cột tính nên tự tăng phần thiếu. Khách chưa giao gì thì `ExpectedDeliveryCount` về NULL theo `CK_OM_Delivery`. Ghi AuditLog giá trị cũ, mới, lý do trong cùng giao dịch. Đơn mua NCC không đổi.
- **Giữ nguyên:** hệ thống không tự tạo đơn mua hay đơn từ; Quản đốc tự tạo đơn mua khi cần. Chốt không bù vẫn chặn lập thêm phiếu khách cấp cho NVL đó.
- **Chưa xử lý:** đơn thiếu đã chốt không bù trước thay đổi này không được sửa lại số khách cấp; Quản đốc chỉnh tay ở NVL của đơn nếu cần. Phiếu khách cấp còn chờ xác nhận lúc chốt không được tính vào số đã nhận.
- **Cần sửa trong tài liệu:** Report-3 UC39; `NX-MTD_AI_Context.md` mục 4.1.
- **Trạng thái:** Mở

### DEV-ALL-46 · Vải cố định đơn vị mét, khổ vải tính bằng mét

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC24 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `MaterialService`, validator NVL, `WorkOrderFabricChecker`, form NVL ở FE. Không đổi schema.
- **Tài liệu gốc ghi:** `Material.Unit` là chữ tự do; khổ vải nhập bằng cm.
- **Lý do:** yêu cầu của người dùng. Vải khác mét không tính được vải cần, khổ vải quen dùng đơn vị mét.
- **Code đang làm:** NVL loại vải luôn lưu `Unit = m`, backend bỏ qua đơn vị gửi lên, form khóa ô đơn vị. Khổ vải trên form nhập bằng mét (tối đa 2 số lẻ), đổi sang cm khi gửi; API và cột `WidthCm` vẫn là cm vì bìa và chi tiết tính bằng cm. Cảnh báo "rộng hơn khổ vải" báo khổ bằng mét.
- **Giữ nguyên:** phụ liệu nhập đơn vị tự do. Bìa, chi tiết vẫn nhập cm. Chiều dài bàn cắt vẫn là mét.
- **Chưa xử lý:** database không có ràng buộc đơn vị của vải; vải cũ khác mét (nếu có) đổi sang mét khi sửa và lưu lại NVL, chưa đổi số lượng tồn tương ứng.
- **Cần sửa trong tài liệu:** Report-3 UC24; ERD (`Material.Unit`).
- **Trạng thái:** Mở

### DEV-ALL-47 · Nút tạo đơn mua NVL chuyển sang màn Phiếu nhập NVL

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC23, UC37 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OrderMaterialPage`, `MaterialReceiptListPage` ở FE. Không đổi API, schema.
- **Tài liệu gốc ghi:** Quản đốc tạo đơn mua NVL dùng chung ở màn NVL của đơn (TH-12).
- **Lý do:** yêu cầu của người dùng.
- **Code đang làm:** màn NVL của đơn bỏ nút; màn Phiếu nhập NVL có nút "Tạo đơn mua" cho Admin và Quản đốc. Thủ kho không thấy nút, vẫn chỉ lập phiếu nhập. Nút ở màn Đơn mua NVL giữ nguyên.
- **Cần sửa trong tài liệu:** Report-3 UC23 (màn thao tác).
- **Trạng thái:** Mở

### DEV-ALL-48 · Phải phân công đủ công đoạn trước khi nhận BTP

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC52, UC42, GBR-20 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `MaterialIssueService.ConfirmAsync`, mã lỗi `ASSIGNMENT_INCOMPLETE`, màn Phân công công đoạn ở FE. Không đổi schema, API phân công giữ nguyên.
- **Tài liệu gốc ghi:** GBR-20: phân công chỉ là gợi ý nạp lưới sản lượng, không bắt buộc.
- **Lý do:** yêu cầu của người dùng. Phân công là việc làm trước khi nhận BTP, làm cơ sở cho cả đợt làm đơn: công nhân nào làm công đoạn nào.
- **Code đang làm:**
  - **Chặn khi nhận BTP:** tổ may xác nhận nhận phiếu cấp BTP thì mọi công đoạn may đang dùng của các mã hàng trên phiếu phải có ít nhất một công nhân đang làm của tổ; thiếu thì báo 409, nêu số công đoạn thiếu và tối đa 5 mã. Phân công của đơn khác, tổ khác, đã bỏ, hoặc công nhân đã nghỉ, chuyển tổ không tính. Phiếu cấp vải của tổ cắt không kiểm.
  - **Validate của phân công:** chỉ công đoạn tổ may, chỉ công nhân (không phải tổ trưởng, tổ phó) đang làm của tổ; đơn đã đóng thì không bỏ phân công được; mỗi lần giao 1 đến 500 công đoạn, không trùng.
  - **Mã hàng chưa có công đoạn:** mã hàng trên phiếu không có công đoạn may đang dùng thì cũng bị chặn, nêu mã hàng, vì chưa phân công được. Màn phân công báo trước: mã được chia mà chưa có công đoạn vẫn hiện trong ô chọn mã với nhãn "chưa khai công đoạn", kèm cảnh báo nêu mã hàng; mặc định mở mã đã có công đoạn.
  - **Dữ liệu demo:** đơn DEMO-DH003 phân công đủ công đoạn trong `SQL/NX-MTD_Database.sql`; database đã dựng chạy `SQL/patches/2026-11-02_all_changes.sql`.
  - **Màn phân công:** mỗi công đoạn một dòng, chọn nhiều công nhân ngay trên dòng; chọn thêm là phân công, bỏ chọn là đóng phân công (giữ lịch sử). Có thanh tiến độ; tìm theo mã, tên; lọc theo nhóm, công nhân (kèm số công đoạn đang làm), tình trạng. Bảng phân trang; tích chọn nhiều dòng (giữ khi chuyển trang) rồi giao một lần cho một công nhân, thay hộp phân công nhiều công đoạn. Vẫn có chép từ đơn khác. Bỏ hộp "Đổi người" vì chọn và bỏ chọn đã thay thế.
- **Giữ nguyên:** sau khi đã nhận BTP, công nhân làm thay vẫn nhập sản lượng được và gắn nhãn ngoài phân công (phần còn lại của GBR-20). Phiếu đã nhận trước thay đổi này không bị ảnh hưởng. API đổi người ở BE vẫn còn.
- **Chưa xử lý:** phiếu cấp BTP vẫn lập được khi tổ chưa phân công, chỉ chặn lúc tổ nhận. Bỏ phân công sau khi đã nhận BTP không bị chặn, chỉ ảnh hưởng lần nhận sau.
- **Cần sửa trong tài liệu:** Report-3 UC52, UC42, GBR-20.
- **Trạng thái:** Mở

### DEV-ALL-49 · Quản đốc, Admin chia dòng đơn (mã hàng × màu × size) cho tổ may

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC52, UC42 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** bảng mới `OrderLineTeam`, `OrderLineTeamService`, `OperationAssignmentService`, `MaterialIssueService`, API `manager/order-line-teams`, `LookupService`, `OrderLookupService`, `RequestService`, `KpiService`; màn mới "Chia đơn cho tổ may", màn Phân công công đoạn. Patch `SQL/patches/2026-11-02_all_changes.sql`.
- **Tài liệu gốc ghi:** tổ may phân công theo đơn, không có bước chia đơn hoặc mã hàng cho tổ.
- **Lý do:** yêu cầu của người dùng. Một tổ có thể chỉ làm một mã hàng, một màu hoặc một size trong đơn. Tổ cắt chỉ có một tổ nên không chia.
- **Code đang làm:**
  - **Chia:** màn "Chia đơn cho tổ may" cho Admin, Quản đốc liệt kê từng dòng đơn (mã hàng × màu × size) của đơn đang mở, chọn một hoặc nhiều tổ may ngay trên dòng; tích nhiều dòng rồi chia cho thêm tổ một lần (tối đa 500 dòng, tổ đang được chia giữ nguyên). Quan hệ nhiều-nhiều: một dòng có nhiều tổ, một tổ nhận nhiều dòng. Tổ trưởng tổ mới được chia nhận thông báo. Thay đổi ghi nhật ký.
  - **Không bỏ chia được** (409) tổ có phiếu cấp BTP chưa bị từ chối của đúng dòng đó, hoặc dòng đó là dòng cuối của mã hàng mà tổ đang có phân công hiệu lực, chỉ tiêu KPI chưa hủy.
  - **Màn phân công và KPI vẫn theo mã hàng,** vì công đoạn khai theo mã, không theo màu, size: tổ được làm mã hàng khi có ít nhất một dòng của mã đó. Đơn có từ 2 mã được chia thì chọn mã, bảng, bộ lọc và tiến độ theo mã đang chọn. API phân công và chép từ đơn khác cũng chặn mã chưa được chia.
  - **Cấp BTP:** Thủ kho lập phiếu cấp BTP có dòng chưa chia cho tổ nhận thì bị chặn, nêu mã hàng, màu, size.
  - **Ô chọn đơn và dòng đơn:** API tra cứu (`lookups`, `order-lookups`) chỉ trả đơn có dòng được chia và đúng các dòng đó khi người dùng thuộc tổ may, nên áp dụng cho mọi màn của tổ. Quản đốc, Admin, QA/QC, Thủ kho và tổ cắt không bị giới hạn.
  - **Đơn từ:** tổ may tạo, sửa đơn nêu dòng đơn chưa được chia, hoặc nêu đơn mà tổ không có dòng nào, thì bị chặn.
  - **Chỉ tiêu KPI:** ô chọn tổ chỉ liệt kê tổ có ít nhất một dòng của mã hàng; API cũng chặn (409).
  - **Không chặn thêm ở:** giao việc, sản lượng, hàng hỏng, QC, vì các bước này đã giới hạn theo BTP tổ nhận hoặc sản lượng của tổ, mà BTP đã phải được chia.
  - **Dòng bị bỏ khỏi đơn** (chỉ khi đơn còn NEW): việc chia của dòng đó bị xóa theo. Dòng mới thêm vào đơn đã chia thì chưa thuộc tổ nào, phải chia thêm.
  - **Dữ liệu đang có:** patch chia sẵn mọi màu × size của mã hàng cho tổ đang có phân công hiệu lực, phiếu cấp BTP, chỉ tiêu KPI chưa hủy hoặc đơn Xin BTP đang chờ. Đơn khác phải chia trước.
- **Cần sửa trong tài liệu:** Report-3 UC52, UC42; thêm chức năng chia dòng đơn cho tổ may.
- **Trạng thái:** Mở

### DEV-ALL-50 · Admin dùng màn công đoạn, thêm quản lý nhóm công đoạn

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC25, UC26 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OperationGroupService`, `OperationService`, API `admin/operations`, `admin/operation-groups`, `accountant/operation-groups`, màn Công đoạn và đơn giá ở FE. Không đổi schema.
- **Tài liệu gốc ghi:** UC25: Kế toán lập công đoạn. Nhóm công đoạn chỉ tạo được bằng cách gõ tên khi sửa từng công đoạn, không có chức năng quản lý.
- **Lý do:** yêu cầu của người dùng: chỉnh màn công đoạn và nhóm công đoạn của Admin và Kế toán.
- **Code đang làm:**
  - **Admin:** dùng được menu, thêm, sửa, ngừng dùng, dùng lại, nhập Excel công đoạn và quản lý nhóm. Admin chỉ xem đơn giá, không đặt hay gửi duyệt; nhập Excel của Admin không đọc đơn giá (API bỏ qua ngày hiệu lực). Lý do: Admin là người duyệt đơn giá (UC26), không tự đặt rồi tự duyệt.
  - **Nhóm công đoạn:** thêm, đổi tên, xóa trong một hộp thoại riêng theo mã hàng; tên không trùng trong mã hàng (409). Xóa nhóm đưa công đoạn trong nhóm về chưa có nhóm, vì nhóm chỉ để nhóm và tìm kiếm.
  - **Xếp nhóm hàng loạt:** tích nhiều công đoạn (giữ khi chuyển trang, tối đa 500) rồi xếp vào nhóm hoặc bỏ nhóm. Công đoạn và nhóm phải cùng mã hàng.
  - **Màn hình:** bảng phân trang, lọc theo nhóm kể cả "Chưa có nhóm", đổi mã hàng thì xóa bộ lọc. Gọi thống nhất là "Nhóm công đoạn" thay cho "Công đoạn to".
  - **Validate:** API chặn bậc ngoài 1 đến 9, thời gian chuẩn quá `DECIMAL(9,2)`, tên nhóm quá 200 ký tự, thiếu mã hàng khi lấy danh sách, mã công đoạn có dấu hoặc khoảng trắng, công đoạn cuối của tổ cắt. Đơn giá phải lớn hơn 0 (tài liệu và DB cũ cho phép 0), tối đa 100.000.000 đồng, tối đa 2 chữ số thập phân, bắt buộc ngày hiệu lực. File Excel cũng kiểm giới hạn TGCT và TIỀN theo từng dòng. Patch `SQL/patches/2026-11-02_all_changes.sql` thêm ràng buộc tương ứng ở DB.
  - **Ảnh hưởng tới các bảng khác:** không ngừng dùng được công đoạn còn việc đang chờ xác nhận hoặc chưa làm xong trong đơn đang mở (`WorkAllocation`, `vw_WorkerOutputCap`), vì màn giao việc ẩn công đoạn đã ngừng nên không thu hồi được và sản lượng cũng bị chặn. Công đoạn đã ngừng không sửa, gửi duyệt hay duyệt đơn giá được (`PieceRate`). Mã hàng đã ngừng không thêm, nhập công đoạn được. Excel không đánh dấu công đoạn cuối lên công đoạn đã ngừng.
  - **Gửi duyệt hàng loạt:** Kế toán tích nhiều công đoạn có đơn giá Nháp để gửi duyệt một lần, Admin nhận một thông báo chung.
  - **Bỏ ô tích "Giao việc kèm BTP":** cờ `Operation.UsesSemiFinished` từ 26/10 chỉ để tham khảo, chỉ tạo thẻ chữ "Kèm BTP" ở màn Công đoạn và "Dùng BTP" ở màn Chia việc, không quy tắc nào dùng. Đã bỏ cột, bỏ cột trong `vw_OperationAllocationProgress`, bỏ ở form, API và hai màn hình. Patch `SQL/patches/2026-11-02_all_changes.sql` (dữ liệu cột này bị xóa, trường này cũng bị xóa khỏi JSON của các dòng `AuditLog` của `Operation`, nên các dòng nhật ký cũ mất thông tin về cờ đó); `SQL/NX-MTD_Database.sql` đã sửa theo. API cũ gửi `usesSemiFinished` vẫn được, trường bị bỏ qua.
  - **Công đoạn cuối:** tick "Là công đoạn cuối" ở một công đoạn thì công đoạn cuối đang dùng trước đó tự bỏ tick (có log), nên mã hàng không bao giờ có hai công đoạn cuối đang dùng. Hệ thống lưu bỏ cờ cũ trước rồi mới ghi công đoạn mới, vì chỉ mục `UX_Operation_FinalStep` chặn hai dòng cùng là công đoạn cuối trong một lô lệnh. Ngừng công đoạn cuối hoặc bỏ tick vẫn được, hộp xác nhận cảnh báo mã hàng sẽ không còn công đoạn cuối. Nhập Excel vẫn báo 409 khi mã hàng đã có công đoạn cuối.
  - **Lọc theo trạng thái:** màn Công đoạn và màn Tổ bỏ ô "Hiện cả đã ngừng", dùng bộ lọc Trạng thái như các màn danh sách khác. Mặc định là Tất cả nên hiện cả dòng đã ngừng. Dòng tóm tắt của màn Công đoạn vẫn chỉ tính công đoạn đang dùng. Thêm bộ lọc Trạng thái cho màn Bàn cắt (`CuttingLayQuery.Status`, sai giá trị trả 400), Hàng hỏng của tôi (`DefectQuery.Status` ở `ListMineAsync`) và tab Lịch sử đồng bộ (`sync-sessions?status=`, sai giá trị trả 400); ba màn này lọc ở backend vì danh sách có giới hạn số dòng.
- **Chưa xử lý:** nhập Excel chưa đọc nhóm từ dòng tiêu đề nhóm của file. Gộp hai nhóm làm bằng cách lọc nhóm, tích hết rồi xếp sang nhóm kia.
- **Cần sửa trong tài liệu:** Report-3 UC25; thêm quyền Admin và chức năng quản lý nhóm công đoạn.
- **Trạng thái:** Mở

### DEV-ALL-51 · Nhân viên chưa bắt buộc thuộc tổ, quản lý thành viên trong màn Tổ

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC17, UC18 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `EmployeeService`, `TeamService`, validator tạo / sửa nhân viên, import nhân viên Excel, API `admin/teams` và `manager/teams`, màn Tổ ở FE. Không đổi schema (`Employee.TeamId` đã cho phép NULL).
- **Tài liệu gốc ghi:** UC17: nhân viên Công nhân, Tổ trưởng, Tổ phó bắt buộc chọn tổ khi tạo. UC18: tổ chỉ có chuyển tổ và bổ nhiệm.
- **Lý do:** yêu cầu của người dùng: tạo nhân viên trước, xếp vào tổ sau; quản lý thành viên ngay trong màn Tổ.
- **Code đang làm:**
  - **Tạo, sửa, import nhân viên:** chỉ Tổ trưởng và Tổ phó bắt buộc có tổ (trigger `trg_Employee_TeamLeadership` yêu cầu, và tổ phải là tổ cắt hoặc tổ may). Công nhân và các vai trò khác để trống tổ được, kể cả dòng import Excel không có mã tổ.
  - **Thêm nhân viên vào tổ** (`POST teams/{id}/add-members`): chỉ thêm người đang làm việc và chưa thuộc tổ nào; người đang ở tổ khác báo 409 `TEAM_MEMBER_HAS_TEAM`, phải dùng chuyển tổ. Tổ phải đang hoạt động. Danh sách người chọn lấy từ `GET teams/candidates` (không gồm Admin, Quản đốc, Kế toán). Có ghi `AuditLog` từng người, người được thêm phải đăng nhập lại.
  - **Loại khỏi tổ** (`POST teams/{id}/remove-members`): `TeamId` về NULL, người đó chờ được thêm vào tổ khác. Tổ trưởng, tổ phó báo 409 `TEAM_REMOVE_LEADER`, phải thôi giữ chức trước (giống chuyển tổ).
  - **Điều chuyển sang tổ khác:** giữ nguyên chức năng chuyển tổ có ngày hiệu lực (DEV-KH-10-1), chọn nhiều người trong tổ.
  - **Thôi giữ chức** (`POST teams/{id}/dismiss`): tổ trưởng hoặc tổ phó về Công nhân, vẫn ở tổ, giữ kiểu lương. Trước đây chỉ rời chức được bằng cách bổ nhiệm người khác.
  - **Bổ nhiệm:** màn Tổ hiện tổ trưởng, tổ phó đang giữ chức (hoặc "Chưa có"), tổ trưởng và tổ phó xếp đầu danh sách thành viên, tổ trưởng và tổ phó không tích chọn được để chuyển hay loại. Bổ nhiệm giữ nguyên quy tắc DEV-KH-10-2.
  - **Ảnh hưởng của công nhân chưa có tổ:** không có tổ nên không xuất hiện ở điểm danh, suất ăn, KPI, giao việc của tổ nào cho đến khi được thêm vào tổ.
- **Cần sửa trong tài liệu:** Report-3 UC17 (tổ không bắt buộc với công nhân), UC18 (thêm, loại thành viên, thôi giữ chức).
- **Trạng thái:** Mở

### DEV-ALL-52 · Lệnh cắt tự hoàn thành khi kho nhận đủ BTP

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC19, UC43 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `CutHandoverService.ConfirmAsync`, `WorkOrderCompletion` (mới), `WorkOrderService.CloseShortAsync` (thay `FinishCuttingAsync`), API `manager/work-orders/{id}/close-short` (mới, Admin dùng chung), bỏ API `team-leader/work-orders/{id}/finish-cutting`, màn chi tiết lệnh cắt. Không đổi schema.
- **Tài liệu gốc ghi / code cũ làm:** theo swimlane, BTP vào kho → tổ cắt trả vải thừa → tổ cắt bấm "Cắt xong" thì lệnh mới Hoàn thành và Quản đốc nhận số vải thực dùng (mục 943 của DEV-ALL-15, DEV-ALL-35).
- **Lý do:** yêu cầu của người dùng: tổ cắt không tự báo cắt xong nữa; Thủ kho nhận đủ số bàn giao theo lệnh thì hệ thống tự cập nhật lệnh cắt Hoàn thành.
- **Code đang làm:**
  - **Tự hoàn thành:** ngay khi Thủ kho xác nhận một phiếu bàn giao BTP, nếu mọi dòng của lệnh (màu × size, kể cả dòng chi tiết cắt lẻ) đã nhận đủ số kế hoạch tính theo số kho xác nhận (cộng mọi phiếu đã xác nhận) thì lệnh chuyển `COMPLETED`, ghi `CompletedAt`. Quản đốc nhận thông báo kèm vải đã nhận, đã trả, thực dùng tại thời điểm đó; tổ cắt nhận thông báo "lệnh cắt đã hoàn thành" cùng thông báo phiếu đã vào kho. Nhận dư kế hoạch vẫn tính là đủ.
  - **Bỏ nút "Cắt xong"** của tổ trưởng, tổ phó cắt. Trả vải thừa không còn là điều kiện để lệnh hoàn thành; tổ cắt vẫn lập phiếu trả vải sau khi lệnh hoàn thành được.
  - **Cắt thiếu:** Quản đốc hoặc Admin bấm "Đóng lệnh cắt thiếu" ở lệnh đang cắt, lý do bắt buộc (tối đa 300 ký tự, nối vào ghi chú lệnh). Chặn khi còn phiếu bàn giao hoặc phiếu trả vải chờ kho, hoặc còn BTP đã cắt chưa vào kho. Tổ cắt nhận thông báo lệnh đã đóng kèm số đã nhận / kế hoạch và lý do.
- **Cần sửa trong tài liệu:** Report-3 UC19, UC43 và swimlane tổ cắt: bỏ bước "báo cắt xong", thêm bước Quản đốc đóng lệnh cắt thiếu.
- **Trạng thái:** Mở

### DEV-ALL-53 · Vải còn lại chuyển sang gợi ý ở phiếu trả vải thừa

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC51, UC42 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** form bàn cắt (`LayFormModal`, bỏ `LayFabricBalance` và `utils/layFabric`), `MaterialReturnService.GetReturnableAsync` (thêm `ReturnableLineDto.SuggestedQty`), màn Lập phiếu trả vải. Không đổi schema.
- **Code cũ làm:** form bàn cắt hiện khối "Tổ đang giữ … m, đã cắt … m, còn lại … m" và số dư sau bàn này.
- **Lý do:** yêu cầu của người dùng: form bàn cắt gọn lại; số mét vải còn lại để hệ thống gợi ý khi tổ trưởng cắt trả vải về kho.
- **Code đang làm:**
  - **Form bàn cắt:** các ô Ngày cắt, Ca, Vải, Số lớp, Chiều dài bàn cắt nằm một hàng; bỏ khối vải còn lại; nhãn "Vải (tùy chọn)" sửa thành "Vải" vì ô này bắt buộc.
  - **Phiếu trả vải:** mỗi dòng phiếu cấp có số gợi ý = đã nhận − đã trả / đang trả − đã cắt (Σ số lớp × chiều dài các bàn của tổ trên cùng đơn, cùng vải), chia vào các dòng phiếu cấp cùng đơn, cùng vải (phiếu mới trước), không quá số còn trả được. Chọn phiếu cấp thì ô "Trả lần này" tự điền số gợi ý, tổ trưởng sửa lại theo cuộn vải thực tế. Có bàn cắt chưa nhập chiều dài thì không gợi ý và báo nhập theo cuộn thực tế.
- **Cần sửa trong tài liệu:** Report-3 UC42 (số trả gợi ý), UC51 (form bàn cắt).
- **Trạng thái:** Mở

### DEV-ALL-54 · Hộp thư tách thông báo do cấp trên gửi và do hệ thống tạo

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC05, UC20 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `NotificationQuery.Group`, `NotificationDto.IsManual`, `NotificationGroups`, màn hộp thư (`InboxTab`), `WorkAllocationService`; không đổi schema.
- **Tài liệu gốc ghi:** AI Context 4.8: thông báo gồm `Announcement` → `Notification`, không nêu việc lọc theo nguồn.
- **Code đang làm:** hộp thư lọc Tất cả / Từ quản lý (`SourceType = ANNOUNCEMENT`) / Hệ thống (các nguồn còn lại), mỗi dòng có nhãn nguồn. Hai thông báo phân việc của `WorkAllocationService` đổi nguồn từ WAREHOUSE sang PRODUCTION; thông báo đã tạo trước đó giữ nguồn cũ.
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC05 (bộ lọc hộp thư).
- **Trạng thái:** Mở

### DEV-ALL-55 · Phân công công đoạn theo công nhân

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC52 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OperationAssignmentsPage`, `AssignmentByWorker`, `WorkerOperationsModal`, `useSaveWorkerOperations`, `OperationOptionDto.StandardTimeSec`, bộ lọc tình trạng đổi thành dropdown; không đổi schema.
- **Tài liệu gốc ghi:** UC52: chọn công nhân theo từng công đoạn.
- **Code đang làm:** giữ màn cũ và thêm nút chuyển sang Theo công nhân: bảng công nhân kèm số công đoạn và các công đoạn đang làm, khung chọn công đoạn có lọc nhóm, tình trạng và nút Lưu. Lưu gồm một lần thêm theo lô rồi đóng từng phân công bị bỏ tích, chưa có API đóng hàng loạt nên không gói trong một transaction: lỗi giữa chừng thì phần trước vẫn đã lưu.
- **Lý do:** yêu cầu của người dùng, tổ đông người khó tìm công nhân trong ô chọn.
- **Cần sửa trong tài liệu:** Report-3 UC52 (thêm cách phân công theo công nhân).
- **Trạng thái:** Mở

### DEV-ALL-56 · KPI của tổ ở trang chủ tổ trưởng may

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC19 (KPI), UC21 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `TeamLeader/KpiTargetsController` (`GET /api/v1/team-leader/kpi-targets`), `TeamKpiPanel`, `HomePage`, `kpiColumns`; không đổi schema.
- **Tài liệu gốc ghi:** AI Context 4.8: KPI tổ may do Quản đốc lập, không nêu màn xem cho tổ trưởng.
- **Code đang làm:** tổ trưởng, tổ phó tổ may thấy khối KPI của tổ ở trang chủ, mặc định chỉ tiêu đang theo dõi, chỉ đọc. Tổ lấy từ token, bỏ qua `sewingTeamId` gửi lên (R1).
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC19 (KPI), UC21 (trang chủ theo vai trò).
- **Trạng thái:** Mở

### DEV-ALL-57 · Nhập sản lượng cuối ca theo công nhân và theo nhóm công đoạn

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC55, GBR-20 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OutputEntryBoard`, `OutputByWorker`, `WorkerOutputModal`, `workerOutputColumns`, `utils/outputWorkerBoard`, `useOutputEntry`, bỏ `OutputExtraRowBar`; `OutputGridRowDto.GroupName`. Không đổi schema, không đổi quy tắc lưu ở BE. DEV-KI-14-1: tổ trưởng không còn dạng thẻ trên điện thoại.
- **Tài liệu gốc ghi:** AI Context 4.3.5: lưới nạp sẵn từ phân công theo công nhân × công đoạn, công đoạn ngoài phân công thêm được cho riêng ca đó (GBR-20).
- **Code đang làm:**
  - Tổ trưởng, tổ phó thấy bảng công nhân của tổ theo ngày, ca, dòng đơn; mở khung của từng người để nhập và bấm Lưu. Quản đốc vẫn dùng lưới cũ (UC22).
  - Công đoạn chia theo nhóm. Nhập ở dòng nhóm điền cùng số cho các công đoạn lưu được của nhóm (còn hạn sửa, có đơn giá duyệt, còn số lần được giao); sửa lại từng công đoạn vẫn được.
  - Khung nhập chỉ hiện các công đoạn lấy từ màn Giao việc (đã giao và công nhân đã xác nhận), kèm dòng đã nhập từ trước. Bỏ thao tác thêm công đoạn ngoài phân công (GBR-20) ở màn tổ trưởng: theo quyết định của người dùng, muốn báo công đoạn nào thì giao ở màn Giao việc trước; trần `vw_WorkerOutputCap` (MSG16, trigger 50052) giữ nguyên. Công đoạn đã giao nhưng ngoài phân công vẫn hiện, có nhãn Ngoài phân công.
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC55 (màn nhập, nhập theo nhóm), GBR-20.
- **Trạng thái:** Mở

### DEV-ALL-58 · Dữ liệu demo đủ chức năng (mục 19.7, 19.8)

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · dữ liệu demo · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `SQL/NX-MTD_Database.sql` mục 19.7, `SQL/patches/2026-11-02_demo_full_test_data.sql`, `SQL/patches/2026-11-02_demo_output_group_test_data.sql`; không đổi schema.
- **Tài liệu gốc ghi:** AI Context mục 1: khách hàng duy nhất là công ty mẹ (seed 1 dòng `Customer`). Coding Rules 3.12: migrate đặt ở `SQL/Migrations/`.
- **Code đang làm:** thêm Công ty B và Công ty C (ngừng) để thử danh sách và lọc. Công đoạn cuối DEMO-QU02 chuyển sang công đoạn đang dùng có thứ tự lớn nhất vì công đoạn cuối cũ đã ngừng dùng. Tháng 2026-05 chuyển LOCKED. Patch đặt ở `SQL/patches/` theo cách repo đang làm, không có `SQL/Migrations/`.
- **Lý do:** yêu cầu tạo dữ liệu test đủ chức năng của người dùng.
- **Cần sửa trong tài liệu:** không có, chỉ là dữ liệu demo; cần xóa Công ty B, C nếu vẫn giữ quy tắc một khách hàng khi demo.
- **Trạng thái:** Mở

### DEV-ALL-59 · NVL của đơn nằm trong chi tiết đơn; Quản đốc xem đơn hàng

- **Ngày / Người / Task / PR:** 02/11/2026 · Claude (AI) · UC09 (phần NVL) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `Manager/CustomerOrdersController` (`GET /api/v1/manager/customer-orders`, `GET .../{id}`), `CustomerOrderService` (`ListOverviewAsync`, `GetOverviewAsync`, link thông báo đơn mới), `OrderOverviewPage`, `OrderOverviewListPage`, `OrderDetailTabs`, `OrderMaterialsTab`, `OrderMaterialLinkRedirect`; bỏ `OrderMaterialPage`, `PendingMaterialOrdersTable`, `GET admin|manager/order-materials/pending-orders`; không đổi schema. Thay phần đơn chờ khai báo của DEV-ALL-10 và DEV-ALL-26.
- **Tài liệu gốc ghi:** AI Context mục 3 và 4.1: đơn hàng do Admin quản lý, vai trò Quản đốc không có màn đơn hàng. DEV-ALL-10, DEV-ALL-26: NVL của đơn khai báo ở màn riêng `/warehouse/order-materials`, thông báo "Có đơn hàng mới" mở màn đó.
- **Code đang làm:**
  - Tạo đơn không nhập NVL. Tạo xong chuyển sang chi tiết đơn, tab "NVL của đơn"; thêm, sửa, sửa cả đơn, xóa NVL đều ở tab này. Đơn đã đóng thì tab chỉ đọc.
  - Admin và Quản đốc đều khai báo NVL ở tab này như trước đây ở màn riêng.
  - Bỏ menu và màn "NVL của đơn" cùng danh sách đơn chờ khai báo / mua NVL, theo quyết định của người dùng. Quản đốc, Admin tìm đơn cần NVL ở màn Đơn hàng (cột NVL). Thông báo đơn mới trỏ `/manager/orders/{id}?tab=materials`; đường dẫn cũ `/warehouse/order-materials` trong thông báo đã gửi chỉ còn chuyển hướng tới đơn hoặc danh sách đơn.
  - Quản đốc có menu "Đơn hàng" và màn chi tiết, chỉ xem: không có nút tạo, sửa, hủy, dừng, chuyển sản xuất; API tạo, sửa, hủy, dừng vẫn chỉ Admin gọi được. Lọc theo trạng thái và tìm kiếm; không có ô lọc khách hàng vì API danh sách khách chỉ dành cho Admin.
  - Giữ GBR-02: API của Quản đốc không trả đơn giá CMT, thành tiền; không có tab Lịch sử vì lịch sử đơn chứa đơn giá.
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC09 (luồng, màn NVL của đơn, quyền Quản đốc); AI Context mục 3 (vai trò Quản đốc).
- **Trạng thái:** Mở

### DEV-ALL-60 · Thêm NVL của đơn theo mã hàng hoặc NVL ngoài

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC09 (phần NVL) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `OrderMaterialService` (`GetProductMaterialsAsync`, `CreateBatchAsync`), `GET /api/v1/{admin|manager}/order-materials/product-materials`, `POST /api/v1/{admin|manager}/order-materials/batch`, `OrderMaterialsTab`, `OrderMaterialByProductModal`; không đổi schema. Bổ sung DEV-ALL-59.
- **Tài liệu gốc ghi:** UC09: khai báo từng NVL của đơn, chọn trong toàn bộ danh mục NVL.
- **Code đang làm:**
  - Tab NVL của đơn có hai nút. "Thêm theo mã hàng": chọn mã hàng trong đơn (đơn một mã thì tự chọn), bảng liệt kê NVL định mức của những màu × size đơn đặt, nhập số cần, khách cấp, số lần giao, ghi chú. "Thêm NVL ngoài": form từng dòng như trước, ô chọn NVL không có NVL đã có trong đơn.
  - Số lượng vẫn nhập tay, không tính từ định mức vì định mức không còn lượng dùng. NVL dùng chung cho nhiều mã hàng vẫn chỉ một dòng trong đơn (`UQ_OM`), không ghi NVL thuộc mã nào.
  - Bảng không hiện NVL đơn đã khai báo, NVL hoặc thành phần đã ngừng dùng. NVL không dùng thì xóa khỏi bảng; mọi dòng còn lại phải có số. Lưu cả bảng một lần: một dòng lỗi thì không lưu dòng nào.
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC09 (luồng thêm NVL của đơn).
- **Trạng thái:** Mở

### DEV-ALL-61 · Thêm NVL mới ngay ở màn định mức mã hàng

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC10, UC38 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `POST /api/v1/accountant/materials`, `SpecNormsTab`, `specNormColumns`, `useSaveMaterial`; không đổi schema.
- **Tài liệu gốc ghi:** UC38: Thủ kho quản lý danh mục NVL. Admin, Quản đốc được thêm nhanh khi khai báo NVL của đơn. Coding Rules 4.3: feature không import chéo feature khác.
- **Code đang làm:**
  - Ô chọn NVL trên từng dòng định mức có nút Thêm NVL mới như màn Thêm NVL ngoài; tạo xong tự chọn NVL đó cho dòng đang sửa.
  - Kế toán được thêm NVL mới vì là người nhập định mức. Sửa, ngừng dùng NVL vẫn chỉ Thủ kho.
  - Feature đơn hàng nạp lười `MaterialFormModal` qua `index.ts` của feature kho, như `purchase` đang dùng `PurchaseOrderFormModal`.
- **Lý do:** yêu cầu của người dùng.
- **Cần sửa trong tài liệu:** Report-3 UC10, UC38 (quyền thêm NVL của Kế toán); AI Context mục 3.
- **Trạng thái:** Mở

### DEV-ALL-62 · Chỉ tiêu KPI tổ may chia theo màu × size

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC19 (KPI tổ may), UC21 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** schema: bảng mới `KpiTargetLine` (`KpiTargetId`, `OrderLineId`, `TargetQty`; `UQ_KpiTargetLine`), patch `SQL/patches/2026-11-03_all_changes.sql`, script chính đã cập nhật. API: `SaveKpiTargetDto` bỏ `TargetFinishedQty`, thêm `Lines` (`orderLineId`, `targetQty`); `KpiTargetDto` thêm `Lines` (màu, size, chỉ tiêu, QC đạt); thêm `GET manager/kpi-targets/line-capacity`. `KpiService`, `IOutputQueryService.GetKpiLineFinishedAsync`, `KpiTargetFormModal`, `KpiLineTargetsTable`, cột Màu × size ở bảng KPI và KPI của tổ ở trang chủ. Bổ sung DEV-ALL-23, DEV-ALL-49.
- **Tài liệu gốc ghi:** UC19 / FR 3.14: chỉ tiêu KPI theo đơn + mã hàng + tổ + kỳ, một số `TargetFinishedQty`. DEV-ALL-23: tổng chỉ tiêu các tổ không vượt Σ số đặt của mã hàng. DEV-ALL-49: KPI vẫn theo mã hàng, chưa chia màu, size.
- **Lý do:** yêu cầu của người dùng. Khi nhiều tổ cùng làm một mã hàng, chia KPI chỉ có số lượng nên không biết tổ nào làm màu, size nào.
- **Code đang làm:**
  - **Lập / sửa:** chọn tổ xong, form liệt kê các màu × size của mã hàng đã chia cho tổ (`OrderLineTeam`): số đặt, đã giao cho tổ khác, tối đa; Quản đốc, Admin nhập chỉ tiêu từng dòng, để trống là không giao. Chỉ tiêu cả kỳ = tổng các dòng (BE tính, vẫn lưu ở `KpiTarget.TargetFinishedQty` nên lịch KPI theo ngày, kết thúc đơn, thông báo nhận thành phẩm không đổi).
  - **Trần theo từng dòng:** chỉ tiêu dòng ≤ số đặt − phần đã giao cho tổ khác ở dòng đó (chỉ tiêu đang chạy tính số giao, đã đóng tính QC đạt của dòng trong kỳ, đã hủy không tính), 409 `KPI_EXCEEDS_ORDER_QTY` nêu màu, size. Vẫn kiểm cả mã hàng như DEV-ALL-23 vì chỉ tiêu cũ có thể chỉ có số tổng.
  - **Dòng không hợp lệ:** dòng không thuộc mã hàng hoặc chưa chia cho tổ thì 409 `KPI_INVALID_REFERENCE`. Validator: ít nhất một dòng, tối đa 500, không trùng dòng, mỗi dòng 1 đến 1.000.000, tổng tối đa 1.000.000.
  - **Sửa:** dòng mới thêm, dòng bỏ đi xóa, dòng còn sửa số. Một dòng không được hạ (hoặc bỏ) dưới số QC đạt của tổ ở dòng đó trong kỳ (409 `KPI_PLAN_INVALID`). Nhật ký ghi cả danh sách dòng trước và sau.
  - **Xem:** bảng KPI (Quản đốc, Admin) và KPI của tổ ở trang chủ tổ trưởng có cột Màu × size: bấm xem QC đạt / chỉ tiêu từng màu × size. QC đạt theo dòng đếm như `vw_KpiDailyResult`: QC của tổ, đúng đơn + mã hàng, trong kỳ.
  - **Chỉ tiêu cũ:** patch chia số tổng của chỉ tiêu chưa hủy cho các màu × size đã chia cho tổ, theo tỉ lệ số còn trống của từng dòng; không đủ chỗ thì để nguyên, bảng hiện "Chưa chia", sửa thì form nhắc nhập lại theo màu × size.
  - **Không đổi:** KPI theo ngày vẫn theo tổng của chỉ tiêu, không chia màu × size.
- **Ảnh hưởng người khác:** Minh (KPI tổ may), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới.
- **Cần sửa trong tài liệu:** Report-3 UC19, UC21, FR 3.14 (form lập KPI theo màu × size, trần theo dòng); `NX-MTD_AI_Context.md` mục 4.8 (KPI tổ may) và 6.2 (bảng mới); `NX-MTD_Database.dbml`, `NX-MTD_Database_Mo_ta.md`, ERD.
- **Trạng thái:** Mở

### DEV-ALL-63 · Giao sản lượng công đoạn theo ngày cho công nhân

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC53, UC54, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** schema: `WorkAllocation` thêm `WorkDate`, `RetrievalNote`; `CK_WA_Mode` thêm `LEADER`, `SYSTEM`; `CK_WA_Behalf` chỉ bắt lý do với `ON_BEHALF`; `CK_WA_Retr` thêm `END_OF_DAY`, `ADJUSTED`; thêm `IX_WA_Day`; patch `SQL/patches/2026-11-03_all_changes.sql`, script chính đã cập nhật. API (`team-leader/work-allocations`): `GET daily`, `PUT daily`, `POST daily/retrieve-remaining`; `WorkAllocationDto` thêm `workDate`, `retrievalNote`. BE: `DailyWorkAllocationService`, `WorkAllocationAutoRetrieveJob`. FE: màn "Giao sản lượng theo ngày" (`DailyAllocationBoard`, `DailyWorkerModal`, `RetrieveRemainingModal`) thay bảng chia việc theo công đoạn và khung Giao / Thu hồi của từng công đoạn.
- **Tài liệu gốc ghi:** UC53 / UC54 / UC60: tổ trưởng chia việc theo công đoạn (số lần làm), công nhân xác nhận hoặc tổ trưởng xác nhận hộ; không có khái niệm ngày. Trần sản lượng cộng dồn theo công nhân × dòng đơn × công đoạn.
- **Code đang làm:**
  - **Giao theo ngày:** mỗi ngày tổ trưởng chọn ngày, đơn, dòng đơn; bảng công nhân của tổ (đã giao, đã làm, chưa làm hết trong ngày). Khung của từng công nhân lấy sẵn các công đoạn đã phân công (`OperationAssignment`) trước khi may, nhập số lần giao của ngày, nhập ở dòng nhóm thì điền cả nhóm như màn Sản lượng cuối ca. Thêm được công đoạn ngoài phân công (gắn nhãn).
  - **Phiếu của tổ trưởng ghi là CONFIRMED ngay** (`ConfirmMode = LEADER`, `ConfirmedQty = Quantity`), công nhân không phải xác nhận. Đường xác nhận / từ chối của công nhân và xác nhận hộ giữ nguyên cho phiếu PENDING cũ. Chỉ giao cho hôm nay hoặc ngày đã qua.
  - **Lưu là "số của ngày":** BE so với số giao ròng của ngày, giao thêm phần chênh (tối đa số còn giao được của công đoạn, 409 `ALLOCATION_EXCEEDS_REQUIRED`); hạ số thì ghi phiếu thu hồi `ADJUSTED`, bắt buộc lý do (`RetrievalNote`), không hạ dưới sản lượng đã báo của ngày (409 `PIECE_RETRIEVAL_EXCEEDS_HOLDING`).
  - **Thu hồi cuối ngày:** tổ trưởng bấm Thu hồi cuối ngày (chọn công nhân hoặc cả tổ, bắt buộc lý do): thu phần được giao nhưng chưa làm hết của ngày (`END_OF_DAY`). Nếu không thu, `WorkAllocationAutoRetrieveJob` (15 phút một lần) tự thu các ngày đã qua hạn sửa sản lượng (ngày D thu khi sang D+2), `ConfirmMode = SYSTEM`, ghi lý do tự động.
  - **Trần sản lượng không đổi:** `vw_WorkerOutputCap`, `trg_OutputRecord_Check`, `trg_WorkAllocation_Check` vẫn cộng dồn giao − thu hồi. Vì phần chưa làm hết của mỗi ngày bị thu hồi nên trần cộng dồn bằng phần giao còn lại; trong lúc ngày D chưa được thu, báo sản lượng của ngày D+1 vẫn tính trên phần dư đó. Phiếu cũ: `WorkDate` = ngày tạo.
  - **Màn đổi tên:** "Giao việc cho công nhân" thành "Giao sản lượng công đoạn theo ngày" (menu: Giao sản lượng theo ngày). Tab Phiếu giao / thu hồi giữ, thêm cột ngày làm việc và lý do thu hồi. Màn Phân công công đoạn (`OperationAssignment`) không đổi.
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh (sản lượng, UC55), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới. Chưa có test tích hợp trên SQL Server cho trigger với phiếu LEADER / SYSTEM.
- **Cần sửa trong tài liệu:** Report-3 UC53, UC54, UC60 (giao theo ngày, thu hồi cuối ngày, không còn xác nhận của công nhân với phiếu của tổ trưởng); FR 3.5, 3.6, 3.8; `NX-MTD_AI_Context.md` mục 4.3; `NX-MTD_Database_Mo_ta.md`, DBML, ERD (WorkAllocation).
- **Trạng thái:** Mở

### DEV-ALL-64 · Giao việc chuyển sang hôm sau, chuyển phần vượt khi nhập sản lượng cuối ca

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC53, UC55, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** không đổi schema (dùng `WorkAllocation.WorkDate`, `RetrievalReason = ADJUSTED`, `ConfirmMode = LEADER` đã có từ DEV-ALL-63; trigger 50050 / 50052 giữ nguyên). API: bỏ `POST team-leader/work-allocations/daily/retrieve-remaining`; `GET daily` thêm `carriedQty`, `previousQty` ở mỗi dòng; `DailyAllocationResultDto` bỏ `retrieved`; `GET .../output-records/grid` thêm `transferableQty` ở mỗi dòng, `POST .../output-records` thêm `transferExcess` ở thân lưu. BE: bỏ `WorkAllocationAutoRetrieveJob`, `RetrieveRemainingAsync`, `AutoRetrieveAsync`; thêm `OutputCapTransfer`. FE: bỏ nút / modal Thu hồi cuối ngày; bảng và khung giao việc thêm cột Tồn từ hôm trước, nút Giao như lần trước; khung nhập sản lượng của công nhân có cảnh báo chuyển phần vượt và hỏi xác nhận.
- **Tài liệu gốc ghi:** DEV-ALL-63: cuối ngày phần chưa làm hết được thu hồi (tổ trưởng bấm, hoặc hệ thống tự thu sau hạn sửa sản lượng). UC55: sản lượng vượt số lần được giao thì chặn (MSG16), tổ trưởng phải sang màn Giao việc giao thêm.
- **Code đang làm:**
  - **Không thu hồi cuối ngày:** phần chưa làm hết của các ngày trước là "Tồn từ hôm trước" của chính công nhân đó. Trần sản lượng của ngày = tồn từ hôm trước + giao trong ngày (trần cộng dồn `vw_WorkerOutputCap` vốn đã như vậy). Hạ số giao của ngày: tồn + số giao mới không nhỏ hơn sản lượng đã báo trong ngày. Phiếu `END_OF_DAY` / `SYSTEM` cũ vẫn hiện trong lịch sử.
  - **Giao như lần trước:** khung giao việc điền lại số giao ròng của lần giao gần nhất trước ngày đang xem cho từng công đoạn, đưa về khoảng nhập được.
  - **Trách nhiệm theo công đoạn, không theo BTP vật lý:** một BTP qua nhiều công đoạn do nhiều người làm thì mỗi người chịu trách nhiệm số lần của công đoạn mình; hàng chuyền tay giữa các công nhân trong ngày không phải ghi.
  - **Chuyển phần vượt cuối ca:** hai người chia nhau một công đoạn mà làm lệch so với lúc giao, khi nhập sản lượng người làm vượt, màn hình báo phần vượt chuyển được (phần dư của người cùng tổ, cùng công đoạn × dòng đơn, cộng phần tổ chưa giao). Tổ trưởng xác nhận thì trong một giao dịch: thu hồi `ADJUSTED` từ người dư nhiều trước (ghi lý do vào `RetrievalNote`), thiếu thì lấy phần tổ chưa giao, giao phần vượt cho người báo vượt, rồi mới ghi sản lượng. Lưu thu hồi, giao, sản lượng theo thứ tự (gọi `SaveChanges` mỗi bước) để trigger 50050 / 50052 thấy đúng trần. Người đang báo thêm trong cùng lần lưu không bị lấy phần dư. Không đủ nguồn thì chặn như cũ (409 `OUTPUT_EXCEEDS_CAP`).
- **Lý do:** yêu cầu của người dùng: một BTP có nhiều công đoạn chia cho nhiều người, hàng chuyền liên tục nên tổ trưởng không thể thu hồi / giao lại trong ngày; tổ trưởng chỉ nhập sản lượng cuối ca.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh (sản lượng, UC55). Không cần chạy patch DB.
- **Cần sửa trong tài liệu:** Report-3 UC53, UC55 (MSG16: cho chuyển phần vượt), UC60; FR 3.5, 3.6, 3.8; `NX-MTD_AI_Context.md` mục 4.3; `NX-MTD_Database_Mo_ta.md` mục 4.7 (`WorkAllocation`: không còn thu hồi cuối ngày, ví dụ chuyển phần vượt).
- **Trạng thái:** Mở

### DEV-ALL-65 · Quản đốc, Admin quản lý danh mục NVL

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC38 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** API: `admin/materials` và `manager/materials` thêm `GET` (danh sách phân trang), `GET {id}`, `PUT {id}`, `PATCH {id}/status` (trước chỉ có `POST` thêm nhanh). FE: menu và route "Danh mục NVL" (`ROUTES.materials`) mở cho Admin, Quản đốc; trang dùng chung `MaterialListPage`, gọi API theo role đang đăng nhập. Không đổi schema.
- **Tài liệu gốc ghi:** UC38: Thủ kho quản lý danh mục NVL. Quản đốc / Admin chỉ thêm nhanh NVL mới khi lập NVL của đơn (UC09), sửa / ngừng dùng vẫn do Thủ kho.
- **Code đang làm:** Quản đốc và Admin xem, tìm, lọc, thêm, sửa, ngừng dùng / dùng lại NVL như Thủ kho, cùng quy tắc kiểm tra của `IMaterialService` (trùng mã, màu NVL...).
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Thái (UC38, danh mục NVL).
- **Cần sửa trong tài liệu:** Report-3 UC38 (thêm actor Quản đốc, Admin); `NX-MTD_AI_Context.md` mục 3 (quyền theo role).
- **Trạng thái:** Mở

### DEV-ALL-66 · Xác nhận giao không nhập số khách nhận; xuất kho báo Quản đốc

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC45, UC47 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `DispatchNoteService` (`ConfirmDeliveryAsync`, `ExportAsync`), `ConfirmDeliveryDto` (bỏ `Lines`, bỏ `DeliveryLineInputDto`), `ConfirmDeliveryDtoValidator`, `WarehouseMessages.DispatchReceivedExceedsIssued` (bỏ). API `POST accountant/dispatch-notes/{id}/confirm-delivery` chỉ còn thân `{ customerReceivedDate, rowVer }`. FE: màn chi tiết phiếu xuất bỏ ô nhập số khách nhận, cột Khách nhận chỉ hiển thị. Không đổi schema.
- **Tài liệu gốc ghi:** UC47 / AI_Context mục 4.4: Kế toán xác nhận khách đã nhận → `DELIVERED` / `PARTIALLY_DELIVERED`; GBR-24: giao hàng luôn thành công. Code trước đây cho Kế toán nhập số khách nhận từng dòng (≤ số xuất). Xuất kho chỉ báo Kế toán.
- **Code đang làm:**
  - **Khách nhận = số xuất:** Kế toán chỉ chọn ngày khách nhận và tải ảnh biên bản giao; hệ thống ghi `ReceivedQty = IssueQty` cho mọi dòng, phiếu luôn `DELIVERED`. Phiếu không còn vào `PARTIALLY_DELIVERED` (giá trị vẫn giữ trong `CK_DN_Status` cho dữ liệu cũ). Trạng thái đơn hàng vẫn theo GBR-23 (`PARTIALLY_DELIVERED` khi tổng đã giao < số đặt).
  - **Thông báo khi xuất kho:** ngoài Kế toán, báo thêm Quản đốc "Hàng đã xuất kho"; Admin nhận bản sao thông báo của Quản đốc (DEV-ALL-67).
  - **Hủy phiếu:** giữ như cũ, Quản đốc chỉ hủy được phiếu `PENDING` (hàng chưa xuất kho).
- **Lý do:** yêu cầu của người dùng. Nhập số khách nhận nhỏ hơn số xuất làm phần chênh lệch đã trừ kho nhưng không quay lại kho, không lập phiếu giao bù được và đơn không lên được `DELIVERED`.
- **Ảnh hưởng người khác:** Thái (xuất hàng UC45–47).
- **Cần sửa trong tài liệu:** Report-3 UC47 (bỏ bước nhập số khách nhận, bỏ `PARTIALLY_DELIVERED` của phiếu), UC46 (thông báo Quản đốc, Admin); `NX-MTD_AI_Context.md` mục 4.4.
- **Trạng thái:** Mở

### DEV-ALL-67 · Admin nhận thông báo của Quản đốc; Quản đốc khác nhận thông báo việc Quản đốc làm

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · thông báo (KH-12) · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `NotificationService` (Infrastructure, thêm `ICurrentUser`). Không đổi `INotificationService`, không đổi chỗ gọi trong các service, không đổi schema. Thông báo chung (`Announcement`, `NotificationCenterService`) không đổi.
- **Tài liệu gốc ghi:** mỗi UC nêu người nhận thông báo riêng (VD UC37 phiếu nhập chờ xác nhận báo Quản đốc, UC46 Thủ kho từ chối phiếu xuất báo Quản đốc); Admin chỉ nhận một số thông báo (nguy cơ trễ hạn JOB-04, duyệt đơn giá, đề xuất bậc...).
- **Code đang làm:** áp chung cho mọi thông báo gửi qua `INotificationService`:
  - **Admin nhận bản sao** mọi thông báo có Quản đốc trong danh sách người nhận (thông báo Quản đốc nhận được coi là việc quan trọng cấp quản lý): phiếu nhập chờ xác nhận, đơn từ chờ Quản đốc xử lý, phiếu xuất bị từ chối, xuất kho, lệnh cắt hoàn thành, nhận thành phẩm báo KPI, kiểm kê chờ duyệt, thiếu NVL, đơn mua...
  - **Quản đốc khác nhận bản sao** mọi thông báo phát sinh từ thao tác của một Quản đốc (VD Quản đốc lập phiếu xuất → Thủ kho và các Quản đốc khác cùng nhận). Bản sao này không kéo thêm Admin.
  - **Người thao tác không nhận** thông báo về việc chính mình làm (trước đây Quản đốc / Admin thao tác có thể tự nhận).
  - Cùng một thông báo chỉ ghi một lần cho mỗi người trong một request (gọi Quản đốc rồi gọi Admin với cùng nội dung không bị trùng).
  - Job nền và agent chấm công không có người thao tác: chỉ áp luật Admin nhận bản sao.
- **Lý do:** yêu cầu của người dùng: hoạt động có thông báo quan trọng thì báo thêm Admin; thông báo do Quản đốc làm thì báo cho các Quản đốc khác.
- **Ảnh hưởng người khác:** tất cả luồng có thông báo (Khiêm, Kiều, Thái, Minh, Thảo); Admin và Quản đốc sẽ nhận nhiều thông báo hơn.
- **Cần sửa trong tài liệu:** Report-3 các UC có bước thông báo (người nhận); `NX-MTD_AI_Context.md` mục 4.8 (Thông báo).
- **Trạng thái:** Mở

### DEV-ALL-68 · Chọn đơn hàng, mã hàng, màu - size trước khi giao việc và nhập sản lượng

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC53, UC55 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** FE: component dùng chung `OrderLinePicker` (`components/common`), `OrderSelect` (thêm `sewingTeamId`, `disabled`), `useOrderOptions` / `useOrderLineLookup` (thêm `sewingTeamId`), `DailyAllocationBoard` (Giao sản lượng theo ngày), `OutputFilterBar` / `useOutputEntry` (Sản lượng cuối ca). BE: `DailyWorkAllocationService` (`GetBoardAsync`, `ValidateAsync`), `OutputService` (`GetGridAsync`, `SaveAsync`), `LookupService.GetOpenOrdersAsync`, `OrderLookupService.LinesAsync`. API: `GET common/lookups/orders` và `GET common/order-lookups/orders/{id}/lines` nhận thêm `sewingTeamId` (tùy chọn). Không đổi schema.
- **Tài liệu gốc ghi:** DEV-ALL-63: màn giao việc chọn ngày, đơn, dòng đơn (dòng đơn không bắt buộc, để trống là xem mọi dòng đơn). Sản lượng cuối ca chọn dòng đơn trong một ô "mã hàng - màu - size".
- **Code đang làm:**
  - Cả hai màn chọn theo thứ tự **Đơn hàng → Mã hàng → Màu - Size** (ô màu - size chỉ hiện các màu - size của mã hàng đã chọn, kèm số đặt nếu có). Đơn chỉ có một mã hàng thì mã đó được chọn sẵn.
  - **Giao sản lượng theo ngày:** chưa chọn đủ thì bảng công nhân trống và báo "Chọn mã hàng và màu - size để giao việc"; bỏ lựa chọn "Tất cả dòng đơn". Khung giao việc của công nhân chỉ có công đoạn của dòng đơn đã chọn.
  - **Sản lượng cuối ca:** vẫn bắt buộc dòng đơn như trước, tách ô chọn thành mã hàng và màu - size. Quản đốc phải chọn tổ may trước; đổi tổ thì bỏ đơn, dòng đơn đã chọn.
  - **Chỉ phần đã chia cho tổ (`OrderLineTeam`, DEV-ALL-49):** ô đơn hàng, mã hàng, màu - size chỉ hiện đơn / dòng đơn đã chia cho tổ (tổ trưởng: tổ của mình; Quản đốc: tổ đang chọn qua `sewingTeamId`, tổ may truyền tổ khác vẫn chỉ thấy tổ mình). BE chặn thêm: bảng giao việc bỏ dòng đơn chưa chia cho tổ; lưu giao việc, tải lưới và lưu sản lượng với dòng đơn chưa chia trả 409 `ASSIGNMENT_PRODUCT_NOT_ALLOTTED` (MSG "Màu, size này chưa được chia cho tổ của bạn..."). Trước đây màn giao việc hiện mọi dòng đơn cùng mã hàng và màn sản lượng không kiểm tra việc chia.
- **Lý do:** yêu cầu của người dùng: phải chọn đơn hàng, mã hàng, màu, size rồi mới giao để công nhân biết đang may cái gì; chỉ được chọn phần đã giao cho tổ.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh (UC55 sản lượng).
- **Cần sửa trong tài liệu:** Report-3 UC53, UC55 (mockup bộ lọc); `NX-MTD_AI_Context.md` mục 4.3.
- **Trạng thái:** Mở

### DEV-ALL-69 · Màn Sửa sản lượng sau hạn dùng bố cục của Sản lượng cuối ca

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC22, UC55 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** FE: `OutputEntryBoard`, `OutputByWorker` (dùng được cho tổ may Quản đốc chọn), `WorkerOutputModal` (thêm `requireReason`), `useOutputEntry` (bỏ số đang sửa trên lưới, lý do chung, `handleSave`); thêm `OutputReasonField`, `WorkerOutputAlerts`; xóa `outputColumns.tsx`, `OutputMobileList.tsx` (lưới công nhân × công đoạn và dạng thẻ trên điện thoại của Quản đốc), `outputKeyOf`. Không đổi API, không đổi schema.
- **Tài liệu gốc ghi:** UC22 / KI-11: Quản đốc sửa sản lượng sau hạn trên lưới công nhân × công đoạn, ghi một lý do cho cả lần lưu.
- **Code đang làm:**
  - Quản đốc chọn ngày, ca, **tổ may**, đơn hàng, mã hàng, màu - size (DEV-ALL-68) → bảng công nhân của tổ đó (số công đoạn đã nhập trong ca, tổng sản lượng, cảnh báo chưa chấm công; tìm và lọc chưa nhập / đã nhập) → bấm công nhân mở khung nhập theo nhóm công đoạn như tổ trưởng (điền theo nhóm, tìm công đoạn, cảnh báo vượt số giao, chuyển phần vượt).
  - **Lý do sửa** nằm trong khung nhập của từng công nhân, bắt buộc với Quản đốc (chưa ghi thì nút Lưu bị khóa và báo "Quản đốc sửa sản lượng phải ghi lý do."); mỗi lần lưu là sản lượng của một công nhân. Quản đốc vẫn sửa được dòng đã quá hạn (cờ `canEdit` do BE trả), tổ trưởng thì không. Khung của tổ trưởng không có ô lý do.
  - Điện thoại: dùng chung bảng công nhân của tổ trưởng thay cho dạng thẻ riêng của Quản đốc.
- **Lý do:** yêu cầu của người dùng: màn của Quản đốc gần giống màn Sản lượng cuối ca của tổ trưởng.
- **Ảnh hưởng người khác:** Minh (UC55 sản lượng), Kiều (UC22 sửa dữ liệu quá hạn).
- **Cần sửa trong tài liệu:** Report-3 UC22 (mockup, lý do theo từng lần lưu của công nhân), UC55.
- **Trạng thái:** Mở

### DEV-ALL-70 · Phiếu xuất hàng bỏ trạng thái giao một phần và số khách nhận

- **Ngày / Người / Task / PR:** 03/11/2026 · Claude (AI) · UC45–UC47 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** schema: `CK_DN_Status`, `CK_DN_Delivered`, `CK_DN_Dispatched` bỏ `PARTIALLY_DELIVERED`; bỏ cột `DispatchNoteLine.ReceivedQty` và `CK_DNL_Received`; `vw_OrderLineProgress.DeliveredQty` = tổng `IssueQty` của phiếu `DELIVERED`. Patch `SQL/patches/2026-11-03_dispatch_delivered_only.sql` (chuyển phiếu `PARTIALLY_DELIVERED` cũ thành `DELIVERED`, đơn `PARTIALLY_DELIVERED` đã đủ số thành `DELIVERED`); `SQL/NX-MTD_Database.sql` (bảng, view, dữ liệu demo XH-DEMO-010) và `docs/NX-MTD_Database.dbml` đã cập nhật. BE: `DispatchStatuses` (bỏ `PartiallyDelivered`), `DispatchNoteLine` (bỏ `ReceivedQty`), `DispatchNoteListItemDto` (bỏ `TotalReceivedQty`), `DispatchNoteLineDto` (bỏ `ReceivedQty`), `DispatchNoteService`, `DispatchNoteAttachmentAccess`, Excel phiếu xuất (bỏ cột "SL khách nhận"). FE: bỏ trạng thái "Giao một phần" (bộ lọc, nhãn), bỏ cột Khách nhận ở danh sách và chi tiết phiếu; "Đã giao đủ" đổi thành "Đã giao".
- **Tài liệu gốc ghi:** AI_Context 4.4 / UC47: Kế toán xác nhận khách đã nhận → `DELIVERED` / `PARTIALLY_DELIVERED`; DB có `ReceivedQty` (khách nhận thực tế ≤ số xuất). DEV-ALL-66 đã bỏ ô nhập số khách nhận (ghi bằng số xuất) nhưng còn giữ cột và trạng thái.
- **Code đang làm:** phiếu xuất chỉ còn PENDING / REJECTED / CANCELLED / IN_DELIVERY / DELIVERED. Kế toán xác nhận khách nhận (ngày + ảnh biên bản) thì phiếu `DELIVERED`, khách nhận đúng số xuất. Đơn hàng vẫn có `PARTIALLY_DELIVERED` theo GBR-23: tổng số xuất của các phiếu đã giao < số đặt.
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Thái (xuất hàng UC45–47), Khiêm (tiến độ đơn UC21 đọc `vw_OrderLineProgress`), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới (entity không còn `ReceivedQty`). Patch dữ liệu demo cũ `SQL/patches/2026-11-02_demo_full_test_data.sql` còn ghi `ReceivedQty` / `PARTIALLY_DELIVERED`: chỉ chạy được trước patch này.
- **Cần sửa trong tài liệu:** Report-3 UC47 (bỏ giao một phần, bỏ số khách nhận), sơ đồ trạng thái phiếu xuất; `NX-MTD_AI_Context.md` mục 4.4 và bảng trạng thái (`DispatchNote.Status`); `NX-MTD_Database_Mo_ta.md`, ERD (`DispatchNoteLine`).
- **Trạng thái:** Mở

### DEV-ALL-71 · Màu áo thành bảng `ProductColor`; mã hàng tối đa 5 ảnh phụ, mỗi màu 1-3 ảnh

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: bảng mới `ProductColor` (`ProductId`, `Color` NVARCHAR(50), UNIQUE (`ProductId`, `Color`), UNIQUE (`ProductColorId`, `ProductId`)). `ProductVariant`, `ProductMarkerFabric` **bỏ cột `Color`**, thêm `ProductColorId` với FK ghép (`ProductColorId`, `ProductId`) → `ProductColor`. `UQ_PV` thành (`ProductColorId`, `SizeCode`), `UQ_PMF` thành (`ProductId`, `MarkerNo`, `ProductColorId`). Bảng mới `ProductColorImage` (`ProductColorId`, `ImageKey`, `SortOrder` 1-3, UNIQUE (`ProductColorId`, `SortOrder`)). `CK_ProductImage_Sort` đổi từ 1-10 thành 1-5. `vw_OrderLineProgress.Color` đọc từ `ProductColor`.
  - Patch `SQL/patches/2026-11-05_product_color_images.sql`: đưa các tên màu đang có vào `ProductColor` (bỏ khoảng trắng đầu cuối, màu chỉ khác hoa thường gộp làm một), chuyển biến thể và vải của bìa sang `ProductColorId` rồi bỏ cột `Color`, gỡ ảnh phụ thứ 6 trở đi. `SQL/NX-MTD_Database.sql` (bảng, view, dữ liệu demo), `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật.
  - BE: entity `ProductColor`, `ProductColorImage`; `ProductVariant.Color`, `ProductMarkerFabric.Color` đổi thành điều hướng `ProductColor`. Mọi chỗ đọc màu của dòng đơn (cắt, sản xuất, KPI, kho, xuất hàng, đơn từ…) đọc `ProductVariant.ProductColor.Color`. DTO, API vẫn trả `color` dạng chuỗi như cũ nên FE không đổi. Lưu đơn hàng gặp màu mới thì tạo `ProductColor` trước, rồi mới tạo biến thể; lưu vải của bìa tra `ProductColorId` theo tên màu.
  - API mã hàng: danh sách và chi tiết trả thêm `colorImages` (`[{ color, images }]`), chi tiết trả thêm `colors` (các màu của mã hàng); `POST / PUT admin/products` nhận `colorImages` (null = giữ nguyên, rỗng = xóa hết). Job dọn ảnh mồ côi giữ cả ảnh trong `ProductColorImage`.
- **Tài liệu gốc ghi:** DB: màu áo là cột chữ `ProductVariant.Color`, và `ProductMarkerFabric.Color` chép lại tên màu đó. DEV-ALL-28: mã hàng có 1 ảnh chính và tối đa 10 ảnh phụ, không có ảnh theo màu.
- **Code đang làm:**
  - **Màu áo chỉ lưu tên ở `ProductColor`.** Biến thể, vải của bìa và ảnh theo màu đều trỏ `ProductColorId`. Database chặn hai màu trùng tên trong một mã hàng (collation không phân biệt hoa thường), và chặn biến thể hay vải bìa trỏ sang màu của mã hàng khác (FK ghép).
  - Ảnh phụ tối đa **5** (BE `ProductImageLimits.MaxExtra`, FE `MAX_EXTRA_IMAGES`, CHECK database). Mã hàng đang có hơn 5 ảnh phụ thì patch gỡ ảnh thứ 6 trở đi, file ảnh để job dọn ảnh mồ côi xóa.
  - **Ảnh theo màu:** form mã hàng có mục "Ảnh theo màu", mỗi dòng một màu với **1 đến 3 ảnh**. Ô màu gợi ý các màu của mã hàng và màu ở mã hàng khác. Tên trùng màu đã có (không phân biệt hoa thường, bỏ khoảng trắng) thì dùng lại màu đó; chưa có thì tạo `ProductColor` mới, vì mã hàng mới chưa có đơn hàng nào tạo màu. Màu bị bỏ khỏi danh sách mà không có biến thể hay vải bìa (tức chỉ được tạo để khai ảnh) thì xóa luôn. Không trùng màu, không dùng một ảnh cho hai màu, tối đa 30 màu mỗi lần lưu, tên màu tối đa 50 ký tự. Lưu là thay nguyên danh sách ảnh theo màu trong cùng transaction với ảnh phụ; gửi đúng như cũ (kể cả đổi thứ tự màu) thì không ghi lại.
  - Danh sách mã hàng: nhãn "+N" tính cả ảnh theo màu; khung "Xem tất cả ảnh" có thêm phần ảnh theo từng màu. Nhật ký ghi thêm "Số ảnh theo màu".
- **Lý do:** yêu cầu của người dùng (mỗi màu 1-3 ảnh, ảnh phụ còn 5). Lúc đầu ảnh theo màu chép tên màu như `ProductMarkerFabric`; người dùng chỉ ra tên màu sẽ lệch giữa các bảng vì không có khóa ngoại, nên tách màu thành bảng riêng.
- **Ảnh hưởng người khác:** Khiêm (UC10 mã hàng, đơn hàng), Thái (lệnh cắt, bìa cắt, xuất hàng), Minh (giao việc, sản lượng, KPI), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới (entity không còn `ProductVariant.Color`). Câu SQL tự viết đọc `ProductVariant.Color` phải join `ProductColor`. Các patch dữ liệu demo cũ (`SQL/patches/2026-11-02_demo_*.sql`) còn ghi `ProductVariant.Color`, chỉ chạy được trước patch này.
- **Cần sửa trong tài liệu:** Report-3 UC10 (ảnh phụ tối đa 5, ảnh theo màu, mockup form mã hàng); ERD và `NX-MTD_Database_Giai_thich.md` (bảng `ProductColor`, `ProductColorImage`; `ProductVariant`, `ProductMarkerFabric` bỏ `Color`); `NX-MTD_AI_Context.md` mục 8 dòng "giới hạn 5 ảnh".
- **Trạng thái:** Mở

### DEV-ALL-72 · Mật khẩu mới tối đa 50 ký tự; mọi ô "Lý do" tối đa 500 ký tự

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC03 (đổi mật khẩu), mọi UC có ô "Lý do" · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `ChangePasswordDtoValidator` (mật khẩu mới), các validator có ô lý do (đơn hàng, mua hàng, kho, cắt, sản xuất, giao việc, nhân sự, bậc thợ, chấm công, lương, đơn từ), cấu hình EF các cột lý do, tham số `@Reason` của `usp_Attendance_ApplyAdjustment` trong `AttendanceRepository`. FE: `ChangePasswordForm`, các ô nhập lý do. Không đổi schema (các cột lý do vốn đã NVARCHAR(500), `Account.LockReason` vẫn 300).
- **Tài liệu gốc ghi:** `NX-MTD_AI_Context.md` R2: không có luật mật khẩu (chỉ hai lần nhập khớp). Report-3 không ghi độ dài tối đa của ô lý do.
- **Code đang làm:**
  - **Mật khẩu mới** tối đa **50** ký tự (trước đây 100 ở BE); không có độ dài tối thiểu. Đăng nhập vẫn không giới hạn trên để tài khoản cũ còn vào được.
  - **Lý do** tối đa **500** ký tự ở mọi nơi, lấy từ `TextLimits.Reason` (BE) và `REASON_MAX_LENGTH` (FE) thay cho số 500 rải rác. Lý do của đơn từ (`RequestDtoValidators`) giảm từ 1.000 xuống 500. Ngoại lệ giữ nguyên: lý do khóa tài khoản 300 (cột `Account.LockReason`), lý do cắt thiếu 300 (nối vào ghi chú lệnh cắt, DEV trước đó).
  - Tham số `@Reason` của `usp_Attendance_ApplyAdjustment` ở `AttendanceRepository` lấy theo `TextLimits.Reason` (trước đây số 500 viết cứng).
- **Lý do:** yêu cầu của người dùng (kiểm tra giá trị biên của Search, Lý do, Mật khẩu). Mật khẩu được băm BCrypt (work factor 11) nên độ dài tối đa 50 không ảnh hưởng cột `PasswordHash`.
- **Ảnh hưởng người khác:** Khiêm (đơn từ UC, đơn hàng), Thái (kho, cắt), Minh (sản xuất, giao việc, chấm công, lương). Đơn từ cũ có lý do dài hơn 500 vẫn đọc được nhưng không sửa lại được nếu không rút ngắn.
- **Cần sửa trong tài liệu:** Report-3 UC03 (thêm "mật khẩu tối đa 50 ký tự"), các UC có ô lý do (giới hạn 500 ký tự); `NX-MTD_AI_Context.md` mục R2.
- **Trạng thái:** Mở

### DEV-ALL-73 · Công đoạn phải có đơn giá được duyệt mới giao được cho công nhân

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC53, UC55, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `OperationAssignmentService` (phân công một / nhiều công đoạn, sao chép phân công), `WorkAllocationService` (giao việc), `DailyWorkAllocationService` (giao theo ngày), lớp mới `AllocationRateCheck`, thông báo `Messages.AllocationPieceRateMissing`. Không đổi schema, không đổi API (lỗi trả 409, mã `PIECE_RATE_NOT_APPROVED` đã có).
- **Tài liệu gốc ghi:** Report-3 MSG18: chưa có đơn giá duyệt thì không nhập được sản lượng. Giao việc / phân công không đòi đơn giá.
- **Code đang làm:** công đoạn chưa có đơn giá **Approved** hiệu lực đến ngày giao (Nháp, Chờ duyệt, Từ chối, hoặc đơn giá bắt đầu sau ngày giao không tính) thì không phân công, không giao (phiếu giao, giao theo ngày với số lượng > 0) được; thông báo nêu mã công đoạn thiếu đơn giá. Giảm số giao và thu hồi không bị chặn. Sao chép phân công từ đơn khác bỏ qua công đoạn chưa có đơn giá. Ngày giao tính theo hôm nay (phân công, phiếu giao) hoặc ngày làm việc của phiếu (giao theo ngày).
- **Lý do:** yêu cầu của người dùng. Tránh giao việc rồi mới biết không nhập được sản lượng (MSG18).
- **Ảnh hưởng người khác:** Minh (đơn giá công đoạn, giao việc, sản lượng), Thái (tổ may). Công đoạn mới tạo phải được Admin duyệt đơn giá trước khi tổ trưởng giao việc.
- **Cần sửa trong tài liệu:** Report-3 UC53 / UC55 / UC60 (điều kiện trước: công đoạn đã có đơn giá duyệt), MSG18.
- **Trạng thái:** Mở

### DEV-ALL-74 · Họ tên nhân viên chỉ có chữ cái; ô mã chặn ký tự không cho phép

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC15, UC16, UC18 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `PersonNameRule`, `CreateEmployeeDtoValidator`, `AdminUpdateEmployeeDtoValidator`, `ManagerUpdateEmployeeDtoValidator` (kể cả nhập Excel vì dùng chung validator). FE: `utils/textInput.ts`; ô Họ tên, Mã nhân viên (`EmployeeFormModal`), Mã tổ (`TeamFormModal`), Mã công đoạn (`OperationFormModal`), Mã bậc thợ (`GradeCodeFormModal`). Dữ liệu mẫu `SQL/NX-MTD_Database.sql` và patch `SQL/patches/2026-11-05_employee_name_letters_only.sql` (đổi 5 tên mẫu có số hoặc `/` sang chữ).
- **Tài liệu gốc ghi:** Report-3 không ghi ký tự được phép trong họ tên.
- **Code đang làm:** họ tên gồm chữ cái (kể cả tiếng Việt có dấu) và một dấu cách giữa các từ, tối đa 100 ký tự; không số, không dấu gạch, chấm, nháy, `/`. BE trả 400 kèm thông báo; FE bỏ ký tự không hợp lệ ngay khi gõ hoặc dán và vẫn báo lỗi nếu còn sai. Ô mã chỉ nhận chữ, số và `. _ -` (mã bậc thợ chỉ chữ và số, tối đa 5), khớp quy tắc BE đã có. Ô số điện thoại và ô số lượng đã có bộ lọc từ trước. Nhân viên cũ có tên chứa số hay ký tự đặc biệt vẫn xem được nhưng phải sửa tên khi lưu lại.
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Khiêm (nhân viên, nhập Excel): file Excel có họ tên chứa số hoặc ký tự đặc biệt sẽ báo lỗi ở dòng đó. Morgan (dữ liệu mẫu).
- **Cần sửa trong tài liệu:** Report-3 UC15 / UC16 / UC18 (quy tắc họ tên), mẫu Excel nhập nhân viên.
- **Trạng thái:** Mở

### DEV-ALL-75 · Chi tiết đơn hàng hiện số đã giao

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC09 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `OrderLineDto.DeliveredQty` (chi tiết Admin), `OrderOverviewLineDto` mới thay cho `OrderLineLookupDto` trong `OrderOverviewDto` (chi tiết Quản đốc), `OrderRepository.GetDetailAsync` đọc `vw_OrderLineProgress.DeliveredQty`. FE: `OrderReadOnlyGrid`, `OrderSummary`, `orderGrid.ts`. Không đổi schema.
- **Tài liệu gốc ghi:** Report-3 UC09 chi tiết đơn không có số đã giao (tiến độ giao nằm ở Trang chủ).
- **Code đang làm:** lưới số lượng của đơn có thêm cột Đã giao và Còn phải giao theo từng màu; phần thông tin chung có "Đã giao / Tổng SL". Số đã giao = tổng số xuất của phiếu xuất ở trạng thái `DELIVERED` (DEV-ALL-70). Admin và Quản đốc đều thấy (không phải dữ liệu mật).
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Khiêm (UC09, UC21), Thái (xuất hàng).
- **Cần sửa trong tài liệu:** Report-3 UC09 (mockup chi tiết đơn).
- **Trạng thái:** Mở

### DEV-ALL-76 · Ngừng hợp tác với khách hàng / nhà cung cấp không bắt buộc ghi lý do

- **Ngày / Người / Task / PR:** 05/11/2026 · Claude (AI) · UC06, UC38 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `DiscontinueCustomerDto`, `DiscontinueSupplierDto` (`Reason` nhận null), validator bỏ bắt buộc, `CustomerService`, `SupplierService`. FE: hộp nhập lý do ở `CustomersPage`, `SuppliersPage` dùng `NoteModal` không bắt buộc. Không đổi schema (cột `DiscontinueReason` vốn cho NULL).
- **Tài liệu gốc ghi:** `NX-MTD_Database.sql` ghi lý do ngừng hợp tác bắt buộc; Report-3 MSG09.
- **Code đang làm:** lý do để trống (hoặc toàn khoảng trắng) vẫn ngừng được, `DiscontinueReason` lưu NULL và nhật ký không có lý do; nhập thì tối đa 500 ký tự (DEV-ALL-72).
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Khiêm (khách hàng), Thái (nhà cung cấp).
- **Cần sửa trong tài liệu:** Report-3 UC khách hàng / nhà cung cấp (bỏ MSG09 ở bước ngừng hợp tác), `NX-MTD_Database.sql` chú thích cột `DiscontinueReason`.
- **Trạng thái:** Mở

### DEV-ALL-77 · Ngày làm việc trong thời gian gia công; validate đơn Xin NVL / BTP; đề xuất khi cấp vải / BTP

- **Ngày / Người / Task / PR:** 06/11/2026 · Claude (AI) · UC40, UC53, UC55, UC56, UC57 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - BE: `ProductionGuard.BeforeOrderStart`, `DefectService`, `OutputService`, `QcBatchService`, `DailyWorkAllocationService` (kiểm ngày); `RequisitionRequestHandlers` (đơn Xin NVL / Xin BTP, đăng ký ở `WarehouseModule`, mã lỗi `REQUEST_LINES_INVALID`); `WorkOrderService.GetFabricNeedsAsync` và API mới `GET warehouse-keeper/work-orders/{id}/fabric-needs?color=&sizeCode=`. Không đổi schema.
  - FE: bộ chọn ngày ở form hàng hỏng, giao việc theo ngày, sản lượng cuối ca (`useWorkDateRange`); form đơn xin (`RequestFormModal`); thanh đề xuất ở `IssueCreateModal` (`FabricSuggestionBar`, `PieceSuggestionBar`).
- **Tài liệu gốc ghi:** Report-3 chỉ cấm ngày chưa tới (MSG ngày tương lai); đơn Xin NVL / BTP dùng form chung, chỉ kiểm số lượng > 0.
- **Code đang làm:**
  - **Thời gian gia công:** ngày làm việc của phiếu hàng hỏng, sản lượng cuối ca, đợt QC và giao việc theo ngày phải từ ngày nhận đơn trở đi và không quá hôm nay; sai thì báo "Ngày … trước ngày nhận đơn …". Ô chọn ngày ở FE chặn cùng khoảng này sau khi chọn đơn.
  - **Đơn Xin NVL / Xin BTP:** phải có 1 đến 50 dòng, không trùng; ngày cần không trước hôm nay khi tạo mới. **Xin NVL:** mỗi dòng phải chọn NVL trong danh mục đang dùng (không còn gõ tên tự do); **vải** nhập số lẻ tối đa 2 chữ số sau dấu phẩy, **NVL khác vải** (chỉ, cúc, phụ liệu…) chỉ nhập số nguyên, tối đa 9.999.999 mỗi dòng; đổi sang NVL không phải vải thì số đã nhập tự làm tròn. **Xin BTP:** số nguyên từ 1 đến 1.000.000. Loại đơn khác (linh kiện, máy…) giữ cách nhập cũ (lẻ tối đa 3 chữ số). Đơn Xin NVL cũ chỉ có tên hàng (chưa gắn NVL) phải chọn lại NVL khi sửa.
  - **Đề xuất khi lập phiếu cấp:** cấp BTP: chọn mã hàng + màu (+ size) rồi "Thêm dòng đề xuất" thêm các dòng đơn khớp, số cấp = nhỏ hơn của khả dụng trong kho BTP và số đặt, bỏ dòng hết hàng hoặc đã có. Cấp vải: chọn màu (+ size) của lệnh cắt rồi "Đề xuất số cấp" điền số mét cần (tính theo bìa / định mức, cùng bộ tính cảnh báo vải của lệnh cắt), không vượt khả dụng trong kho; Thủ kho vẫn sửa được trước khi lưu.
- **Lý do:** yêu cầu của người dùng. Tổ trưởng may chọn được ngày nhiều năm trước khi ghi hàng hỏng và giao sản lượng; số lượng đơn xin không bị chặn đúng kiểu.
- **Ảnh hưởng người khác:** Minh (sản xuất, QC, giao việc), Thái (kho, cắt, đơn xin).
- **Cần sửa trong tài liệu:** Report-3 UC53 / UC55 / UC56 / UC57 (khoảng ngày hợp lệ), UC40 (đề xuất số cấp), đơn Xin NVL / Xin BTP (quy tắc dòng và số lượng).
- **Trạng thái:** Mở

### DEV-ALL-78 · Giao sản lượng công đoạn theo ngày: chỉ sửa trong ngày, sang ngày sau chỉ xem

- **Ngày / Người / Task / PR:** 06/11/2026 · Claude (AI) · UC53, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `DailyWorkAllocationService.SaveAsync`, `WarehouseMessages.DailyDateMustBeToday` (thay `DailyDateInFuture`). FE: `DailyAllocationBoard`, `DailyWorkerModal`, `dailyModalColumns`. Không đổi schema, không đổi API.
- **Tài liệu gốc ghi:** DEV-ALL-63: "Chỉ giao cho hôm nay hoặc ngày đã qua" (cho giao bù ngày cũ).
- **Code đang làm:** `PUT team-leader/work-allocations/daily` chỉ nhận `workDate` = hôm nay (ngày đã qua hoặc chưa tới trả 409 `WAREHOUSE_INVALID_REFERENCE`, thông báo "Chỉ giao và sửa việc trong ngày hôm nay..."). `GET daily` vẫn xem được mọi ngày. Trên màn Giao sản lượng theo ngày, chọn ngày đã qua thì có thông báo "chỉ xem", các ô nhập số giao và nút Lưu bị khóa. Bộ chọn ngày vẫn chỉ cho từ ngày nhận đơn đến hôm nay (DEV-ALL-77).
- **Lý do:** yêu cầu của người dùng: tổ trưởng không được giao hay sửa sản lượng cho quá khứ; sang ngày hôm sau chỉ còn xem.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh (UC55 sản lượng cuối ca: phần chuyển sang hôm sau vẫn tự tính, không phụ thuộc việc sửa ngày cũ).
- **Cần sửa trong tài liệu:** Report-3 UC53 / UC60 (điều kiện: chỉ giao trong ngày); DEV-ALL-63 dòng "ngày đã qua" nay thay bằng mục này.
- **Trạng thái:** Mở

### DEV-ALL-79 · Phiếu lỗi thêm loại "Nhập sai sản lượng"; màn Hàng hỏng đổi tên thành Phiếu lỗi / điều chỉnh

- **Ngày / Người / Task / PR:** 06/11/2026 · Claude (AI) · UC56, UC55, UC59 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `CK_DR_Type` thêm `'OUTPUT_ERR'` (cột `DefectType` là VARCHAR(10) nên mã loại là `OUTPUT_ERR`); `trg_WorkAllocation_Check`, `trg_OutputRecord_Check`, `vw_WorkerOutputCap`, `vw_OperationAllocationProgress`, `vw_WorkerDailyEstimatedPay` tính sản lượng hiệu lực = Σ `OutputRecord` − Σ phiếu `OUTPUT_ERR` chưa hủy. Patch `SQL/patches/2026-11-06_defect_output_error.sql` (đã chạy thử trên DB tạm: dựng mới và nâng cấp từ bản cũ, chạy lại không lỗi); `SQL/NX-MTD_Database.sql` đã cập nhật.
  - BE: `DefectTypes.OutputError` / `DefectTypes.All`, `DefectService` (ghi phiếu, hủy phiếu), validator `CreateDefectDto` / `DefectQuery`, `Messages`, `AuditText`. API không đổi, `defectType` nhận thêm `OutputErr`.
  - FE: `DefectFormModal`, `defectText.ts`, `types.ts`, `auditLabels.ts`; tên màn ở menu, tiêu đề trang, thông báo.
- **Tài liệu gốc ghi:** UC56: phiếu lỗi có hai loại Rework (không trừ sản lượng) và Scrap (trừ tiền theo đơn giá khóa); màn tên "Hàng hỏng".
- **Code đang làm:**
  - **Loại mới "Nhập sai sản lượng"** (`OUTPUT_ERR`): tổ trưởng may chọn công nhân, dòng đơn, công đoạn, **ngày đã nhập sai** và số lượng cần trừ. Phiếu **không sửa bản ghi sản lượng cũ** mà trừ bên ngoài (phiếu điều chỉnh âm): sản lượng của công nhân = đã nhập − Σ phiếu. Hệ quả: trần sản lượng còn lại của công nhân tăng lên (nhập lại số đúng được), số "đã làm" của công đoạn giảm nên số còn phải làm / BTP còn trên chuyền tính lại, tiền sản phẩm trong lương tạm tính giảm theo đơn giá duyệt khóa lúc ghi (như Scrap) và tiền Chủ nhật tính trên phần còn lại.
  - **Ràng buộc:** bắt buộc ghi chú lý do nhập sai (mã lý do tự đặt là Khác); phải có đơn giá duyệt (MSG18); số trừ không vượt sản lượng công nhân đã nhập đúng công đoạn trong **ngày đó** trừ các phiếu nhập sai đã ghi (không tính phiếu đã hủy); hủy phiếu chỉ được khi công nhân còn chỗ dưới trần số lần được giao (hủy trả sản lượng lại). Công nhân vẫn được thông báo và phản hồi như các loại khác; hạn sửa, khóa tháng giữ nguyên.
  - **Không đổi:** tỉ lệ lỗi, `ReworkQty` / `ScrapQty`, tồn BTP trong kho, cắt bù và các số liệu hàng hỏng thật không tính loại này (không phải hàng lỗi vật lý, hàng không rời xưởng). NVL: hệ thống không có số NVL nào suy ra từ sản lượng công đoạn nên không có số NVL để cộng lại.
  - **Tên màn hình:** "Hàng hỏng" thành "Phiếu lỗi / điều chỉnh" (Quản đốc: "Phiếu lỗi / điều chỉnh của các tổ"; công nhân: "Phiếu lỗi / điều chỉnh của tôi"). Đường dẫn `/defect-records` giữ nguyên.
- **Lý do:** yêu cầu của người dùng: tổ trưởng nhập sai sản lượng công đoạn cần một đường chính thức để trừ sản lượng của công nhân (sau hạn sửa, hoặc khi không muốn sửa bản ghi cũ) và tính lại số liệu BTP.
- **Ảnh hưởng người khác:** Minh (UC55 sản lượng, UC56 phiếu lỗi), Kiều (lương tạm tính UC59, view `vw_WorkerDailyEstimatedPay`), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới, nếu không ghi phiếu loại mới sẽ vướng `CK_DR_Type`.
- **Cần sửa trong tài liệu:** Report-3 UC56 (loại phiếu thứ ba, tên màn hình), UC55 / UC59 (sản lượng hiệu lực), `NX-MTD_AI_Context.md` mục `DefectRecord.DefectType`; `NX-MTD_Database_Mo_ta.md` bảng `DefectRecord`, các view nêu trên.
- **Trạng thái:** Mở

### DEV-ALL-80 · Bỏ ảnh theo màu của mã hàng

- **Ngày / Người / Task / PR:** 06/11/2026 · Claude (AI) · UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: bỏ bảng `ProductColorImage` (patch `SQL/patches/2026-11-06_drop_product_color_image.sql`, đã chạy thử trên DB tạm: dựng mới và nâng cấp từ bản cũ, chạy lại không lỗi); `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Bảng `ProductColor` (nơi duy nhất lưu tên màu) và `ProductImage` (tối đa 5 ảnh phụ) giữ nguyên.
  - BE: bỏ entity / cấu hình `ProductColorImage`, `ProductColorImagesDto`, trường `colorImages` ở `ProductListItemDto`, `ProductDetailDto`, `SaveProductDto`; `ProductService`, validator, `ProductImageCleanupService` (không còn tính ảnh theo màu là ảnh đang dùng); bỏ các thông báo liên quan. `ProductDetailDto.colors` (các màu đã có biến thể) vẫn trả như cũ.
  - FE: bỏ `ColorImagesField`, `ColorImagesRow`, mục "Ảnh theo màu" ở form mã hàng, ở khung xem tất cả ảnh, số "+N" ở cột ảnh danh sách mã hàng chỉ còn đếm ảnh phụ.
- **Tài liệu gốc ghi:** DEV-ALL-71: mỗi màu áo có 1-3 ảnh (`ProductColorImage`); mã hàng có 1 ảnh chính và tối đa 5 ảnh phụ.
- **Code đang làm:** mã hàng chỉ còn 1 ảnh chính và tối đa 5 ảnh phụ, không có ảnh theo màu. Phần "ảnh theo màu" của DEV-ALL-71 không còn hiệu lực (phần tách màu thành `ProductColor` vẫn giữ). Dữ liệu ảnh theo màu đã nhập bị xóa cùng bảng; file ảnh trên ổ lưu trữ do job dọn ảnh mồ côi xóa sau 24 giờ.
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Khiêm (UC10 mã hàng), Morgan (schema). DB đang chạy phải chạy patch trước hoặc sau khi chạy backend mới đều được (backend mới không còn đọc bảng này); chạy patch thì mất dữ liệu ảnh theo màu.
- **Cần sửa trong tài liệu:** Report-3 UC10 (bỏ ảnh theo màu, mockup form mã hàng); ERD và `NX-MTD_Database_Giai_thich.md` (bỏ `ProductColorImage`); `NX-MTD_AI_Context.md` mục 8.
- **Trạng thái:** Mở

### DEV-ALL-81 · Dừng đơn chặn khi hàng đã xuất hết; hủy / dừng đơn tự hủy phiếu xuất, lệnh cắt, KPI đang chờ

- **Ngày / Người / Task / PR:** 07/11/2026 · Claude (AI) · UC09, UC49 (phiếu xuất hàng) · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** `CustomerOrder.Status`, `DispatchNote.Status`, mã lỗi `ORDER_FULLY_DISPATCHED`. Không đổi schema.
- **Tài liệu gốc ghi:** hủy / dừng đơn không nói gì về phiếu xuất hàng của đơn.
- **Code đang làm:**
  - **Dừng đơn** (đơn `IN_PRODUCTION` / `IN_DELIVERY` / `PARTIALLY_DELIVERED`, kể cả đã giao một phần) bị chặn khi tổng số của các phiếu `IN_DELIVERY` + `DELIVERED` ≥ tổng số đặt: trả `ORDER_FULLY_DISPATCHED` (409). Lúc đó không còn phần nào để dừng; khách nhận xong thì đơn tự sang `DELIVERED` (GBR-23). Phiếu `PENDING`, `REJECTED`, `CANCELLED` không tính.
  - **Hủy hoặc dừng đơn tự hủy mọi phiếu xuất `PENDING` của đơn** (cùng lần lưu), ghi lịch sử từng phiếu và báo Thủ kho. Phiếu `IN_DELIVERY` / `DELIVERED` giữ nguyên. Vì dừng chỉ được khi còn phần chưa xuất, đơn `STOPPED` có phiếu `IN_DELIVERY` đang giao vẫn xác nhận giao được nhưng giữ `STOPPED` (không thể thành `DELIVERED` vì số xuất chưa đủ).
  - **Hủy hoặc dừng đơn cũng xử lý lệnh cắt và KPI:** lệnh cắt chưa làm gì (`OPEN`, chưa có bàn cắt, chưa có phiếu cấp vải trừ phiếu bị từ chối) thì **hủy**; lệnh đã có việc (có bàn cắt / phiếu cấp, hoặc đang `CUTTING`) thì **đóng** (`COMPLETED`, ghi lý do vào ghi chú) nếu đủ điều kiện như Quản đốc đóng tay (hết phiếu bàn giao / trả vải chờ kho, BTP đã cắt đã vào kho hết; điều kiện dùng chung `WorkOrderFinishCheck`), chưa đủ thì để nguyên và báo Quản đốc đóng sau. Báo tổ trưởng / tổ phó tổ cắt. Chỉ tiêu KPI `ACTIVE` của đơn thì hủy, báo tổ may. Ghi lịch sử từng bản ghi (`OrderCloseCascade`).
  - **Giữ nguyên:** lệnh cắt chưa đủ điều kiện đóng, KPI đã đóng kỳ, phiếu cấp NVL và phiếu bàn giao thành phẩm / bán thành phẩm chờ xác nhận (hàng đã rời tay người giao), đơn từ đang chờ duyệt, đơn mua NVL, giao việc theo ngày (đã bị chặn lập mới khi đơn đóng).
- **Lý do:** yêu cầu của người dùng: phiếu `PENDING` bị treo khi đơn đóng; đơn đã xuất hết hàng thì không nên dừng.
- **Ảnh hưởng người khác:** Thủ kho (phiếu xuất), tổ trưởng / tổ phó tổ cắt (lệnh cắt), tổ trưởng / tổ phó tổ may (KPI) nhận thông báo khi bản ghi bị hủy tự động.
- **Cần sửa trong tài liệu:** Report-3 UC09 (điều kiện dừng đơn), UC49 (phiếu xuất tự hủy), UC47 (lệnh cắt tự hủy / đóng), UC19 (KPI tự hủy); `NX-MTD_AI_Context.md` mục trạng thái đơn hàng.
- **Trạng thái:** Mở

### DEV-ALL-82 · Ngày chứng từ kho, ngày dự kiến giao hàng, kiểm trả vải thừa

- **Ngày / Người / Task / PR:** 07/11/2026 · Claude (AI) · UC41–UC46, UC09 · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: thêm `OrderMaterial.ExpectedDeliveryDate`, `PurchaseOrder.ExpectedDeliveryDate` (DATE, NULL) + `CK_OM_DeliveryDate`, `CK_PO_DeliveryDate`. Patch `SQL/patches/2026-11-07_expected_delivery_date.sql` (chạy lại không lỗi); `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Chưa chạy thử patch trên DB thật.
  - BE: `DocumentDateRules` (dùng chung), `MaterialIssueService`, `MaterialReceiptService`, `StocktakeService`, `OrderMaterialService`, `PurchaseOrderService`, `PurchaseOrderFlowService`, `PurchaseDeliveryDate`, `ShortDeliveryService` (xóa ngày khi khách cấp về 0), `MaterialReturnService`, validators, DTO, mã lỗi `RETURN_PENDING_EXISTS`, `RETURN_EXCEEDS_LEFTOVER`.
  - FE: form tạo đơn mua, form đặt hàng, form NVL của đơn (từng dòng và sửa cả đơn), cột ngày ở danh sách NVL của đơn và màn NVL chờ nhận, chi tiết đơn mua.
- **Tài liệu gốc ghi:** không có quy tắc cho ngày phiếu cấp / phiếu nhập (kiểm kê chỉ cấm ngày tương lai); đơn mua và NVL khách cấp chỉ có số lần giao dự kiến (23/10 đã bỏ ngày dự kiến); trả vải thừa chỉ kiểm số trả ≤ số còn lại của dòng phiếu cấp.
- **Code đang làm:**
  - **Ngày phiếu cấp, ngày phiếu nhập (kể cả phiếu bổ sung), ngày kiểm kê:** không sau hôm nay, không trước hôm nay quá 7 ngày (`DocumentDateRules.MaxBackDays`), và (phiếu cấp, phiếu nhập có đơn) không trước ngày nhận đơn. Phiếu nhập theo đơn mua còn không trước ngày đặt đơn mua. Lỗi trả 400 (validation).
  - **Ngày dự kiến giao:** bắt buộc khi tạo đơn mua, khi đặt hàng đơn chờ chốt và khi NVL của đơn có khách cấp (`CustomerQty > 0`); khách không cấp thì phải để trống. Không trước hôm nay, không trước ngày đặt (đơn mua), không sau hạn giao của đơn hàng (nếu đơn mua / NVL gắn đơn). Ngày giữ nguyên khi sửa thì không kiểm lại (sửa ghi chú đơn cũ vẫn được). Số lần giao dự kiến giữ nguyên. Dữ liệu cũ để trống ngày.
  - **Trả vải thừa:** mỗi dòng phiếu cấp chỉ có một phiếu trả đang chờ Thủ kho xác nhận (`RETURN_PENDING_EXISTS`); tổng số trả theo (đơn, vải) không vượt số vải còn thừa theo số đã cắt, cộng các phiếu cấp cùng đơn, cùng vải (`RETURN_EXCEEDS_LEFTOVER`), không chặn khi còn bàn cắt chưa nhập chiều dài. Giữ nguyên: số trả ≤ còn lại của dòng, phiếu cấp phải `RECEIVED`, số xác nhận ≤ số tổ trả, lệch phải có lý do.
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Thủ kho (lập phiếu cấp / nhập / kiểm kê, trả vải), Quản đốc (đặt hàng, khai NVL khách cấp), tổ cắt (trả vải), Morgan (schema). DB đang chạy phải chạy patch trước khi chạy backend mới, nếu không đọc / ghi đơn mua và NVL của đơn sẽ lỗi cột.
- **Cần sửa trong tài liệu:** Report-3 UC41–UC46 (quy tắc ngày, trả vải thừa), UC09 và UC23 (ngày dự kiến giao); ERD và `NX-MTD_Database_Giai_thich.md` (hai cột và hai CHECK mới); `NX-MTD_AI_Context.md` mục `PurchaseOrder`, `OrderMaterial`.
- **Trạng thái:** Mở

### DEV-ALL-83 · Kiểm biển số, xăng, tiền xăng; đơn xin của Cơ điện chỉ số nguyên có trần

- **Ngày / Người / Task / PR:** 07/11/2026 · Claude (AI) · UC35, đơn xin của Cơ điện · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** không đổi schema. BE: `VehiclePlate`, `VehicleLimits`, `VehicleDtoValidators`, `MachineRequestHandlers` (đăng ký ở `RequestModule`), `Messages`, `WarehouseMessages`. FE: `features/vehicle-log` (`VehicleFormModal`, `TripCompleteModal`, `TripModals`, `constants`), `features/requests` (`lineQuantity`, `constants`).
- **Tài liệu gốc ghi:** biển số chỉ cần duy nhất; xăng / tiền xăng chỉ kiểm ≥ 0; đơn xin linh kiện / máy / vật tư nhận số lẻ đến 3 chữ số, trần chung 9.999.999, không bắt buộc có dòng.
- **Code đang làm:**
  - **Biển số:** đúng mẫu ô tô (mã tỉnh 2 số, 1-2 chữ cái, gạch ngang, 4-5 số, biển mới có dấu chấm trước 2 số cuối), ví dụ `51C-123.45`, `30F-1234`; tự viết hoa, vẫn duy nhất. Biển đã lưu không đúng mẫu vẫn dùng được, chỉ bị kiểm khi sửa xe.
  - **Số xăng:** lớn hơn 0, tối đa 1.000 lít, tối đa 2 số lẻ. **Tiền xăng:** số nguyên đồng lớn hơn 0, tối đa 100.000.000 ₫. Phải nhập cả hai hoặc để trống cả hai (0 không còn hợp lệ). **Số km** (đầu, cuối) tối đa 9.999.999; **định mức xăng** tối đa 2 số lẻ.
  - **Đơn xin của Cơ điện:** linh kiện và vật tư máy là số nguyên 1-9.999 mỗi dòng, máy mới số nguyên 1-99 mỗi dòng; bắt buộc có ít nhất một dòng, tối đa 50 dòng, không trùng tên hàng, ngày cần không ở quá khứ (dùng chung kiểm của đơn Xin NVL / BTP).
- **Lý do:** yêu cầu của người dùng.
- **Ảnh hưởng người khác:** Kế toán (nhập xe, chuyến xe), Cơ điện (đơn xin), tester (dữ liệu mẫu hiện có vẫn hợp lệ).
- **Cần sửa trong tài liệu:** Report-3 UC35 (quy tắc biển số, xăng, tiền xăng) và mục đơn xin của Cơ điện (số nguyên, trần).
- **Trạng thái:** Mở

### DEV-ALL-84 · Số suất ăn của tổ không vượt số người trong tổ

- **Ngày / Người / Task / PR:** 07/11/2026 · Claude (AI) · UC30 · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** không đổi schema. BE: `MealService.ConfirmTeamMealAsync`, `IMealRepository` / `MealRepository` (`GetTeamMemberCountAsync`), `ErrorCodes.MealCountExceedsMembers`, `Messages`.
- **Tài liệu gốc ghi:** tổ trưởng xác nhận số suất, chỉ kiểm ≥ 0.
- **Code đang làm:** số suất xác nhận phải ≤ số người đang làm (`Status = ACTIVE`) của tổ, vượt thì trả 409 `MEAL_COUNT_EXCEEDS_MEMBERS`. Suất do job tự lấy từ chấm công thì không cần kiểm (chấm công không vượt số người).
- **Lý do:** yêu cầu của người dùng, tránh đặt dư suất.
- **Ảnh hưởng người khác:** Tổ trưởng (xác nhận suất ăn), Kế toán (tổng suất).
- **Cần sửa trong tài liệu:** Report-3 UC30 (quy tắc kiểm số suất).
- **Trạng thái:** Mở

### DEV-ALL-85 · Bìa cắt theo đơn: ước mét vải = số lớp × chiều dài bìa

- **Ngày / Người / Task / PR:** 09/11/2026 · Claude (AI) · UC10, UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `ProductMarker` thành bìa của đơn (thêm `OrderId`, `MarkerCode`, `LengthM`, `Status`; bỏ `SizeCode`, `LengthCm`, `WidthCm`; `UQ_PM` thành (OrderId, ProductId, MarkerNo, MarkerCode)); bảng mới `ProductMarkerRatio` (tỉ lệ size của bìa), `ProductMarkerComponent` (chi tiết trên nhóm bìa); `ProductComponentMaterial` bỏ `LengthCm`, `WidthCm`, `CK_PCM_Size`; `Material` bỏ `WidthCm` (khổ vải), `CK_Material_Size`: **khổ vải cố định 1,5 m**, cách ước theo bìa không cần khổ nên backend không còn hằng số khổ; bỏ `vw_RecutFabricNeed`, `vw_ProductLastSizeRatio`; trigger mới `trg_ProductMarker_Check`, `trg_ProductMarkerRatio_Check` (mã lỗi 50055). `ProductMarkerFabric` giữ nguyên, `MarkerNo` nay là nhóm bìa.
  - Patch phần A của `SQL/patches/2026-11-09_all_changes.sql` (gộp 3 patch 09/11); `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên 2 DB tạm (dựng mới; dựng từ script cũ rồi chạy patch 2 lần): cấu trúc và dữ liệu bìa của 5 bảng giống nhau, 10 ca kiểm ràng buộc / trigger đúng; DB tạm đã xóa.
  - Backend: entity `ProductMarker` (OrderId, MarkerNo, MarkerCode, LengthM, Status), `ProductMarkerRatio`, `ProductMarkerComponent`; bỏ `Material.WidthCm`, kích thước chi tiết, 2 view, `PieceFabricEstimator`. Định mức mã hàng (`ProductSpecService`) nhận `MarkerComponents` (nhóm × chi tiết) thay cho kích thước bìa và kiểm: không trùng, chi tiết là PANEL, nhóm có cả chi tiết và vải, mọi PANEL thuộc ít nhất một nhóm, vải có trong định mức chi tiết cắt của màu, không bỏ nhóm đang có bìa của đơn. API mới `GET api/v1/manager/order-markers/{orderId}`, `PUT .../{orderId}/products/{productId}` (`OrderMarkerService`, Admin dùng chung API manager): gửi đủ danh sách bìa của một mã hàng, đơn đã đóng không sửa, mã bìa không trùng trong nhóm, nhóm phải đã khai vải, size phải có trong đơn; mã lỗi `ORDER_MARKER_INVALID`. Ước vải lệnh cắt (`WorkOrderFabricChecker` + `MarkerFabricEstimator`) và kiểm vải cắt bù (`WorkOrderService.CheckRecutFabricAsync`) theo bìa của đơn; bìa dư quá `CUT_SURPLUS_PERCENT` thì cảnh báo lệch tỉ lệ (trạng thái `Enough` kèm ghi chú).
  - Frontend: định mức mã hàng tab "Nhóm bìa" (chọn chi tiết cắt và vải theo màu cho từng nhóm; số nhóm giữ cố định khi xóa nhóm khác vì bìa của đơn trỏ theo số nhóm); bỏ cột dài / rộng chi tiết, ô khổ vải ở NVL và cột khổ ở NVL của đơn; chi tiết đơn (Admin, Quản đốc) có tab "Bìa cắt": mỗi mã hàng một bảng bìa (nhóm, mã, dài m, số sản phẩm theo từng size của đơn, trạng thái); cảnh báo vải lệnh cắt có nhóm "Bìa lệch tỉ lệ lệnh cắt".
  - Test: backend 2115 test qua (thêm `MarkerFabricEstimatorTests`, `OrderMarkerServiceTests`, viết lại `WorkOrderFabricCheckTests`), frontend 593 test qua (thêm `orderMarker.test.ts`, viết lại `markerSpec.test.ts`), typecheck, lint, build qua.
  - Chưa làm: xóa dòng đơn / bỏ mã hàng khỏi đơn khi đã có bìa không bị chặn; tỉ lệ của size đã bỏ nằm lại trên bìa nhưng không ảnh hưởng ước vải (size không cần thì không tính) và bị bỏ ở lần lưu bìa sau.
- **Tài liệu gốc ghi:** DEV-ALL-42: bìa thuộc mã hàng, mỗi dòng là một bìa ở một size (dài × rộng cm); mét vải tính bằng xếp hình chữ nhật lên khổ vải; cắt bù tính theo kích thước chi tiết.
- **Code đang làm:**
  - Bìa do phía trên giác theo tỉ lệ size của từng đơn: mỗi bìa thuộc đơn × mã hàng × nhóm bìa, có chiều dài (m) và tỉ lệ size (`PiecesPerPly`). Nhóm bìa, vải theo màu áo (`ProductMarkerFabric`) và chi tiết trên nhóm bìa (`ProductMarkerComponent`) khai một lần ở mã hàng.
  - Cách ước: cắt cả bộ: số lớp = max theo size của ⌈cần ÷ số sản phẩm size đó trên 1 lớp⌉, mét = số lớp × chiều dài, chọn bìa ít mét nhất; cắt lẻ / cắt bù: tối thiểu một chiều dài bìa. Chỉ để cảnh báo đủ / thiếu, không lưu.
  - **Bàn cắt không gắn bìa** (khác bản thiết kế ban đầu): một lần nhập có thể dùng nhiều bìa; vải đã cắt = Σ `PlyCount × LayLengthM`, sản lượng = các dòng `CuttingLayLine` như hiện tại. Không có `CuttingLay.ProductMarkerId`, không có mã lỗi 50054.
  - DB chặn (50055): mã hàng của bìa phải có trong đơn; nhóm bìa phải đã khai vải; size trong tỉ lệ phải có trong đơn. Backend kiểm thêm: mọi chi tiết PANEL thuộc ít nhất một nhóm, bìa có ít nhất một dòng tỉ lệ (xem trên).
- **Dữ liệu:** chạy patch **xóa toàn bộ bìa cũ** (theo size, không đổi sang được) và kích thước chi tiết; dữ liệu demo có 18 bìa ở các đơn DEMO-% (DEMO-DH001 có thêm bìa 1B để thử chọn bìa).
- **Lý do:** yêu cầu của người dùng: xưởng cắt theo bìa phía trên giác theo tỉ lệ đơn, nên tính mét theo hình chữ nhật không đối chiếu được với vải thực dùng. Người dùng chốt không gắn bìa vào bàn cắt vì một lần nhập dùng nhiều bìa, chỉ cần số mét và sản lượng của lần nhập.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, bàn cắt, cấp vải), Khiêm (định mức mã hàng UC10, nhập bìa theo đơn), Morgan (schema). **Chạy patch cùng lúc với bản code này** (code mới đọc cột / bảng mới; code cũ đọc cột đã bỏ).
- **Cần sửa trong tài liệu:** Report-3 UC10 (bìa, bỏ kích thước chi tiết), UC49–UC51 (ước vải theo bìa của đơn); ERD và `NX-MTD_Database_Giai_thich.md`; DEV-ALL-42 chuyển sang thay thế bởi mục này.
- **Trạng thái:** Mở

### DEV-ALL-86 · Công đoạn chỉ gắn chi tiết vải; mỗi chi tiết cắt một vải

- **Ngày / Người / Task / PR:** 09/11/2026 · Claude (AI) · UC25, UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `OperationComponent` giữ 3 cột (OperationId, ProductComponentId, ProductId), PK (OperationId, ProductComponentId). Bản đầu của mục này (commit `1c3afe4`) đã thêm `MaterialId`; người dùng chốt bỏ vì cách tách vải lót thành chi tiết riêng gọn hơn. Patch phần B của `SQL/patches/2026-11-09_all_changes.sql` chạy được cho cả DB chưa chạy bản đầu lẫn DB đã có `MaterialId` (gộp dòng, bỏ cột, FK, index); bỏ liên kết với phụ liệu; in các chi tiết cắt đang khai hơn một vải. Đã kiểm trên 3 DB tạm (script trước DEV-ALL-86 + patch 2 lần; script bản `MaterialId` + patch 2 lần; script mới): cột, PK, FK, index, mô tả và 25 dòng demo giống hệt nhau; DB tạm đã xóa. NXMTD lúc kiểm: chưa có `MaterialId`, không chi tiết cắt nào khai hơn một vải, 5 liên kết phụ liệu sẽ bị bỏ.
  - Backend: `OperationService` chỉ nhận chi tiết PANEL của đúng mã hàng (`OPERATION_INVALID`). `ProductSpecService` chặn chi tiết cắt khai hơn một NVL loại vải ở cùng màu – size (`ProductSpecPanelManyFabrics`), và gỡ liên kết công đoạn khi chi tiết đổi thành phụ liệu. `ProductNormDto` thêm `MaterialType`.
  - Frontend: form công đoạn chỉ cho chọn chi tiết cắt; màn định mức báo lỗi trước khi lưu khi chi tiết cắt khai hai vải ở cùng màu – size. `fill()` (`utils/format.ts`) thay mọi chỗ `{n}` trong mẫu, không chỉ chỗ đầu.
  - Test: backend 2119 test qua (công đoạn chỉ gắn PANEL; chặn hai vải; vải lót là chi tiết riêng; gỡ liên kết khi đổi thành phụ liệu), frontend 595 test qua (`panelFabricProblem`).
- **Tài liệu gốc ghi:** `OperationComponent` (25/10): công đoạn làm trên chi tiết nào, thành phần bất kỳ (cả phụ liệu); định mức cho một chi tiết dùng nhiều vải.
- **Code đang làm:** công đoạn chỉ gắn chi tiết vải. Vải công đoạn làm trên tra qua `ProductComponentMaterial` theo chi tiết (và màu – size). Một chi tiết cắt chỉ một vải ở một màu – size; chi tiết có vải lót thì khai phần lót thành chi tiết riêng (vd "Lót tay áo"). Mex (INTERLINING) và bo (RIB) cũng là NVL loại vải nên cũng khai thành chi tiết riêng (vd "Mex cổ"), mỗi chi tiết thuộc một nhóm bìa của nó. Phụ liệu (cùng NVL khác như chỉ trên chi tiết cắt) không bị giới hạn.
- **Lý do:** yêu cầu của người dùng: công đoạn phải biết làm trên vải chính hay vải lót mà không lưu thêm vải ở bảng công đoạn (vải theo màu nên lưu `MaterialId` làm một chi tiết lặp nhiều dòng). Khớp phía cắt: bìa, bàn cắt, kho BTP đều tách theo vải.
- **Ảnh hưởng người khác:** Kiều (công đoạn, đơn giá UC25), Khiêm (định mức mã hàng UC10: khai vải lót thành chi tiết riêng), Morgan (schema). Chạy patch cùng lúc với bản code này.
- **Cần sửa trong tài liệu:** Report-3 UC25 (công đoạn chỉ gắn chi tiết vải), UC10 (mỗi chi tiết cắt một vải, vải lót là chi tiết riêng), ERD.
- **Trạng thái:** Đã làm

### DEV-ALL-87 · Định mức NVL theo màu áo, không theo size

- **Ngày / Người / Task / PR:** 09/11/2026 · Claude (AI) · UC10, UC40–UC56 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `ProductComponentMaterial` thay `ProductVariantId` (FK `FK_PCM_Variant`) bằng `ProductColorId` (FK ghép `FK_PCM_Color` → `ProductColor`), `UQ_PCM` thành (ProductColorId, ProductComponentId, MaterialId). 6 trigger kiểm chi tiết của chứng từ (50041: `trg_StockBalance_Check`, `trg_WorkOrderLine_Check`, `trg_RequestLine_Check`, `trg_MaterialIssueLine_Check`, `trg_CuttingLayLine_Check`, `trg_CutHandoverLine_Check`) so màu của định mức với màu của dòng đơn thay cho so biến thể. Patch phần C của `SQL/patches/2026-11-09_all_changes.sql`: thêm cột, tạo lại trigger, gộp các dòng cùng (mã hàng, màu, thành phần, NVL) về dòng Id nhỏ nhất và trỏ lại chứng từ, rồi đổi khóa. `SQL/NX-MTD_Database.sql` (bảng, trigger, dữ liệu demo), `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên 2 DB tạm (script đã push + patch công đoạn + patch này 2 lần; script mới): cột, ràng buộc, 14 dòng định mức demo và dòng đơn từ cắt bù trỏ vào định mức giống nhau, thân trigger giống nhau; DB tạm đã xóa. NXMTD lúc kiểm: 42 dòng định mức thành 16, 2 dòng chứng từ cần trỏ lại, không màu nào khác NVL hay ghi chú giữa các size.
  - Backend: entity `ProductComponentMaterial.ProductColorId` (nav `ProductColor`). `ProductSpecService` đọc / ghi định mức theo màu; `ProductNormDto`, `SaveProductNormDto` bỏ `SizeCode`; kiểm "mỗi chi tiết cắt một vải" (DEV-ALL-86) theo màu. Các chỗ so định mức với dòng đơn đổi sang so màu: `FabricPlanner` (`FabricLine` mang `ProductColorId`), `CuttingLayService`, `WorkOrderService` (cắt lẻ; ước vải cắt bù lấy size từ dòng đơn của đơn từ), `WorkOrderFabricChecker`, `MaterialIssueService`, `StocktakeService`, `ReplacementCuttingRequestHandler`, `LookupService` (chi tiết cắt bù của dòng đơn), `OrderMaterialService` (NVL theo mã hàng trong đơn).
  - Sửa kèm lỗi của DEV-ALL-85 (commit `1c3afe4`): cấu hình EF đã bỏ nhưng entity còn `Material.WidthCm`, `ProductComponentMaterial.LengthCm`, `WidthCm`, nên EF vẫn đọc các cột đã xóa và sẽ lỗi "Invalid column name" sau khi chạy patch DEV-ALL-85. Đã bỏ ba thuộc tính.
  - Frontend: màn định mức, cột "Áp dụng cho màu" thay cho màu – size; bỏ bộ lọc size; dòng định mức gộp theo màu (`NormRow.colorKeys`). Vải chọn được cho nhóm bìa lấy theo màu.
  - Test: backend 2120 test qua (`TestVariant` dùng chung một `ProductColor` cho cùng mã hàng và tên màu; thêm test cắt lẻ dùng định mức của màu cho mọi size, cắt lẻ khác màu bị chặn), frontend 595 test qua.
- **Tài liệu gốc ghi:** định mức theo biến thể (màu × size), ghi tường minh từng biến thể.
- **Code đang làm:** định mức theo màu áo; mọi size của một màu dùng chung. Chứng từ vẫn trỏ `ProductComponentMaterialId` và vẫn có `OrderLineId` nên kho BTP, lệnh cắt, bàn cắt, phiếu cấp vẫn tách theo size như trước.
- **Lý do:** yêu cầu của người dùng: định mức chỉ cần theo màu, không cần theo size; nhập lặp từng size không có ích vì các size dùng cùng NVL.
- **Ảnh hưởng người khác:** Khiêm (định mức mã hàng UC10), Thái (lệnh cắt, cắt bù, bàn cắt, cấp vải), Thủ kho (kho BTP, kiểm kê), Morgan (schema). Chạy `2026-11-09_all_changes.sql` cùng lúc với bản code này.
- **Cần sửa trong tài liệu:** Report-3 UC10 (định mức theo màu áo), các UC lệnh cắt / kho BTP nhắc "định mức của màu × size"; ERD.
- **Trạng thái:** Đã làm

### DEV-ALL-88 · Ghép bìa cho ít mét nhất; số mét và bìa nên dùng chỉ để tham khảo

- **Ngày / Người / Task / PR:** 10/11/2026 · Claude (AI) · UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** không đổi schema. Thêm gói NuGet `Google.OrTools` 9.12.4544 vào `be/NX-MTD.csproj` (có thư viện native theo nền tảng; build / deploy cần bản cho Windows hoặc Linux). Backend: `IMarkerPlanSolver` (Application/Interfaces/Cutting), `OrToolsMarkerPlanSolver` (Infrastructure/Optimization, đăng ký Singleton ở `WarehouseModule`), `BranchAndBoundMarkerSolver` (dự phòng), `MarkerPlanning.cs` (`MarkerProblem`, `MarkerPlan.IsProvenOptimal`), `MarkerFabricEstimator` (dựng bài toán, `MarkerPlan` / `MarkerUse` thay `MarkerChoice`), `WorkOrderFabricChecker` (bỏ phụ thuộc `ISystemSettingReader`, bỏ `FabricCheckRatioWarning`), `WorkOrderFabricCheckDto.MarkerPlan` mới, `WorkOrderService` bỏ `CheckRecutFabricAsync`, bỏ mã lỗi `CUTTING_FABRIC_SHORTAGE` và `WarehouseMessages.FabricShortage`. Frontend: `FabricCheckAlerts` (khối "Số mét vải cần và bìa nên dùng"), `types.ts` (`markerPlan`), bỏ `fabricRatioWarning`, `ERROR_CODES.CuttingFabricShortage`.
- **Tài liệu gốc ghi:** DEV-ALL-85: mỗi nhóm bìa chọn một bìa có đủ mọi size (ít mét nhất); bìa dư quá `CUT_SURPLUS_PERCENT` thì cảnh báo lệch tỉ lệ; lệnh cắt bù thiếu vải thì chặn.
- **Code đang làm:**
  - Mỗi bài toán là (mã hàng × nhóm bìa × vải). Ký hiệu: bìa j dài Dⱼ (m), có rⱼₛ sản phẩm size s trên 1 lớp; xⱼ = số lớp nguyên ≥ 0 cần tìm.
    Cắt cả bộ: với mọi size s, Σⱼ rⱼₛ · xⱼ ≥ Nₛ (số sản phẩm cần). Cắt lẻ / cắt bù: với mọi chi tiết k và size s, Σⱼ rⱼₛ · pₖ · xⱼ ≥ Mₖₛ (số miếng cần, pₖ = số chi tiết trên 1 sản phẩm).
    Mục tiêu: Σⱼ Dⱼ · xⱼ nhỏ nhất. Bằng mét thì ít dư → ít loại bìa → ít lớp → theo mã bìa. Không giới hạn số loại bìa. Dư = mọi đơn vị cắt ra trừ nhu cầu, tính cả size lệnh không cần.
  - Giải: `OrToolsMarkerPlanSolver` dùng Google.OrTools CP-SAT. Biến xⱼ nguyên 0..số lớp nhiều nhất còn có ích, uⱼ = có dùng bìa j; tối ưu lần lượt bốn bước, mỗi bước giữ nguyên kết quả bước trước: tổng mét (chiều dài tính bằng cm cho nguyên) → số dư → số loại bìa → tổng số lớp; tối đa 1 giây mỗi bước (`MaxSecondsPerStep`). Trước đó thử nhanh bằng duyệt nhánh có cận dưới (`BranchAndBoundMarkerSolver`, giới hạn 20.000 nút): nhóm nhỏ duyệt hết thì dùng luôn. CP-SAT lỗi hoặc không ra phương án thì dùng duyệt nhánh đầy đủ (200.000 nút). Bước tổng mét không chứng minh được tối ưu trong thời gian cho phép thì dòng "bìa nên dùng" ghi thêm "(chưa chắc là ít mét nhất)".
  - Đo trên nhóm sinh ngẫu nhiên: 3 bìa × 3 size 2 ms; 5 bìa × 6 size 0,12 s; 8 bìa × 8 size 0,07 s; 12 bìa × 10 size 0,22 s; 20 bìa × 12 size 0,22 s, đều chứng minh được tối ưu. Duyệt nhánh một mình chạm giới hạn từ 5 bìa và ra nhiều hơn 15–27% số mét.
  - Khi mọi tiêu chí bằng nhau, CP-SAT có thể chọn một trong các phương án tương đương (không xét thứ tự mã bìa như duyệt nhánh).
  - Ví dụ: S33, M100, L130 với A (1S 2L, 2,1 m), B (3M 1L, 2,8 m), C (1S 1M 1L, 2,1 m) → A × 48, B × 33, C × 1 = 195,3 m, dư 16 (chỉ dùng C: 130 lớp, 273 m).
  - Màn lập lệnh, chi tiết lệnh luôn hiện khung thông báo "Số mét vải cần và bìa nên dùng", mỗi vải một dòng kèm tỉ lệ size của từng bìa (số sản phẩm trước, size sau, theo thứ tự size), vd "V01 Vải gió (Đen): cần khoảng 195,3 m. Nhóm bìa 1: A (1S, 2L) × 48 lớp, B (3M, 1L) × 33 lớp, C (1S, 1M, 1L) × 1 lớp (dư 16)"; ghi chú là ước tính, có thể chênh lệch với thực tế. Thiếu vải, chưa tính được thì cảnh báo riêng như trước. Backend trả dữ liệu có cấu trúc (`WorkOrderFabricCheckDto.MarkerPlans`: `FabricMarkerPlanDto` / `FabricMarkerUseDto`, cùng `WarehouseQty`, `HoldingQty`), frontend dựng dòng chữ (`cutting/utils/fabricPlan.ts`); tỉ lệ size sắp theo thứ tự size chuẩn (`SizeOrder`). Lệnh cắt thường và lệnh cắt bù đều không bị chặn vì vải.
- **Lý do:** yêu cầu của người dùng: hệ thống phải chọn tổ hợp bìa tối ưu ít mét nhất cho mọi số size và tỉ lệ bìa; một nhóm có thể hơn 5 bìa nên dùng bộ giải quy hoạch nguyên chuyên dụng (OR-Tools); số liệu chỉ là tính toán nên luôn hiện để tham khảo, không chặn lệnh cắt bù.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, cắt bù, cấp vải). `CUT_SURPLUS_PERCENT` vẫn dùng ở bàn cắt (`CuttingLayService`), không còn dùng để cảnh báo bìa.
- **Cần sửa trong tài liệu:** Report-3 UC49–UC51 (cách ước vải ghép bìa, cắt bù không chặn vì vải), BR-08 nếu có nhắc cảnh báo lệch tỉ lệ bìa.
- **Trạng thái:** Đã làm

### DEV-ALL-89 · Dạng bìa theo màu áo; vải của nhóm bìa lấy từ định mức

- **Ngày / Người / Task / PR:** 10/11/2026 · Claude (AI) · UC10, UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: không thêm bảng. `ProductMarkerFabric` giữ nguyên cấu trúc, nay mỗi dòng là "màu áo dùng nhóm bìa", `MaterialId` do backend ghi từ định mức. Dạng bìa không có bảng riêng: là các màu dùng chung đúng một bộ nhóm (suy ra từ `ProductMarkerFabric`; tên A, B... chỉ để hiển thị, theo thứ tự nhóm). Patch `SQL/patches/2026-11-10_marker_layouts.sql`: bỏ bảng thử `ProductMarkerColor` (+ trigger) nếu DB đã chạy bản thử `2026-11-10_marker_colors.sql` (file này đã bỏ); sửa `MaterialId` đang khác vải định mức; nếu DB đã chạy bản trước của patch (áo Xanh demo ở nhóm 3, 4) thì đưa về dùng chung nhóm 1, 2 và dựng lại bìa `<nhóm>A` của các đơn DEMO-%; in các chỗ còn sai luật dạng bìa và nhóm × màu có 0 hoặc hơn 1 vải. `SQL/NX-MTD_Database.sql` (chú thích; bìa demo theo size của các màu dùng nhóm), `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md`, từ điển Coding Rules mục 7 đã cập nhật. Đã kiểm trên DB tạm: script trước sửa + patch 2 lần, và script mới giả lập trạng thái áo Xanh ở nhóm 3, 4 + patch, đều giống hệt script mới (nhóm, màu, vải, chi tiết, 26 dòng bìa và tỉ lệ). DB tạm đã xóa.
  - Backend: định mức (`ProductSpecService`): `SaveProductSpecDto.MarkerFabrics` (có vải) thay bằng `MarkerColors` (nhóm, màu, không có vải); backend lấy vải định mức của các chi tiết trên nhóm ở màu đó để ghi `ProductMarkerFabric`. Kiểm mới: màu dùng chung một nhóm thì dùng chung mọi nhóm (`ProductSpecLayoutGroups`); ở mỗi màu, chi tiết cắt có vải nằm đúng một nhóm (`ProductSpecPanelWithoutMarker`, `ProductSpecPanelManyMarkers`); nhóm × màu đúng một vải (`ProductSpecMarkerNoFabric`, `ProductSpecMarkerManyFabrics`); nhóm có bìa của đơn chưa xong (chưa dừng, hủy, giao xong) thì không đổi chi tiết (`ProductSpecMarkerGroupLocked`); bỏ `ProductSpecMarkerFabricInvalid`. Bìa của đơn (`OrderMarkerService`): `OrderMarkerProductDto.MarkerGroups` thành danh sách (nhóm, màu của đơn dùng nhóm); size trong tỉ lệ phải có trong đơn ở các màu dùng nhóm. Ước vải (`WorkOrderFabricChecker`): cảnh báo thiếu bìa ghi thêm màu (`FabricCheckNoOrderMarkerLabel`).
  - Frontend: tab "Nhóm bìa" chia theo **Dạng bìa** (A, B, ...): mỗi dạng chọn các màu (màu đã thuộc dạng khác bị khóa) và các nhóm bìa; mỗi nhóm chọn chi tiết cắt, xem vải theo từng màu của dạng (lấy từ định mức, đỏ nếu thiếu hoặc lệch); chi tiết đã ở nhóm khác của dạng hoặc khác vải bị khóa kèm lý do. Nút "Tạo dạng bìa theo định mức" (khi chưa có dạng nào): màu dùng được mọi nhóm của một dạng đã có (mỗi nhóm một vải ở màu đó) thì vào dạng đó, không thì tạo dạng mới, mỗi nhóm là các chi tiết cùng vải. Kiểm trước khi lưu như backend (`markerValidation.ts`). Tab "Bìa cắt" của đơn: ô nhóm hiện kèm màu dùng nhóm, vd "Nhóm 3 (Xanh)"; không chọn màu riêng cho bìa.
  - Test: backend 2161 test qua (dạng bìa: màu chỉ chung một phần nhóm bị chặn; hai màu chia vải khác nhau vẫn chung dạng khi mỗi nhóm một vải ở mỗi màu; mỗi dạng chia chi tiết riêng và ghi đúng vải; chặn chi tiết khác vải, chi tiết hai nhóm cùng màu, nhóm không có vải; khóa chi tiết của nhóm có bìa đơn chưa xong, đổi màu thì được, đơn đã xong thì đổi chi tiết được; size của bìa theo màu dùng nhóm; mỗi màu chỉ dùng bìa các nhóm của dạng nó). Frontend: typecheck, lint, build qua; 601/605 test qua, 4 test lỗi ở `OperationsPage.test.tsx` do timeout khi chạy cả bộ (chạy riêng qua, không liên quan mục này); viết lại `markerSpec.test.ts` (dạng bìa, gợi ý dạng, khóa chi tiết, kiểm lỗi), sửa `orderMarker.test.ts`.
- **Tài liệu gốc ghi:** DEV-ALL-85: nhóm bìa khai một lần cho mã hàng (chi tiết trên nhóm dùng chung mọi màu); người dùng chọn vải của nhóm theo từng màu (`ProductMarkerFabric`), backend chỉ kiểm vải "có trong định mức chi tiết cắt của màu đó"; bìa của đơn dùng chung cho mọi màu.
- **Code đang làm:**
  - Vải của nhóm bìa lưu ở `ProductMarkerFabric` nhưng do backend lấy từ định mức của các chi tiết trên nhóm, nên không lệch với định mức (trước đây nhóm Thân có thể lưu vải lót của nhóm khác mà vẫn qua kiểm tra).
  - Dạng bìa: các màu dùng chung đúng một bộ nhóm bìa. Ở mỗi màu, các chi tiết trong một nhóm phải cùng vải (một bìa chỉ trải trên một vải); chỉ cần một nhóm có chi tiết khác vải ở một màu (vd áo Đen thân sau khác vải thân trước, không dùng được nhóm "thân trước + thân sau") là cả màu đó dùng dạng bìa riêng cho toàn bộ chi tiết, không chung nhóm nào. Hai màu chia vải khác nhau mà mỗi nhóm vẫn một vải ở mỗi màu thì vẫn chung dạng (vd demo: áo Đen cả áo một vải, áo Xanh tay vải Trắng, dùng chung nhóm thân và nhóm tay). Màu cần bìa riêng vì lý do khác (vd vải in hoa) cũng khai thành dạng riêng. Trong một dạng, mỗi chi tiết cắt có vải nằm đúng một nhóm.
  - Bìa của đơn khai theo nhóm (như trước), nhóm thuộc một dạng nên bìa dùng cho đúng các màu của dạng đó; size trong tỉ lệ phải có trong đơn ở các màu đó. Ước vải: mỗi màu chỉ đi vào các nhóm của dạng nó và dùng bìa của các nhóm đó; các màu cùng vải trong cùng nhóm vẫn gộp nhu cầu theo size.
  - Nhóm đang có bìa của đơn chưa xong: không đổi chi tiết của nhóm (bìa được giác cho đúng các chi tiết đó). Đổi vải của chi tiết hoặc đổi màu dùng nhóm vẫn được: hình chi tiết không đổi nên bìa vẫn đúng.
- **Lý do:** yêu cầu của người dùng: vải của bìa liên kết mã vải, chi tiết liên kết định mức NVL nên chọn vải riêng ở nhóm bìa làm DB lệch lúc nhập và lưu; các màu có thể khác vải giữa các chi tiết nên cách chia chi tiết vào bìa phải theo màu; người dùng chốt "chỉ cần một thành phần dùng vải khác thì cả màu đó dùng dạng bìa khác", hiểu là: màu có nhóm mà chi tiết khác vải ở màu đó thì cả màu sang dạng riêng (bản đầu bắt hai màu chia vải giống hệt mới chung dạng, quá chặt, đã bỏ theo người dùng). Giữ bảng `ProductMarkerFabric` (thay vì bỏ bảng) để ít thay đổi, cho backend tự điền vải. Bản thử gắn màu riêng cho từng bìa của đơn (`ProductMarkerColor`) đã bỏ vì dạng bìa đã xác định màu của bìa, lưu thêm sẽ lệch.
- **Ảnh hưởng người khác:** Khiêm (định mức mã hàng UC10, bìa của đơn), Thái (ước vải lệnh cắt, cắt bù), Morgan (schema). **Chạy patch cùng lúc với bản code này.** Mã hàng có màu chỉ dùng chung một phần nhóm, hoặc nhóm × màu có 0 / hơn 1 vải (patch in ở mục 4) sẽ không lưu được định mức tới khi tách dạng bìa ở tab "Nhóm bìa".
- **Cần sửa trong tài liệu:** Report-3 UC10 (tab nhóm bìa: dạng bìa gồm màu và nhóm, vải lấy từ định mức), mục bìa cắt của đơn (bìa theo nhóm của dạng), UC49–UC51 (mỗi màu chỉ dùng bìa các nhóm của dạng nó); DEV-ALL-85 phần "người dùng chọn vải của nhóm" thay bởi mục này.
- **Trạng thái:** Mở

### DEV-ALL-90 · Bàn cắt nhập số lượng sau cắt và số mét vải đã dùng

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `CuttingLay` thêm `FabricUsedM DECIMAL(9,2) NULL` (`CK_CL_FabricUsed` > 0), bỏ `PlyCount`, `LayLengthM` (cùng `CK_CL_Ply`, `CK_CL_Length`); `CuttingLayLine` bỏ `RatioValue`, `CalculatedQty`, `AdjustReason` (cùng `CK_CLL_Ratio`, `CK_CLL_Calc`, `CK_CLL_Reason`). Patch `SQL/patches/2026-11-11_cutting_lay_fabric_used.sql`: điền `FabricUsedM = PlyCount × LayLengthM` cho bàn đã có chiều dài, bàn cũ chưa có chiều dài để NULL, rồi bỏ cột. `SQL/NX-MTD_Database.sql` (bảng, dữ liệu demo bàn cắt cùng số mét và số lượng như trước), `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên DB tạm: script cũ + patch 2 lần cho cùng cột, ràng buộc và dữ liệu bàn cắt như script mới (chỉ khác thứ tự cột). DB tạm đã xóa. **Có xóa cột: báo cả nhóm trước khi merge.**
  - API: `POST`, `PUT` bàn cắt: `SaveCuttingLayDto` bỏ `plyCount`, `layLengthM`, thêm `fabricUsedM` (bắt buộc); dòng `SaveLayLineDto` chỉ còn `orderLineId`, `productComponentMaterialId`, `actualQty`. `CuttingLayDto` bỏ `plyCount`, `layLengthM`, `sizeRatio`, thêm `sizeSummary` (số lượng theo size, VD "M:90, L:60"); `CuttingLayLineDto` bỏ `ratioValue`, `calculatedQty`, `adjustReason`. `CuttingLayService` nhận thêm `FabricPlanner`.
  - Frontend: form bàn cắt bỏ ô số lớp, chiều dài bàn cắt, cột tỉ lệ, số tính, lý do sửa số; mỗi màu - size nhập số lượng sau cắt (trống / 0 = không cắt dòng đó), một ô "Số mét vải đã dùng (m)" cho cả bàn; dưới đó hiện vải của tổ trên đơn: tổ đang giữ, các bàn khác đã dùng, còn lại, bàn này dùng, còn lại sau bàn này (đổi ngay khi nhập, đỏ khi âm), cảnh báo nếu còn bàn cũ chưa có số mét. Danh sách và chi tiết bàn cắt hiện số mét vải đã dùng và số lượng theo size thay số lớp, tỉ lệ.
  - Test: backend 2165 test qua (giá trị biên số mét, số lượng dòng, thiếu dòng, trùng dòng; chặn số mét vượt vải còn lại, bằng đúng số còn lại thì lưu, chỉ trừ bàn cùng tổ, đơn, vải, bàn cũ chưa có số mét không trừ, sửa bàn không tính trùng chính nó). Frontend: typecheck, lint, build qua; 609/613 test qua (4 test `OperationsPage.test.tsx` timeout khi chạy cả bộ, chạy riêng qua, không liên quan), thêm `LayFormModal.test.tsx` (hiện vải còn lại, chặn vượt, bắt buộc số mét, dữ liệu gửi đi) và test `teamFabricBalance`.
- **Tài liệu gốc ghi:** Report-3 UC51, FR 2.7, `NX-MTD_AI_Context.md` mục 3.3: bàn cắt nhập số lớp × tỉ lệ size, số thực tế khác số tính phải có lý do. DEV-ALL-43: thêm chiều dài bàn cắt, vải đã cắt của bàn = số lớp × chiều dài; vượt vải còn lại chỉ cảnh báo.
- **Code đang làm:**
  - Tổ cắt nhập thẳng số lượng sản phẩm (cắt bù: số chi tiết) sau khi cắt của từng màu - size và số mét vải đã dùng của cả bàn. Không còn số lớp, tỉ lệ, số tính, lý do sửa số.
  - Vải đã cắt của tổ trên đơn = Σ số mét vải đã dùng của các bàn; vải còn lại = tổ đang giữ (đã nhận − đã trả về kho) − đã cắt, như DEV-ALL-43. Vải còn lại hiện ở lệnh cắt và ngay trong form bàn cắt.
  - Kiểm khi lưu: số mét bắt buộc, lớn hơn 0, tối đa 10.000 m, tối đa 2 số lẻ; số lượng mỗi dòng từ 1 đến 100.000, ít nhất một dòng, không trùng dòng; số mét **không được vượt** vải còn lại của tổ trên đơn (trước đây chỉ cảnh báo) → 409 `WAREHOUSE_INSUFFICIENT_STOCK`. Sửa bàn thì không tính số mét cũ của chính bàn đó. Vẫn chặn tổng số lượng vượt kế hoạch + % dư và cảnh báo khi vượt kế hoạch như trước.
- **Lý do:** yêu cầu của người dùng: bàn cắt không nhập số lớp, tỉ lệ, chiều dài nữa mà nhập số lượng sản phẩm sau khi cắt và một số mét vải đã dùng chung cho bàn, để hệ thống tính và hiện luôn số mét vải còn lại của tổ, có kiểm tra. Chặn vượt vải còn lại là cách hiểu phần "có validate": tổ không thể dùng nhiều vải hơn số đang giữ.
- **Ảnh hưởng người khác:** Thái (bàn cắt, trả vải thừa dùng số đã cắt), Morgan (schema). **Chạy patch cùng lúc với bản code này.** Bàn cũ chưa có chiều dài vẫn không cộng vào số đã cắt (màn hình báo số bàn thiếu); sửa bàn đó thì phải nhập số mét. Phiếu nhận vải chưa xác nhận kịp thì tổ chưa lưu được bàn vượt số đang giữ.
- **Cần sửa trong tài liệu:** Report-3 UC51 (luồng nhập bàn cắt, màn hình), FR 2.7; ERD (`CuttingLay`, `CuttingLayLine`); `NX-MTD_AI_Context.md` mục 3.3; DEV-ALL-43 phần số lớp × chiều dài và "chỉ cảnh báo" thay bởi mục này.
- **Trạng thái:** Mở

### DEV-ALL-91 · Đơn Khác (người tạo chọn vai trò xử lý) và giao diện đơn từ

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC07, UC08 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `Request` thêm `HandlerRoleCode VARCHAR(30) NULL`, `HandlerTeamId INT NULL` (FK `Team`); `CK_Request_Type` thêm `OTHER`; `CK_Request_Handler`: chỉ `OTHER` có vai trò xử lý (bắt buộc, một trong `ADMIN`, `MANAGER`, `ACCOUNTANT`, `WAREHOUSE_KEEPER`, `TEAM_LEADER`), `TEAM_LEADER` thì phải có `HandlerTeamId`, vai trò khác thì không. Patch `SQL/patches/2026-11-11_request_other.sql`; `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên DB tạm: script cũ + patch 2 lần cho cùng ràng buộc với script mới; ràng buộc chặn `OTHER` thiếu vai trò, `TEAM_LEADER` thiếu tổ, loại khác có vai trò. DB tạm đã xóa.
  - API: `POST /common/requests` thêm `handlerRole` (PascalCase, chỉ đơn `Other`); `GET /common/requests/types` thêm `handlerRoleOptions` (vai trò người dùng được chọn); chi tiết đơn thêm `handlerRole`, `handlerTeamId`, `handlerTeamName`. `/common/request-inbox` mở thêm cho tổ trưởng, tổ phó.
  - Backend: `RequestTypePolicy` thêm `HandlerChosenOnCreate`; `RequestAccess` xét người xử lý theo vai trò người tạo chọn (`ChosenHandler`), Admin xử lý được đơn gửi Quản đốc, tổ phó cùng quyền tổ trưởng, tổ trưởng chỉ xử lý đơn của tổ mình. `OtherRequestHandler`: không có dòng, ngày cần không ở quá khứ. Thông báo đơn mới: gửi vai trò đã chọn, gửi tổ trưởng thì báo tổ trưởng / tổ phó của tổ đó.
  - Frontend: menu "Đơn từ của tôi" cho mọi vai trò, "Đơn cần xử lý" thêm tổ trưởng / tổ phó. Form tạo đơn: chọn loại đơn bằng ô chọn, mô tả ngắn của loại hiện dưới ô; đổi loại khi đã nhập dòng thì hỏi trước khi xóa dòng; đơn Khác có ô "Người xử lý" cạnh ô loại đơn, không có dòng. Dòng chi tiết dạng bảng có tiêu đề cột, hiện đơn vị NVL, giãn theo màn hình. Danh sách: bấm cả dòng để mở đơn; ô lọc trạng thái ghi kèm số đơn của trạng thái đang chờ, vd "Chờ duyệt (3)"; đơn còn mở quá ngày cần tô đỏ "Quá hạn". Chi tiết: thanh tiến trình Đã gửi → Phê duyệt (loại có duyệt) → Hoàn thành, dừng đỏ khi bị từ chối / hủy; hiện người xử lý của đơn Khác.
  - Test: backend 2165 + 14 test mới của đơn Khác (`OtherRequestTests`) qua; frontend thêm test form (ô chọn loại đơn, đơn Khác có người xử lý, không có dòng, thiếu người xử lý không gửi) và `RequestProgress`.
- **Tài liệu gốc ghi:** Report-3 UC07, UC08, AI Context 4.8: 10 / 11 loại đơn cố định, mỗi loại có vai trò tạo và vai trò xử lý cố định; công nhân không tạo đơn; tổ trưởng không xử lý đơn từ.
- **Code đang làm:**
  - Đơn Khác (`OTHER`): mọi vai trò tạo được, chỉ có tiêu đề, nội dung, ngày cần, ảnh; người tạo chọn vai trò xử lý trong Admin, Quản đốc, Kế toán, Thủ kho, Tổ trưởng. Không chọn được vai trò của chính mình (Admin không chọn Quản đốc vì Admin xử lý được đơn Quản đốc); tổ trưởng chỉ dành cho công nhân đang thuộc tổ (Admin, Quản đốc, Kế toán, Thủ kho, QA/QC, Cơ điện không thuộc tổ nên không chọn được; tổ trưởng / tổ phó không gửi cho chính tổ mình).
  - Gửi tổ trưởng: tổ trưởng / tổ phó của tổ người tạo lúc gửi xử lý (`HandlerTeamId`), tổ khác không thấy. Đơn Khác của người không thuộc vai trò tổ không gắn `CreatedByTeamId` để tổ trưởng không thành "phía người tạo" (không sửa / hủy được đơn của công nhân).
  - Luồng như đơn có duyệt: Chờ duyệt → Duyệt / Từ chối → Hoàn thành; người tạo sửa / hủy khi còn chờ.
- **Lý do:** yêu cầu của người dùng: thêm mục đơn từ "Khác", chọn vai trò xử lý lúc tạo; công nhân gửi tổ trưởng thì tổ trưởng của công nhân đó xử lý; sửa đơn từ cho dễ dùng (chọn loại, dòng chi tiết, danh sách, chi tiết).
- **Ảnh hưởng người khác:** Morgan (schema `Request`), cả nhóm (menu đơn từ mở cho mọi vai trò, tổ trưởng có hộp "Đơn cần xử lý"). **Chạy patch cùng lúc với bản code này.**
- **Cần sửa trong tài liệu:** Report-3 UC07, UC08 (thêm loại đơn Khác, người tạo chọn người xử lý, màn hình đơn từ), bảng loại đơn ở `NX-MTD_AI_Context.md` mục 4.8; ERD (`Request`).
- **Trạng thái:** Mở

### DEV-ALL-92 · Đơn xin NVL theo lệnh cắt, trần theo tỉ lệ sai lệch của lệnh

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC19, UC07 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `WorkOrder` thêm `FabricTolerancePercent DECIMAL(5,2) NOT NULL DEFAULT 0` (`CK_WO_FabricTolerance` 0–100). Patch `SQL/patches/2026-11-11_work_order_fabric_tolerance.sql` (lệnh cũ để 0); `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên DB tạm: script cũ + patch 2 lần cho cùng cột, mặc định, ràng buộc với script mới. DB tạm đã xóa. Đơn xin NVL dùng lại cột có sẵn `Request.WorkOrderId`.
  - API: `POST` / `PUT` lệnh cắt thêm `fabricTolerancePercent` (0–100, tối đa 2 số lẻ); chi tiết lệnh trả thêm `fabricTolerancePercent`. Mới `GET /team-leader/work-orders/{id}/material-allowance?exceptRequestId=` (tổ cắt của lệnh): mỗi vải hệ thống tính cho lệnh có cần, trần, các đơn khác đã xin, còn xin được. Tạo đơn xin NVL nhận `workOrderId` (đã có trong DTO), chi tiết đơn trả thêm `workOrderId`, `workOrderCode`.
  - Backend: `WorkOrderFabricNeeds` (`IWorkOrderFabricNeeds`) tách phần tính số mét vải của lệnh (ghép bìa DEV-ALL-88) dùng chung cho gợi ý số cấp của Thủ kho và trần đơn xin NVL. `MaterialRequisitionRequestHandler` kiểm thêm khi có lệnh cắt.
  - Frontend: form lệnh cắt có ô "Tỉ lệ sai lệch vải" (%), chi tiết lệnh hiện tỉ lệ. Form đơn xin NVL của tổ cắt có ô "Lệnh cắt" (không bắt buộc, chỉ lệnh đang mở / đang cắt của tổ): chọn lệnh thì tự điền mỗi vải số còn thiếu so với số hệ thống tính (cần − đã xin, không quá còn xin được; đã nhập dòng thì hỏi trước khi thay), hiện bảng vải của lệnh với "Tổng của lệnh" (trần) và "Có thể lấy" (trần − các đơn khác đã xin); khi có lệnh chỉ chọn được vải của lệnh và không nhập quá số còn xin được. Chi tiết đơn hiện mã lệnh cắt. Tổ may không có ô này.
  - Test: backend 2196 test qua (thêm `WorkOrderRequisitionTests`: không chọn lệnh thì không kiểm trần, đúng trần thì qua, vượt trần báo tên vải, vải ngoài lệnh / chưa tính được bị chặn, lệnh tổ khác / đã xong / đã hủy bị chặn, cách tính trần làm tròn xuống, đã xin chỉ tính đơn xin NVL còn hiệu lực của đúng lệnh và bỏ đơn đang sửa). Frontend 626 test qua (thêm test tự điền và chặn vượt khi chọn lệnh, tổ may không có ô lệnh cắt, hàm gợi ý dòng).
- **Tài liệu gốc ghi:** Report-3 UC07 / AI Context 4.8: đơn xin NVL của tổ chỉ có dòng NVL và số lượng, không gắn lệnh cắt, không có trần theo lệnh; UC19: lệnh cắt không có tỉ lệ sai lệch vải.
- **Code đang làm:**
  - Quản đốc nhập tỉ lệ sai lệch (%) khi lập / sửa lệnh cắt (mặc định 0; lệnh cắt bù để 0).
  - Trần mỗi vải của lệnh = số mét hệ thống tính cho cả lệnh × (1 + tỉ lệ), làm tròn xuống 2 số lẻ. Số mét hệ thống tính lấy lúc kiểm (không lưu), nên đổi bìa / định mức thì trần đổi theo.
  - Đơn xin NVL chọn lệnh cắt: lệnh phải của tổ người tạo, đang mở / đang cắt; mọi dòng phải là vải hệ thống tính được cho lệnh (vải khác, NVL khác vải thì lập đơn xin NVL riêng không chọn lệnh); với mỗi vải, tổng các đơn xin NVL của lệnh (trừ đơn bị từ chối / hủy, trừ chính đơn đang sửa) + đơn này ≤ trần. Được xin một phần, chia nhiều đơn.
  - Không chọn lệnh: đơn xin NVL như trước, không kiểm trần.
  - Trần chỉ tính trên đơn xin NVL, không cộng phiếu cấp vải Thủ kho lập thẳng theo lệnh (không qua đơn xin).
- **Lý do:** yêu cầu của người dùng: tổ cắt chọn lệnh cắt để tự lấy NVL và số lượng hệ thống tính; lệnh cắt có tỉ lệ sai lệch để chặn đơn xin NVL vượt; vẫn xin riêng được, xin một phần được, tổng các đơn của lệnh không vượt trần.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, cấp vải), Morgan (schema `WorkOrder`). **Chạy patch cùng lúc với bản code này.**
- **Cần sửa trong tài liệu:** Report-3 UC19 (form lệnh cắt: tỉ lệ sai lệch), UC07 (đơn xin NVL theo lệnh cắt, trần), `NX-MTD_AI_Context.md` mục 4.8; ERD (`WorkOrder`).
- **Trạng thái:** Mở

### DEV-ALL-93 · Bàn cắt nhập số mét từng vải

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: thêm bảng `CuttingLayFabric` (`CuttingLayId`, `MaterialId`, `UsedM DECIMAL(9,2) NULL` > 0, `UQ_CLF`); `CuttingLay` bỏ `FabricMaterialId` (`FK_CL_Material`), `FabricUsedM` (`CK_CL_FabricUsed`); `trg_CuttingLayLine_Check` bỏ kiểm 50049 (vải chi tiết cắt bù = vải của bàn). Patch `SQL/patches/2026-11-11_cutting_lay_fabrics.sql` (chạy sau `2026-11-11_cutting_lay_fabric_used.sql`): chuyển vải + số mét của mỗi bàn đang có sang `CuttingLayFabric`, rồi bỏ cột. `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên DB tạm: script cũ + patch 2 lần cho cùng cột, ràng buộc, trigger, dữ liệu bàn cắt (6 dòng) với script mới. DB tạm đã xóa. **Có xóa cột: báo cả nhóm trước khi merge.**
  - API: `POST` / `PUT` bàn cắt: `fabricMaterialId`, `fabricUsedM` thay bằng `fabrics: [{ materialId, usedM }]`. `CuttingLayDto` bỏ `fabricMaterialId`, `fabricMaterialCode`, `fabricColor`, `fabricUsedM`, thêm `fabrics` (mã, tên, màu, số mét). Dòng lệnh cắt (`WorkOrderLineDto`) thêm `fabricMaterialIds` (vải dòng đó cần).
  - Backend: `FabricPlanner.FabricIdsByLineAsync` (vải mỗi dòng cần), `GetCutAsync` cộng theo `CuttingLayFabric`; `CuttingLayService` kiểm đủ đúng bộ vải và vải còn lại theo từng vải.
  - Frontend: form bàn cắt bỏ ô chọn vải và ô số mét; sau khi nhập số lượng, bảng "Vải đã dùng (m)" tự liệt kê vải các dòng cần (cả bộ: mọi vải của bộ), mỗi vải một ô số mét bắt buộc, hiện còn lại của tổ và sau bàn này, chặn vượt số còn lại. Danh sách và chi tiết bàn hiện "V01: 66; V02: 10".
  - Test: backend 2200 test qua (thiếu vải của bộ, thừa vải, một vải vượt số còn lại báo đúng vải, đủ vải thì lưu từng vải, dòng cắt bù chỉ cần vải của chi tiết, sửa bàn không tự trừ chính nó, kiểm trùng / thiếu vải). Frontend: thêm test form (chưa nhập số lượng chưa hiện vải, cả bộ hiện đủ vải, bắt buộc đủ vải, chặn vượt, dữ liệu gửi đi) và hàm `requiredFabricIds`, `formatLayFabrics`.
- **Tài liệu gốc ghi:** DEV-ALL-90 / Report-3 UC51: bàn cắt có một vải và (từ DEV-ALL-90) một số mét đã dùng; vải chi tiết cắt bù phải trùng vải của bàn (50049).
- **Code đang làm:**
  - Vải bàn phải nhập = hợp vải của các dòng có số lượng: dòng cả bộ cần mọi vải chi tiết PANEL trong định mức màu áo đó; dòng cắt bù / cắt lẻ cần vải của dòng định mức. Phải nhập đủ đúng bộ này (thiếu hay thừa đều chặn), mỗi vải số mét > 0, tối đa 10.000 m, 2 số lẻ.
  - Mỗi vải không vượt vải còn lại của tổ trên đơn (đang giữ − các bàn khác đã dùng vải đó), như DEV-ALL-90.
  - Bàn cũ: mỗi bàn có một dòng `CuttingLayFabric` từ vải + số mét cũ; sửa bàn cũ cắt cả bộ thì phải nhập thêm các vải còn thiếu.
- **Lý do:** yêu cầu của người dùng: bàn cắt nguyên cả bộ thì phải nhập số mét vải đã dùng cho cả bộ đó; người dùng chọn nhập riêng từng vải và bắt buộc đủ mọi vải.
- **Ảnh hưởng người khác:** Thái (bàn cắt, trả vải thừa), Morgan (schema). **Chạy patch cùng lúc với bản code này.**
- **Cần sửa trong tài liệu:** Report-3 UC51 (màn nhập bàn cắt: số mét từng vải); ERD (`CuttingLay`, `CuttingLayFabric`); DEV-ALL-90 phần "một số mét của cả bàn" thay bởi mục này.
- **Trạng thái:** Mở

### DEV-ALL-94 · Khoảng ngày giao, chặn vượt số lần giao, kế hoạch giao bù

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC09, UC23, UC37–UC39, UC08 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `OrderMaterial.ExpectedDeliveryDateTo`, `PurchaseOrder.ExpectedDeliveryDateTo` (DATE NULL, `CK_OM_DeliveryDateTo`, `CK_PO_DeliveryDateTo`: chỉ có khi giao >= 2 lần, không trước ngày giao từ); `Request.ExpectedDeliveryCount` (SMALLINT NULL), `Request.TargetDateTo` (DATE NULL), `CK_Request_Delivery`. `vw_OrderMaterialDelivery`, `vw_PurchaseOrderDelivery`: số lần đã nhận chỉ đếm phiếu nhập thường (trước đếm cả phiếu bổ sung). Patch `SQL/patches/2026-11-11_delivery_date_range.sql`; `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã chạy patch trên DB `NXMTD` (11/11/2026), kiểm lại cột, CHECK, 2 view.
  - API: NVL của đơn, tạo / đặt đơn mua nhận và trả thêm `expectedDeliveryDateTo`; chi tiết đơn mua phía kho (`PurchaseOrderDto`) thêm `expectedDeliveryCount`, mỗi dòng thêm `receivedCount`; `ResolveShortDeliveryDto` thêm `expectedDeliveryCount`, `expectedDeliveryDate`, `expectedDeliveryDateTo` (bắt buộc khi REPLENISH); `ShortDeliveryDto` thêm `expectedDeliveryCount`, `replenishDeliveryCount`, `expectedDeliveryDate`, `expectedDeliveryDateTo`. Mã lỗi mới `RECEIPT_DELIVERY_COUNT_REACHED`.
  - Backend: `DeliveryCountGuard` (mới); `MaterialReceiptService` kiểm khi lập / sửa / xác nhận phiếu thường và phiếu bổ sung; `ShortDeliveryService.ReplenishAsync` lưu kế hoạch giao bù.
  - Frontend: nút "Thêm NVL ngoài" mở bảng nhiều dòng (`OrderMaterialExternalModal`, dùng chung cột với "Thêm theo mã hàng" / "Sửa cả đơn"); ô ngày giao dùng chung `DeliveryDateFields` (giao >= 2 lần hiện "Giao từ ngày" + "Giao đến ngày"); hộp đơn thiếu NVL có ô số lần + ngày giao bù và dòng "Giao bù: x / y lần · ngày".
  - Test: backend 2215 test qua (chặn phiếu thường thứ N+1 theo dòng đơn mua / NVL khách cấp, dòng đơn mua chưa về vẫn nhận được khi dòng khác đã đủ lần, chặn lúc xác nhận, chặn phiếu bổ sung vượt số lần giao bù, trả đơn về khi giao bù đủ lần mà còn thiếu, chọn giao bù lại cộng dồn số lần và số bù, kiểm khoảng ngày ở validator). Frontend: test `rowError` / `applyDraftChange` cho khoảng ngày, `utils/expectedDelivery`, mở hộp thêm NVL ngoài.
- **Tài liệu gốc ghi:** UC09: thêm NVL ngoài từng dòng, một ngày dự kiến giao (DEV-ALL-82); UC37–UC39: chỉ chặn số lượng nhận vượt số đặt / khách cấp; chọn giao bù chỉ nhập số bù từng dòng, không có số lần / ngày giao bù; đơn thiếu NVL chỉ đóng khi nhận đủ hàng bù hoặc chốt không bù.
- **Code đang làm:**
  - Thêm NVL ngoài nhiều NVL cùng lúc, lưu một lần (một dòng lỗi thì không dòng nào lưu). Sửa một dòng vẫn dùng form cũ.
  - Giao từ 2 lần trở lên (NVL khách cấp, đơn mua NCC, giao bù) bắt buộc có ngày giao đến, không trước ngày giao từ, theo cùng quy tắc ngày (không trước hôm nay, không sau hạn giao của đơn); giao 1 lần thì bỏ ngày giao đến.
  - Số phiếu nhập thường đã xác nhận không vượt số lần giao dự kiến (`ExpectedDeliveryCount`, mặc định 1), **đếm theo từng dòng**: mỗi dòng đơn mua được giao tối đa số lần khai ở đầu đơn mua, mỗi NVL khách cấp tối đa số lần khai ở NVL đó. Dòng đủ số lần thì chặn lập, sửa và xác nhận phiếu thường có dòng đó; dòng chưa về lần nào vẫn nhận bình thường (không bị kẹt khi dòng khác đã đủ lần). Dòng đủ số lần mà còn thiếu thì sinh đơn thiếu NVL cho đúng dòng đó; hàng giao thêm chỉ nhận bằng phiếu bổ sung sau khi Quản đốc chọn giao bù. Muốn giao thêm lần theo kế hoạch thì Quản đốc tăng số lần giao. Phiếu nhập chỉ cho chọn NVL của lần giao đó: NVL khách có cấp / dòng của đơn mua, chưa đủ số và số lần, không trùng dòng khác.
  - Chọn giao bù: Quản đốc nhập số lần giao bù (1–99), ngày / khoảng ngày giao bù, lưu vào `Request.ExpectedDeliveryCount` (cộng dồn), `TargetDate`, `TargetDateTo`. Phiếu bổ sung đã xác nhận không vượt số lần giao bù. Nhận đủ số lần giao bù mà còn thiếu: đơn thiếu NVL về lại "chưa xử lý" (`ShortageResolution` = NULL), báo Quản đốc chọn giao bù tiếp (số bù tối đa = phần chưa nhận bù, `ReplenishQty` = đã bù + bù thêm) hoặc chốt không bù.
  - Đơn thiếu NVL cũ (chưa có số lần giao bù) không giới hạn số phiếu bổ sung.
- **Lý do:** yêu cầu của người dùng (11/11/2026): thêm nhiều NVL ngoài một lúc, giao nhiều lần thì có khoảng ngày giao; số phiếu nhập đã thông qua không được quá số lần giao khi chưa xác nhận có giao thêm; Quản đốc chọn giao bổ sung thì lưu số lần và ngày giao bù.
- **Ảnh hưởng người khác:** Thái (NVL của đơn, phiếu nhập, thiếu NVL), Minh (đơn mua), Morgan (schema `OrderMaterial`, `PurchaseOrder`, `Request`, 2 view). **Chạy patch cùng lúc với bản code này.**
- **Cần sửa trong tài liệu:** Report-3 UC09 (thêm NVL ngoài nhiều dòng, khoảng ngày giao), UC23 (khoảng ngày NCC giao), UC37–UC39 (chặn vượt số lần giao, phiếu bổ sung theo số lần giao bù), UC08 (form giao bù: số lần + ngày; trả về khi giao bù chưa đủ); ERD (`OrderMaterial`, `PurchaseOrder`, `Request`); DEV-ALL-82 phần một ngày dự kiến giao.
- **Ghi chú sau:** phần "NVL khách cấp khai số lần + ngày giao riêng từng NVL" và "đếm số lần giao theo từng dòng" đã thay bằng DEV-ALL-95 (dùng chung cho cả đơn). Khoảng ngày giao, chặn vượt số lần giao, kế hoạch giao bù vẫn giữ.
- **Trạng thái:** Mở

### DEV-ALL-95 · Số lần giao và ngày giao dùng chung cho cả đơn

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC09, UC37–UC39, UC08 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `CustomerOrder` thêm `CustomerDeliveryCount`, `CustomerDeliveryDate`, `CustomerDeliveryDateTo` (`CK_CO_CustomerDelivery`); `OrderMaterial` **bỏ** `ExpectedDeliveryCount`, `ExpectedDeliveryDate`, `ExpectedDeliveryDateTo` (+ `CK_OM_Delivery`, `CK_OM_DeliveryDate`, `CK_OM_DeliveryDateTo`); `RequestLine` thêm `PurchaseOrderLineId`, `OrderMaterialId` (FK, `CK_RequestLine_Source`); `vw_OrderMaterialDelivery` lấy số lần dự kiến từ đơn hàng, số lần đã nhận = số phiếu khách cấp thường đã xác nhận của cả đơn. Patch `SQL/patches/2026-11-11_order_delivery_plan.sql` (chạy sau `2026-11-11_delivery_date_range.sql`): chuyển lịch giao của các NVL khách cấp lên đơn (số lần lớn nhất, ngày sớm nhất, ngày đến muộn nhất), điền nguồn cho dòng đơn thiếu NVL cũ, rồi bỏ cột. `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên 2 DB tạm: script mới và script cũ + 2 patch (chạy patch 2 lần) cho cùng cấu trúc; dữ liệu demo chuyển đúng; DB tạm đã xóa. **Có xóa cột: báo cả nhóm trước khi chạy.**
  - API: NVL của đơn (`CreateOrderMaterialDto`, `UpdateOrderMaterialDto`, `CreateOrderMaterialLineDto`) bỏ `expectedDeliveryCount`, `expectedDeliveryDate`, `expectedDeliveryDateTo`; `OrderMaterialDto` vẫn trả 3 trường này nhưng lấy từ đơn hàng (chỉ đọc). Thêm `GET` / `PUT order-materials/customer-delivery/{orderId}` (Admin, Quản đốc). `SupplementaryLineDto` đổi `originalReceiptLineId` → `requestLineId`; `ShortDeliveryLineDto.materialReceiptLineId` có thể null. Chi tiết đơn mua phía kho: `PurchaseOrderDto` có `expectedDeliveryCount`, `receivedCount` của cả đơn (bỏ `receivedCount` từng dòng của DEV-ALL-94).
  - Backend: `CustomerDeliveryPlanService` (mới), `ShortageTracker` (mới: tính thiếu theo cả đơn, sinh đơn thiếu, đếm hàng bù theo dòng đơn thiếu), `DeliveryCountGuard` đếm theo đơn mua / đơn hàng.
  - Frontend: tab NVL của đơn có khối "Lịch khách giao NVL" (đã giao x / y lần, ngày / khoảng ngày; nút Khai lịch giao); form và bảng NVL bỏ ô số lần / ngày giao; phiếu nhập khóa mọi dòng khi đơn đã đủ số lần giao; phiếu bổ sung theo dòng đơn thiếu.
  - Test: backend 2223 qua (chặn thêm / tăng NVL khách cấp khi đơn đủ lần, tăng số lần mà giữ ngày cũ đã qua bị chặn; đơn mua đủ lần thì dòng chưa về vào đơn thiếu và bị chặn phiếu thường; phiếu bổ sung cho dòng chưa về lấy nguồn từ dòng đơn mua; khách cấp đếm theo cả đơn, NVL không có trong phiếu vào đơn thiếu; lịch khách giao: lưu, bỏ ngày đến khi giao 1 lần, không nhỏ hơn số lần đã giao, không sau hạn đơn). Frontend 201 qua (khối lịch khách giao, tình trạng đủ lần / quá ngày, khóa dòng đơn mua theo cả đơn).
- **Tài liệu gốc ghi:** DEV-ALL-94 / UC09: số lần + ngày giao khai ở từng NVL khách cấp; UC37–UC39: thiếu NVL chỉ tính cho các dòng có trong phiếu nhập; phiếu bổ sung trỏ về dòng phiếu nhập gốc.
- **Code đang làm:**
  - Khách cấp: lịch giao khai một lần ở cả đơn hàng. Mỗi phiếu khách cấp thường đã xác nhận của đơn là một lần giao, dù phiếu có những NVL nào. Chưa khai thì coi như giao 1 lần. Số lần không được nhỏ hơn số lần khách đã giao.
  - Đơn mua: số lần NCC giao vẫn khai ở đầu đơn mua, đếm theo cả đơn mua. Một NVL vẫn mua được qua nhiều đơn mua / nhiều NCC; mỗi đơn mua đếm riêng.
  - Đơn đủ số lần giao: chặn lập / sửa / xác nhận phiếu thường của đơn; khi phiếu làm đủ số lần được xác nhận, mọi dòng còn thiếu của đơn (kể cả dòng chưa về lần nào) vào một đơn thiếu NVL. Dòng đơn thiếu trỏ thẳng về dòng đơn mua / NVL khách cấp; phiếu bổ sung nhận theo dòng đơn thiếu.
  - Thêm NVL khách cấp hoặc tăng số khách cấp khi đơn đã nhận đủ số lần khách giao: chặn (`CUSTOMER_DELIVERY_FULL`), Quản đốc phải tăng số lần khách giao trước (NVL đó không còn lượt giao, cũng không phải hàng thiếu). Sửa số cần / ghi chú vẫn được.
  - Tăng số lần khách giao thì ngày giao cuối (giao 1 lần: ngày giao; từ 2 lần: ngày giao đến) phải từ hôm nay trở đi.
  - Lịch đã quá ngày giao mà còn lượt: không chặn, chỉ cảnh báo ở khối lịch giao và trong các hộp thêm / sửa NVL (kèm nút Khai lịch giao).
- **Lý do:** yêu cầu của người dùng (11/11/2026): số lần giao nên chung cho cả đơn, không theo từng NVL; NVL chưa về lần nào khi đơn đã đủ số lần giao thì đưa vào đơn thiếu NVL.
- **Ảnh hưởng người khác:** Thái (NVL của đơn, phiếu nhập, thiếu NVL), Minh (đơn mua), Morgan (schema). **Chạy patch cùng lúc với bản code này** (code cũ đọc cột đã bỏ của `OrderMaterial`).
- **Cần sửa trong tài liệu:** Report-3 UC09 (lịch khách giao ở cả đơn), UC37–UC39 (đếm lần giao theo đơn, thiếu NVL tính cho mọi dòng của đơn, phiếu bổ sung theo dòng đơn thiếu), UC08; ERD (`CustomerOrder`, `OrderMaterial`, `RequestLine`).
- **Trạng thái:** Mở

### DEV-ALL-96 · Báo cáo nhập xuất tồn thành tab của màn Tồn kho

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC24 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** màn Tồn kho (`/warehouse/inventories`), báo cáo nhập xuất tồn; không đổi API, không đổi DB.
- **Tài liệu gốc ghi:** báo cáo nhập xuất tồn là một mục menu / màn riêng (`/warehouse/nxt-report`).
- **Code đang làm:** màn Tồn kho có thêm tab "Báo cáo nhập xuất tồn" (sau các tab tồn 3 kho và BTP tổ may): chọn đơn hàng + kỳ, mỗi kho một tab con như trước. Bỏ mục menu, đường dẫn và trang riêng. Quyền xem giữ nguyên (Thủ kho, Quản đốc, Admin).
- **Lý do:** yêu cầu của người dùng (11/11/2026): gom báo cáo nhập xuất tồn vào màn Tồn kho.
- **Ảnh hưởng người khác:** Thái (kho) — link cũ `/warehouse/nxt-report` không còn.
- **Cần sửa trong tài liệu:** Report-3 UC24 / mockup màn Tồn kho, danh sách menu.
- **Trạng thái:** Mở

### DEV-ALL-97 · Thủ kho nhận hàng bù ngay trong màn NVL chờ nhận

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC37–UC39, UC08 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** màn NVL chờ nhận (`/warehouse/incoming-materials`), màn Thiếu NVL khi nhập (`/warehouse/short-deliveries`), menu kho; không đổi API, không đổi DB.
- **Tài liệu gốc ghi:** Thủ kho lập phiếu bổ sung ở màn Thiếu NVL khi nhập; NVL chờ nhận chỉ có khách cấp và đơn mua.
- **Code đang làm:** màn NVL chờ nhận có 4 tab (Khách cấp, Mua nhà cung cấp, Giao bù, Đã đóng thiếu), mỗi tab có tìm kiếm và bộ lọc riêng. Tab "Giao bù" liệt kê đơn thiếu NVL (mặc định xem tất cả, có ô lọc đơn chờ nhận hàng bù); đơn Quản đốc đã chọn giao bù thì bấm Lập phiếu bổ sung mở form nhận hàng bù riêng, đơn khác chỉ xem. Modal chi tiết ở màn Thiếu NVL khi nhập bỏ form lập phiếu bổ sung (Quản đốc / Admin vẫn xử lý giao bù hoặc chốt không bù ở đó). Mục menu "Thiếu NVL khi nhập" chỉ còn cho Quản đốc và Admin; đường dẫn cũ vẫn mở được (link từ phiếu nhập). Đơn mua chờ nhận và NVL khách cấp: mỗi đơn một dòng, nút Xem mở modal chi tiết NVL của đơn; Lập phiếu nhập từ dòng khách cấp điền sẵn mọi NVL còn phải nhận của đơn.
- **Lý do:** yêu cầu của người dùng (11/11/2026): gom việc nhận hàng bù của Thủ kho về một màn, bớt phải trượt khi đơn nhiều NVL.
- **Ảnh hưởng người khác:** Thái (kho), Quản đốc / Admin (vẫn dùng màn Thiếu NVL khi nhập).
- **Cần sửa trong tài liệu:** Report-3 UC37–UC39, UC08 (luồng Thủ kho lập phiếu bổ sung), mockup màn NVL chờ nhận và Thiếu NVL khi nhập, danh sách menu theo role.
- **Trạng thái:** Mở

### DEV-ALL-98 · Mọi đơn từ tạo tay cần duyệt + trạng thái Không hoàn thành

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC07, UC40 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** bảng `Request` (`Status`, `ResultNote`): thêm giá trị `NOT_COMPLETED` vào `CK_Request_Status` và `CK_Request_NotComplete` (`NOT_COMPLETED` thì `ResultNote` bắt buộc). Patch `SQL/patches/2026-11-11_requisition_needs_approval.sql`; `SQL/NX-MTD_Database.sql` đã cập nhật (seed `YC-DEMO-001/002` thành `APPROVED`, `YC-DEMO-005` thành `PENDING_APPROVAL`). API thêm `POST common/request-inbox/{id}/not-complete` (`{ reason, rowVer }`); `permissions` thêm `canNotComplete`.
- **Tài liệu gốc ghi:** AI Context 4.8: Vật tư máy, Xin NVL, Xin BTP không qua bước duyệt (Chờ xử lý → Hoàn thành); trạng thái đơn chỉ có PENDING_APPROVAL / PENDING_PROCESSING / APPROVED / REJECTED / COMPLETED / CANCELLED.
- **Code đang làm:**
  - Vật tư máy (Kế toán duyệt), Xin NVL và Xin BTP (Thủ kho duyệt) có bước duyệt: Chờ duyệt → Đã duyệt → Hoàn thành. Chỉ còn Thiếu hàng khi nhập và Mua NVL (hệ thống tự tạo) là không duyệt. Phiếu cấp NVL / BTP chỉ nhận đơn xin ở trạng thái Đã duyệt; ô chọn đơn xin ở phiếu cấp cũng chỉ liệt kê đơn đã duyệt. Đơn cũ đang Chờ xử lý của ba loại này được patch chuyển về Chờ duyệt.
  - Trạng thái `NOT_COMPLETED` (Không hoàn thành): người xử lý bấm "Không hoàn thành" trên đơn Đã duyệt (hoặc Chờ xử lý với loại không duyệt), bắt buộc nêu lý do (lưu ở `ResultNote`, thời điểm ở `CompletedAt`). Là trạng thái cuối (không làm lại), người tạo nhận thông báo; chỉ cho loại đơn có hoàn thành bằng tay (`AllowManualComplete`), đơn không tính vào trần vải của lệnh cắt.
- **Lý do:** yêu cầu của người dùng (11/11/2026): tất cả đơn tạo tay cần duyệt; đơn đã duyệt mà không hoàn thành được cần một trạng thái riêng.
- **Ảnh hưởng người khác:** Thái (phiếu cấp NVL / BTP, đơn xin của tổ), Kế toán và Thủ kho (nay phải duyệt đơn Vật tư máy / Xin NVL / Xin BTP trước khi xử lý). **Chạy patch cùng lúc với bản code mới.** Khởi động lại API sau khi cập nhật.
- **Cần sửa trong tài liệu:** AI Context 4.8 (cột "duyệt" của ba loại đơn, danh sách trạng thái), Report-3 UC07 / UC40 (luồng và sơ đồ trạng thái đơn từ), ERD / `_Mo_ta` (`CK_Request_Status`).
- **Trạng thái:** Mở

### DEV-ALL-99 · Phiếu cấp NVL / BTP: lệnh cắt và đơn xin tùy chọn, tổ may nhận cả NVL, kiểm biên số lượng

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC40 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** API `POST .../material-issues` (`CreateMaterialIssueDto` giữ nguyên field, đổi quy tắc), `CreateMaterialIssueDtoValidator`, `MaterialIssueService`, form lập phiếu cấp ở FE (`IssueCreateModal`, `MaterialIssueLines` thay `FabricIssueLines`, `PieceIssueLines`). Không đổi DB (`MaterialIssue.OrderId` vẫn bắt buộc, `RequestId` / `WorkOrderId` vốn đã cho NULL).
- **Tài liệu gốc ghi:** cấp NVL cho tổ cắt bắt buộc theo lệnh cắt; cấp BTP cho tổ may bắt buộc có đơn Xin BTP; cấp NVL chỉ dành cho tổ cắt.
- **Code đang làm:**
  - Lệnh cắt và đơn xin đều tùy chọn cho cả phiếu cấp NVL và BTP. Thiếu lệnh cắt / đơn xin thì phải có tổ nhận + đơn hàng (lệnh cắt hoặc đơn xin điền sẵn hai thứ này). Cấp theo lệnh cắt vẫn chỉ cấp vải trong định mức của lệnh; lệnh cắt phải đang mở / đang cắt (lệnh đã hoàn thành không có trong danh sách chọn).
  - Phiếu cấp NVL nhận tổ cắt hoặc tổ may đang hoạt động; mọi NVL còn dùng trong danh mục đều cấp được (chỉ, cúc… nằm trong nhóm NVL).
  - Chọn đơn xin (đã duyệt, đúng loại, đúng tổ nhận): tự điền tổ nhận, đơn hàng, lệnh cắt (nếu đơn xin gắn lệnh) và các dòng với số lượng trong đơn. Đơn xin thuộc lệnh cắt khác với lệnh đã chọn bị từ chối (FE bỏ chọn đơn, BE trả lỗi `WAREHOUSE_INVALID_REQUEST`). Dòng cấp phải có trong đơn xin và không quá số lượng đơn xin.
  - Chỉ cấp hàng trong phạm vi phiếu (FE chỉ liệt kê, BE kiểm lại): theo lệnh cắt → vải của lệnh; không theo lệnh → NVL đã khai trong NVL của đơn hàng (`OrderMaterial`); phiếu BTP → dòng của đơn hàng; có đơn xin → chỉ hàng trong đơn xin.
  - Kiểm biên số lượng (FE chặn nhập, BE kiểm lại): tối đa 50 dòng; mỗi dòng 1 đến 9.999.999; vải lẻ tối đa 2 chữ số sau dấu phẩy, NVL khác vải là số nguyên; BTP số nguyên từ 1 đến 1.000.000; không vượt số khả dụng trong kho.
- **Lý do:** yêu cầu của người dùng (11/11/2026): cấp phát linh hoạt hơn, tổ may cũng cần chỉ, cúc để may.
- **Ảnh hưởng người khác:** Thái (phiếu cấp), tổ trưởng tổ may (xin và nhận NVL), Thủ kho.
- **Cần sửa trong tài liệu:** Report-3 UC40 (điều kiện lập phiếu cấp, đối tượng nhận NVL), AI Context (luật phiếu cấp).
- **Trạng thái:** Mở

### DEV-ALL-100 · Giao sản lượng theo ngày chờ công nhân xác nhận; hiện thành phần của công đoạn

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC53, UC54, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `DailyWorkAllocationService` (`SaveAsync`, `GetBoardAsync`), `DailyAllocationRowDto` thêm `pendingQty`, `components` (`OperationComponentRefDto`), `WarehouseMessages` (`DailySavedPendingConfirm`, `DailyNotifyTitle`, `DailyNotifyBody`, `DailyPendingWithdrawn`). FE: `DailyAllocationBoard` (cột tách ra `dailyBoardColumns`), `dailyModalColumns`, `OperationComponentsLine`, `ConfirmMovementModal`, `dailyBoard.ts`, `constants.ts`. Không đổi schema, không đổi URL API.
- **Tài liệu gốc ghi:** DEV-ALL-63: phiếu giao theo ngày do tổ trưởng ghi là `CONFIRMED` ngay (`ConfirmMode = LEADER`), không chờ công nhân. Report-3 UC60: công nhân tự xác nhận số được giao, UC54: tổ trưởng xác nhận hộ (bắt buộc lý do).
- **Code đang làm:**
  - Lưu giao theo ngày: phần giao thêm ghi phiếu `HANDOVER` `PENDING` (`ConfirmMode = WORKER`), công nhân được thông báo và xác nhận / từ chối ở màn "Sản lượng công đoạn được giao" (UC60, lệch số phải có lý do). Tổ trưởng / tổ phó xác nhận hộ ở tab "Phiếu giao / thu hồi" (UC54, bắt buộc lý do); bấm Xác nhận thì hiện modal cảnh báo "Xác nhận hộ công nhân?" trước khi gửi.
  - Chỉ phần đã xác nhận mới vào trần sản lượng cuối ca (`vw_WorkerOutputCap`, trigger không đổi). Phần chờ xác nhận đã giữ chỗ trong số còn giao được của công đoạn (`vw_OperationAllocationProgress.PendingQty` vốn có).
  - Bảng giao theo ngày: "Giao trong ngày" = đã xác nhận + đang chờ, kèm nhãn "Chờ CN xác nhận n" ở từng công đoạn và ở dòng công nhân. "Chưa làm hết" chỉ tính phần đã xác nhận. "Giao như lần trước" tính cả phiếu giao chưa xác nhận.
  - Hạ số giao trong ngày (vẫn bắt buộc lý do): trừ trước vào phiếu đang chờ (phiếu mới nhất trước: bớt số trên phiếu, phiếu bớt hết chuyển `REJECTED` với lý do "Tổ trưởng hạ số giao trước khi công nhân xác nhận: …"), phần còn lại ghi thu hồi `ADJUSTED` `CONFIRMED` như cũ. Nhãn trạng thái `REJECTED` ở FE đổi thành "Từ chối / đã rút lại".
  - Khung giao việc của công nhân hiện dưới tên mỗi công đoạn các thành phần (chi tiết vải, `OperationComponent`) công đoạn làm trên đó,, chỉ ghi tên, không kèm số chi tiết / sản phẩm (VD "Thành phần: Tay áo, Thân sau"); ô tìm công đoạn tìm được theo tên thành phần.
- **Lý do:** yêu cầu của người dùng (11/11/2026): công nhân phải xác nhận số sản lượng công đoạn được giao sau khi tổ trưởng giao; tổ trưởng xác nhận hộ được nhưng có cảnh báo; khi giao cần thấy thành phần của sản phẩm trong công đoạn.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh / Kiều (UC55 sản lượng cuối ca: công nhân chưa xác nhận thì chưa có trần, nhập sản lượng vượt sẽ đi đường chuyển phần vượt của DEV-ALL-64 hoặc bị chặn MSG16 cho tới khi xác nhận).
- **Cần sửa trong tài liệu:** Report-3 UC53 / UC54 / UC60 (giao theo ngày cần công nhân xác nhận, cảnh báo xác nhận hộ, hiện thành phần của công đoạn); DEV-ALL-63 dòng "phiếu của tổ trưởng CONFIRMED ngay" nay thay bằng mục này.
- **Trạng thái:** Mở

### DEV-ALL-101 · Hệ thống tự xác nhận phiếu giao việc quá 1 giờ công nhân không xác nhận

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC53, UC60 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `WorkAllocationAutoConfirmService` + `IWorkAllocationAutoConfirmService` (mới), job nền `WorkAllocationAutoConfirmJob` (mới, đăng ký ở `WarehouseModule`), hằng số `AllocationAutoConfirmWindow.Minutes = 60`, `WarehouseMessages.AllocationAutoConfirmed*`. FE: nhãn `CONFIRM_MODE_LABEL.SYSTEM` thành "Hệ thống tự xác nhận", ghi chú ở màn công nhân và khung giao việc. Không đổi schema (`CK_WA_Mode` vốn đã có `SYSTEM`), không đổi API.
- **Tài liệu gốc ghi:** Report-3 UC60: công nhân tự xác nhận hoặc tổ trưởng xác nhận hộ (UC54); không có tự xác nhận. DEV-ALL-63: `ConfirmMode = SYSTEM` dùng cho tự thu hồi cuối ngày (đã bỏ ở DEV-ALL-64).
- **Code đang làm:**
  - Mỗi 5 phút job quét phiếu `HANDOVER` còn `PENDING` có `CreatedAt` cách hiện tại quá 60 phút (giao theo ngày lẫn giao lẻ), chuyển sang `CONFIRMED` với `ConfirmedQty = Quantity`, `ConfirmMode = SYSTEM`, `ConfirmedAt` = lúc chạy; mỗi lần tối đa 500 phiếu. Phiếu thu hồi đang chờ không tự xác nhận.
  - Chạy trong một transaction, khóa theo tổ × dòng đơn như các luồng xác nhận khác và đọc lại sau khi khóa, nên phiếu công nhân vừa xác nhận / từ chối không bị ghi đè. Ghi `AuditLog` từng phiếu (người ghi rỗng = hệ thống, lý do "Quá 60 phút công nhân không xác nhận…"); mỗi công nhân nhận một thông báo gộp.
  - Phiếu được xác nhận trễ nhất khoảng 5 phút sau khi hết hạn 60 phút.
- **Lý do:** yêu cầu của người dùng (11/11/2026): quá 1 giờ sau khi giao mà công nhân không xác nhận thì hệ thống tự xác nhận.
- **Ảnh hưởng người khác:** Thái (TH-19 giao việc), Minh / Kiều (UC55: sau tối đa ~65 phút phần giao có trần sản lượng dù công nhân không thao tác).
- **Cần sửa trong tài liệu:** Report-3 UC60 (thêm luồng tự xác nhận sau 60 phút), mục Job (thêm job tự xác nhận phiếu giao việc); `NX-MTD_AI_Context.md` mục 4.3.2 (`WorkerPieceMovement` / `WorkAllocation` có `ConfirmMode = SYSTEM` tự xác nhận).
- **Trạng thái:** Mở

### DEV-ALL-102 · Thêm lại khổ vải và khổ bìa, tối đa 3,5 m

- **Ngày / Người / Task / PR:** 11/11/2026 · Claude (AI) · UC10, UC24, UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:**
  - Schema: `Material.WidthM DECIMAL(4,2) NULL` (khổ vải; phụ liệu NULL) + `CK_Material_Width` (NULL hoặc 0 < WidthM ≤ 3,5); `ProductMarker.WidthM DECIMAL(4,2) NOT NULL DEFAULT 1.50` + `CK_PM_Width` (0 < WidthM ≤ 3,5). Patch `SQL/patches/2026-11-11_fabric_marker_width.sql`; `SQL/NX-MTD_Database.sql`, `docs/NX-MTD_Database.dbml`, `docs/NX-MTD_Database_Mo_ta.md` đã cập nhật. Đã kiểm trên 2 DB tạm (dựng mới từ script mới; dựng từ script cũ rồi chạy patch 2 lần): cột, ràng buộc, dữ liệu giống nhau, ràng buộc chặn 3,51 / 3,6 m; DB tạm đã xóa.
  - Backend: entity + cấu hình EF `Material.WidthM`, `ProductMarker.WidthM`; `MaterialDto` / `CreateMaterialDto` / `UpdateMaterialDto` thêm `widthM`; `OrderMarkerDto` / `SaveOrderMarkerDto` thêm `widthM`; rule dùng chung `WidthRule.ValidWidthM` (bắt buộc, > 0, ≤ `WidthLimits.MaxM` = 3,5, tối đa 2 số lẻ), `Messages.Width*`; `MaterialService` bỏ khổ của phụ liệu (luôn NULL); `OrderMarkerService` lưu khổ bìa, chặn bìa thiếu khổ.
  - Frontend: form NVL có ô "Khổ vải (m)" (chỉ với vải, bắt buộc), danh sách NVL có cột khổ; bảng bìa của đơn có cột "Rộng (m)", kiểm trước khi gửi; hằng số `WIDTH_MIN_M`, `WIDTH_MAX_M`, `WIDTH_DECIMALS` ở `constants/limits.ts`.
- **Tài liệu gốc ghi:** DEV-ALL-85: bỏ `Material.WidthCm` (khổ vải), `ProductMarker.WidthCm` (khổ bìa); khổ vải cố định 1,5 m, ước vải theo bìa không cần khổ.
- **Code đang làm:**
  - Khổ tính bằng mét (cùng đơn vị `LengthM` của bìa), 2 số lẻ, lớn hơn 0 và tối đa 3,5 m; bắt buộc khi tạo / sửa NVL loại vải và khi lưu bìa của đơn. Phụ liệu không có khổ (gửi lên cũng bỏ qua).
  - Dữ liệu cũ: patch điền 1,5 m (khổ cố định đang giả định từ DEV-ALL-85) cho mọi vải và mọi bìa đang có; vải mẫu trong script dựng DB cũng 1,5 m.
  - Ước vải lệnh cắt vẫn theo số lớp × chiều dài bìa như DEV-ALL-85, **chưa dùng khổ**; chưa kiểm khổ bìa ≤ khổ vải của nhóm bìa.
- **Lý do:** yêu cầu của người dùng (11/11/2026): thêm lại chiều rộng cho vải, bìa và chặn quá 3,5 m; người dùng chọn bắt buộc nhập.
- **Ảnh hưởng người khác:** Thái (NVL, lệnh cắt), Khiêm (bìa của đơn), Morgan (schema). **Chạy patch trước khi chạy backend mới** (backend mới đọc cột `WidthM`).
- **Cần sửa trong tài liệu:** Report-3 UC10 (bìa có khổ), UC24 / form NVL (khổ vải); ERD và `NX-MTD_Database_Giai_thich.md` (cột `WidthM` của `Material`, `ProductMarker`); DEV-ALL-85 phần "bỏ khổ vải, khổ bìa" thay bằng mục này.
- **Trạng thái:** Mở

### DEV-ALL-103 · Ước vải lệnh cắt cảnh báo vải không đủ rộng cho bìa

- **Ngày / Người / Task / PR:** 12/11/2026 · Claude (AI) · UC19, UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `WorkOrderFabricChecker` (đọc khổ vải `Material.WidthM`, khổ bìa `ProductMarker.WidthM`), `WorkOrderFabricCheckDto` thêm `widthWarning`, `WarehouseMessages.FabricCheckTooNarrow`, `FabricCheckNarrowMarkerLabel`. FE: `FabricCheckAlerts` thêm khung "Vải không đủ rộng để cắt", `LABELS.fabricTooNarrow`, type `WorkOrderFabricCheck.widthWarning`. Không đổi schema (dùng cột của DEV-ALL-102), API chỉ thêm field.
- **Tài liệu gốc ghi:** DEV-ALL-85 / DEV-ALL-88: ước vải lệnh cắt = số lớp × chiều dài bìa, ghép bìa cho ít mét nhất; khổ vải cố định 1,5 m nên không so khổ.
- **Code đang làm:**
  - Khổ vải và khổ bìa không còn cố định 1,5 m (DEV-ALL-102). Khi ước vải lệnh cắt (cả bộ và cắt lẻ / cắt bù), với mỗi vải: bìa nào trong phương án nên dùng rộng hơn khổ vải thì thêm cảnh báo "{vải}: khổ vải X m hẹp hơn bìa {mã} (rộng Y m), không trải được bìa này trên vải (vải không đủ rộng để cắt)". Màn lập / xem lệnh cắt hiện thành khung cảnh báo riêng.
  - Chỉ cảnh báo: số mét cần, trạng thái đủ / thiếu vải và bìa nên dùng giữ nguyên; lệnh vẫn lưu được. Vải chưa có khổ thì không so.
  - Chưa làm (chờ người dùng quyết): bỏ bìa rộng hơn khổ vải khỏi danh sách chọn khi ghép bìa; cảnh báo ở tab Bìa cắt của đơn.
- **Lý do:** yêu cầu của người dùng (12/11/2026): khổ bìa và khổ vải không còn giới hạn 1,5 m nên không có vải đủ rộng để cắt thì hệ thống cảnh báo.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, cắt bù), Khiêm (bìa của đơn).
- **Cần sửa trong tài liệu:** Report-3 UC19 / UC49–UC51 (cảnh báo vải không đủ rộng khi lập lệnh cắt); DEV-ALL-85 phần "khổ vải cố định 1,5 m".
- **Trạng thái:** Bỏ — 12/11/2026 người dùng chọn bỏ bìa rộng hơn khổ vải khi ghép bìa thay cho chỉ cảnh báo, xem DEV-ALL-104.

### DEV-ALL-104 · Ghép bìa bỏ bìa rộng hơn khổ vải; tab Bìa cắt cảnh báo bìa rộng hơn vải

- **Ngày / Người / Task / PR:** 12/11/2026 · Claude (AI) · UC19, UC49–UC51, UC10 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `WorkOrderFabricChecker` (`MarkersFor`, `NoMarkerProblem`, `WidthWarning`), `WarehouseMessages.FabricCheckTooNarrow` (đổi câu), `FabricCheckNoFittingMarkerLabel` (mới); `OrderMarkerService.GetAsync`, `OrderMarkerGroupDto` thêm `fabrics` (`MarkerGroupFabricDto`: mã, tên, màu, khổ vải). FE: `FabricCheckAlerts` (khung "Vải không đủ rộng để cắt" của DEV-ALL-103 giữ, nay liệt kê bìa bị bỏ), `orderMarkerColumns` (ô "Rộng (m)" viền vàng + biểu tượng + chú thích khi rộng hơn vải), `orderMarker.ts` (`narrowFabricsOf`, `tooWideWarning`), type `OrderMarkerGroup.fabrics`, `MESSAGES.orders.markers.tooWideForFabric`. Không đổi schema, API chỉ thêm field.
- **Tài liệu gốc ghi:** DEV-ALL-88: mỗi bài toán (mã hàng × nhóm bìa × vải) ghép mọi bìa đang dùng của nhóm cho ít mét nhất. DEV-ALL-103: bìa rộng hơn khổ vải chỉ cảnh báo, vẫn được chọn.
- **Code đang làm:**
  - Công thức mét không đổi (Σ số lớp × chiều dài bìa, ít mét nhất); khổ chỉ quyết định bìa nào dùng được. Với mỗi (nhóm bìa × vải), bìa có khổ > khổ vải bị bỏ khỏi danh sách đem ghép; ghép trên các bìa còn lại. Vải chưa có khổ thì dùng mọi bìa.
  - Có bìa bị bỏ mà vẫn ghép được: số mét / bìa nên dùng theo các bìa vừa khổ (có thể nhiều mét hơn), khung "Vải không đủ rộng để cắt" ghi "{vải}: khổ vải X m hẹp hơn bìa {mã (rộng Y m)} nên không dùng các bìa này khi ước…".
  - Không còn bìa vừa khổ đủ size: vải đó "Chưa tính được", lý do "bìa vừa khổ vải X m cho nhóm N (bìa … rộng hơn khổ vải, vải không đủ rộng để cắt)". Lệnh vẫn lưu được như mọi cảnh báo vải (DEV-ALL-88).
  - Tab Bìa cắt của đơn: API trả vải của từng nhóm ở các màu của đơn kèm khổ; khi khổ bìa nhập lớn hơn khổ của một vải trong nhóm, ô "Rộng (m)" chuyển trạng thái cảnh báo, rê chuột hiện "Rộng hơn khổ vải V01 (1,5 m): vải không đủ rộng để cắt bằng bìa này". Chỉ cảnh báo, vẫn lưu được (bìa có thể dùng cho màu khác của nhóm có vải rộng hơn).
- **Lý do:** người dùng chọn (12/11/2026): "1 sang cách B, 2 có cảnh báo" sau khi so hai cách (A chỉ cảnh báo, B loại bìa không vừa khổ).
- **Ảnh hưởng người khác:** Thái (lệnh cắt, cắt bù: số mét ước có thể tăng hoặc thành "chưa tính được" khi bìa không vừa khổ vải), Khiêm (tab Bìa cắt).
- **Cần sửa trong tài liệu:** Report-3 UC19 / UC49–UC51 (ghép bìa chỉ dùng bìa vừa khổ vải), UC10 / bìa của đơn (cảnh báo bìa rộng hơn vải); DEV-ALL-88 phần "ghép mọi bìa của nhóm".
- **Trạng thái:** Mở

### DEV-ALL-105 · Ước vải lệnh cắt tính trải nhiều bìa song song khi vải rộng gấp nhiều lần bìa

- **Ngày / Người / Task / PR:** 12/11/2026 · Claude (AI) · UC19, UC49–UC51 · cùng nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `MarkerOption`, `MarkerCandidate`, `MarkerUse` thêm `Across`; `MarkerProblem.Create` nhân tỉ lệ size với `Across`, `MarkerProblem.Plan` trả tỉ lệ của một bìa kèm `Across`; `WorkOrderFabricChecker.MarkersFor` tính `Across`; `FabricMarkerUseDto` thêm `across`. FE: `fabricPlan.markerUseLabel`, `LABELS.markerUseAcross`, type `FabricMarkerUse.across`. Không đổi schema, API chỉ thêm field.
- **Tài liệu gốc ghi:** DEV-ALL-88: bìa j có rⱼₛ sản phẩm size s trên 1 lớp; điều kiện Σⱼ rⱼₛ · xⱼ ≥ Nₛ (cắt lẻ: Σⱼ rⱼₛ · pₖ · xⱼ ≥ Mₖₛ), mục tiêu Σⱼ Dⱼ · xⱼ nhỏ nhất. Mỗi lớp trải một bìa.
- **Code đang làm:**
  - Với mỗi (nhóm bìa × vải) đã có khổ: kⱼ = ⌊khổ vải ÷ khổ bìa j⌋, **không trừ biên vải** (người dùng xác nhận xưởng không có biên). kⱼ = 0: bìa rộng hơn vải, bỏ (DEV-ALL-104). kⱼ = 1: như cũ. kⱼ ≥ 2: một lớp trải kⱼ bìa song song, hoặc cắt khổ vải thành kⱼ phần rồi trải (tốn vải như nhau).
  - Điều kiện đổi thành Σⱼ kⱼ · rⱼₛ · xⱼ ≥ Nₛ (cắt lẻ: Σⱼ kⱼ · rⱼₛ · pₖ · xⱼ ≥ Mₖₛ); **mục tiêu tổng mét Σⱼ Dⱼ · xⱼ giữ nguyên** (k bìa nằm cạnh nhau trên cùng một đoạn vải dài Dⱼ). Số dư tính theo sản phẩm thực cắt ra (đã nhân k). Vải chưa có khổ: k = 1.
  - Ví dụ: vải 3 m, bìa 1A dài 2,2 m rộng 1,4 m, 2 áo M / bìa, cần 30 áo M: k = 2, một lớp 4 áo → 8 lớp × 2,2 = 17,6 m (dư 2), trước đây 15 lớp, 33 m. Bìa hẹp trải song song có thể thành lựa chọn tốt hơn bìa rộng, bộ giải tự ghép (vd 1B × 7 lớp song song 2 + 1A × 1 lớp = 19,7 m).
  - Dòng bìa nên dùng ghi "1A (2M) × 2 bìa song song × 8 lớp" (tỉ lệ là của một bìa); k = 1 ghi như cũ.
- **Lý do:** người dùng (12/11/2026): khổ vải / khổ bìa không cố định nên vải có thể rộng gấp đôi bìa; xưởng có thể cắt đôi khổ vải hoặc trải 2 bìa; không có biên vải.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, cắt bù, xin / cấp vải theo số mét ước: số mét giảm khi vải rộng gấp nhiều lần bìa).
- **Cần sửa trong tài liệu:** Report-3 UC19 / UC49–UC51 (công thức ước vải thêm số bìa song song); DEV-ALL-88 (điều kiện của bài toán ghép bìa).
- **Trạng thái:** Mở

### DEV-ALL-106 · Phiếu lỗi: bỏ khiếu nại, tổ trưởng sửa / hủy trong 24 giờ, Quản đốc sửa / hủy theo ràng buộc

- **Ngày / Người / Task / PR:** 12/11/2026 · Claude (AI) · UC56, UC22 · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `DefectService` (thêm `UpdateAsync`, bỏ `ObjectAsync` / `ConfirmAsync`), `DefectRecordsController` (tổ trưởng + Quản đốc thêm `PUT {id}`, bỏ `POST manager/{id}/confirm`), `MyDefectsController` (bỏ `POST {id}/object`), bỏ `DefectAutoConfirmService` + `DefectAutoConfirmJob`, `DefectEditWindow` (24 giờ) thay `DefectObjectionWindow`, `RequestStatuses.Dead`, `DefectDto` bỏ `WorkerObjection` / `ObjectedAt`, `DefectQuery` bỏ `Objection`. FE: `DefectEditModal` (mới), `defectColumns`, `DefectBoard`, `MyDefectsPage`, `defectRules`. Không đổi schema: cột `WorkerObjection`, `ObjectedAt` và trạng thái `CONFIRMED` giữ để không mất dữ liệu cũ, ứng dụng không còn ghi.
- **Tài liệu gốc ghi:** Công nhân phản đối phiếu lỗi trong 48 giờ; Quản đốc chấp nhận (CONFIRMED) hoặc hủy; quá 48 giờ không phản đối thì tự CONFIRMED; tổ trưởng hủy được tới hết ngày làm việc kế tiếp (hạn sửa như sản lượng, GBR-09).
- **Code đang làm:**
  - Công nhân không khiếu nại; chỉ xem phiếu của mình (không thấy phiếu đã hủy). Job tự chốt 48 giờ bỏ. Phiếu cũ `CONFIRMED` vẫn tính còn hiệu lực và sửa / hủy được như phiếu đã ghi.
  - Tổ trưởng / tổ phó chỉ xem, sửa, hủy phiếu của tổ mình, trong 24 giờ kể từ `RecordedAt` (đúng 24 giờ vẫn được). Quản đốc / Admin xem mọi tổ, không giới hạn giờ.
  - Hủy bắt buộc lý do (mọi vai trò), ghi nhật ký và báo công nhân. Sửa (mới) đổi được ca, công đoạn, công nhân, loại, số lượng, lý do; không đổi ngày và dòng đơn (ghi sai thì hủy rồi ghi lại). Quản đốc sửa bắt buộc lý do. Đơn giá khóa giữ nguyên khi vẫn là phiếu trừ lương cùng công đoạn; đổi công đoạn hoặc từ Sửa lại sang Hủy / Nhập sai thì lấy lại đơn giá duyệt của ngày làm việc (MSG18 nếu chưa có). Công nhân cũ và mới được báo.
  - Ràng buộc chặn sửa / hủy (cả tổ trưởng và Quản đốc): kỳ lương đã khóa; đơn hàng đã đóng; đã có đơn cắt bù còn hiệu lực gắn với phiếu (trừ đơn Từ chối / Không hoàn thành / Đã hủy) — phải hủy đơn trước; phiếu Nhập sai sản lượng: hủy hoặc sửa làm công nhân được nhập lại vượt trần số được giao thì chặn, sửa tăng số trừ không vượt sản lượng đã nhập trong ngày.
- **Lý do:** yêu cầu của người dùng (12/11/2026); các ràng buộc của Quản đốc do AI đề xuất, người dùng cho phép đề xuất khi thiếu.
- **Ảnh hưởng người khác:** Kiều (luồng sản lượng / lương: phiếu lỗi sửa được nên số trừ lương tạm tính đổi theo), Thái (đơn cắt bù chặn sửa / hủy phiếu gốc).
- **Cần sửa trong tài liệu:** Report-3 UC56, UC22 (bỏ phản đối của công nhân, thêm sửa phiếu, hạn 24 giờ, ràng buộc của Quản đốc); `NX-MTD_Database.sql` / `_Mo_ta.md`: ghi chú `WorkerObjection`, `ObjectedAt`, `CONFIRMED` chỉ còn là dữ liệu cũ.
- **Trạng thái:** Mở

### DEV-ALL-107 · Kết thúc đơn: lệch theo từng công đoạn chỉ cảnh báo (không tự trừ lương); sửa tăng phiếu lỗi theo hàng trên chuyền

- **Ngày / Người / Task / PR:** 12/11/2026 · Claude (AI) · UC57–UC58, UC56 · nhánh `feature/ALL-ui-sync-grade-levels`
- **Ảnh hưởng tới:** BE: `EndOfOrderService` (bỏ tạo phiếu Scrap, bỏ `Distribute`, so MỌI công đoạn thay vì chỉ công đoạn cuối, thông báo tóm tắt, link riêng theo vai trò; constructor còn `uow, notifier, audit, settings`; `PreviewAsync(id, teamId?, ct)`), `EndOfOrderPreviewDto` (`Operations` → `Lines` → `Workers`, bỏ `FinalOperationName`, `Lines`, `Rows`), `TeamLeader/KpiTargetsController` thêm `GET {id}/finish-result` (chỉ xem tổ mình, tổ khác 404), `Messages.NotifyEndOfOrderMismatchTitle` (bỏ `KpiFinishNoFinalOperation`); `ProductionGuard.ComputeOnLineAsync` (chuyển từ `QcBatchService`), `DefectService.UpdateAsync` (`CheckIncreaseWithinOnLineAsync`), `Messages.DefectIncreaseOverOnLine`. FE: `MismatchDetail` (3 tầng + ô tìm), `MismatchDetailModal` (điều khiển bằng id), `FinishOrderModal`; notification: `NotificationModals`, `useOpenNotification`, `useNotificationModal`, chuông / toast / hộp thư mở chi tiết tại chỗ. Không đổi schema.
- **Tài liệu gốc ghi:** DEV-ALL-15: kết thúc đơn so sản lượng báo ở công đoạn cuối với QC đạt + hàng hủy, phần lệch ghi thành phiếu hàng hủy chia theo tỉ lệ sản lượng cho từng công nhân (trừ lương).
- **Code đang làm:**
  - Với mỗi công đoạn và mỗi dòng đơn: lệch = sản lượng tổ báo − QC đạt − hàng hủy (Scrap chưa hủy); > 0 là lệch (mỗi sản phẩm qua mỗi công đoạn đúng một lần nên một công đoạn không thể báo nhiều hơn QC đạt + hủy). Hàng Rework không tính. Báo thiếu (ít hơn QC đạt) chưa cảnh báo.
  - Không ghi phiếu, không trừ lương. Hệ thống không biết ai báo dư nên chỉ liệt kê mọi người đã báo công đoạn đó kèm sản lượng (nhiều nhất trước). Quản đốc / tổ trưởng xác minh rồi ghi phiếu lỗi cho đúng người.
  - Màn kết thúc đơn cảnh báo kèm bảng công đoạn → dòng đơn → công nhân (lệch nhiều nhất lên đầu, có ô tìm theo công đoạn / tên công nhân). Công đoạn không lệch không hiện.
  - Khi bấm kết thúc, Quản đốc và tổ trưởng nhận thông báo TÓM TẮT có độ dài bị chặn: tối đa 3 công đoạn lệch nhiều nhất, mỗi công đoạn tối đa 2 người báo nhiều nhất kèm sản lượng, còn lại "và N người khác" / "và N công đoạn khác" (cột Message tối đa 1000 ký tự, còn cắt an toàn). Bấm thông báo (ở chuông, toast hoặc hộp thư) mở NGAY TẠI CHỖ cửa sổ chi tiết chỉ xem, không chuyển trang: thông báo mang `RefTable = KpiMismatch`, `RefId = KpiTargetId`, không có `LinkUrl`; `NotificationDto` thêm `RefTable`, `RefId`; cửa sổ dựng ở thanh trên cùng (`NotificationModals`) qua điểm mở rộng `KpiMismatchModalSlot`. Quản đốc / Admin xem bằng `GET manager/kpi-targets/{id}/finish-preview`, tổ trưởng / tổ phó bằng `GET team-leader/kpi-targets/{id}/finish-result` (chỉ tổ mình, tổ khác 404). Chi tiết tính lại từ dữ liệu hiện tại mỗi lần mở (không lưu bản chụp) nên lệch đã xử lý bằng phiếu lỗi sẽ giảm đi; chỉ tiêu đã đóng vẫn xem được.
  - Link của thông báo "KPI không đạt" trước đây là `/kpi` (không có route): nay Quản đốc `/kpi/targets`, tổ trưởng `/`.
  - Sửa phiếu lỗi (DEV-ALL-106): tăng số lượng Scrap chỉ được tăng thêm tối đa bằng hàng đang trên chuyền (BTP tổ đã nhận − QC đạt − Scrap chưa hủy) của tổ ở dòng đơn; Rework tăng cũng bị kiểm cùng cách; đổi Rework sang Scrap cần đủ cả số lượng trên chuyền. Giảm hoặc giữ số lượng, và phiếu nhập sai sản lượng (có trần riêng), không bị kiểm. Ghi phiếu mới chưa kiểm hàng trên chuyền (không đổi so với trước). Vế "tăng trong ca" chưa có quy tắc rõ nên chưa làm.
- **Lý do:** yêu cầu của người dùng (12/11/2026): hệ thống không biết ai gây lệch nên không tự trừ lương; thông báo phải ngắn và không bị cắt khi nhiều công đoạn lệch; mỗi sản phẩm qua mỗi công đoạn một lần nên so được mọi công đoạn.
- **Ảnh hưởng người khác:** Kiều (lương: kết thúc đơn không còn sinh phiếu trừ lương), Thái / QA-QC (cùng cách tính hàng trên chuyền).
- **Cần sửa trong tài liệu:** Report-3 UC57–UC58 (kết thúc đơn: lệch theo công đoạn chỉ cảnh báo và thông báo tóm tắt), UC56 (giới hạn tăng số lượng khi sửa); DEV-ALL-15 phần "lệch ghi thành phiếu hàng hủy".
- **Trạng thái:** Mở

---

### DEV-ALL-108 · Trần ô nhập số: trần cố định tự về trần khi gõ, trần nghiệp vụ báo lỗi; cấp NVL và lệnh cắt chỉ cảnh báo

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) · ALL · —
- **Ảnh hưởng tới:** UC19 (lập lệnh cắt), UC40 (cấp NVL / BTP), các màn nhập số lượng (bàn giao BTP / thành phẩm, xuất hàng, trả NVL, nhận phiếu cấp, xác nhận giao việc, giao việc theo ngày, thiếu NVL / giao bù); API lookup dòng đơn (`GET .../lookups/orders/{orderId}/lines`) thêm `plannedQty`; bỏ mã lỗi `CUTTING_PLAN_EXCEEDS_ORDER`.
- **Tài liệu gốc ghi:** DEV-ALL-99: dòng cấp theo đơn xin không quá số lượng đơn xin (BE chặn). UC19 / code cũ: tổng kế hoạch cắt cả bộ của các lệnh thường ≤ số đặt của dòng đơn (BE chặn `CUTTING_PLAN_EXCEEDS_ORDER`). FE cũ: ô số tự cắt về trần nghiệp vụ (không báo gì); ô `InputNumber` thường chỉ về trần khi rời ô.
- **Code đang làm:**
  - Trần cố định (hằng số giới hạn của ô: 1.000.000 chiếc, 100.000.000 NVL, giới hạn thứ tự, khổ, km…): gõ / dán vượt thì ô thành đúng trần ngay lúc gõ. Các ô `InputNumber` có trần chuyển sang ô số dùng chung để có hành vi này.
  - Trần nghiệp vụ (số còn lại, số đã giao / đã cấp, khả dụng, số còn giao được…): ô không tự cắt số, báo "Không được vượt quá {trần}." dưới ô và không cho lưu. Giao việc theo ngày: ô của dòng nhóm điền cùng số cho mọi công đoạn trong nhóm, chỉ nâng lên số giao tối thiểu, không cắt về số tối đa; công đoạn vượt thì báo lỗi, dòng nhóm hiện số công đoạn vượt (kể cả khi nhóm đang đóng), nút Lưu bị khóa.
  - Ngoại lệ — chỉ cảnh báo, vẫn lưu: màn cấp NVL / BTP của Thủ kho (vượt khả dụng hoặc số trong đơn xin; BE vẫn chặn khi tồn kho không đủ) và màn tạo / sửa lệnh cắt (vượt số còn lên lệnh được). BE bỏ hai kiểm tra: số cấp vượt số trong đơn xin (vẫn chặn dòng không có trong đơn xin) và tổng kế hoạch vượt số đặt.
  - Màn lệnh cắt thêm cột "Còn lên lệnh được" = số đặt − kế hoạch cả bộ của các lệnh cắt thường chưa hủy (không tính lệnh cắt bù); sửa lệnh thì cộng trả lại số của chính lệnh đó.
- **Lý do:** yêu cầu của người dùng (13/11/2026): nhập vượt trần phải được báo lỗi thay vì âm thầm sửa số; ô chạm giới hạn phải tự về giới hạn ngay khi gõ; Thủ kho và Quản đốc cần lưu được khi thực tế vượt; người lập lệnh cần biết còn lên lệnh được bao nhiêu.
- **Ảnh hưởng người khác:** Thái (lệnh cắt có thể có tổng kế hoạch vượt số đặt), Kho (phiếu cấp có thể vượt đơn xin).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC19 (bỏ điều kiện tổng kế hoạch ≤ số đặt, thêm cảnh báo và cột còn lên lệnh được), UC40 (cấp vượt đơn xin chỉ cảnh báo)
  - [ ] DEV-ALL-99 phần "không quá số lượng đơn xin"
  - [ ] Mô tả chung form nhập số (trần cố định / trần nghiệp vụ)
- **Trạng thái:** Mở

### DEV-ALL-109 · Đơn xin NVL / BTP chỉ hoàn thành khi tổ nhận phiếu cấp

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) · ALL · —
- **Ảnh hưởng tới:** UC07 (đơn từ), UC40 (cấp NVL / BTP), bảng `Request` (`Status`, `ResultNote`, `CompletedAt`), `MaterialIssue` (`RequestId`). Không đổi DB, không đổi API.
- **Tài liệu gốc ghi:** TH-05 / code cũ: Thủ kho lập phiếu cấp theo đơn xin = đã xử lý đơn, đơn xin sang Hoàn thành ngay trong cùng giao dịch (phiếu cấp vẫn đang Chờ nhận và có thể bị tổ từ chối).
- **Code đang làm:**
  - Lập phiếu cấp theo đơn xin: đơn xin giữ `APPROVED` (Đã duyệt).
  - Tổ xác nhận nhận phiếu (`RECEIVED`): đơn xin sang `COMPLETED`, `ResultNote` = mã phiếu cấp. Nếu trong lúc phiếu chờ nhận người xử lý đã tự bấm Hoàn thành / Không hoàn thành đơn thì giữ nguyên quyết định đó, phiếu vẫn nhận bình thường.
  - Tổ từ chối phiếu (`REJECTED`): đơn xin vẫn Đã duyệt; thông báo cho Thủ kho lập phiếu thêm câu "Đơn xin … vẫn đang chờ cấp, vui lòng lập lại phiếu cấp".
  - Đơn xin đang có phiếu cấp Chờ nhận thì không lập thêm phiếu theo đơn đó (`WAREHOUSE_INVALID_REQUEST`, nêu mã phiếu đang chờ).
  - Các luồng tự hoàn thành khác đã rà, vốn đúng: đơn cắt bù hoàn thành khi kho xác nhận nhận đủ BTP của lệnh cắt bù (phiếu bàn giao `CONFIRMED`); đơn thiếu NVL hoàn thành khi các phiếu nhập bù đã xác nhận đủ số; "chốt không bù" là quyết định trực tiếp của Quản đốc.
- **Lý do:** yêu cầu của người dùng (13/11/2026): đơn tự hoàn thành ngay khi gắn phiếu trong khi phiếu chưa xong và có thể bị từ chối.
- **Ảnh hưởng người khác:** Thái (phiếu cấp), Thủ kho (đơn xin còn ở "Đơn cần xử lý" tới khi tổ nhận phiếu), tổ trưởng (thấy đơn của mình Đã duyệt tới khi nhận hàng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC40 (đơn xin hoàn thành khi tổ nhận phiếu, phiếu bị từ chối thì cấp lại), UC07 (sơ đồ trạng thái đơn Xin NVL / Xin BTP)
  - [ ] DEV-ALL-98 phần "Đã duyệt → Hoàn thành" của Xin NVL / Xin BTP
- **Trạng thái:** Mở

### DEV-ALL-110 · Đơn Xin NVL / Xin BTP: chọn hàng theo đơn hàng, trần là khả dụng trong kho

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) · ALL · —
- **Ảnh hưởng tới:** UC07 (đơn từ của tổ), UC40 (cấp NVL / BTP theo đơn xin), bảng `Request` (`OrderId`), `RequestLine` (`OrderLineId`). API mới: `GET common/lookups/requisition-materials?orderId=` (NVL kèm `availableQty`), `GET common/lookups/orders/{orderId}/requisition-pieces` (dòng đơn kèm số bộ khả dụng). `IStockService` thêm hai hàm đọc khả dụng theo lô. Không đổi DB.
- **Tài liệu gốc ghi:** DEV-ALL-77: Xin BTP gõ tên hàng tự do, số nguyên 1–1.000.000; Xin NVL chọn NVL trong danh mục, không có trần theo tồn kho; đơn hàng chỉ gắn khi xin theo lệnh cắt (DEV-ALL-92).
- **Code đang làm:**
  - Xin BTP (tổ may): bắt buộc chọn đơn hàng (chỉ đơn có dòng chia cho tổ); mỗi dòng chọn mã hàng – màu – size (cả bộ) của đơn, không còn gõ tên hàng. Phiếu cấp BTP chọn đơn xin này thì tự điền đúng dòng.
  - Xin NVL của tổ may: bắt buộc chọn đơn hàng; chỉ chọn NVL đã khai trong NVL của đơn (`OrderMaterial`), khớp phạm vi phiếu cấp không theo lệnh cắt (DEV-ALL-99). Tổ cắt giữ như cũ (lệnh cắt không bắt buộc).
  - Trần số lượng: mỗi dòng Xin NVL / Xin BTP (cả tổ cắt và tổ may) không vượt số khả dụng trong kho lúc gửi / sửa đơn (kho NVL: theo NVL; kho BTP: theo bộ của dòng đơn). Vượt thì báo lỗi dưới ô (FE) và BE chặn, nêu từng dòng vượt kèm số khả dụng. Đơn theo lệnh cắt còn kiểm trần của lệnh như DEV-ALL-92 (lấy trần nhỏ hơn).
  - Form: thêm ô Đơn hàng (đổi đơn thì hỏi trước rồi xóa dòng, sửa đơn thì khóa), bảng dòng có cột Khả dụng và Đơn vị; chưa chọn đơn thì ô chọn hàng bị khóa.
  - Đơn cũ đang chờ duyệt không có đơn hàng / dòng gõ tên hàng thì sửa sẽ bị báo lỗi; hủy và tạo lại.
- **Lý do:** yêu cầu của người dùng (13/11/2026): chỉnh đơn xin NVL / BTP của tổ may — chỉ NVL của đơn, form dễ dùng hơn, trần số lượng lấy theo kho cho cả tổ cắt và tổ may.
- **Ảnh hưởng người khác:** Thái (tổ cắt: đơn xin NVL bị giới hạn theo tồn kho), Thủ kho (đơn xin luôn trong số kho có), tổ trưởng tổ may.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC07 (form Xin NVL / Xin BTP, trần theo tồn kho), UC40 (đơn xin BTP gắn dòng đơn)
  - [ ] DEV-ALL-77 phần "Xin BTP gõ tên hàng"
- **Trạng thái:** Mở

### DEV-ALL-111 · Tổ may trả NVL thừa về kho

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) · ALL · —
- **Ảnh hưởng tới:** UC42 (trả vải thừa), `MaterialReturnService`, màn "Trả NVL thừa" (menu, tiêu đề, thông báo). Không đổi DB, không đổi API.
- **Tài liệu gốc ghi:** UC42 / TH-10: chỉ tổ cắt trả vải thừa; tổ may không trả phụ liệu.
- **Code đang làm:** Tổ trưởng / tổ phó của tổ may được lập phiếu trả NVL theo phiếu cấp NVL đã nhận của tổ (từ DEV-ALL-99 tổ may nhận cả chỉ, cúc…). Quy tắc giữ như tổ cắt: số trả ≤ số đã nhận − số đã trả (kể cả đang chờ), mỗi dòng một phiếu chờ, Thủ kho đếm và nhận vào kho NVL (lệch phải có lý do) hoặc từ chối. Tổ may không có bàn cắt nên số "đã cắt" là 0 và không có trần theo số đã cắt. Tổ khác loại (văn phòng) vẫn bị từ chối. Vẫn chỉ trả theo dòng của phiếu cấp đã nhận, chưa trả được NVL / BTP ngoài phiếu cấp.
- **Lý do:** yêu cầu của người dùng (13/11/2026): tổ may được trả NVL về kho.
- **Ảnh hưởng người khác:** Thái (phiếu trả), Thủ kho (nhận phiếu trả của cả tổ may).
- **Cần sửa trong tài liệu:** Report-3 UC42 (tác nhân và tên "trả vải thừa" thành "trả NVL thừa"), AI Context (luật trả vải).
- **Trạng thái:** Mở

### DEV-ALL-112 · Trả hàng về kho: tổ cắt theo lệnh cắt, tổ may NVL / BTP, thêm NVL phế phẩm

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) · ALL · —
- **Ảnh hưởng tới:** UC42 (trả vải thừa), UC24 (danh mục NVL), bảng `Material` (cột tính `MaterialType` thêm `SCRAP`, `Category` thêm `SCRAP_FABRIC` / `SCRAP_NEEDLE` / `SCRAP_OTHER`), `MaterialReturn` (thêm `ReturningTeamId`, `WarehouseType`, `OrderId`, `WorkOrderId`; `MaterialIssueId` cho NULL), `MaterialReturnLine` (thêm `MaterialId`, `OrderLineId`; `MaterialIssueLineId` cho NULL; unique theo từng loại). Patch `SQL/patches/2026-11-13_material_return_scrap.sql` (chạy lại được; phiếu cũ được điền cột mới); `SQL/NX-MTD_Database.sql` đã cập nhật (kèm seed NVL phế phẩm PP-0001..3). API: `GET team-leader/material-returns/returnable?warehouseType=&workOrderId=&orderId=` (đổi), `POST team-leader/material-returns` (đổi body), `GET common/lookups/scrap-materials` (mới); phiếu trả trả về `teamId`, `teamName`, `warehouseType`, `workOrderCode` thay `cuttingTeam*`, `issueCode`.
- **Tài liệu gốc ghi:** UC42 / TH-10 và DEV-ALL-111: trả vải / NVL theo phiếu cấp gốc đã nhận; mỗi dòng một phiếu chờ; chỉ trả NVL, không có BTP; không có NVL phế phẩm.
- **Code đang làm:**
  - **Tổ cắt:** trả NVL theo lệnh cắt của tổ (bắt buộc chọn lệnh khi trả NVL không phải phế phẩm). Trần mỗi vải = đã nhận theo lệnh − số mét đã cắt của lệnh (nếu mọi bàn đã nhập số mét) − đã trả / đang chờ trả của lệnh. Phiếu cấp không theo lệnh cắt (DEV-ALL-99) thì tổ cắt không trả lại theo đường này được.
  - **Tổ may trả NVL:** không theo đơn, không theo phiếu cấp. Trần mỗi NVL = tổng đã nhận ở mọi phiếu cấp đã nhận − đã trả / đang chờ trả. NVL không phải vải chỉ trả số nguyên.
  - **Tổ may trả BTP:** bắt buộc chọn đơn hàng; mỗi dòng là mã hàng – màu – size của đơn (cả bộ). Trần = BTP đã nhận (phiếu cấp BTP đã nhận) − Σ `QcBatch.FinishedQty` của tổ ở dòng đó − đã trả / đang chờ trả. Thủ kho xác nhận thì cộng vào kho BTP (khóa `SemiFinished(dòng đơn, không chi tiết)`). Tổ cắt không trả BTP.
  - **NVL phế phẩm:** loại NVL mới `SCRAP` trong danh mục (mã PP-, đơn vị tự chọn, không khổ). Cả tổ cắt và tổ may chọn thêm khi trả NVL, không cần đã nhận, không trần; đơn vị `kg` nhập được tối đa 3 số lẻ, đơn vị khác (cái…) là số nguyên. Cộng vào kho NVL khi Thủ kho nhận. Phế phẩm không có trong ô chọn NVL của đơn xin, phiếu cấp, NVL của đơn hàng (BE từ chối ở đơn xin và phiếu cấp).
  - Bỏ quy tắc "mỗi dòng chỉ một phiếu chờ": số đang chờ đã tính vào số đã trả nên không trả vượt được. Thủ kho đếm / từ chối giữ như cũ. Đóng lệnh cắt vẫn bị chặn khi còn phiếu trả chờ của lệnh đó.
  - Màn "Trả hàng về kho" (đổi tên từ "Trả vải thừa"): tổ may chọn NVL / BTP; tổ cắt chọn lệnh cắt; bảng hàng còn trả được kèm số đã nhận, đã cắt / QC đạt, đã trả, còn trả được; mục "NVL phế phẩm trả thêm" cho cả hai tổ.
- **Lý do:** yêu cầu của người dùng (13/11/2026): tổ cắt trả NVL theo lệnh cắt, tổ may trả NVL không theo đơn và BTP theo đơn – mã – màu – size; thêm NVL phế phẩm (vải theo kg, kim theo cái…) để hai tổ trả về kho. Trần trả NVL tổ may và BTP do người dùng chốt.
- **Ảnh hưởng người khác:** Thái (cắt: trả vải theo lệnh, đóng lệnh), Thủ kho (nhận cả BTP và phế phẩm), tổ trưởng tổ cắt / tổ may. **Chạy patch cùng lúc với bản code mới, rồi khởi động lại API.**
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC42 (tên "trả hàng về kho", tác nhân tổ may, BTP, phế phẩm, cách tính trần), UC24 (loại NVL phế phẩm)
  - [ ] AI Context 6.3 / luật trả vải; ERD / `_Mo_ta` (`MaterialReturn`, `MaterialReturnLine`, `CK_Material_Category`)
  - [ ] DEV-ALL-111 phần "chỉ trả theo phiếu cấp gốc"
- **Trạng thái:** Mở

### DEV-ALL-113 · Số lần giao NVL = số ngày giao, bỏ khoảng "từ ngày – đến ngày"

- **Ngày / Người / Task / PR:** 13/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** đơn mua (tạo, đặt hàng), lịch khách giao NVL của đơn hàng, giao bù đơn thiếu NVL; bảng `PurchaseOrder`, `CustomerOrder`, `Request`, bảng mới `DeliveryScheduleDate`
- **Tài liệu gốc ghi:** DEV-ALL-94 / DEV-ALL-95: giao từ 2 lần trở lên thì nhập khoảng ngày (ngày từ – ngày đến).
- **Code đang làm:** giao N lần thì nhập đúng N ngày (mỗi lần một ngày, ngày sau không trước ngày trước, mỗi ngày kiểm như ngày dự kiến giao). API nhận `expectedDeliveryDates` (lịch khách giao: `deliveryDates`) thay cho cặp ngày từ / đến. Ngày lưu ở bảng `DeliveryScheduleDate` (PurchaseOrderId / OrderId / RequestId — đúng một cột có giá trị và có khoá ngoại —, SeqNo, DeliveryDate; xoá đơn thì xoá theo); các cột ngày đầu / ngày cuối cũ vẫn được ghi (ngày đầu; ngày cuối khi giao từ 2 lần) để màn báo chậm và ràng buộc cũ không đổi. Dữ liệu cũ được điền N ngày chia đều từ ngày đầu tới ngày cuối.
- **Lý do:** UI tự tính khoảng ngày nên dễ lệch so với số lần giao thực tế; người dùng yêu cầu nhập từng ngày.
- **Ảnh hưởng người khác:** Thủ kho (màn NVL chờ nhận, đơn mua), Quản đốc (đặt hàng, giao bù, lịch khách giao). Migrate: `SQL/patches/2026-11-13_delivery_schedule_date.sql`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC lập đơn mua, UC lịch khách giao NVL, UC chọn giao bù (ô ngày giao từng lần)
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: bảng `DeliveryScheduleDate`
  - [ ] DEV-ALL-94, DEV-ALL-95 (phần khoảng ngày giao)
- **Trạng thái:** Mở

### DEV-ALL-114 · Tự sửa ngày sinh và số điện thoại ở "Hồ sơ của tôi"

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · UC04 · chưa có PR
- **Ảnh hưởng tới:** `PUT common/profile` (`UpdateProfileDto`: `DateOfBirth`, `Phone`), `ProfileService.UpdateAsync`, màn Hồ sơ của tôi ở FE (nút Sửa + `ProfileEditModal`); không đổi schema
- **Tài liệu gốc ghi:** UC04: hồ sơ cá nhân chỉ đọc.
- **Code đang làm:** mọi vai trò tự cập nhật ngày sinh và số điện thoại của chính mình; để trống thì xóa giá trị. Ngày sinh phải trước hôm nay; số điện thoại theo `PhoneRule` (10 số bắt đầu bằng 0, hoặc +84 kèm 9 số), cùng quy tắc với form nhân viên ở UC16. Ghi `AuditLog` (`Employee`, Update) với giá trị cũ / mới. Họ tên, giới tính, tổ, vai trò, kiểu lương, mã chấm công vẫn chỉ Admin / Quản đốc sửa; sửa hồ sơ không làm đổi `SecurityStamp` nên không đẩy các phiên đăng nhập khác ra.
  - Đổi mật khẩu (UC03) nằm trong cùng hộp thoại Sửa, không còn card riêng ở màn hồ sơ. Để trống ba ô mật khẩu là không đổi; nhập một ô thì phải nhập đủ ba. Bấm Lưu: nếu có đổi mật khẩu thì gọi `POST common/profile/change-password` trước (sai mật khẩu hiện tại thì chưa lưu gì), rồi mới gọi `PUT common/profile` nếu ngày sinh / số điện thoại có đổi. Đổi mật khẩu vẫn đẩy các phiên khác ra như cũ (MSG08). Menu người dùng ở góc trên phải bỏ mục "Đổi mật khẩu" (chỉ còn "Hồ sơ của tôi" và "Đăng xuất"); muốn đổi mật khẩu thì vào Hồ sơ của tôi → Sửa. Màn bắt buộc đổi mật khẩu tạm (`ForceChangePasswordPage`) giữ nguyên.
- **Lý do:** tài khoản tạo từ RJ hoặc Admin thường chưa có hai trường này nên màn hồ sơ hiện "—" mà người dùng không tự bổ sung được.
- **Ảnh hưởng người khác:** không; Admin / Quản đốc vẫn sửa được hai trường này ở UC16.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC04 (thêm luồng tự sửa ngày sinh, số điện thoại); Tổng hợp Use Case
### DEV-ALL-115 · Nhập Excel định mức mã hàng và bìa cắt (một file 4 bảng)

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC10 (định mức mã hàng), bìa của đơn (DEV-ALL-85, DEV-ALL-89); màn Mã hàng → Định mức, màn Đơn hàng → tab Bìa cắt; `ProductSpecService`, `OrderMarkerService`, `SpecImportService` (mới), `ClosedXmlSpecWorkbookParser` (mới); lookup đơn `common/order-lookups/orders` thêm lọc `productId`. Không đổi schema.
- **Tài liệu gốc ghi:** Report-3 UC10 và các DEV trước: thành phần, định mức NVL, nhóm bìa và bìa của đơn chỉ nhập tay trên form.
- **Code đang làm:**
  - Nút "Nhập từ Excel" ở form Định mức (Admin) và ở tab Bìa cắt của đơn (Admin, Quản đốc) mở cùng một hộp thoại. Một file mẫu (`fe/public/templates/Mau_Nhap_Dinh_Muc.xlsx`) gồm 4 bảng: Thành phần (tên, loại PANEL/TRIM, số chi tiết / áo), Định mức NVL (màu áo, chi tiết, **mã NVL**, ghi chú), Nhóm bìa (số nhóm, chi tiết trên nhóm, màu dùng nhóm; nhiều giá trị cách nhau dấu ;), Bìa của đơn (nhóm, mã bìa, dài, khổ, trạng thái, mỗi cột size là số áo trên một lớp). Bảng nhận theo **tên cột**, không theo tên sheet; thiếu bảng nào thì bỏ qua.
  - **Chỉ gộp**: dòng trong file thêm mới hoặc ghi đè dòng cùng khóa, dữ liệu không có trong file giữ nguyên. Khóa: thành phần = tên chi tiết; định mức = màu + chi tiết (thay cả bộ NVL của cặp đó); nhóm bìa = số nhóm (thay chi tiết và màu của nhóm); bìa của đơn = nhóm + mã bìa (giữ Id bìa cũ).
  - Màu áo phải là màu đã có trong đơn hàng của mã hàng (không tạo màu mới); mã NVL phải có trong danh mục NVL đang dùng; nhóm bìa chỉ nhận chi tiết PANEL; size không có trong đơn bị bỏ qua (có ghi chú); dòng bìa của mã hàng khác bị bỏ qua.
  - **Xem trước** kiểm từng dòng (Thêm mới / Cập nhật / Không đổi / Lỗi kèm lý do, số dòng hợp lệ / lỗi / trùng theo MSG24) và chạy **mọi kiểm tra của nút Lưu** trên bản đã gộp (`ProductSpecService.CheckAsync`, validator của DTO; bìa: `OrderMarkerService.CheckAsync`). Còn lỗi chéo thì không nhập được.
  - **Nhập** lập lại bản gộp từ file (không tin dữ liệu màn hình gửi) rồi ghi định mức và bìa trong **một giao dịch** (`ProductSpecService.WriteAsync` → `OrderMarkerService.CheckAsync` + `WriteAsync`); lỗi thì không ghi gì. Nhật ký giống khi lưu tay. `SaveAsync` của hai service được tách thành `CheckAsync` + `WriteAsync` (hành vi không đổi) vì `UnitOfWork` không lồng giao dịch.
  - Ở màn Mã hàng chọn đơn đang chạy có mã hàng để nhập kèm bìa của đơn (bỏ trống = chỉ định mức); ở màn Đơn hàng chọn mã hàng của đơn.
  - API: `POST admin/products/{id}/import/preview|import?orderId=`, `POST manager/order-markers/{orderId}/products/{productId}/import/preview|import` (multipart: file). Mã lỗi mới `SPEC_IMPORT_INVALID`.
- **Lý do:** yêu cầu của người dùng (17/11/2026), thiết kế đã duyệt: một hộp thoại đọc đủ 4 bảng, có ở cả màn Mã hàng và màn Đơn hàng, chỉ gộp, xem trước đủ kiểm tra rồi lưu luôn.
- **Ảnh hưởng người khác:** Khiêm (mã hàng / định mức), Thái (bìa, lệnh cắt ước vải theo bìa).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10: thêm luồng nhập Excel định mức + mẫu file
  - [ ] Mô tả màn Bìa cắt của đơn (DEV-ALL-85): nhập Excel
- **Trạng thái:** Mở

### DEV-ALL-116 · Nhập công đoạn từ Excel ghi thêm nhóm công đoạn, chi tiết và công đoạn cuối

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC25, `ClosedXmlOperationParser`, `OperationService.PreviewImportAsync / ImportAsync`, bảng `OperationGroup`, `OperationComponent` (không đổi schema)
- **Tài liệu gốc ghi:** DEV-KI-01-2 / ghi chú ở mục công đoạn: nhập Excel không đổi nhóm công đoạn và chi tiết của công đoạn (chỉ sửa tay).
- **Code đang làm:** file quy trình công nghệ có thêm 3 cột **tùy chọn**: NHÓM CÔNG ĐOẠN (chưa có thì tạo, một lần nhập dùng chung), CHI TIẾT (tên chi tiết PANEL của mã hàng, cách nhau dấu ;; ô trống = bỏ hết chi tiết), CUỐI (đánh x; hơn một dòng có x thì các dòng đó lỗi; màn hình chọn sẵn công đoạn cuối theo cột này khi mã hàng chưa có công đoạn cuối). Có cột thì so khác biệt cả nhóm và chi tiết (dòng chỉ đổi nhóm / chi tiết là Cập nhật, có ghi chú "Nhóm: A → B", "Chi tiết: … → …"); không có cột thì giữ nguyên như trước, nên file công nghệ cũ vẫn nhập y như cũ. Chi tiết lạ hoặc là phụ liệu (TRIM) thì dòng lỗi.
- **Lý do:** yêu cầu của người dùng ("phân công đoạn" = nhóm công đoạn).
- **Ảnh hưởng người khác:** Kiều (công đoạn, nhóm công đoạn).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25: cột đọc khi nhập công đoạn từ Excel
  - [ ] DEV-KI-01-2 (danh sách cột đọc), ghi chú "nhập Excel không đổi nhóm / chi tiết"
- **Trạng thái:** Mở

### DEV-ALL-117 · Đổi quyền: Kế toán chỉ xem định mức; Quản đốc nhập định mức qua Excel; Admin chỉ xem công đoạn

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC10, UC25, UC26; `Accountant/ProductsController` (bỏ `PUT {id}/spec`), `Admin/OperationsController` và `Admin/OperationGroupsController` (chỉ còn `GET`), `Manager/OrderMarkersController` (thêm nhập Excel); FE `ProductsPage` (định mức chỉ xem với Kế toán), `OperationsPage` (Admin chỉ xem: không thêm / sửa / ngừng / dùng lại / nhóm / nhập Excel / tích dòng).
- **Tài liệu gốc ghi:** DEV-ALL-16, DEV-ALL-42, DEV-ALL-61: Kế toán cùng Admin sửa định mức, nhóm bìa, thêm NVL mới từ màn định mức. DEV-ALL-50: Admin quản lý công đoạn như Kế toán (thêm, sửa, ngừng, dùng lại, nhập Excel không đọc đơn giá, quản lý nhóm).
- **Code đang làm:**
  - **Định mức:** Admin sửa tay và nhập Excel; Quản đốc nhập Excel (định mức + bìa của đơn) từ tab Bìa cắt của đơn, không có form sửa tay định mức; Kế toán chỉ xem (form định mức ở chế độ chỉ xem, không Lưu, không thêm NVL mới).
  - **Bìa của đơn:** Admin và Quản đốc như cũ.
  - **Công đoạn:** Kế toán thêm, sửa, ngừng, dùng lại, quản lý nhóm, nhập Excel và đặt đơn giá; Admin chỉ xem danh sách công đoạn và duyệt đơn giá ở màn Duyệt đơn giá công đoạn (`Admin/PieceRatesController` giữ nguyên).
- **Lý do:** người dùng chốt phân quyền 17/11/2026.
- **Ảnh hưởng người khác:** Khiêm (mã hàng), Kiều (công đoạn), Minh (Kế toán).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10, UC25, UC26: tác nhân
  - [ ] DEV-ALL-16, DEV-ALL-42, DEV-ALL-50, DEV-ALL-61: ghi bị thay bởi DEV-ALL-117 phần quyền
- **Trạng thái:** Mở

### DEV-ALL-118 · Nhập dòng hàng của đơn từ Excel (ma trận màu × size)

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC09 (tạo / sửa đơn hàng); FE `OrderForm`; BE `OrderImportService`, `ClosedXmlOrderLinesParser` (mới), `POST admin/customer-orders/import/preview`. Không đổi schema.
- **Tài liệu gốc ghi:** Report-3 UC09: dòng hàng của đơn nhập tay trên form.
- **Code đang làm:** form tạo / sửa đơn (Admin, khi đơn còn Mới; đơn đã khóa dòng hàng thì không có nút) có nút "Nhập từ Excel". File có bảng Mã hàng, Màu, Đơn giá CMT và mỗi size một cột (ô là số lượng, trống / 0 = không đặt); sheet "Đơn hàng" trong file mẫu `Mau_Nhap_Dinh_Muc.xlsx`. Xem trước ở máy chủ, không ghi gì: mã hàng phải có và đang sản xuất, số lượng nguyên dương ≤ 1.000.000, đơn giá 0–100.000.000 (2 số lẻ), mỗi mã hàng một đơn giá, không trùng mã hàng + màu; màu mới được phép. Áp dụng thì các dòng hợp lệ được gộp vào form (mã hàng đã có: ghi đè số lượng các size trong file của màu trùng, giữ size khác, màu mới thêm dòng, đơn giá lấy theo file; mã hàng chưa có: thêm khối), người dùng bấm Lưu như tạo tay nên mọi kiểm tra khi lưu đơn giữ nguyên. Mã lỗi mới `ORDER_IMPORT_INVALID`.
- **Lý do:** yêu cầu của người dùng (17/11/2026), đã duyệt 7 điểm thiết kế.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC09: luồng nhập dòng hàng từ Excel + mẫu file
- **Trạng thái:** Mở

### DEV-ALL-119 · Nhập NVL của đơn từ Excel; tách số đã nhập theo nguồn

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC09 (NVL của đơn), DEV-ALL-60; `OrderMaterialService` (+ `OrderMaterialService.Import.cs`), `ClosedXmlOrderMaterialParser` (mới), `Admin/OrderMaterialsController`, `Manager/OrderMaterialsController`; FE tab NVL của đơn. Không đổi schema.
- **Tài liệu gốc ghi:** UC09 / DEV-ALL-60: NVL của đơn nhập tay (từng NVL hoặc theo mã hàng); cột Đã nhập gộp mọi phiếu nhập.
- **Code đang làm:**
  - Nút "Nhập từ Excel" ở tab NVL của đơn (Admin, Quản đốc; ẩn khi đơn đã đóng). File có bảng Mã NVL, Số cần, Khách cấp (tùy chọn), Ghi chú (tùy chọn); sheet "NVL của đơn" trong `Mau_Nhap_Dinh_Muc.xlsx`. Phải mua vẫn là cột tính `PurchaseQty` = max(Số cần − Khách cấp, 0).
  - Gộp theo NVL: NVL đã có trong đơn được cập nhật Số cần / Khách cấp / Ghi chú theo file, NVL chưa có được thêm, NVL không có trong file giữ nguyên. Mỗi dòng qua đúng kiểm tra của thêm / sửa tay (NVL đang dùng, trùng, CustomerDeliveryFull, validator số). Xem trước: Mới / Cập nhật / Không đổi / Lỗi + MSG24; Nhập lưu các dòng hợp lệ có thay đổi bằng một lần SaveChanges. API `POST {admin|manager}/order-materials/import/preview|import?orderId=`, mã lỗi `ORDER_MATERIAL_IMPORT_INVALID`.
  - Bảng NVL của đơn: cột Đã nhập tách thành **Khách đã giao** (phiếu nhập không gắn đơn mua, như `vw_OrderMaterialDelivery`) và **Đã mua về** (phiếu nhập theo đơn mua), thêm **Còn thiếu** = max(Số cần − tổng đã nhập, 0). `OrderMaterialDto` thêm `CustomerReceivedQty`, `PurchasedReceivedQty`, `ShortQty` (`ReceivedQty` giữ nguyên).
- **Lý do:** yêu cầu của người dùng (18/11/2026).
- **Ảnh hưởng người khác:** Thái (NVL của đơn, phiếu nhập).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC09 phần NVL: nhập Excel, cột Khách đã giao / Đã mua về / Còn thiếu
- **Trạng thái:** Mở

### DEV-ALL-120 · Tạo mã hàng hàng loạt từ Excel

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-spec-excel-import`, chưa có PR
- **Ảnh hưởng tới:** UC10 (mã hàng); `ProductImportService`, `ClosedXmlProductParser` (mới), `Admin/ProductsController` (`POST import-products/preview`, `POST import-products`); FE màn Mã hàng. Không đổi schema.
- **Tài liệu gốc ghi:** UC10: Admin thêm từng mã hàng qua form.
- **Code đang làm:** nút "Nhập từ Excel" cạnh "Thêm mới" (Admin). File có bảng Mã hàng, Tên mã hàng, Mô tả (sheet "Mã hàng" trong `Mau_Nhap_Dinh_Muc.xlsx`). Mỗi dòng kiểm như form (`SaveProductDtoValidator`); trùng mã trong file là lỗi; mã đã có trong hệ thống được **bỏ qua** (không sửa tên / mô tả). Xem trước Mới / Đã có / Lỗi; Tạo mã hàng thì tạo các mã mới trong một giao dịch, trạng thái Đang sản xuất, mỗi mã một dòng nhật ký Insert. Không nhập ảnh, không nhập định mức (định mức cần màu từ đơn hàng). Mã mới chọn được ngay ở form đơn hàng. Mã lỗi `PRODUCT_IMPORT_INVALID`.
- **Lý do:** yêu cầu của người dùng (18/11/2026).
- **Ảnh hưởng người khác:** Khiêm (mã hàng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10: tạo mã hàng từ Excel
- **Trạng thái:** Mở

### DEV-ALL-121 · Nhập Excel từng bảng ngay trong form mã hàng

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC10 (mã hàng), UC09 (NVL của đơn); `SpecImportService`, `SpecImportParts` (mới), `Admin/ProductsController` (`import/preview`, `import` nhận thêm `?parts=`); FE `ProductFormModal`, `ProductExcelImports` (mới), `utils/productExcelImports`. Không đổi schema.
- **Tài liệu gốc ghi:** UC10: form mã hàng chỉ có mã, tên, mô tả, ảnh; định mức nhập ở hộp thoại Định mức.
- **Code đang làm:** form Thêm mới / Sửa mã hàng ở màn Mã hàng (Admin) có mục "Nhập từ Excel": chọn file riêng cho Thành phần, Định mức NVL, Nhóm bìa, Bìa cắt, NVL của đơn và chọn đơn (đơn đang chạy có mã hàng này; mã hàng mới chưa có đơn nên ô chọn đơn bị khóa). Bấm Lưu thì lưu mã hàng trước, rồi nhập lần lượt theo thứ tự trên; mỗi mục là một lần xem trước + nhập riêng (dòng lỗi bỏ qua, mục lỗi không chặn mục sau), xong hiện hộp thoại kết quả từng mục kèm tối đa 5 dòng lỗi. API nhập định mức nhận `parts` (components, norms, groups, markers, cách nhau dấu phẩy): chỉ lấy các bảng đó trong file, bảng khác coi như không có; file thiếu bảng được chọn thì báo lỗi. Mã hàng mới chưa có màu (màu tạo khi lập đơn) nên Định mức NVL, Nhóm bìa của mã mới sẽ báo lỗi màu; Mã hàng mới ở màn Mã hàng chưa thuộc đơn nào nên form chỉ hiện ghi chú cho Bìa cắt, NVL của đơn. Form tạo nhanh mã hàng trong màn tạo / sửa đơn hiện đủ 5 mục: Lưu ở form chỉ lưu mã hàng và giữ file; bấm Lưu đơn thành công thì nhập các file vào chính đơn vừa lưu (định mức, nhóm bìa có màu từ đơn; bìa cắt, NVL của đơn theo đơn đó), chạy nền sau khi chuyển sang chi tiết đơn rồi hiện kết quả. Mã hàng bị bỏ khỏi đơn trước khi lưu thì không nhập. Hộp "Nhập dòng hàng từ Excel" của form đơn: dòng có mã hàng chưa có thì hiện nút "Tạo mã hàng X", mở form Thêm mới điền sẵn từ sheet Mã hàng và gán sẵn chính file đó cho 5 mục (nhập sau khi Lưu đơn); Lưu mã hàng xong hộp tự kiểm lại file. Nút "Tải lên 1 file" đọc sheet Mã hàng (qua API xem trước nhập mã hàng, không ghi) để điền Mã hàng, Tên, Mô tả vào form (Thêm mới: cả ba; Sửa: tên, mô tả khi mã trùng), và gán file cho mọi mục; mục thiếu bảng (mã lỗi `IMPORT_TABLE_MISSING`) hoặc chưa chọn đơn thì bỏ qua. Nhập Excel nhóm bìa (mọi nơi nhập định mức): màu chưa có ở mã hàng thì bỏ qua màu đó kèm ghi chú thay vì lỗi cả dòng (chỉ lỗi khi không còn màu nào), giống định mức NVL bỏ qua dòng màu lạ.
- **Lý do:** yêu cầu của người dùng (18/11/2026), chọn cách "chọn file ngay khi Thêm mới, lưu xong nhập lần lượt".
- **Ảnh hưởng người khác:** Khiêm (mã hàng, định mức), người làm NVL của đơn.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10: nhập Excel từng bảng trong form mã hàng
- **Trạng thái:** Mở

### DEV-ALL-122 · Popup kiểm tra file Excel nhiều sheet trước khi lưu mã hàng

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; `ExcelBundleService` (mới), `SpecImportService` (overload nhận `SpecWorkbookDto`, `CheckAsync`), `ProductImportService`, `OrderMaterialService` (overload nhận dòng JSON); API Admin `products/excel/parse`, `products/excel/check`, `products/{id}/import/preview-data`, `products/{id}/import-data`, `order-materials/import/preview-data`, `order-materials/import-data`; FE `ExcelReviewModal`, `ExcelReviewStatusCell`, `excelReviewColumns`, `useExcelReview`, `ProductExcelImports`, `ProductFormModal`, `OrderImportModal`. Không đổi schema.
- **Tài liệu gốc ghi:** không có (nhập Excel định mức là DEV-ALL-115/121).
- **Code đang làm:** chọn file (chung nhiều sheet hoặc riêng một mục) ở form mã hàng thì máy chủ đọc mọi bảng thành JSON (không ghi gì) và mở popup "Kiểm tra dữ liệu từ Excel": mỗi sheet một tab (Mã hàng, Thành phần, Định mức NVL, Nhóm bìa, Bìa cắt, NVL của đơn), sửa trực tiếp trong ô, thêm / xóa dòng, lọc "Chỉ hiện dòng lỗi". Sau mỗi lần sửa (chờ 0,5 giây) máy chủ kiểm lại bằng đúng logic xem trước: Hợp lệ / Lỗi (nền đỏ, kèm lý do) / Chờ kiểm (màu chưa có ở mã hàng hoặc chưa có đơn — kiểm khi Lưu đơn) / Đã có (mã hàng). Mã hàng chưa tạo thì coi tạm các màu trong file là có để kiểm phần còn lại (chi tiết, NVL, trùng dòng, PANEL). Xác nhận: điền Mã / Tên / Mô tả vào form và giữ bản đã sửa; Hủy: bỏ. Chỉ khi bấm Lưu mã hàng (hoặc Lưu đơn ở form đơn) mới ghi, bằng các API "-data" nhận JSON đã sửa; dòng còn lỗi bị bỏ qua như trước. Hộp "Nhập dòng hàng" của form đơn: nút "Tạo mã hàng X" đọc file thành dữ liệu và mở form kèm popup ngay. Sheet Dòng hàng vẫn xem và áp dụng ở hộp "Nhập dòng hàng" (không sửa trong popup này).
- **Lý do:** yêu cầu của người dùng (18/11/2026): admin xem lại, sửa và xác nhận trước khi lưu; hệ thống chỉ ra dòng lỗi.
- **Ảnh hưởng người khác:** Khiêm (mã hàng, định mức), người làm NVL của đơn.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10: popup kiểm tra dữ liệu Excel trước khi lưu
- **Trạng thái:** Mở

### DEV-ALL-123 · NVL chưa có trong danh mục khi nhập Excel: cảnh báo và hỏi thêm vào danh mục

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, danh mục NVL; `SpecImportService.CheckAsync`, `ExcelBundleService` (thêm `MissingMaterials` vào kết quả kiểm), `SpecImportBuilder.ActionNewMaterial`; FE `ExcelReviewModal`, `MissingMaterialsPanel` (mới), `useExcelReview`, `productExcelImports` (tạo NVL trước khi nhập). Không đổi schema.
- **Tài liệu gốc ghi:** định mức / NVL của đơn chỉ chọn NVL đã có trong danh mục.
- **Code đang làm:** ở popup kiểm tra Excel (DEV-ALL-122), dòng định mức NVL hoặc NVL của đơn dùng mã NVL chưa có (hoặc đã ngừng dùng) không còn là lỗi mà là cảnh báo "NVL chưa có" (nền vàng); máy chủ coi tạm NVL đó là có để kiểm phần còn lại. Đầu popup có khung "N NVL chưa có trong danh mục kho" để điền thông tin NVL mới, gợi ý sẵn: mã dùng cho chi tiết PANEL → Vải, Vải chính, màu = màu áo đầu tiên dùng mã, khổ 1,5 m; còn lại → Phụ liệu, Khác, cái; Tên để trống (bắt buộc). Bấm Xác nhận thì hỏi "Thêm NVL vào danh mục?": Thêm vào danh mục (phải điền đủ Tên, khổ với vải) → khi Lưu mã hàng / Lưu đơn, tạo các NVL này (API Admin tạo NVL, giữ đúng mã trong file) rồi mới nhập; Không thêm → vẫn lưu được, các dòng dùng NVL đó bị bỏ qua khi lưu. Sheet NVL của đơn đọc thêm cột tùy chọn "Tên NVL", "Đơn vị" (hiện ở popup, sửa được) làm tên / đơn vị gợi ý của NVL mới; NVL đã có vẫn lấy theo danh mục. Hộp hỏi thêm NVL có nút X: đóng hộp, quay lại popup, chưa chọn gì. Hộp kết quả sau khi lưu có mục "NVL mới vào danh mục" (NVL tạo lỗi, vd mã vừa có người tạo, báo riêng, không chặn phần còn lại).
- **Lý do:** yêu cầu của người dùng (18/11/2026).
- **Ảnh hưởng người khác:** Thái (kho, danh mục NVL), Khiêm (mã hàng, định mức).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10 / danh mục NVL: thêm NVL từ file Excel định mức
- **Trạng thái:** Mở

### DEV-ALL-124 · Thêm mới mã hàng bắt buộc có dữ liệu Excel

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC10; FE `ProductFormModal`, `ProductExcelImports`, `utils/productExcelImports` (`requiredKindsFor`, `missingKinds`). Không đổi backend, schema.
- **Tài liệu gốc ghi:** Thêm mới mã hàng chỉ cần Mã hàng, Tên mã hàng.
- **Code đang làm:** khi Thêm mới mã hàng (không áp dụng khi Sửa), bấm Lưu mà thiếu dữ liệu Excel bắt buộc thì không lưu gì: báo "Thiếu dữ liệu Excel bắt buộc: …", ô mục thiếu viền đỏ "Bắt buộc — chưa có dữ liệu". Mục bắt buộc (dấu * đỏ, có dòng gợi ý trong khung Nhập từ Excel): form Thêm mới mở từ màn tạo / sửa đơn (dữ liệu nhập vào chính đơn sau Lưu đơn) — Thành phần, Định mức NVL, Nhóm bìa, Bìa cắt, NVL của đơn; màn Mã hàng (mã mới chưa có đơn) — Thành phần, Định mức NVL, Nhóm bìa. "Có dữ liệu" = mục có ít nhất một dòng sau khi Xác nhận popup kiểm tra (dòng lỗi vẫn bị bỏ qua khi lưu như trước). Mã hàng, Tên mã hàng vẫn bắt buộc như cũ.
- **Lý do:** yêu cầu của người dùng (18/11/2026); Thành phần thêm vào danh sách bắt buộc vì định mức, nhóm bìa của mã mới cần chi tiết (người dùng đồng ý).
- **Ảnh hưởng người khác:** Khiêm (mã hàng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC10: dữ liệu Excel bắt buộc khi thêm mã hàng
- **Trạng thái:** Mở

### DEV-ALL-125 · Không cho trùng số điện thoại / email giữa khách hàng và nhà cung cấp

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC14 (nhà cung cấp), quản lý khách hàng; BE `PartnerContactChecker` (`IPartnerContactChecker`, đăng ký ở `SharedModule`), `CustomerService`, `SupplierService` (Create / Update), `Messages` (`PartnerPhoneDuplicate`, `PartnerEmailDuplicate`, `PartnerOwnerCustomer`, `PartnerOwnerSupplier`), `ErrorCodes` (`PartnerPhoneDuplicate`, `PartnerEmailDuplicate`, đồng bộ FE `errorCodes.ts`). Không đổi schema.
- **Tài liệu gốc ghi:** chỉ kiểm trùng tên khách hàng / nhà cung cấp; số điện thoại, email không ràng buộc.
- **Code đang làm:** thêm / sửa khách hàng hoặc nhà cung cấp mà số điện thoại hoặc email đã dùng cho **bất kỳ** khách hàng hay nhà cung cấp nào (kể cả bản ghi đã ngừng; bỏ qua chính bản ghi đang sửa) thì báo lỗi 400 kèm `errors.phone` / `errors.email`, ví dụ "Số điện thoại đã dùng cho nhà cung cấp Phương Mắm."; form hiện lỗi ngay dưới ô. Số điện thoại so theo phần chữ số (bỏ khoảng trắng, dấu chấm, gạch), email so không phân biệt hoa thường, bỏ khoảng trắng hai đầu.
- **Lý do:** yêu cầu của người dùng (18/11/2026), phạm vi "chéo cả khách hàng và NCC". Không thêm unique index ở DB vì phải kiểm chéo hai bảng, cần so theo dạng chuẩn hóa và dữ liệu cũ có thể đang trùng.
- **Ảnh hưởng người khác:** Minh (MI-07 nhà cung cấp), Khiêm (khách hàng): dữ liệu cũ đang trùng vẫn giữ, chỉ chặn khi lưu lại bản ghi đó.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC14 / quản lý khách hàng: số điện thoại, email không trùng giữa khách hàng và nhà cung cấp
- **Trạng thái:** Mở

### DEV-ALL-126 · Công nhân xác nhận nhiều phiếu giao việc một lần

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC60; BE `POST /api/v1/worker/work-allocations/confirm-batch` (`ConfirmWorkAllocationBatchDto`, `ConfirmWorkAllocationBatchDtoValidator`), `WorkAllocationService.Batch.cs` (`ConfirmBatchByWorkerAsync`; `DecideAsync` tách `LoadPendingAsync`, `AuditDecision`, `LeaderIdsAsync` để dùng chung), `WarehouseMessages` (khối DEV-ALL-126); FE `MyPieceMovementsPage` (chọn dòng), `ConfirmBatchModal`, `utils/confirmBatch`, cột "Lý do lệch" trong `allocationColumns`. Không đổi schema.
- **Tài liệu gốc ghi:** UC60 — công nhân xác nhận hoặc từ chối từng phiếu giao việc.
- **Code đang làm:** bảng "Việc của tôi" cho chọn các phiếu "Chờ công nhân xác nhận" (nút "Chọn tất cả phiếu đang chờ" của trang đang xem; tối đa 100 phiếu một lần) rồi "Xác nhận các phiếu đã chọn". Popup liệt kê từng phiếu: Số xác nhận mặc định bằng số giao, sửa được (1..số giao); phiếu khác số giao phải có Lý do lệch (ô viền đỏ); ô "Lý do chung" điền nhanh cho mọi phiếu lệch chưa có lý do (không đè lý do đã nhập). BE xác nhận tất cả trong **một transaction** với đúng các kiểm tra của xác nhận từng phiếu (của mình, đang chờ, số trong khoảng, lệch phải có lý do, thu hồi không vượt số đang giữ, khóa tổ × dòng đơn); một phiếu lỗi thì không lưu phiếu nào và báo tên công đoạn lỗi. Ghi nhật ký từng phiếu; tổ trưởng / tổ phó nhận **một** thông báo gộp. Từ chối vẫn làm từng phiếu.
- **Lý do:** yêu cầu của người dùng (18/11/2026): công nhân nhận nhiều phiếu mỗi ngày, xác nhận từng phiếu mất thời gian; không cho lưu một phần để tránh công nhân tưởng đã xác nhận hết.
- **Ảnh hưởng người khác:** Kiều / Minh (giao việc, sản lượng): trần sản lượng tính như xác nhận từng phiếu.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC60: thêm xác nhận hàng loạt và lý do chung
- **Trạng thái:** Mở

### DEV-ALL-127 · Thủ kho chọn cách giao khi xuất kho; xe công ty thì tạo luôn chuyến xe

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC46, UC35; schema `DispatchNote.DeliveryMethod VARCHAR(20) NULL` + `CK_DN_DeliveryMethod` (`CUSTOMER_PICKUP` / `COMPANY_VEHICLE`) + `CK_DN_DeliveryMethodSet` (phiếu `IN_DELIVERY` / `DELIVERED` phải có cách giao) — patch `SQL/patches/2026-11-18_dispatch_delivery_method.sql` (dữ liệu cũ đã xuất điền `COMPANY_VEHICLE`); BE `ExportDispatchDto` + `ExportDispatchDtoValidator` (thay `DispatchActionDto` ở API xuất kho), `DispatchNoteService.ExportAsync`, `IVehicleService.PrepareTripAsync` (tách từ `StartTripAsync`, dùng chung), `GetAvailableVehiclesAsync`, API mới `GET /api/v1/warehouse-keeper/vehicles/available`, `DispatchNoteDto` thêm `DeliveryMethod`, `VehiclePlate`, `DriverName`; `DeliveryMethods` (Domain); FE `ExportDispatchModal`, `DispatchModalBody`, `DispatchInfo`, `useExportDispatch`, `useAvailableVehicles`.
- **Tài liệu gốc ghi:** UC46 — Thủ kho xác nhận xuất hàng; UC35 — Kế toán ghi sổ chuyến xe (bắt đầu / kết thúc chuyến), chuyến có thể gắn phiếu xuất.
- **Code đang làm:** nút "Xác nhận xuất hàng" mở popup chọn **Khách tự lấy hàng** hoặc **Xe công ty giao**. Xe công ty: chọn xe (chỉ xe đang hoạt động và không còn chuyến chưa kết thúc), tài xế (tên), km lúc đi (điền sẵn km cuối chuyến trước). Khi xuất, trong cùng transaction với trừ kho, hệ thống tạo chuyến xe `STARTED` gắn phiếu (ngày hôm nay, mục đích "Giao hàng {mã phiếu} – đơn {mã đơn}") với cùng kiểm tra như Kế toán bắt đầu chuyến (xe hoạt động, không có chuyến đang chạy, không trùng ngày + km, cảnh báo lệch km vẫn lưu). Không tạo được chuyến thì không xuất kho. Kế toán vẫn kết thúc chuyến (km về, xăng) ở Sổ xe. Chi tiết phiếu hiện Cách giao, biển số, tài xế. Vẫn bắt buộc ảnh phiếu xuất đã ký trước khi xuất.
- **Lý do:** yêu cầu của người dùng (18/11/2026): "khi xuất kho chưa có màn thủ kho chọn xe"; người dùng chọn "tạo luôn chuyến xe" và cho hai lựa chọn khách lấy / xe công ty.
- **Ảnh hưởng người khác:** Minh (UC35 Sổ xe): chuyến tạo từ phiếu xuất xuất hiện ở Sổ xe với mã phiếu; Thái / Khiêm (phiếu xuất): API xuất kho đổi body.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC46: bước chọn cách giao và xe khi xuất kho
  - [ ] `NX-MTD_Database_Giai_thich.md`: cột `DispatchNote.DeliveryMethod`
- **Trạng thái:** Mở

### DEV-ALL-128 · Giới hạn 5 ảnh tính theo từng nhóm ảnh; vai trò nào tải nhóm ảnh nấy

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC46, UC47; BE `AttachmentService.UploadAsync`, `IAttachmentRepository.CountCurrentAsync` (thêm `purpose`), `IAttachmentOwnerAccess.CanWritePurpose` (mặc định cho phép), `DispatchNoteAttachmentAccess`, `ErrorCodes` / `Messages` `AttachmentPurposeNotAllowed`. Không đổi schema.
- **Tài liệu gốc ghi:** ảnh phiếu xuất tối đa 5; ảnh phiếu xuất có Quản đốc ký do Thủ kho chụp, biên bản giao có khách ký do Kế toán chụp.
- **Code đang làm:** đếm giới hạn 5 ảnh theo đúng nhóm ảnh đang tải (`Purpose`) thay vì mọi ảnh của chứng từ — trước đây Thủ kho đủ 5 ảnh phiếu xuất thì Kế toán không thêm được biên bản giao. Phiếu xuất: Thủ kho chỉ tải `SIGNED_ISSUE_SLIP`, Kế toán chỉ tải `SIGNED_DELIVERY_NOTE` (khác thì 403). Chứng từ khác chỉ có một nhóm ảnh nên kết quả không đổi.
- **Lý do:** lỗi người dùng báo (18/11/2026); kiểm vai trò ↔ nhóm ảnh trước đây chỉ có ở FE.
- **Ảnh hưởng người khác:** Khiêm (`AttachmentService` dùng chung).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC46 / UC47: "tối đa 5 ảnh mỗi loại ảnh"
- **Trạng thái:** Mở

### DEV-ALL-129 · Đơn mua "Chốt không bù": Kế toán nhập Tổng giá trị thực tế, trạng thái thanh toán xét theo giá trị này

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC34; schema `PurchaseOrder.ActualAmount DECIMAL(18,2) NULL` + `CK_PO_ActualAmount` (> 0) — patch `SQL/patches/2026-11-18_purchase_actual_amount.sql` (đơn `CLOSED_SHORT` đã trả: `ActualAmount = PaidAmount`); BE `ConfirmPaymentDto.ActualAmount`, `PurchaseOrderFlowService.ConfirmPaymentAsync` (`PayableAmount`), `PurchaseOrderFlowDto` thêm `ActualAmount`, `ReceivedAmount`, `MaterialSupplyUpdater`, `Messages` (`PaymentActualAmountRequired`, `PaymentActualAmountExceedsTotal`, `PaymentAmountExceedsActual`); FE `ConfirmPaymentModal`, `PaymentAmountFields`, `PurchaseOrderInfo`, `purchaseLineColumns` (cột Đã nhận / Không bù).
- **Tài liệu gốc ghi:** Kế toán xác nhận thanh toán đơn mua (một lần, `PaidAmount`). Commit 6710036 (chưa có mục DEV) thêm thanh toán một phần và quy tắc "đơn Chốt không bù luôn Đã thanh toán, tổng giá trị thực tế = số đã trả".
- **Code đang làm:** đơn `CLOSED_SHORT` (Quản đốc chốt không bù phần NCC giao thiếu): popup thanh toán có ô **Tổng giá trị thực tế** — bắt buộc, > 0, ≤ tổng giá trị đơn, điền sẵn gợi ý = Σ(số đã nhận × đơn giá); số tiền trả mặc định = thực tế và không được vượt thực tế. Trả ≥ thực tế → `PAID`, ít hơn → `PARTIALLY_PAID`; popup báo trước trạng thái. Đơn khác giữ quy tắc so với tổng giá trị đơn. Chi tiết đơn hiện Tổng giá trị thực tế đã nhập, chưa nhập thì "Chưa nhập (gợi ý … theo số đã nhận)" thay cho 0 ₫. Đơn đang `PARTIALLY_PAID` rồi mới thành `CLOSED_SHORT`: lấy giá trị đã nhận làm thực tế, đủ thì chuyển `PAID`.
- **Lý do:** yêu cầu của người dùng (18/11/2026): Kế toán là người nhập tổng giá trị thực tế, hệ thống dựa vào đó để xác định đã thanh toán hay thanh toán một phần; trước đây chưa trả thì màn hình hiện 0 ₫ và mọi đơn chốt không bù đều thành Đã thanh toán.
- **Ảnh hưởng người khác:** Minh (MI-07, DEV-MI-07-1), Thái (nhập kho / chốt không bù cập nhật `GoodsStatus`).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC34: thanh toán một phần; Tổng giá trị thực tế của đơn Chốt không bù
  - [ ] `NX-MTD_Database_Giai_thich.md`: cột `PurchaseOrder.ActualAmount`
- **Trạng thái:** Mở

### DEV-ALL-130 · Km cuối chuyến xe phải lớn hơn km đầu, báo lỗi ngay dưới ô

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC35; FE `TripCompleteModal` (rule `endAfterStart`, `VL_MESSAGES.odometerEndTooSmall`); BE `VehicleService.CompleteTripAsync` trả `ResultKind.Validation` kèm `errors.odometerEnd`, `WarehouseMessages.OdometerEndInvalid` có số km đầu. Không đổi schema.
- **Tài liệu gốc ghi:** km cuối phải lớn hơn km đầu (MSG30).
- **Code đang làm:** trước đây ô Km cuối tự kẹp về km đầu + 1 nên người dùng không thấy lỗi; nay ô nhận mọi số, Km cuối ≤ km đầu thì hiện "Km cuối phải lớn hơn km đầu (X)." dưới ô và không lưu; BE vẫn chặn và giữ chuyến đang chạy.
- **Lý do:** yêu cầu của người dùng (18/11/2026).
- **Ảnh hưởng người khác:** Minh (UC35 Sổ xe).
- **Cần sửa trong tài liệu:** không (đúng tài liệu, chỉ đổi cách báo lỗi).
- **Trạng thái:** Mở

### DEV-ALL-131 · Thanh toán nốt đơn mua Thanh toán một phần

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC34; BE `POST /api/v1/accountant/purchase-payments/{id}/pay-remaining` (`PayRemainingDto`, `PayRemainingDtoValidator`), `PurchaseOrderFlowService.PayRemainingAsync`, `PurchaseOrderPermissionsDto.CanPayRemaining`, `PurchaseOrderFlowDto.RemainingAmount`, `Messages` (`PaymentRemaining*`); FE `PayRemainingModal`, `PurchaseOrderModal` (nút "Thanh toán nốt"), `PaymentInfo` (dòng Còn phải trả), `usePayRemaining`. Không đổi schema.
- **Tài liệu gốc ghi:** Kế toán xác nhận thanh toán một lần; schema chỉ lưu một lần thanh toán (`PaymentDate`, `PaidAmount`, `PaymentMethod`, `PaymentNote`).
- **Code đang làm:** đơn `PARTIALLY_PAID` có nút "Thanh toán nốt" (chỉ Kế toán). Popup hiện Phải trả (tổng đơn, hoặc Tổng giá trị thực tế với đơn Chốt không bù — DEV-ALL-129), Đã trả, Còn phải trả; số tiền mặc định = còn phải trả, không được vượt; trả ít hơn thì đơn vẫn Thanh toán một phần và bấm tiếp được. Lưu: `PaidAmount` cộng dồn; ngày, hình thức, ghi chú lấy theo lần trả mới nhất (ghi chú trống thì giữ ghi chú cũ); từng lần trả ghi vào nhật ký (trước / sau số đã trả, số trả thêm) vì schema không có bảng lịch sử thanh toán. Thông báo Quản đốc như khi thanh toán.
- **Lý do:** yêu cầu của người dùng (18/11/2026); đơn Thanh toán một phần trước đây không còn thao tác nào.
- **Ảnh hưởng người khác:** Minh (MI-07).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC34: thanh toán nhiều lần cho đến khi đủ
- **Trạng thái:** Mở

### DEV-ALL-132 · Gợi ý màu theo mã hàng khi tạo đơn

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · nhánh `feature/ALL-product-form-excel-imports`, chưa có PR
- **Ảnh hưởng tới:** UC09; BE `GET /api/v1/common/order-lookups/product-colors?productId=` (tham số không bắt buộc), `IOrderLookupService.ColorsAsync`, `IProductRepository.ListColorsAsync`; FE `ColorAutoComplete` (prop `productId`), `useProductColors`, `blockGridColumns`. Không đổi schema.
- **Tài liệu gốc ghi:** không nói về gợi ý màu.
- **Code đang làm:** tạo / sửa đơn → chọn mã hàng → ô Màu chỉ gợi ý các màu đã có trong DB của đúng mã đó (`ProductColor`) cộng màu đã gõ ở các dòng khác của cùng khối. Chưa chọn mã thì không gợi ý; mã mới tạo chưa có màu thì danh sách trống. Vẫn gõ được màu mới. Gọi API không kèm `productId` vẫn trả màu của mọi mã như trước.
- **Lý do:** yêu cầu của người dùng (18/11/2026).
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở


### DEV-ALL-133 · Số điện thoại, email không trùng giữa các khách hàng / nhà cung cấp

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** màn Khách hàng, màn Nhà cung cấp (tạo, sửa); bảng `Customer`, `Supplier`
- **Tài liệu gốc ghi:** chỉ tên khách hàng, tên nhà cung cấp là UNIQUE; `Phone`, `Email` cho phép trùng.
- **Code đang làm:** DB có 4 unique index có điều kiện `WHERE ... IS NOT NULL` (`UQ_Customer_Phone`, `UQ_Customer_Email`, `UQ_Supplier_Phone`, `UQ_Supplier_Email`) chặn trùng trong từng bảng. Việc kiểm trùng và báo lỗi dưới ô nhập (mã `PARTNER_PHONE_DUPLICATE` / `PARTNER_EMAIL_DUPLICATE`, kiểm chéo khách hàng và nhà cung cấp) theo `PartnerContactChecker` của DEV-ALL-125; phần kiểm riêng từng loại của bản đầu DEV-ALL-133 đã bỏ khi gộp với main.
- **Lý do:** tránh nhập trùng một đối tác thành hai bản ghi; người dùng yêu cầu.
- **Ảnh hưởng người khác:** Minh (nhà cung cấp, MI-07), người phụ trách khách hàng. Migrate: `SQL/patches/2026-11-17_customer_supplier_unique_contact.sql` (dừng và liệt kê nếu dữ liệu đang có giá trị trùng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC quản lý khách hàng, UC quản lý nhà cung cấp (quy tắc và thông báo lỗi trùng số điện thoại / email)
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: index `UQ_Customer_Phone`, `UQ_Customer_Email`, `UQ_Supplier_Phone`, `UQ_Supplier_Email`
- **Trạng thái:** Mở

### DEV-ALL-134 · Bỏ nhóm NVL, loại NVL là cột người dùng chọn

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** màn Danh mục NVL (form thêm / sửa, bảng, API), kho NVL; bảng `Material`, view `vw_MaterialStock`
- **Tài liệu gốc ghi:** người dùng chọn `Category` (vải chính, vải lót, mex, bo, chỉ, khóa, cúc... và nhóm phế phẩm); `MaterialType` là cột tính từ `Category` (22/10, DEV-ALL-112 thêm SCRAP).
- **Code đang làm:** không còn `Category`. `MaterialType` (FABRIC / TRIM / SCRAP) là cột thật `NOT NULL` có `CK_Material_Type`, người dùng chọn ở ô "Loại". API NVL bỏ trường `category` (tạo, sửa, trả về); view `vw_MaterialStock` bỏ cột `Category`. Khóa duy nhất `UQ_Material_NameType` giữ nguyên (tên, loại, màu). Giá trị Loại của NVL hiện có được giữ nguyên khi migrate. Mất khả năng phân biệt vải chính / lót / mex / bo, các loại phụ liệu và các loại phế phẩm; các chỗ nghiệp vụ trước đây chỉ dùng Loại nên không đổi.
- **Lý do:** nhóm chỉ dùng để suy ra Loại, người dùng thấy thừa; người dùng yêu cầu bỏ hẳn.
- **Ảnh hưởng người khác:** Thủ kho (danh mục NVL, nhập NVL mới), Tổ cắt / Quản đốc (chọn vải khi lập định mức, lệnh cắt: vẫn lọc theo Loại). Migrate: `SQL/patches/2026-11-17_material_drop_category.sql`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC38 (nhập NVL mới: bỏ ô nhóm), mockup màn Danh mục NVL
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: bảng `Material` (bỏ `Category`, `MaterialType` là cột thật), view `vw_MaterialStock`
  - [ ] DEV-ALL-112 (phần nhóm phế phẩm SCRAP_FABRIC / SCRAP_NEEDLE / SCRAP_OTHER)
- **Trạng thái:** Mở

### DEV-ALL-135 · Xóa dòng định mức NVL: chưa dùng thì xóa, đã dùng thì ẩn

- **Ngày / Người / Task / PR:** 17/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** màn Định mức mã hàng (lưu), chọn vải khi lập lệnh cắt / cắt bù / phiếu cấp BTP / kiểm kê BTP, danh sách NVL của đơn; bảng `ProductComponentMaterial`
- **Tài liệu gốc ghi:** không nói rõ; code cũ chặn xóa dòng định mức đã được lệnh cắt, đơn xin, phiếu cấp, bàn cắt, bàn giao hoặc tồn BTP dùng (báo lỗi, bắt sửa số lượng thay vì xóa).
- **Code đang làm:** bỏ dòng định mức khỏi form rồi lưu: chưa dùng ở đâu thì xóa hẳn; đã dùng thì đặt `Status = DISCONTINUED` (ẩn), chứng từ cũ vẫn giữ nguyên tham chiếu. Dòng ẩn không hiện lại ở form định mức, không tính vào nhu cầu vải của lệnh cắt mới và không chọn được cho chứng từ mới. Thêm lại đúng dòng đã ẩn (cùng màu, chi tiết, NVL) thì dùng lại dòng đó. Cách làm giống thành phần mã hàng khi bị bỏ.
- **Lý do:** đổi vải của mã hàng (vải cũ sang vải mới) mà không phải giữ dòng cũ hoặc bị chặn; người dùng yêu cầu.
- **Ảnh hưởng người khác:** Thái (lệnh cắt, kho BTP): lệnh cắt nguyên bộ đang mở sẽ không còn tính vải của dòng đã ẩn. Migrate: `SQL/patches/2026-11-17_pcm_status.sql`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC định mức mã hàng (xóa dòng định mức: xóa hoặc ẩn)
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: bảng `ProductComponentMaterial` (cột `Status`, `CK_PCM_Status`)
- **Trạng thái:** Mở

### DEV-ALL-136 · Đơn mua: thanh toán nhiều lần, giá trị thực tế

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC34 (Kế toán xác nhận thanh toán đơn mua), màn Thanh toán mua hàng và chi tiết đơn mua; bảng `PurchaseOrder`, bảng mới `PurchasePayment`
- **Tài liệu gốc ghi:** một đơn mua có một lần thanh toán (`PaymentDate`, `PaidAmount`, `PaymentMethod`, `PaymentNote` ngay trên `PurchaseOrder`); Kế toán xác nhận một lần rồi đơn đã thanh toán.
- **Code đang làm:** mỗi lần Kế toán thanh toán là một dòng `PurchasePayment`; đơn ở trạng thái "Thanh toán một phần" thì thêm lần nữa được, đủ giá trị thực tế thì thành "Đã thanh toán". `PurchaseOrder.PaidAmount` là tổng các lần, `PaymentDate / PaymentMethod / PaymentNote` là của lần gần nhất. Mốc trả đủ: đơn thường = tổng giá trị đơn; đơn Chốt không bù = `PurchaseOrder.ActualAmount` do Kế toán nhập khi thanh toán (DEV-ALL-129, không nhỏ hơn số đã trả). Tổng các lần trả không vượt mốc này. Thanh toán thêm cho đơn "Thanh toán một phần" dùng chính nút Xác nhận thanh toán (không có API "thanh toán nốt" của DEV-ALL-131); bản đầu từng có `ActualAmountOverride` đã bỏ khi gộp với main. Không xóa lần thanh toán; sửa một lần trong 24 giờ kể từ lúc nhập, bắt buộc lý do, sửa xong trạng thái thanh toán tính lại. "Trả lại Quản đốc" chỉ khi chưa trả lần nào. Chốt giao thiếu: nếu số đã trả đã đủ giá trị thực tế mới thì thành "Đã thanh toán" (trước đây một phần tự thành đã thanh toán).
- **Lý do:** đơn mua thường trả nhiều đợt, NCC giao thiếu thì giá trị phải trả đổi; người dùng yêu cầu.
- **Ảnh hưởng người khác:** Minh (đơn mua, MI-07), Quản đốc (theo dõi đơn mua: thấy thêm danh sách các lần thanh toán). Migrate: `SQL/patches/2026-11-18_purchase_payment.sql` (đơn đã thanh toán cũ được chuyển thành một dòng, không còn sửa được).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC34 (thanh toán nhiều lần, sửa trong 24 giờ, giá trị thực tế), sơ đồ trạng thái thanh toán đơn mua
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: bảng `PurchasePayment`; cột `ActualAmount` (DEV-ALL-129) của `PurchaseOrder`
- **Trạng thái:** Mở

### DEV-ALL-137 · Đơn hàng khách: giá trị chốt (có thể âm) và thanh toán nhiều lần

- **Ngày / Người / Task / PR:** 18/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** màn mới "Thanh toán đơn hàng" (Kế toán, menu Quản lí đơn hàng); bảng `CustomerOrder`, bảng mới `OrderPayment`
- **Tài liệu gốc ghi:** đơn hàng không có khái niệm thanh toán; số tiền chỉ nằm ở đơn giá gia công (`OrderLine.CmtUnitPrice`, dữ liệu mật chỉ Admin).
- **Code đang làm:** Kế toán nhập "giá trị chốt" cả đơn (`FinalAmount`, cho phép âm hoặc 0, bắt buộc lý do) và ghi các lần thanh toán vào `OrderPayment` (số dương: khách trả mình; số âm: mình trả khách, dùng cho đền hợp đồng). Tổng các lần luôn nằm giữa 0 và giá trị chốt. Còn lại = giá trị chốt − đã thanh toán (dương: khách còn phải trả; âm: mình còn phải trả khách). Trạng thái hiển thị tính ra: Chưa chốt giá trị / Chưa thanh toán / Thanh toán một phần / Đã tất toán. Không xóa lần thanh toán; sửa trong 24 giờ kèm lý do. Lịch sử ghi dưới bảng "OrderPayment", không dùng lịch sử `CustomerOrder` để Kế toán không thấy thay đổi đơn giá gia công. **Khác với phương án đã trao đổi:** giá trị chốt không mặc định bằng Σ đơn giá × số lượng, vì Kế toán không được thấy đơn giá gia công (GBR-02); phải nhập tay lần đầu. Doanh thu (`FinanceService`) vẫn tính theo đơn giá × sản lượng, chưa đọc giá trị chốt. Chỉ Kế toán dùng màn này (Admin chưa có).
- **Lý do:** có đơn phải nhập lại giá tiền, phải đền hợp đồng, thu / trả nhiều đợt; người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng), Admin (chưa có màn thanh toán đơn hàng). Migrate: `SQL/patches/2026-11-18_order_payment.sql`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC mới "Thanh toán đơn hàng khách" (giá trị chốt, thu / chi nhiều lần), mockup màn hình
  - [ ] `NX-MTD_Database.sql` / `_Giai_thich.md`: bảng `OrderPayment`; cột `FinalAmount`, `FinalAmountReason` của `CustomerOrder`; `CK_CustomerOrder_Final`
- **Trạng thái:** Mở

### DEV-ALL-138 · File mẫu Excel riêng cho từng chức năng nhập, dựng từ dữ liệu hiện có

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, UC25, UC37–UC39; BE `GET api/v1/common/import-templates/{kind}` (`ImportTemplatesController`, `ImportTemplateService`, `ClosedXmlImportTemplateWriter`; Admin, Quản đốc, Kế toán); FE `ImportTemplateLink` dùng ở `ProductExcelImports`, `OrderImportModal`, `SpecImportModal`, `OperationImportModal`, `OrderMaterialImportModal`; test `ImportTemplateServiceTests`
- **Tài liệu gốc ghi:** DEV-ALL-115 đến 122 dùng chung một file mẫu tĩnh `Mau_Nhap_Dinh_Muc.xlsx` (9 sheet, dữ liệu ví dụ cố định) cho mọi chức năng nhập Excel.
- **Code đang làm:** không còn file mẫu tĩnh. Bấm Tải file mẫu thì server dựng file theo chức năng: `spec` (Định mức mã hàng / Bìa cắt: Thành phần, Định mức NVL, Nhóm bìa, Bìa của đơn), `order-lines` (dòng hàng của đơn), `order-materials` (NVL của đơn), `operations` (công đoạn, có đơn giá đã duyệt hiện hành), `product-form` (form mã hàng: Mã hàng, Thành phần, Định mức NVL, Nhóm bìa; thêm Bìa của đơn, NVL của đơn khi form Sửa mã hàng hoặc form đơn hàng). Mỗi bảng: có dữ liệu của mã hàng / đơn đang mở thì ghi dữ liệu đó (chữ thường), chưa có thì ghi dòng ví dụ (chữ xám nghiêng, tiêu đề sheet ghi "ví dụ"); mỗi file có sheet Hướng dẫn riêng. Nút xanh ở form mã hàng đổi tên thành "Chọn 1 file chung cho tất cả". Thêm nút Tải file mẫu cho hộp thoại nhập công đoạn. Bộ đọc file không đổi (nhận bảng theo tên cột).
- **Lý do:** một file chung 9 sheet gây rối và dữ liệu ví dụ cố định không dùng được cho mã hàng / đơn đang mở; người dùng yêu cầu tách theo chức năng và dùng dữ liệu thật nếu có.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng), Thái (công đoạn), Minh (NVL của đơn).
- **Cần sửa trong tài liệu:** không (các mục DEV-ALL-115 đến 122 nhắc tới file mẫu chung nay thay bằng file dựng theo chức năng).
- **Trạng thái:** Mở

### DEV-ALL-139 · Bỏ tạo nhiều mã hàng từ Excel ở màn Mã hàng

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10; BE `ProductsController` (bỏ `POST import-products/preview` và `POST import-products`), `IProductImportService` / `ProductImportService` (chỉ còn xem trước theo dòng cho popup kiểm tra), `Messages`, `ErrorCodes.ProductImportInvalid`; FE `ProductsPage`, `ProductImportModal` (xóa), `orderApi`, `useSpecImport`; file mẫu của chức năng này (xóa)
- **Tài liệu gốc ghi:** DEV-ALL-120: màn Mã hàng có nút Nhập từ Excel tạo nhiều mã hàng một lần (mã đã có bỏ qua).
- **Code đang làm:** màn Mã hàng không còn nút Nhập từ Excel; mã hàng chỉ thêm tay qua form. Form mã hàng vẫn đọc sheet Mã hàng của file chung (nút "Chọn 1 file chung cho tất cả") để điền Mã hàng, Tên, Mô tả của form, chỉ lấy dòng đầu; mã hàng chỉ được tạo bằng nút Lưu của form.
- **Lý do:** người dùng yêu cầu bỏ.
- **Ảnh hưởng người khác:** Khiêm (mã hàng).
- **Cần sửa trong tài liệu:** DEV-ALL-120 (phần màn Mã hàng), DEV-ALL-122 (phần sheet Mã hàng chỉ còn điền form).
- **Trạng thái:** Mở

### DEV-ALL-140 · Nhập Excel có chế độ thay thế (bỏ dòng cũ không có trong file)

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, UC25, UC37–UC39; BE `SpecImportBuilder` / `SpecImportService` (tham số `replace`), `OrderMaterialService.Import`, `OperationService` (nhập công đoạn), các controller nhập Excel dạng file (Admin `products/{id}/import`, Quản đốc `order-markers/.../import`, Admin / Quản đốc `order-materials/import`, Kế toán `operations/import`, đều thêm `?replace=true`); FE `ReplaceImportOption` (mới), `SpecImportModal`, `OrderMaterialImportModal`, `OperationImportModal`
- **Tài liệu gốc ghi:** DEV-ALL-115, 116, 119: nhập Excel chỉ gộp (thêm mới hoặc ghi đè theo khóa), dòng không có trong file giữ nguyên, không xóa gì.
- **Code đang làm:** mỗi hộp thoại có ô "Thay thế dữ liệu cũ" (mặc định tắt = vẫn chỉ gộp). Bật thì xem trước ghi rõ những dòng cũ sẽ bị bỏ và nhập xong dòng đó mất: thành phần không có trong file (chi tiết đang được dùng chuyển sang ngừng dùng, theo `ProductSpecService`), cặp màu + chi tiết của định mức, nhóm bìa, bìa của đơn; NVL của đơn bị xóa (NVL đã có phiếu nhập hoặc dòng đơn mua thì giữ nguyên và báo lại); công đoạn may đang dùng bị ngừng dùng (đang có việc mở thì giữ nguyên và báo lại; công đoạn của tổ cắt không bị đụng). Chỉ áp dụng cho bảng có trong file; dòng lỗi của file vẫn coi là "có trong file" nên dòng cũ cùng khóa không bị bỏ; file không có dòng nào đọc được thì không bỏ gì. Xác nhận nhập có thêm câu nêu số dòng sẽ bị bỏ. Bảng Dòng hàng của đơn không có chế độ này (nhập chỉ điền form), và đường nhập qua popup kiểm tra Excel nhiều sheet (nút "Chọn 1 file chung") vẫn chỉ gộp.
- **Lý do:** người dùng muốn file Excel có thể làm bản chuẩn thay cho dữ liệu cũ, không phải xóa tay từng dòng.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng), Thái (công đoạn), Minh (NVL của đơn).
- **Cần sửa trong tài liệu:** DEV-ALL-115, 116, 119 (câu "không xóa dòng nào" nay chỉ đúng khi không bật chế độ thay thế).
- **Trạng thái:** Mở

### DEV-ALL-141 · Form Sửa mã hàng bỏ phần nhập theo đơn

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10; FE `ProductExcelImports` (bỏ `ProductOrderSelect`), file mẫu `product-form`
- **Tài liệu gốc ghi:** DEV-ALL-121: form Sửa mã hàng chọn đơn rồi nhập Bìa cắt, NVL của đơn.
- **Code đang làm:** form Thêm mới / Sửa mã hàng chỉ nhập Thành phần, Định mức NVL, Nhóm bìa. Bìa cắt và NVL của đơn chỉ nhập ở chi tiết đơn (tab Bìa cắt, tab NVL của đơn) hoặc ở form đơn hàng. File mẫu của form mã hàng chỉ có 4 sheet (Mã hàng, Thành phần, Định mức NVL, Nhóm bìa); bản "theo đơn" chỉ còn cho form đơn hàng.
- **Lý do:** người dùng yêu cầu bỏ ô chọn đơn ở form Sửa mã hàng.
- **Ảnh hưởng người khác:** Khiêm (mã hàng, đơn hàng).
- **Cần sửa trong tài liệu:** DEV-ALL-121 (phần form Sửa mã hàng).
- **Trạng thái:** Mở

### DEV-ALL-142 · Thay thế khi nhập Excel không đụng dữ liệu đã dùng; bảng Bìa của đơn chỉ hiện size của đơn

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, UC25, UC37–UC39; BE `SpecImportBuilder` (`SpecImportUsage`), `SpecImportService`, `NormUsage` (mới, tách từ `ProductSpecService`), `OperationService`, `OrderMaterialService.Import`, `SpecImportPreviewDto.OrderSizes`; FE `ReplaceImportOption`, `specImportColumns`, `ExcelReviewTabs`
- **Tài liệu gốc ghi:** DEV-ALL-140: chế độ thay thế bỏ dòng cũ không có trong file; dòng đang dùng thì chuyển sang ngừng dùng (thành phần, định mức, công đoạn). Bảng Bìa của đơn ở xem trước hiện cột "Tỉ lệ size" gộp; popup kiểm tra hiện mọi cột size có trong file.
- **Code đang làm:** chế độ thay thế chỉ XÓA dòng chưa được dùng ở bảng khác; dòng đã dùng giữ nguyên hoàn toàn (không xóa, không ngừng dùng) và được liệt kê ở ghi chú xem trước. "Đã dùng": định mức NVL có trong lệnh cắt, đơn xin NVL, bàn cắt, bàn giao, phiếu cấp, tồn BTP (kéo theo giữ thành phần và cặp màu + chi tiết đó); nhóm bìa đã có bìa của đơn (kéo theo giữ các chi tiết trên nhóm); NVL của đơn có phiếu nhập, đơn mua hoặc dòng đơn xin; công đoạn có phiếu giao việc, phân công, sản lượng hoặc phiếu hàng hỏng (công đoạn chưa dùng bị xóa cùng đơn giá và liên kết chi tiết, không còn "ngừng dùng"). Bìa của đơn không bảng nào tham chiếu nên xóa tự do. Dòng đã dùng trùng khóa với dòng trong file vẫn được cập nhật như chế độ gộp thường (chỉ phần "xóa khi thay thế" được khóa). Bảng Bìa của đơn ở xem trước và popup kiểm tra: mỗi size của đơn một cột (máy chủ trả `orderSizes`), không hiện size khác trong file; cột Trạng thái bìa nằm trước cột Kết quả như các bảng khác. Chưa có đơn (thêm mã hàng mới) thì popup tạm hiện size trong file.
- **Lý do:** người dùng yêu cầu thay thế chỉ xóa dữ liệu không ảnh hưởng bảng khác, dữ liệu đã dùng không được sửa; bìa của đơn chỉ cần size của đơn đó.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng), Thái (công đoạn), Minh (NVL của đơn).
- **Cần sửa trong tài liệu:** DEV-ALL-140 (các câu "đang dùng thì ngừng dùng" nay là "đang dùng thì giữ nguyên").
- **Trạng thái:** Mở

### DEV-ALL-143 · Tiến độ đơn hàng: tách "Trễ hạn" và "Nguy cơ trễ"

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC21; FE `OrderProgressPanel`, `features/dashboard/utils/orderDelay.ts` (mới), `features/dashboard/constants.ts` (mới)
- **Tài liệu gốc ghi:** UC21 / JOB-04: đơn có cờ `IsDelayRisk` (SL còn lại ÷ trung bình hoàn thiện > số ngày còn lại) hiện nhãn "Nguy cơ trễ", kể cả khi đã quá ngày giao.
- **Code đang làm:** đơn chưa đóng (không phải Đã giao, Hoàn tất, Đã hủy, Đã dừng) có số ngày còn lại < 0 hiện nhãn đỏ "Trễ hạn" và nằm trong dòng cảnh báo đỏ "N đơn đã trễ hạn"; đơn còn hạn mà có cờ `IsDelayRisk` hiện nhãn cam "Nguy cơ trễ" và dòng cảnh báo vàng "N đơn có nguy cơ trễ hạn". Đơn đã đóng không cảnh báo. BE (JOB-04, cờ `IsDelayRisk`, thông báo) giữ nguyên.
- **Lý do:** người dùng yêu cầu đơn đã quá ngày thì báo là trễ, chưa quá thì báo nguy cơ khi đến gần.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng).
- **Cần sửa trong tài liệu:** Report-3 UC21 (mục cảnh báo đơn trễ).
- **Trạng thái:** Mở

### DEV-ALL-144 · Bỏ Tên mã hàng và Mã NVL, tên NVL thành định danh

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, UC37–UC39 và mọi nơi hiển thị mã hàng / NVL; DB (`Product`, `Material`, view `vw_MaterialStock`), BE (entity, DTO, `MaterialService`, nhập Excel định mức / NVL của đơn / mã hàng, file mẫu, xuất Excel tài chính, phiếu in kho), FE (form mã hàng, form NVL, bảng, popup kiểm tra Excel), seed
- **Tài liệu gốc ghi:** Mã hàng có Mã + Tên mã hàng (bắt buộc, ≤ 200 ký tự); NVL có Mã NVL (tự sinh V-0001 / PL-0001 nếu để trống) + Tên NVL; Excel nhập NVL dùng cột Mã NVL; tên NVL trùng khi cùng tên + loại + màu.
- **Code đang làm:** `Product.ProductName` và `Material.MaterialCode` bị xóa khỏi DB. Mã hàng chỉ còn `ProductCode` (mọi nhãn "mã - tên" chỉ còn mã). NVL chỉ còn `MaterialName`: patch `SQL/patches/2026-11-19_drop_product_name_material_code.sql` thay `MaterialName` bằng mã cũ rồi bỏ cột mã; `MaterialName` duy nhất toàn bảng (`UQ_Material_Name`), không còn tự sinh mã, muốn phân biệt màu thì đặt tên khác nhau (vd V-KATE-TR / V-KATE-XN). Excel nhập định mức và NVL của đơn dùng cột "Tên NVL"; Excel mã hàng chỉ còn "Mã hàng", "Mô tả"; xuất Excel doanh thu / hòa vốn / chi phí và phiếu nhập, phiếu cấp bỏ cột tên. Nhập Excel không còn gợi ý tên cho NVL mới (tên chính là cột Tên NVL của file). Tên NVL chỉ gồm chữ không dấu, số, khoảng trắng và . _ - (không nhập tiếng Việt có dấu), BE Trim + chữ hoa trước khi lưu, kiểm trùng không phân biệt hoa thường; mã hàng, mã đơn hàng đã có quy tắc tương tự từ trước.
- **Lý do:** người dùng yêu cầu bỏ Tên mã hàng, bỏ Mã NVL và đưa dữ liệu mã NVL vào Tên NVL.
- **Ảnh hưởng người khác:** Khiêm (mã hàng, đơn hàng), Minh (NVL, kho), Thái (định mức, công đoạn); DB cũ phải chạy patch trước khi chạy bản BE mới.
- **Cần sửa trong tài liệu:** Report-3 các UC có Mã / Tên mã hàng, Mã / Tên NVL; `NX-MTD_Database_Giai_thich.md` (bảng `Product`, `Material`); file Excel mẫu mô tả trong hướng dẫn.
- **Trạng thái:** Mở

### DEV-ALL-145 · Form mã hàng trong form đơn hàng bỏ phần "Theo đơn hàng"

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; FE `ProductExcelImports`, `productExcelImports.tsx`, `useProductExcelImports`, `ExcelReviewModal`, `ImportTemplateLink`; BE `ImportTemplateService` / `ImportTemplatesController` (bỏ tham số `withOrder`)
- **Tài liệu gốc ghi:** DEV-ALL-124 / DEV-ALL-141: form Thêm mới mã hàng trong màn đơn đủ 5 mục Excel (thêm Bìa cắt, NVL của đơn, nhập vào chính đơn sau khi Lưu đơn); file mẫu có bản "Theo đơn" 6 sheet.
- **Code đang làm:** khung "Nhập từ Excel" của form mã hàng luôn chỉ có 3 mục (Thành phần, Định mức NVL, Nhóm bìa), bắt buộc khi Thêm mới. Bìa cắt và NVL của đơn chỉ nhập ở chi tiết đơn (tab Bìa cắt, tab NVL của đơn). File chung có sheet Bìa của đơn / NVL của đơn thì hai bảng này bị bỏ ngay khi đọc file (không hiện ở popup kiểm tra). File mẫu form mã hàng chỉ có bản 4 sheet.
- **Lý do:** người dùng yêu cầu bỏ phần "Theo đơn hàng" ở form Thêm mới mã hàng.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng), Minh (NVL của đơn).
- **Cần sửa trong tài liệu:** DEV-ALL-124, DEV-ALL-141 (phần form đơn hàng nhập Bìa cắt, NVL của đơn).
- **Trạng thái:** Mở

### DEV-ALL-146 · Nhập công đoạn: chi tiết không gắn được chỉ cảnh báo

- **Ngày / Người / Task / PR:** 19/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25 (nhập công đoạn từ Excel); BE `OperationService.ResolveComponents`, `OperationImportRowDto.Warning`, `OperationImportPreviewDto.WarningCount`; FE `OperationImportModal`, `operationImportColumns`
- **Tài liệu gốc ghi:** DEV-ALL-116: tên ở cột CHI TIẾT phải là chi tiết PANEL của mã hàng, sai thì dòng đó báo lỗi và không nhập.
- **Code đang làm:** tên chi tiết không có ở mã hàng hoặc là phụ liệu (TRIM) chỉ gây cảnh báo: dòng vẫn nhập được, tên đó bị bỏ qua, các tên gắn được vẫn gắn. Nếu không tên nào gắn được thì giữ nguyên bộ chi tiết hiện có của công đoạn (không xóa liên kết). Hộp thoại xem trước hiện một cảnh báo chung (số dòng) và chi tiết từng dòng ở cột Kết quả. Lỗi trùng STT, nhiều dòng CUỐI vẫn là lỗi.
- **Lý do:** người dùng yêu cầu chi tiết không có thì cảnh báo (chung, chi tiết ở xem trước) chứ không báo lỗi.
- **Ảnh hưởng người khác:** Thái (công đoạn, định mức).
- **Cần sửa trong tài liệu:** DEV-ALL-116 (phần báo lỗi chi tiết không có).
- **Trạng thái:** Mở

### DEV-ALL-147 · Địa chỉ giao hàng của đơn hàng

- **Ngày / Người / Task / PR:** 20/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 (tạo / sửa đơn), UC45 (phiếu xuất); DB `CustomerOrder.DeliveryAddress` (patch `SQL/patches/2026-11-20_order_delivery_address.sql`), BE `CustomerOrderService`, `OrderInputValidatorBase`, DTO đơn hàng, lookup đơn / khách; FE form đơn hàng, chi tiết đơn, hộp thoại lập phiếu xuất
- **Tài liệu gốc ghi:** đơn hàng không có địa chỉ giao; địa chỉ chỉ nhập ở phiếu xuất (`DispatchNote.DeliveryAddress`) và địa chỉ mặc định ở khách hàng.
- **Code đang làm:** form tạo / sửa đơn có ô "Địa chỉ giao hàng" bắt buộc; chọn khách khi tạo đơn thì điền sẵn địa chỉ mặc định của khách (không đè nếu người dùng đã tự gõ). Đơn cũ được điền sẵn bằng địa chỉ mặc định của khách. Địa chỉ sửa được ở mọi trạng thái đơn còn sửa được. Chi tiết đơn hiện địa chỉ. Hộp thoại lập phiếu xuất: chọn đơn thì điền sẵn địa chỉ giao từ đơn, vẫn sửa được.
- **Lý do:** người dùng yêu cầu thêm địa chỉ giao hàng lúc tạo đơn hàng.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng), Thái / Minh (phiếu xuất, kho); DB cũ phải chạy patch trước khi chạy bản BE mới.
- **Cần sửa trong tài liệu:** Report-3 UC09 (thông tin đơn hàng), UC45; `NX-MTD_Database_Giai_thich.md` (bảng `CustomerOrder`).
- **Trạng thái:** Mở

### DEV-ALL-148 · AI gợi ý bậc thợ cho cả tổ

- **Ngày / Người / Task / PR:** 20/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC50 (tổ trưởng đề xuất bậc), UC16 (Admin / Quản đốc quyết định); bảng `GradeEvaluation` (không đổi schema); BE `GradeSuggestionService`, `GradeMetricsReader`, `GradeDefectCounter` (tách từ `GradeService`), `GeminiGradeAdvisor`, `LocalGradeSuggestionStore`, `TeamLeader/GradeSuggestionsController` (`/api/v1/team-leader/grade-suggestions`: GET, POST `generate`, PUT `items/{workerId}`, DELETE `items/{workerId}`, POST `confirm`), mã lỗi `GRADE_AI_UNAVAILABLE`, cấu hình `GradeSuggestion` + `Gemini` trong appsettings; FE `AiSuggestionModal`, `AiSuggestionToolbar`, `aiSuggestionColumns`, `SuggestionMetrics`, `useGradeSuggestion`
- **Tài liệu gốc ghi:** tổ trưởng tự đề xuất bậc cho từng công nhân (chọn công nhân, bậc, lý do; hệ thống chỉ tính số lỗi 30 ngày); đề xuất đang chờ thì không đề xuất thêm được. `NX-MTD_AI_Context.md` mục 9 chỉ nêu AI nhận diện lỗi / AI dự báo hòa vốn là ngoài phạm vi, không có AI gợi ý bậc.
- **Code đang làm:**
  - Nút "AI gợi ý bậc cả tổ" (chỉ tổ trưởng / tổ phó) mở modal. Tổ trưởng chọn số ngày gần nhất lấy dữ liệu (ô số ngày cạnh nút "Tạo gợi ý" / "Tạo lại", 7–90 ngày, mặc định và tối đa 90, mở lại thì hiện đúng kỳ của bản đang có) rồi tạo; hệ thống tổng hợp số liệu của mọi công nhân đang làm việc trong tổ trong kỳ đó: ngày công, giờ làm, tăng ca (`DailyTimesheet`); sản lượng công đoạn trừ phần nhập sai, số công đoạn, độ khó trung bình (`Operation.SkillLevel`), hiệu suất = SL × `StandardTimeSec` / giờ làm (`OutputRecord`); SL Rework / Scrap và tỉ lệ lỗi (`DefectRecord` chưa hủy); thâm niên (`Employee.StartDate`).
  - Chỉ gửi Gemini (model `gemini-3.1-flash-lite`; `gemini-2.5-flash` Google không còn mở cho tài khoản mới): danh sách bậc đang dùng (mã + thứ hạng theo tiền bậc đang hiệu lực, không gửi số tiền; bậc không còn tên từ DEV-ALL-149), số ngày của kỳ và cho mỗi công nhân một khóa tạm (W1, W2...) + bậc hiện tại + các số liệu trên. Không gửi tên, mã nhân viên, tổ, đơn giá, lương. Gemini trả JSON theo schema (bậc chỉ trong danh sách); thiếu dòng nào thì dòng đó giữ bậc hiện tại.
  - Bản gợi ý lưu tạm mỗi tổ một bản (file `App_Data/grade-suggestions/team-{id}.json`, không thêm bảng DB), hết hạn sau `RetentionHours` (mặc định 24 giờ); tạo lại thì thay bản cũ. Modal hiện như bản xem trước sửa được ngay: ô chọn bậc và ô lý do luôn mở trên từng dòng; đổi bậc là lưu, gõ lý do rồi rời ô là lưu vào bản gợi ý (không có nút Sửa / Lưu riêng) (giữ cả bản AI để so sánh, đánh dấu "Đã sửa"). Mỗi dòng có nút xóa (có hộp xác nhận) để bỏ gợi ý của công nhân đó khỏi bản gợi ý: dòng bị bỏ không được gửi khi xác nhận, muốn có lại thì Tạo lại. Modal có lọc theo tên / mã, loại thay đổi (đổi bậc, giữ nguyên, đã sửa, đang có đề xuất chờ) và bậc đề xuất.
  - "Xác nhận gửi đề xuất" (có hộp xác nhận): chỉ dòng có bậc khác bậc hiện tại mới thành `GradeEvaluation` SUBMITTED. Công nhân đang có đề xuất SUBMITTED (chưa được Admin / Quản đốc quyết định) thì đề xuất đó được sửa thành bản mới (bậc, lý do, người đề xuất, ngày, số lỗi 30 ngày; ghi `AuditLog`) thay vì tạo thêm. Bỏ qua (có báo) công nhân đã rời tổ, bậc đã ngừng dùng, hoặc trùng `UQ_GradeEval` với đề xuất đã quyết định hôm nay của chính người xác nhận. Gửi một thông báo cho Admin.
- **Lý do:** người dùng yêu cầu dùng AI tổng hợp, gợi ý đánh giá bậc toàn bộ công nhân trong tổ cho tổ trưởng.
- **Ảnh hưởng người khác:** Khiêm (bậc thợ); Minh / Kiều (chỉ đọc bảng công, sản lượng, phiếu lỗi). Cần đặt khóa `Gemini:ApiKey` trong User Secrets / `appsettings.Development.json` / biến môi trường `Gemini__ApiKey` (không commit); chưa có khóa thì nút báo chưa cấu hình. Chạy nhiều máy chủ thì cần đổi kho lưu tạm sang chỗ dùng chung (`GradeSuggestion:RootPath`).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC50 (thêm luồng AI gợi ý cả tổ), mục API ngoài (Gemini), NFR bảo mật dữ liệu gửi ra ngoài
  - [ ] `NX-MTD_AI_Context.md` mục 4.8 (bậc thợ) và mục 9 (ngoài phạm vi)
- **Trạng thái:** Mở

### DEV-ALL-149 · Có lại Mã NVL; bỏ Tên tổ, Tên bậc

- **Ngày / Người / Task / PR:** 20/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, UC37–UC39 (NVL), UC13–UC14 (tổ), UC15–UC16, UC50 (bậc thợ) và mọi màn / file xuất có NVL, tổ, bậc; DB (`Material`, `Team`, `GradeLevelCode`, view `vw_MaterialStock`, `vw_PayrollExportData`), patch `SQL/patches/2026-11-20_restore_material_code.sql`, `SQL/patches/2026-11-20_drop_team_grade_name.sql`; BE (entity, DTO, `MaterialService`, `TeamService`, `GradeService`, `GradeSuggestionService`, nhập Excel định mức / NVL của đơn), FE (form NVL, form tổ, danh mục bậc, mọi bảng / ô chọn tổ), seed
- **Tài liệu gốc ghi:** NVL có Mã NVL + Tên NVL; tổ có Mã tổ + Tên tổ (duy nhất); bậc thợ có Mã bậc + Tên bậc. DEV-ALL-144 đã bỏ Mã NVL (tên NVL thành định danh, chữ hoa, không dấu).
- **Code đang làm:**
  - **NVL:** `Material.MaterialCode` VARCHAR(30) có lại (`UQ_Material_Code`), tên NVL hết là định danh: bỏ `UQ_Material_Name`, trả lại `UQ_Material_NameType` (tên + loại + màu), tên được gõ tiếng Việt, không tự viết hoa. Mã NVL: để trống thì tự sinh (V-0001 / PL-0001 / PP-0001); nhập thì chỉ chữ không dấu, số và . _ - (FE lọc ký tự khi gõ / dán và viết hoa, BE validator chặn), BE Trim + chữ hoa trước khi lưu, kiểm trùng không phân biệt hoa thường; mã không sửa được sau khi tạo. Nhãn NVL lại là "mã tên (màu)", Excel định mức / NVL của đơn lại dùng cột "Mã NVL" (cột "Tên NVL" của NVL của đơn là tùy chọn, gợi ý tên khi thêm NVL mới). Phần bỏ Tên mã hàng của DEV-ALL-144 giữ nguyên.
  - Patch DB cũ: Mã NVL = Tên NVL hiện có (chữ hoa; khoảng trắng → '-', bỏ ký tự ngoài A-Z 0-9 . _ -, tối đa 30 ký tự, trùng thì thêm -<MaterialId>); NVL của dữ liệu mẫu lấy lại tên tiếng Việt cũ (bỏ qua dòng sẽ trùng tên + loại + màu), NVL khác giữ tên = mã để người dùng sửa ở màn NVL.
  - **Tổ:** bỏ `Team.TeamName` (và `UQ_Team_Name`, mã lỗi `TEAM_NAME_DUPLICATE`); form tổ chỉ còn Mã tổ, Loại tổ. Mọi DTO / API trả tên tổ đổi thành mã tổ: `teamName` → `teamCode`, `sewingTeamName` → `sewingTeamCode`, `cuttingTeamName` → `cuttingTeamCode`, `receivingTeamName` → `receivingTeamCode`, `handlerTeamName` → `handlerTeamCode`; DTO vốn có cả mã và tên thì bỏ tên. Tìm kiếm / sắp xếp theo tổ dùng mã; thông báo, nhật ký ghi "tổ <mã>". `vw_PayrollExportData` trả `TeamCode`, file xuất lương / công cột Tổ là mã tổ.
  - **Bậc thợ:** bỏ `GradeLevelCode.GradeName`; thêm bậc chỉ nhập mã + mức tiền đầu tiên, không còn nút / form Sửa bậc (chỉ còn đổi tiền, ngừng / dùng lại, xóa); API `POST grade-codes` body `{ gradeCode }`, `PUT grade-codes/{code}` body `{ status }`. Ô chọn bậc hiện mã. AI gợi ý bậc (DEV-ALL-148) gửi mã bậc + thứ hạng (1 = tiền bậc đang hiệu lực cao nhất) thay cho tên bậc.
- **Lý do:** người dùng yêu cầu "thông tin NVL có lại Mã NVL, tổ bỏ tên tổ, bậc thợ bỏ tên bậc"; mã NVL không nhập tiếng Việt, lưu chữ hoa, kiểm trùng; đồng thời sửa lại tên NVL.
- **Ảnh hưởng người khác:** Minh (NVL, kho), Thái (định mức, lệnh cắt), Khiêm (tổ, bậc thợ, đơn hàng), Kiều (bảng công, lương: cột Tổ là mã). DB cũ phải chạy hai patch trên trước khi chạy bản BE mới. FE / client khác đọc `teamName` phải đổi sang `teamCode`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC NVL (Mã NVL có lại, quy tắc mã), UC13–UC14 (bỏ Tên tổ), UC15–UC16 (bỏ Tên bậc), mockup các bảng có cột tổ / bậc
  - [ ] `NX-MTD_Database_Giai_thich.md`: bảng `Material`, `Team`, `GradeLevelCode`, view `vw_PayrollExportData`
  - [ ] DEV-ALL-144: phần "bỏ Mã NVL" không còn đúng (giữ phần bỏ Tên mã hàng)
- **Trạng thái:** Mở

### DEV-ALL-150 · Nhập Bìa / NVL của đơn ngay ở form đơn, cảnh báo đơn thiếu

- **Ngày / Người / Task / PR:** 20/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 (tạo / sửa đơn, chi tiết đơn), UC10 (bìa của đơn), NVL của đơn; BE `OrderDetailDto` thêm `HasOrderMarkers`, `HasOrderMaterials` (không đổi schema); FE `OrderExcelImports`, `OrderMissingDataAlert`, `OrderFormFooter`, `useOrderExcelImports`, `utils/orderExcelImports`
- **Tài liệu gốc ghi:** bìa của đơn và NVL của đơn khai sau khi có đơn, ở tab Bìa cắt / NVL của đơn. DEV-ALL-145 đã bỏ phần "Theo đơn hàng" ở form mã hàng mở từ form đơn.
- **Code đang làm:**
  - Form tạo / sửa đơn (khi còn sửa được) có khung "Bìa và NVL của đơn (Excel, không bắt buộc)" với 2 ô: Bìa của đơn (sheet "Bìa của đơn" của file mẫu định mức, cột Mã hàng chọn mã hàng của đơn) và NVL của đơn (file mẫu NVL của đơn); có link tải 2 file mẫu. Chọn file chỉ đọc file (không ghi gì), bỏ được từng ô. Bấm Lưu đơn: lưu đơn trước, rồi chạy nền nhập định mức của mã hàng tạo nhanh (nếu có), sau đó NVL của đơn và bìa của từng mã hàng vào đơn vừa lưu; dòng lỗi bỏ qua, xong hiện hộp kết quả. Dòng bìa không ghi Mã hàng chỉ nhận khi đơn có đúng một mã hàng; mã hàng không có trong đơn thì bỏ qua và báo lại.
  - Cảnh báo (không chặn lưu) "Đơn chưa có thông tin cho đơn": ở form khi đơn chưa có và chưa chọn file Bìa / NVL; ở chi tiết đơn (đơn còn sửa được) khi đơn chưa có bìa cắt của đơn hoặc NVL của đơn.
- **Lý do:** người dùng yêu cầu nhập NVL, bìa của đơn ngay lúc tạo đơn (không bắt buộc, chỉ lưu khi bấm Lưu đơn) và cảnh báo đơn thiếu bìa / NVL.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng), Minh (NVL của đơn), Thái (bìa cắt). Dùng lại API nhập có sẵn (`products/{id}/import-data` với `orderId`, `order-materials/import-data`), không thêm endpoint.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09 (form đơn có nhập Excel bìa / NVL của đơn, cảnh báo đơn thiếu)
- **Trạng thái:** Mở

### DEV-ALL-151 · Mã hàng tạo lúc lập đơn chỉ ghi khi lưu đơn

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 (tạo / sửa đơn), UC10 (tạo mã hàng); `CreateOrderDto` / `UpdateOrderDto` thêm `stagedProducts` (không đổi schema); phản hồi lưu đơn từ số Id thành `{ orderId, products: [{ tempId, productId, productCode }] }`; xem trước nhập dòng hàng thêm `missingProduct`
- **Tài liệu gốc ghi:** UC10 tạo mã hàng là một việc riêng (lưu là có mã trong danh mục). Form đơn chọn mã đã có. DEV-ALL-121 ghi mã ngay khi bấm Lưu ở form mã hàng mở từ form đơn, rồi mới nhập Excel sau khi Lưu đơn.
- **Code đang làm:** Bấm Lưu ở form mã hàng mở từ form đơn (nút thêm mã, hoặc tạo mã thiếu trong hộp Nhập dòng hàng) không gọi API tạo mã. Mã nằm trên đơn với Id tạm âm. Bấm Lưu đơn thì máy chủ tạo các mã đó rồi ghi đơn trong cùng một giao dịch: đơn lỗi hoặc mã bị trùng thì không còn mã nào vừa tạo. Đóng form đơn hoặc bỏ khối mã thì mã không được ghi. File Excel của mã vẫn nhập sau khi đơn đã lưu (cần màu, size của đơn). Dòng Excel chỉ thiếu mã hàng được nhận vào form ngay, chưa cần mã có trong danh mục.
- **Lý do:** Khiêm yêu cầu mã hàng tạo lúc lập đơn chỉ được lưu khi đơn được lưu.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng). Màn Mã hàng vẫn lưu mã ngay. API tạo đơn / sửa đơn cũ không gửi `stagedProducts` thì giữ nguyên. Client đọc `data` của POST/PUT đơn phải đọc `orderId` thay vì một số.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09 / UC10 (tạo mã hàng từ form đơn ghi cùng lúc với đơn)
- **Trạng thái:** Mở

### DEV-ALL-152 · Bỏ cảnh báo đơn thiếu bìa / NVL

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 form đơn / chi tiết đơn; xóa `OrderMissingDataAlert`
- **Tài liệu gốc ghi:** (DEV-ALL-150) form và chi tiết đơn cảnh báo khi đơn chưa có bìa cắt hoặc NVL của đơn.
- **Code đang làm:** Không còn banner "Đơn chưa có thông tin cho đơn". Khung nhập Excel Bìa / NVL ở form đơn và API `HasOrderMarkers` / `HasOrderMaterials` giữ nguyên.
- **Lý do:** Khiêm yêu cầu bỏ cảnh báo.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / DEV-ALL-150: bỏ phần cảnh báo đơn thiếu
- **Trạng thái:** Mở

### DEV-ALL-153 · File mẫu bìa cắt chỉ còn Bìa của đơn

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 form đơn (khung Excel Bìa / NVL); `ImportTemplateKinds.OrderMarkers`, file `Mau_Bia_Cua_Don.xlsx`
- **Tài liệu gốc ghi:** file mẫu định mức + bìa cắt (`spec` / `Mau_Dinh_Muc_Bia_Cat.xlsx`) gồm Thành phần, Định mức NVL, Nhóm bìa, Bìa của đơn. DEV-ALL-150 gắn link "File mẫu bìa cắt" ở form đơn tới `spec`.
- **Code đang làm:** Link "File mẫu bìa cắt" ở form đơn tải `order-markers` → chỉ sheet Bìa của đơn. File `spec` (định mức đầy đủ) vẫn dùng ở màn Định mức / tab Bìa cắt khi nhập cả bộ.
- **Lý do:** Khiêm yêu cầu mẫu bìa cắt chỉ nhập bìa của đơn, không cần nhóm bìa / định mức / thành phần.
- **Ảnh hưởng người khác:** Thái (bìa cắt) — tab Bìa cắt vẫn có thể dùng `spec` nếu cần; form đơn dùng mẫu riêng.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / DEV-ALL-150: file mẫu bìa ở form đơn chỉ còn Bìa của đơn
- **Trạng thái:** Mở

### DEV-ALL-154 · Popup kiểm tra / sửa khi nhập Bìa · NVL ở form đơn

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09 form tạo / sửa đơn; `OrderExcelImports`, `useOrderExcelImports`, `ExcelReviewModal` (thêm `orderId`), cột Bìa / NVL trong popup kiểm tra
- **Tài liệu gốc ghi:** (DEV-ALL-150) chọn file Bìa / NVL ở form đơn chỉ đọc vào form, không có bước xem / sửa trước khi giữ dữ liệu.
- **Code đang làm:** Chọn file mở `ExcelReviewModal` (sửa trực tiếp, máy chủ kiểm lại); bảng NVL khớp file mẫu (Mã NVL, Số cần, Khách cấp, Ghi chú); ô chỉ tô cam khi lỗi thật (không tô vì ghi chú Pending); cột Kết quả ghim phải; Xác nhận mới giữ trên form; nút "Xem / sửa lại"; Lưu đơn mới ghi như DEV-ALL-150. Tab Bìa cắt vẫn dùng `SpecImportModal` (xem trước rồi nhập ngay).
- **Lý do:** Khiêm yêu cầu nhập file có view / chỉnh sửa như các chỗ import khác, lỗi định dạng hiện như ô cảnh báo có tooltip; form hiển thị khớp cột file.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / DEV-ALL-150: form đơn nhập Bìa / NVL qua popup kiểm tra trước khi giữ
- **Trạng thái:** Mở

### DEV-ALL-155 · Form sửa mã hàng: ô thay thế dữ liệu cũ khi nhập Excel

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10 form sửa mã hàng; `ExcelReviewModal`, `ProductExcelImports`, `runProductImports`; BE `ExcelBundleCheckDto.Replace`, `SpecImport` Preview/Import JSON `?replace=`, `CheckAsync(replace)`
- **Tài liệu gốc ghi:** DEV-ALL-140: ô thay thế có ở `SpecImportModal`, nhập NVL của đơn, nhập công đoạn; form sửa mã hàng dùng popup kiểm tra Excel (DEV-ALL-122) chưa có ô này.
- **Code đang làm:** Form sửa mã hàng (có `productId`) hiện `ReplaceImportOption` trên popup kiểm tra; bật thì kiểm / nhập với `replace=true` (xóa dòng cũ không có trong file, trừ dòng đã dùng). Form thêm mới không hiện ô (chưa có dữ liệu cũ).
- **Lý do:** Khiêm yêu cầu chỗ sửa mã hàng cũng có "Thay thế dữ liệu cũ" như các chỗ import khác.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / DEV-ALL-140: form sửa mã hàng (popup kiểm tra) cũng có chế độ thay thế
- **Trạng thái:** Mở

### DEV-ALL-156 · Phân công công đoạn: hiện bậc thợ của công nhân

- **Ngày / Người / Task / PR:** 20/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC52 màn Phân công công đoạn (ô chọn công nhân, lọc, giao hàng loạt, xem theo công nhân); BE `EmployeeLookupDto.CurrentGradeCode`, `EmployeeRepository.LookupMembersAsync`
- **Tài liệu gốc ghi:** Report-3 UC52: danh sách công nhân chỉ gồm mã và tên.
- **Code đang làm:** Nhãn công nhân thêm bậc thợ hiện tại (`CurrentGradeCode`) nếu có, dạng `mã - tên (bậc X)`, để tổ trưởng đối chiếu với bậc của công đoạn khi phân công.
- **Lý do:** Khiêm yêu cầu.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC52, mô tả danh sách chọn công nhân
- **Trạng thái:** Mở

### DEV-ALL-157 · Giao sản lượng theo ngày: hạ số cũng chờ công nhân xác nhận

- **Ngày / Người / Task / PR:** 22/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** màn Giao sản lượng theo ngày của tổ trưởng; BE `DailyWorkAllocationService` (`NewRow`, `LowerAsync`, `Position`, `LoadPositionsAsync`), `WarehouseMessages.DailySavedPendingConfirm`
- **Tài liệu gốc ghi:** DEV-ALL-100: giao thêm chờ công nhân xác nhận; hạ số giao ghi thu hồi `ADJUSTED` đã xác nhận ngay (`ConfirmMode = LEADER`).
- **Code đang làm:** Hạ số giao phần đã xác nhận ghi phiếu thu hồi `ADJUSTED` ở trạng thái `PENDING`, `ConfirmMode = WORKER`. Công nhân xác nhận, tổ trưởng xác nhận hộ (kèm lý do) qua luồng xác nhận phiếu sẵn có. Phần hạ đang chờ được trừ vào số giao hiển thị và số còn thu hồi được; công nhân được báo. Phần hạ bớt vào phiếu giao còn chờ vẫn đóng ngay (`REJECTED`).
- **Lý do:** Khiêm yêu cầu: hạ sản lượng của công nhân vẫn phải để công nhân xác nhận, tổ trưởng cũng xác nhận hộ được.
- **Ảnh hưởng người khác:** Công nhân thấy thêm phiếu thu hồi chờ xác nhận.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / DEV-ALL-100: hạ số giao theo ngày chờ xác nhận như giao thêm
- **Trạng thái:** Mở

### DEV-ALL-158 · Chuyến xe: một xe chỉ có một chuyến đang chạy, chặn ở DB và khóa theo xe

- **Ngày / Người / Task / PR:** 22/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC35 bắt đầu chuyến xe, thủ kho xuất hàng bằng xe công ty; BE `VehicleService.PrepareTripAsync` / `StartTripAsync`, `VehicleTripConfiguration`; DB `UQ_VT_OneOpen`, `SQL/patches/2026-11-22_vehicle_trip_one_open.sql`
- **Tài liệu gốc ghi:** Xe đang có chuyến STARTED thì không bắt đầu chuyến mới, chỉ kiểm trong code.
- **Code đang làm:** Khóa `vehicle-trip:{VehicleId}` trong transaction trước khi kiểm (`StartTripAsync` nay chạy trong transaction); thêm chỉ mục unique có lọc `UQ_VT_OneOpen (VehicleId) WHERE Status = 'STARTED'`. Patch dừng và liệt kê nếu DB đã có xe với từ hai chuyến STARTED.
- **Lý do:** Khiêm yêu cầu; hai người xuất hàng cùng lúc bằng một xe có thể cùng thấy xe rảnh.
- **Ảnh hưởng người khác:** DB hiện có xe 2 với hai chuyến STARTED (chuyến 6 và 9), cần xử lý trước khi chạy patch.
- **Cần sửa trong tài liệu:**
  - [ ] NX-MTD_Database.sql (đã thêm chỉ mục), Report-3 UC35
- **Trạng thái:** Mở

### DEV-ALL-159 · Admin xem xe và trạng thái đang chạy

- **Ngày / Người / Task / PR:** 22/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** màn mới `/admin/vehicles` (Admin, chỉ đọc); BE `GET /api/v1/admin/vehicles`, `IVehicleService.GetLiveStatusAsync`, `VehicleLiveStatusDto`; FE `features/vehicle-status`
- **Tài liệu gốc ghi:** UC35 chỉ Kế toán xem danh mục xe và chuyến; Admin không có màn xem xe.
- **Code đang làm:** Admin xem danh sách xe kèm trạng thái: đang chạy (có chuyến STARTED) hay rảnh, tài xế, phiếu xuất, ngày chuyến, km đầu, km hiện tại, tình trạng xe. Lọc theo biển số / loại xe và theo đang chạy / không chạy; tự làm mới 30 giây. Xe có hơn một chuyến STARTED hiện cảnh báo.
- **Lý do:** Khiêm yêu cầu (xe không có cờ "đang chạy" riêng, trạng thái suy ra từ sổ chuyến).
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: thêm màn Admin xem trạng thái xe (UC35 hoặc UC mới)
- **Trạng thái:** Mở

### DEV-ALL-160 · Popup kiểm tra Excel: thiếu trường là lỗi, còn lỗi thì không Xác nhận / không Lưu

- **Ngày / Người / Task / PR:** 23/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; FE `ExcelReviewModal`, `useExcelReview`, `utils/excelReview` (`missingFieldsError`, `withMissingFields`, `bundleErrorCount`), `useProductFormImports.checkNoErrors`, `ProductFormModal`
- **Tài liệu gốc ghi:** DEV-ALL-122: popup báo dòng lỗi / chờ kiểm; dòng lỗi còn lại khi Xác nhận bị bỏ qua khi lưu.
- **Code đang làm:** Dòng thiếu trường bắt buộc (Thành phần: tên, loại, số chi tiết; Định mức NVL: màu, chi tiết, mã NVL; Nhóm bìa: số nhóm, chi tiết, màu; Bìa của đơn: mã hàng, nhóm, mã bìa, dài, khổ, trạng thái, tỉ lệ size; NVL của đơn: mã NVL, số cần) là lỗi ngay trên máy, không chờ máy chủ. Còn dòng lỗi thì Xác nhận bị chặn và bảng tự lọc dòng lỗi. Form Thêm mới mã hàng gọi kiểm lại file với máy chủ khi bấm Lưu; còn dòng lỗi, lỗi chéo hoặc NVL mới thiếu thông tin thì không lưu gì, form vẫn mở để sửa.
- **Lý do:** Khiêm yêu cầu: thiếu trường thì báo lỗi luôn và không cho lưu; tạo mã hàng phải đủ và không lỗi mới lưu.
- **Ảnh hưởng người khác:** Bìa của đơn bắt buộc cột Mã hàng (trước đây đơn một mã hàng được để trống).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC10, UC09 (kiểm tra dữ liệu Excel trước khi lưu)
- **Trạng thái:** Mở

### DEV-ALL-161 · Bỏ hộp hỏi thêm NVL vào danh mục

- **Ngày / Người / Task / PR:** 23/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09, danh mục NVL; FE `ExcelReviewModal` (xóa `AddMaterialsAskModal`)
- **Tài liệu gốc ghi:** DEV-ALL-123: khi Xác nhận hỏi admin có thêm NVL chưa có vào danh mục không; không thêm thì dòng dùng NVL đó bị bỏ qua.
- **Code đang làm:** Không hỏi: Xác nhận là NVL chưa có luôn được thêm vào danh mục khi lưu. NVL mới thiếu Tên (vải thiếu Khổ) thì báo lỗi, chưa Xác nhận.
- **Lý do:** Khiêm yêu cầu bỏ bảng hỏi, tự thêm NVL.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC10 (NVL chưa có trong danh mục khi nhập Excel)
- **Trạng thái:** Mở

### DEV-ALL-162 · Nhập Excel định mức tự tạo màu áo của mã hàng

- **Ngày / Người / Task / PR:** 23/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10; bảng `ProductColor`; BE `SpecImportService` (`EnsureColorsAsync`, `WithColorOnlyAsync`, `PlanAsync`, `ImportCoreAsync`), `SpecImportBuilder.ColorOnlySize`, `ProductSpecService` (`ColorIdsAsync`, kiểm / ghi định mức và nhóm bìa)
- **Tài liệu gốc ghi:** Màu – size của mã hàng lấy từ đơn hàng; định mức NVL, nhóm bìa chỉ nhận màu đã có trong đơn của mã hàng (lỗi "Màu … chưa có trong đơn hàng nào của mã hàng này").
- **Code đang làm:** Nhập Excel định mức (cả file và dữ liệu đã sửa) tạo `ProductColor` cho màu trong sheet Định mức NVL / Nhóm bìa mà mã hàng chưa có, trong cùng giao dịch với ghi định mức (lỗi thì không để lại màu). Định mức và nhóm bìa dùng được màu chưa có size; size vẫn chỉ tạo từ đơn hàng, đơn sau đó dùng lại màu theo tên. Xem trước coi màu trong file là sẽ được tạo; kiểm chéo của nút Lưu chạy lúc Nhập.
- **Lý do:** Khiêm yêu cầu: lưu mã hàng thì lưu luôn định mức NVL và nhóm bìa, không chờ Lưu đơn.
- **Ảnh hưởng người khác:** Màu gõ sai trong file Excel cũng thành màu mới của mã hàng.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC10 (định mức theo màu), quy tắc màu – size lấy từ đơn hàng
- **Trạng thái:** Mở

### DEV-ALL-163 · Nhập dòng hàng nhận mã hàng đã khai trên form đơn

- **Ngày / Người / Task / PR:** 23/11/2026 · AI theo yêu cầu của Khiêm · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09; FE `OrderImportModal`, `OrderImportButton`, `useOrderForm.stagedProducts`, `utils/orderImport.acceptStagedProducts`
- **Tài liệu gốc ghi:** DEV-ALL-151: mã hàng khai trên form đơn chỉ ghi khi Lưu đơn; hộp Nhập dòng hàng chỉ nhận mã đã có trong danh mục hoặc mã tạo trong chính hộp đó.
- **Code đang làm:** Mã hàng đã khai trên form đơn (nút thêm mã, chờ Lưu đơn) được hộp Nhập dòng hàng nhận luôn: dòng của mã đó hợp lệ, gắn vào khối mã hàng đang có, không hiện nút "Tạo mã hàng".
- **Lý do:** Khiêm yêu cầu: mã vừa thêm trong lúc tạo đơn thì không hiện tạo mã hàng nữa khi nhập số lượng màu size.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09 (nhập dòng hàng từ Excel)
- **Trạng thái:** Mở

### DEV-ALL-164 · Hint chỉ hiện khi di chuột, chữ hint ngắn gọn, giao diện gọn hơn

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** mọi màn; FE `components/common/HintTip`, `styles/global.css`, `styles/theme.ts`, `components/layout/MainLayout`, `constants/messages.ts` và `constants` của từng feature (chữ hint)
- **Tài liệu gốc ghi:** Hint / chú thích hiển thị sẵn dưới ô nhập và ở đầu modal, tab (các câu MSG và mockup trong Report-3).
- **Code đang làm:** Hint dưới ô nhập (Form.Item extra) ẩn, chỉ hiện khi di chuột vào ô; di chuột ra là ẩn kể cả khi đang nhập. Hint ở đầu modal / tab (đoạn chữ xám, khung Alert xanh) đổi thành biểu tượng (i), di chuột vào mới hiện. Rút gọn chữ khoảng 55 câu hint. Giảm cỡ chữ 15 xuống 14, chiều cao ô 38 xuống 34, khoảng cách dòng chữ và dòng bảng, menu trái 260 xuống 240; modal cách mép trên 24px.
- **Lý do:** Người dùng yêu cầu giao diện gọn, hint không chiếm chỗ.
- **Ảnh hưởng người khác:** Không. Cảnh báo trạng thái (Alert warning / error) và Alert "chưa có dữ liệu" giữ nguyên.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mockup và chữ hướng dẫn ở các màn có hint
- **Trạng thái:** Mở

### DEV-ALL-165 · Công nợ đơn hàng: Kế toán thấy tổng tiền của đơn

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC34 mở rộng (DEV-ALL-137), GBR-02; BE `OrderPaymentListItemDto.OrderAmount`, `OrderPaymentDto.OrderAmount`, `OrderPaymentService` (`ListAsync`, `GetAsync`, `LoadAsync`); FE `features/order-payment`
- **Tài liệu gốc ghi:** GBR-02: đơn giá CMT và thành tiền là dữ liệu mật. DEV-ALL-137: Kế toán không được thấy đơn giá gia công nên giá trị chốt phải nhập tay.
- **Code đang làm:** Màn đổi tên "Thanh toán đơn hàng" thành "Công nợ đơn hàng" (menu, tiêu đề). API của Kế toán trả thêm `OrderAmount` = Σ số lượng × đơn giá CMT của cả đơn; danh sách có cột "Tổng tiền đơn", chi tiết có dòng "Tổng tiền đơn". Chỉ trả tổng, không trả đơn giá từng dòng. Màn và API chỉ dành cho Kế toán nên Quản đốc không thấy; các API của Quản đốc vẫn không trả đơn giá, thành tiền.
- **Lý do:** Người dùng yêu cầu Kế toán xem được tiền cả đơn để chốt giá trị và theo dõi công nợ; Quản đốc không được xem.
- **Ảnh hưởng người khác:** Kế toán nay suy ra được đơn giá trung bình của đơn (tổng tiền / tổng số lượng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 / `NX-MTD_AI_Context.md` mục 3 tầng dữ liệu (GBR-02): Kế toán thấy tổng tiền đơn hàng
  - [ ] Report-3: tên màn "Công nợ đơn hàng"
- **Trạng thái:** Mở

### DEV-ALL-166 · Thông báo có màu theo loại, dấu * cho trường bắt buộc

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC05; FE `features/notification` (`NotificationTypeTags`, `NOTIFICATION_SOURCE_LABEL`), `utils/zodRule`, `utils/partnerRules`, `LoginPage`
- **Tài liệu gốc ghi:** Thông báo chỉ phân biệt Khẩn và "Từ quản lý" / "Hệ thống"; trường bắt buộc chỉ báo khi lưu.
- **Code đang làm:** Mỗi loại thông báo có nhãn màu riêng ở chuông, trang chủ, hộp thư: Từ quản lý xanh dương, Đơn từ tím, Kho cam, Sản xuất xanh lá, Hệ thống xanh ngọc, Khẩn đỏ. Toast thông báo khẩn hiện màu cam. Trường bắt buộc (tên, địa chỉ, điện thoại, email của khách hàng / nhà cung cấp; tên đăng nhập, mật khẩu) có dấu * đỏ ở nhãn.
- **Lý do:** Người dùng yêu cầu dễ phân biệt loại thông báo và biết trường nào bắt buộc.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC05 (hiển thị thông báo), mockup form Thêm khách / Nhà cung cấp
- **Trạng thái:** Mở

### DEV-ALL-167 · Sổ xe: bỏ ô Xăng (lít) khi kết thúc chuyến

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC35, MSG30 (cảnh báo xăng vượt định mức); FE `TripCompleteModal`, `vehicle-log/constants`; BE `CompleteVehicleTripDtoValidator`, `WarehouseMessages.FuelBothRequired` (xóa)
- **Tài liệu gốc ghi:** Kết thúc chuyến nhập Km cuối, Xăng (lít), Tiền xăng; có xăng thì phải có tiền xăng và ngược lại; xăng vượt định mức × (1 + dung sai) thì cảnh báo MSG30.
- **Code đang làm:** Form kết thúc chuyến chỉ còn Km cuối (bắt buộc) và Tiền xăng (tùy chọn). BE bỏ quy tắc "cả hai hoặc không"; vẫn nhận `FuelLiters` tùy chọn (không có thì để trống). Cột `VehicleTrip.FuelLiters` giữ nguyên trong DB. Vì UI không còn gửi số lít nên cảnh báo xăng vượt định mức (MSG30) không còn được kích hoạt từ màn này; báo cáo kế toán Xe vẫn có cột Tổng xăng (lít) nhưng sẽ là 0 / trống với chuyến mới.
- **Lý do:** Người dùng yêu cầu bỏ trường Xăng (lít) ở Sổ xe và nhiên liệu.
- **Ảnh hưởng người khác:** Báo cáo kế toán (UC36) cột Tổng xăng (lít) và định mức xăng của xe không còn dữ liệu mới.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC35 (form kết thúc chuyến), MSG30; UC36 (cột Tổng xăng)
- **Trạng thái:** Mở

### DEV-ALL-170 · Trang chủ theo vai trò

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC21 (tiến độ đơn), trang chủ; BE `HomeDashboardService` (partial theo role), `HomeController` ở folder Admin / Manager, `HomeModule`; FE `features/dashboard` (`AdminHome`, `ManagerHome`, `StatTile`, `OrderProgressPie`)
- **Tài liệu gốc ghi:** Trang chủ Giám đốc / Quản đốc là bảng Tiến độ đơn hàng (UC21) kèm khối Doanh thu của Giám đốc; các vai trò khác không có trang chủ riêng.
- **Code đang làm:** Mỗi role một API `GET /api/v1/<role>/home` (Admin, Manager, Accountant, WarehouseKeeper, TeamLeader gồm tổ phó, QaQc, Worker, Electrician), logic ở `HomeDashboardService` (chỉ đọc, dùng lại service tiến độ đơn, tổng hợp chi phí, hộp đơn từ, chấm công, NVL chờ nhận, lương tạm tính, suất ăn). Giám đốc: đơn giá và bảng lương chờ duyệt, đơn đang SX, doanh thu / chi phí tháng so tháng trước, lưới biểu đồ tròn tiến độ đơn. Quản đốc: phiếu nhập NVL, đơn từ chờ duyệt, tổ chưa có tổ trưởng điểm danh 08:00, lưới tiến độ đơn, 5 đơn từ mới nhất. Kế toán: lượt thiếu chấm công tháng, mã hàng thiếu / bị trả đơn giá, đơn mua chưa thanh toán đủ, đơn chưa chốt giá trị, tình trạng chi phí / lương. Thủ kho: NVL chờ nhận, lệnh cắt chưa cấp vải, đơn xin chờ cấp, bàn giao chờ nhận. Tổ cắt: phiếu cấp vải chờ nhận, đã cắt chưa bàn giao BTP, lệnh xong chưa trả vải thừa, biểu đồ tròn lệnh cắt đang mở. Tổ may: KPI hôm nay, phiếu BTP chờ nhận (cảnh báo chặn khi còn công đoạn chưa phân công), giao việc chờ xác nhận, suất ăn tổ. QA/QC: hàng trên chuyền chưa kiểm, hoàn thiện chưa nhập kho, bàn giao thành phẩm chờ kho. Công nhân: lương tạm tính hôm nay / từ đầu tháng (ghi rõ số tạm tính, ẩn nếu không khoán sản phẩm), phiếu lương đã duyệt mới nhất, việc chờ xác nhận, phiếu lỗi 7 ngày, suất ăn hôm nay. Cơ điện: đơn từ do mình tạo còn mở hiện như ticket. Biểu đồ tròn chia số đặt theo vị trí hiện tại của hàng: Cắt, May, QC, Giao, chưa cắt. Bỏ bảng tiến độ đơn cũ (ô "gồm đơn đã đóng"), khối doanh thu và bảng KPI tổ ở trang chủ (màn Doanh thu và màn KPI vẫn còn).
- **Lý do:** Người dùng gửi mockup trang chủ theo vai trò và yêu cầu làm theo; chia nhiều đợt.
- **Ảnh hưởng người khác:** Ô mockup chưa có nghiệp vụ được thay bằng số gần nhất: QA/QC "hàng trên chuyền chưa kiểm" (đã cấp may − hoàn thiện − hủy) thay "lô chờ kiểm"; công nhân không có "còn X giờ phản đối" phiếu lỗi (chưa có luồng phản đối); cơ điện chỉ xem đơn từ như ticket, không có nút Close; công nhân chưa đăng ký suất ăn nhanh ngay trên trang chủ (bấm vào mở màn Suất ăn); thủ kho / tổ cắt chưa có "vải đang giữ" từng lệnh.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC21 và mockup trang chủ theo vai trò
- **Trạng thái:** Mở

### DEV-ALL-171 · Hòa vốn: tính cả hai cách chia định phí, popup kiểm dữ liệu đầu vào, chi tiết mã hàng

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC11, GBR-17, MSG25/MSG26; bảng `BreakEvenResult` (`UQ_BER`), patch `SQL/patches/2026-11-24_break_even_both_bases.sql`; BE `FinanceService` (`CalculateAsync`, `BuildEntitiesAsync`, `LabourShares`, `GetBreakEvenInputsAsync`), `BreakEvenCalculateDto` (bỏ `AllocationBasis`), `BreakEvenResultDto.SharePct`, `BreakEvenInputsDto`, API `GET /api/v1/admin/break-even/inputs`, Excel ghi nhãn tiếng Việt; FE `features/break-even` (`BreakEvenCalculateModal`, `BreakEvenResultTable`, `BreakEvenSummaryCard`, `BreakEvenDetailModal`, `utils/pivotResults`); tài liệu `docs/HUONG_DAN_HOA_VON.md`
- **Tài liệu gốc ghi:** SRS 6.1: Admin chọn cách phân bổ định phí (field 3) rồi Tính; DEV-MI-13-1: mỗi lần tính một cách (OUTPUT hoặc LABOUR_HOURS), mã hàng không có giờ công dùng tỉ lệ sản lượng (tổng định phí chia có thể khác định phí tháng). `UQ_BER (PeriodId, CalculatedAt, ProductId)`.
- **Code đang làm:** Bỏ ô chọn cách. Mỗi lần tính lưu 2 dòng / mã hàng (OUTPUT và LABOUR_HOURS) cùng `CalculatedAt`; `UQ_BER` thành `(PeriodId, CalculatedAt, ProductId, AllocationBasis)`. Tỉ lệ giờ công sau khi lấy tỉ lệ sản lượng cho mã không có giờ thì chuẩn hóa để tổng = 100%. Popup Tính hiện 4 mục đầu vào (bảng lương đã duyệt, chi phí tháng, thành phẩm nhập kho, giờ công); ba mục đầu thiếu thì khóa nút Tính, giờ công thiếu chỉ cảnh báo. Bảng kết quả mỗi mã hàng một dòng, hai nhóm cột theo sản lượng / theo giờ công, có khối tổng quan lần tính; bấm dòng mở popup chi tiết (SRS 6.2) có công thức, tỉ lệ chia, thanh % đạt. Lịch sử cũ (một cách / lần) vẫn đọc được, cách còn lại hiện trống. Thêm file hướng dẫn số liệu.
- **Lý do:** Người dùng yêu cầu gộp hai cách cho gọn (chọn: tính cả hai và so sánh), thiết kế lại popup tính và làm tài liệu số liệu.
- **Ảnh hưởng người khác:** Minh (MI-13): đổi công thức chia giờ công và DTO tính; DB cần chạy patch trước khi chạy BE mới.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC11, §6.1 (bỏ ô chọn cách, thêm kiểm dữ liệu đầu vào), §6.2 (chi tiết hai cách)
  - [ ] `NX-MTD_AI_Context.md` mục 12: chốt cách phân bổ định phí = tính cả hai
  - [ ] `NX-MTD_Database.sql` / `_Mo_ta.md`: `UQ_BER` thêm `AllocationBasis`
- **Trạng thái:** Mở

### DEV-ALL-172 · Hòa vốn: tháng đã khóa sổ chỉ cảnh báo, không chặn

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC11, GBR-10, GBR-17; BE `BreakEvenInputsDto.PeriodLocked`, `FinanceService.GetBreakEvenInputsAsync`; FE `BreakEvenCalculateModal`
- **Tài liệu gốc ghi:** GBR-10: dữ liệu tháng đã khóa không sửa, nhập hay tính lại được (gồm hòa vốn). GBR-17: hòa vốn chỉ tính khi bảng lương tháng đã duyệt.
- **Code đang làm:** Duyệt bảng lương khóa luôn kỳ kế toán (`PayrollService.ApproveAsync`), nên mọi tháng đủ điều kiện GBR-17 đều đã khóa. Hai quy tắc mâu thuẫn nếu chặn; code ưu tiên GBR-17: vẫn tính được nhiều lần, popup hiện cảnh báo "tháng đã khóa sổ", mỗi lần tính lưu thêm một bộ kết quả như cũ. GBR-10 áp dụng cho dữ liệu nguồn (chấm công, sản lượng, chi phí, lương).
- **Lý do:** Người dùng chọn "tính được nhiều lần, cảnh báo khi tháng đã khóa" sau khi mình chỉ ra mâu thuẫn.
- **Ảnh hưởng người khác:** Không.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: GBR-10 bỏ "break-even" khỏi cột dữ liệu bị chặn, hoặc đổi GBR-17 / luồng khóa tháng
- **Trạng thái:** Mở

### DEV-ALL-173 · Sổ xe: tiền xăng bắt buộc có ảnh hóa đơn

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC35; BE `VehicleService.CompleteTripAsync` (`HasFuelReceiptAsync`), `WarehouseMessages.FuelReceiptRequired`; FE `TripCompleteModal`, `vehicle-log/constants`
- **Tài liệu gốc ghi:** Ảnh phiếu xăng (FuelReceipt) là tùy chọn, đính kèm sau ở danh sách chuyến xe.
- **Code đang làm:** Nhập tiền xăng ở bước Kết thúc chuyến thì phải có ít nhất một ảnh FuelReceipt đang hiệu lực (chưa bị gỡ) gắn vào chuyến. Popup hiện khung tải ảnh ngay khi có tiền xăng; thiếu ảnh thì báo lỗi dưới ô tiền xăng và không lưu. BE kiểm lại (nguồn sự thật), lỗi `VEHICLE_TRIP_INVALID` kèm field `fuelCost`. Không nhập tiền xăng thì không cần ảnh. Các chuyến đã kết thúc trước đây không bị ảnh hưởng.
- **Lý do:** Người dùng yêu cầu: nhập tiền xăng thì bắt buộc phải có ảnh.
- **Ảnh hưởng người khác:** Kế toán (ghi chuyến, Sổ xe) phải chụp / tải ảnh trước khi lưu chuyến có tiền xăng.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC35 (kết thúc chuyến: ảnh hóa đơn xăng bắt buộc khi có tiền xăng)

### DEV-ALL-168 · Bộ Use Case v26: 73 UC, đánh số lại, thêm 6 UC cho chức năng code đã có

- **Ngày / Người / Task / PR:** 23/11/2026 · Claude (AI) theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** `NX-MTD_Danh_sach_Use_Case_v26.docx`, `NX-MTD_4.2_Use_Cases_VI.docx` / `_EN.docx`, bộ sơ đồ `NX-MTD_UC_Diagrams_v26_VI_EN` (thư mục `Đồ Án/File_visual/UC/v26`); mọi chỗ trong Report-3 và file này tham chiếu số UC
- **Tài liệu gốc ghi:** Bộ UC v26 (28/10/2026) có 67 UC. Nhật ký thay đổi, bìa cắt theo đơn, thanh toán đơn hàng khách, cấu hình giờ suất ăn, Admin xem xe và AI gợi ý bậc thợ chưa có UC riêng (nằm lẫn trong UC19, UC31, UC32, UC67, UC40, UC55) hoặc không được nhắc.
- **Code đang làm:** Các chức năng trên đã chạy (DEV-ALL-85 và DEV-ALL-115 bìa cắt, DEV-ALL-137 thanh toán đơn hàng, DEV-ALL-148 AI gợi ý bậc, DEV-ALL-159 Admin xem xe, màn Cấu hình suất ăn và Nhật ký thay đổi của Admin). Bộ UC được sửa theo code: thêm 6 UC và đánh số lại 73 UC theo thứ tự xếp cạnh UC liên quan (UC01–UC20 giữ nguyên).
  - **UC mới (số mới):** UC21 Xem nhật ký thay đổi dữ liệu (Admin) · UC33 Quản lý bìa cắt theo đơn (Manager, Admin kế thừa) · UC35 Quản lý thanh toán đơn hàng khách (Accountant) · UC39 Cấu hình giờ nhắc và giờ chốt suất ăn (Admin) · UC45 Xem xe và trạng thái đang chạy (Admin) · UC61 AI gợi ý bậc thợ cho tổ (Team Leader; actor phụ mới **AI service**, hiện dùng Gemini).
  - **Đổi số UC cũ của v26 sang số mới:** UC21–UC31 → UC22–UC32; UC32 → UC34; UC33–UC35 → UC36–UC38; UC36–UC40 → UC40–UC44; UC41–UC55 → UC46–UC60; UC56–UC67 → UC62–UC73 (ví dụ Quản lý KPI UC22 → UC23, Quản lý phiếu xuất kho UC50 → UC55, Đồng bộ chấm công UC66 → UC72). Bảng đầy đủ nằm trong `CHANGELOG_v26_vi.md`.
  - **UC07, UC08 (đơn từ), giữ theo tài liệu, code làm khác:** (1) đơn bổ sung NVL: tài liệu cho Manager và Team Leader tạo, code cho Team Leader, Team Deputy và Warehouse Keeper tạo, Manager không tạo được; (2) đơn báo NVL lỗi: tài liệu ghi Warehouse Keeper tạo từ phiếu nhập (UC47), code chỉ cho Team Leader / Team Deputy tổ Cắt tạo, phiếu nhập không có luồng này; (3) đơn cắt bù: tài liệu ghi hoàn thành khi hàng cắt bù đã nhập kho, code chỉ cho Manager bấm Hoàn thành thủ công (`ReplacementCuttingRequestHandler.AllowManualComplete = true`), mỗi đơn gắn đúng một phiếu hàng hỏng Scrap. Đã bổ sung vào mô tả UC07, UC08 phần code có mà tài liệu thiếu: Manager duyệt đơn NVL lỗi thì hệ thống tự tạo đơn xin NVL (đủ tồn) hoặc đơn Mua NVL (thiếu tồn); bỏ quan hệ extend UC07 → UC47 và UC07 → UC67 khỏi bảng quan hệ và sơ đồ (hệ thống không tự tạo đơn từ khi lập phiếu nhập hay ghi hàng hỏng); liên hệ giữa UC08 với UC50, UC23, UC36, UC27 chỉ nằm trong mô tả UC, bảng quan hệ chỉ dùng include / extend chuẩn UML.
  - **Luồng "UC này dẫn sang UC kia", tài liệu và code lệch (rà 23/11/2026, đã sửa mô tả UC theo code):** (1) đơn NVL giao thiếu (UC47, UC49 → UC07): tài liệu ghi hệ thống tự lập khi phiếu nhập có dòng nhận ít hơn số còn thiếu (UC49 ghi "từ lúc Warehouse Keeper gửi phiếu"), code chỉ lập sau khi Manager **xác nhận** phiếu và chỉ khi đơn đã đủ số lần giao dự kiến (`DeliveryCountGuard`, `MaterialReceiptService.HandleShortageAsync`, DEV-ALL-94 / 95), khi đó lập cho mọi NVL còn thiếu của đơn kể cả NVL chưa về lần nào; (2) hủy phần thiếu (UC08 → UC27): tài liệu ghi hệ thống tự lập đơn mua mới ở trạng thái Chờ chốt cho phần bị hủy, code không tự tạo đơn mua (chỉ `PurchaseOrderService` tạo đơn mua, Manager tạo tay); hủy phần thiếu chỉ đóng thiếu dòng đơn mua / giảm NVL khách cấp; (3) đơn xin bán thành phẩm (UC08 → UC50, UC23): tài liệu ghi thiếu tồn thì Warehouse Keeper chuyển phần thiếu cho Manager ra lệnh cắt, còn một phần thì cấp phần có và chuyển phần thiếu, code chặn ngay lúc tạo đơn nếu số xin vượt số bộ khả dụng trong kho (DEV-ALL-110), không có bước chuyển phần thiếu. (4) đơn mua NVL (UC27): tài liệu ghi Warehouse Keeper tạo, code do Manager tạo (`Manager/PurchaseOrdersController`), Warehouse Keeper chỉ xem đơn mua để chọn khi lập phiếu nhập; (5) phiếu cấp vải cho tổ Cắt (UC50): tài liệu ghi tạo từ phiếu yêu cầu bán thành phẩm của tổ May, code tạo từ đơn xin NVL của Team Leader (chọn theo lệnh cắt). Các luồng khớp: ghi hàng hủy không tự tạo đơn mà mở form đơn cắt bù (UC67), duyệt đơn cắt bù → nút Xử lý ngay mở form lập lệnh cắt bù (UC23), đơn chấm công bù đã duyệt → Accountant chấm hộ (UC36), xác nhận giao hàng → đơn Đã giao đủ (UC57 → UC09).
  - **Đối chiếu lần 2 (24/11/2026, sau khi merge main), đã sửa mô tả UC theo code:** UC05, UC07, UC08, UC09, UC10, UC11, UC12, UC15, UC16, UC22, UC23, UC29, UC32, UC35, UC43, UC44, UC48, UC52, UC55, UC56, UC62, UC64, UC67, UC71 (mã hàng chỉ có mã và ảnh; định mức NVL theo màu áo; phiếu xuất do Manager lập, Warehouse Keeper xuất; hòa vốn chạy hai cách chia định phí; danh mục NVL mã tự sinh; thanh toán đơn mua nhiều lần; giao việc chỉ trong ngày, v.v.). Sơ đồ UC32 (Admin), UC56 (Warehouse Keeper) đã sửa theo actor mới. Thêm 3 UC job hệ thống: UC74 kiểm tra nguy cơ trễ đơn hàng (JOB-04), UC75 tự xác nhận phiếu giao việc quá hạn (DEV-ALL-101), UC76 dọn thông báo, ảnh và tệp quá hạn (JOB-05); bộ UC thành 76 UC, số cũ không đổi. UC09 và UC33 viết lại theo code: Manager xem chi tiết đơn rồi chỉnh bìa cắt (UC33) và NVL của đơn (tab NVL của đơn, thuộc UC09); UC09 không còn tự tính NVL khi lưu đơn. Tách UC77 Quản lý NVL của đơn khỏi UC09 (tab NVL của đơn trong chi tiết đơn, UC77 «extend» UC09); bộ UC thành 77 UC.
  - **UC thông báo và UC hệ thống (rà 23/11/2026, đã sửa mô tả UC theo code):** (1) thông báo đẩy (FCM) chưa làm, `PushStatus` luôn `SKIPPED`: UC02, UC05 chỉ còn thông báo trong hộp thư trên web; (2) UC24 ghi "dùng lại mẫu câu có sẵn" nhưng màn gửi thông báo không có mẫu câu, chỉ có nội dung (tối đa 1000 ký tự), mức Thường / Khẩn và phạm vi toàn xưởng / tổ / role, loại người gửi và người đã nghỉ, bắt buộc có người nhận; (3) UC72: đồng bộ chấm công do agent console chạy trên máy Ronald Jack Pro (đọc `RJData.mdb` bằng OleDb, gửi lô kèm khóa agent, theo mốc `CheckInOut.ID`, chu kỳ `ATTENDANCE_SYNC_MINUTES` mặc định 10 phút) chứ không phải hệ thống đọc CSDL SQL; quá ngưỡng (`AttendanceAlertMinutes`, mặc định 30 phút) không đồng bộ chỉ hiện cảnh báo trên màn bảng công và ghi log (`AttendanceSyncMonitorJob`), không gửi thông báo, nên UC05 bỏ "đồng bộ chấm công lỗi" khỏi nguồn thông báo; (4) UC73: nhắc 08:15 là thông báo trong hộp thư gửi Team Leader của tổ chưa xác nhận, mỗi tổ một lần; UC39: giờ nhắc phải sớm hơn giờ chốt; (5) việc nền có trong code mà tài liệu chưa nhắc, đã thêm vào mô tả: JOB-04 lúc 17:00 đặt cờ nguy cơ trễ và báo Admin, Manager ngày đầu gắn cờ (UC25), `WorkAllocationAutoConfirmJob` mỗi 5 phút tự xác nhận phiếu giao việc quá 60 phút công nhân chưa xác nhận (UC64, UC71, DEV-ALL-101), JOB-05 lúc 01:00 xóa thông báo quá 90 ngày (UC05); các việc dọn ảnh mã hàng (02:00) và tệp chứng từ (02:30) chỉ ghi ở danh sách actor, chưa thành UC riêng.
  - **Đánh số lại 24/11/2026 (79 UC):** thêm UC10 Xem chi tiết đơn hàng, UC13 Chia dòng đơn hàng cho tổ may; UC11 Quản lý bìa cắt theo đơn và UC12 Quản lý NVL của đơn «extend» UC10. UC01–UC09 giữ nguyên; UC10–UC32 (bản 73 UC) thành UC14–UC36; UC33 thành UC11; UC34–UC76 thành UC37–UC79; UC77 thành UC12. **Mọi số UC trong mục DEV-ALL-168 ở các bullet phía trên là số của bản 73 UC (trước khi đánh số lại)**; bảng đổi số bên dưới có thêm cột số hiện hành.
  - **Đánh số lại lần 2, 24/11/2026 (81 UC):** thêm UC07 Xem trang chủ theo vai trò (DEV-ALL-170, include UC01) và UC29 Quản lý lệnh cắt (tách khỏi UC28 Quản lý KPI; lệnh cắt có màn và API riêng); UC09 Xử lý đơn từ, UC37 Duyệt đơn giá công đoạn, UC46 Duyệt bảng lương thành UC độc lập (không còn «extend» vì mở trực tiếp từ menu riêng); sơ đồ User dùng «include» tới UC01. Từ số của bản 79 UC: UC01–UC06 giữ nguyên, UC07–UC27 thành UC08–UC28, UC28–UC79 thành UC30–UC81. **Các số UC trong bullet "Đánh số lại (79 UC)" ngay phía trên là số của bản 79 UC.** Bảng đổi số bên dưới có thêm cột số hiện hành (81 UC).
  - **Đánh số lại lần 3, 24/11/2026 (83 UC):** thêm UC55 Xử lý đơn NVL giao thiếu (màn "Thiếu NVL khi nhập", `ShortDeliveriesController`, DEV-ALL-94) và UC58 Xem bán thành phẩm tổ may đang giữ (màn "BTP của tổ may", `PieceHoldingsController`); cả hai có menu riêng nên là UC độc lập. Từ số của bản 81 UC: UC01–UC54 giữ nguyên, UC55–UC56 thành UC56–UC57, UC57–UC81 thành UC59–UC83. **Các số UC trong bullet "lần 2" ngay phía trên là số của bản 81 UC.** Bảng đổi số bên dưới có thêm cột số hiện hành (83 UC).
  - **Đánh số lại lần 4, 24/11/2026 (84 UC):** thêm UC52 Xem NVL chờ nhận (màn "NVL chờ nhận", `IncomingMaterialsController` của Warehouse Keeper, có menu riêng); UC01–UC51 giữ nguyên, UC52–UC83 (bản 83 UC) thành UC53–UC84. **Các số UC trong bullet "lần 3" ngay phía trên là số của bản 83 UC.** Bảng đổi số bên dưới có thêm cột số hiện hành (84 UC).
  - **Xem lại UC22 và UC24 (24/11/2026, số UC của bản 84 UC):** UC22 đổi tên "Quản lý hồ sơ nhân viên", bỏ phần đổi bậc thợ (làm ở UC68, `GradeEvaluationsController` set / apply / reject) và sửa phạm vi của Manager theo `EmployeeScope` (không xem Admin và Accountant; `CanAssign` chặn gán role Admin, Manager, Accountant). UC24: khóa / mở khóa / cấp lại mật khẩu nằm trong thẻ Tài khoản của chi tiết nhân viên (`EmployeesController` `{id}/account/*`, `AccountAdminService`), không có màn hình hay API tài khoản riêng nên UC24 «extend» UC22 và UC23. **Chưa có code cho UC25 Quản lý role** (không có controller hoặc màn hình role; role là danh sách cố định `ROLE_LABEL` / `RoleCodes`).
  - **Đánh số lại lần 5, 24/11/2026 (83 UC):** bỏ UC25 Quản lý role (code không có controller hay màn hình role); từ số của bản 84 UC: UC01–UC24 giữ nguyên, UC26–UC84 thành UC25–UC83. **Các số UC trong các bullet "lần 4" và "Xem lại UC22 và UC24" phía trên là số của bản 84 UC.** Bảng đổi số bên dưới có thêm cột số hiện hành (83 UC). UC25 cũ không có số trong báo cáo cũ nên không có dòng riêng trong bảng.
  - **Đánh số lại lần 6, 24/11/2026 (82 UC):** gộp UC22 Quản lý hồ sơ nhân viên và UC23 Quản lý nhân sự thành UC22 Quản lý nhân viên (một màn Nhân viên, `EmployeesController` của Admin và Manager, khác nhau ở `EmployeeScope`); từ số của bản 83 UC: UC01–UC22 giữ nguyên, UC23 gộp vào UC22, UC24–UC83 thành UC23–UC82. **Các số UC trong các bullet "lần 5" ngay phía trên là số của bản 83 UC.** Bảng đổi số bên dưới có thêm cột số hiện hành (82 UC), UC23 cũ ghi UC22.
  - **Sửa mô tả cho khớp code:** UC04 (User tự sửa ngày sinh, SĐT), UC17 (Manager thêm, đổi role, cho nghỉ việc, đặt bậc trực tiếp), UC38 (cũ UC35) và UC73 (cũ UC67) (hệ thống tự chốt suất ăn 08:30), UC70 (cũ UC64) (có lương tạm tính), cùng nhiều UC được bổ sung chức năng còn thiếu.
- **Lý do:** Người dùng yêu cầu đối chiếu UC với chức năng thực tế của hệ thống và đánh số lại.
- **Ảnh hưởng người khác:** Các mục cũ trong file này dùng số UC của Report-3 / `NX-MTD_Tong_hop_Use_Case.md` (ví dụ UC35 là chuyến xe, UC09 là đơn hàng), **không phải** số v26 mới. Theo mục 8.1 không sửa mục cũ nên chúng giữ nguyên số; khi sửa Report cuối kỳ phải đối chiếu qua tên UC, không qua số. Bảng đổi số Report-3 → v26 mới nằm ngay dưới mục này.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 mục 4.2 và các mục tham chiếu số UC: dùng bộ 73 UC mới
  - [ ] Các mục DEV có ghi "UC mới" hoặc "UC chưa có" (DEV-ALL-159, DEV-ALL-148, DEV-ALL-137, DEV-ALL-85, DEV-ALL-115): đã có UC tương ứng (UC45, UC61, UC35, UC33), đánh dấu khi sửa Report
  - [ ] Danh sách actor của Report: thêm actor hệ thống AI service
  - [ ] Report-3 UC02, UC05, UC24, UC72, UC73: sửa theo code (không có thông báo đẩy, không có mẫu câu, agent đồng bộ chấm công, cảnh báo đồng bộ chỉ trên màn hình); hoặc làm FCM và mẫu câu nếu giữ nguyên Report
  - [ ] Report-3 UC08, UC27, UC47, UC49, UC50: sửa theo code năm luồng đã nêu (bộ UC v26 đã sửa; Report-3 chưa)
  - [ ] Report-3 UC07, UC08: chốt lại ba điểm tài liệu và code đang khác (đơn bổ sung NVL, báo NVL lỗi, hoàn thành đơn cắt bù); sửa tài liệu hoặc sửa code
- Rà soát mô tả UC với code: sửa UC05/UC78 (có thông báo Admin khi đồng bộ chấm công quá hạn), UC10 (luồng trạng thái đơn), UC16, UC40, UC43 (không có xuất MISA). Chỉ sửa tài liệu, không đổi code.
- Đối chiếu sau merge main (25/11/2026): UC10, UC12, UC13, UC34 ghi nhập Excel sửa được trong popup kiểm tra (DEV-ALL-176 đến 179); cập nhật User_Requirements.docx theo bản 4.2 EN (82 UC), actor, ma trận phân quyền và hình sơ đồ.
- Rà soát mô tả UC với code (tiếp, 25/11/2026): sửa UC10, UC47, UC55, UC56, UC58 đến UC61, UC63, UC64, UC66, UC73 theo code kho và sản xuất. Chỉ sửa tài liệu.
- Chốt các điểm ⚠ theo code (25/11/2026): UC10, 18, 21, 26, 31, 41, 43, 58, 63, 65, 66, 68, 69, 73, 75, 79; trả bán thành phẩm (UC58) không gắn mốc đơn hoàn thành; viết gọn UC08, UC09, UC27, UC58, UC73. Chỉ sửa tài liệu.
  - **Đồng bộ UC với DEV-ALL-182..190 (27/11/2026):** UC01 (đăng nhập luôn về trang chủ), UC07 và UC26 (tổ trưởng may xem chỉ tiêu KPI của tổ), UC22, UC31 (đơn mua sửa trong 24 giờ, không đổi nhà cung cấp), UC34 (đơn giá bắt buộc, nhập Excel luôn lấy cột TIỀN), UC38 (giá trị chốt nhập một lần, sửa trong 24 giờ), UC43 và UC45 (kiểm file, popup xem trước), UC46 (giá trị thực tế nút riêng, ảnh chứng từ mỗi lần thanh toán, tối đa 20 ảnh), UC60 và UC74 (QA/QC thuộc tổ may, bàn giao toàn bộ), UC70 và UC71 (xác nhận hộ theo công nhân), UC73 (người gây hỏng chỉ là Worker); cập nhật cả 4 file UC và CHANGELOG_v26_vi.md.
- **Trạng thái:** Mở

#### Bảng đổi số: UC trong code và các mục DEV cũ (Report-3, bản v25, UC01–UC62) → bộ UC v26 mới (73 UC)

- **Cách dựng:** chú thích UCnn trong code (BE, FE) và các mục DEV dùng hệ số của bản v25 (62 UC; mục DEV còn ghi "UC37–UC62" cho bản v25, UC61 là đồng bộ chấm công, UC62 là nhắc suất ăn). Changelog v26 ghi v26 chỉ thêm 5 UC (UC11, UC19, UC20, UC28, UC31 của v26) và không bỏ UC nào (62 + 5 = 67), nên số v25 → v26 tính được theo thứ tự; sau đó áp bảng đánh số lại 73 UC. Tên UC ở cột 2 đã đối chiếu với chú thích trong code cho từng dòng; UC01, UC02, UC53, UC62 không có chú thích nên chỉ dựa vào thứ tự.
- **Cách dùng:** đọc số UC trong mục cũ ở cột 1, tra tên ở cột 2 rồi lấy số mới ở cột 4. Các mục DEV cũ không bị sửa.
- **UC của bản 73 UC không có số cũ (v25):** UC11 Quản lý thông tin khách hàng, UC19 Quản lý tài khoản, UC20 Quản lý role, UC29 Quản lý danh mục NVL, UC32 Quản lý thành phần và thông số mã hàng (5 UC thêm ở v26) và 6 UC thêm ở DEV-ALL-168 (UC21, UC33, UC35, UC39, UC45, UC61). Chức năng của chúng trước đây nằm lẫn trong UC09, UC10, UC16–UC18, UC38 hoặc được ghi "UC mới" trong các mục DEV.
- **Ngoại lệ cần đọc theo ngữ cảnh:** (1) vài mục rất cũ (Phase N, DEV-ALL đầu tiên) ghi "UC13–UC14 (tổ)", "UC15–UC16 (bậc thợ)", "UC13 (phiếu nhập)", "UC43 (phiếu xuất hàng)" không khớp hệ số v25; hãy đọc theo tên chức năng trong mục đó. (2) Một số mục viết "UC22 (KI-11)" là sửa số liệu sau hạn (UC26 mới), còn "UC19 / UC21 (KPI)" là Quản lý KPI (UC23 mới) và Theo dõi tiến độ (UC25 mới).
| UC trong code / mục cũ | Tên UC (theo v26 mới) | UC v26 (28/10) | UC v26 mới (73 UC) | UC hiện hành (79 UC, từ 24/11/2026) | UC hiện hành (81 UC, từ 24/11/2026, lần 2) | UC hiện hành (83 UC, lần 3) | UC hiện hành (84 UC, lần 4) | UC hiện hành (83 UC, lần 5) | UC hiện hành (82 UC, lần 6) |
|---|---|---|---|---|---|---|---|---|---|
| UC01 | Đăng nhập | UC01 | **UC01** | **UC01** | **UC01** | **UC01** | **UC01** | **UC01** | **UC01** |
| UC02 | Đăng xuất | UC02 | **UC02** | **UC02** | **UC02** | **UC02** | **UC02** | **UC02** | **UC02** |
| UC03 | Đổi mật khẩu | UC03 | **UC03** | **UC03** | **UC03** | **UC03** | **UC03** | **UC03** | **UC03** |
| UC04 | Xem thông tin cá nhân | UC04 | **UC04** | **UC04** | **UC04** | **UC04** | **UC04** | **UC04** | **UC04** |
| UC05 | Xem thông báo | UC05 | **UC05** | **UC05** | **UC05** | **UC05** | **UC05** | **UC05** | **UC05** |
| UC06 | Xem phiếu lương | UC06 | **UC06** | **UC06** | **UC06** | **UC06** | **UC06** | **UC06** | **UC06** |
| UC07 | Quản lý đơn từ | UC07 | **UC07** | **UC07** | **UC08** | **UC08** | **UC08** | **UC08** | **UC08** |
| UC08 | Xử lý đơn từ | UC08 | **UC08** | **UC08** | **UC09** | **UC09** | **UC09** | **UC09** | **UC09** |
| UC09 | Quản lý đơn hàng | UC09 | **UC09** | **UC09** | **UC10** | **UC10** | **UC10** | **UC10** | **UC10** |
| UC10 | Quản lý sản phẩm (mã hàng) | UC10 | **UC10** | **UC14** | **UC15** | **UC15** | **UC15** | **UC15** | **UC15** |
| UC11 | Tính điểm hòa vốn và giá trị thặng dư | UC12 | **UC12** | **UC16** | **UC17** | **UC17** | **UC17** | **UC17** | **UC17** |
| UC12 | Xem tổng hợp chi phí | UC13 | **UC13** | **UC17** | **UC18** | **UC18** | **UC18** | **UC18** | **UC18** |
| UC13 | Xuất báo cáo ra Excel | UC14 | **UC14** | **UC18** | **UC19** | **UC19** | **UC19** | **UC19** | **UC19** |
| UC14 | Quản lý nhà cung cấp | UC15 | **UC15** | **UC19** | **UC20** | **UC20** | **UC20** | **UC20** | **UC20** |
| UC15 | Quản lý danh mục bậc thợ | UC16 | **UC16** | **UC20** | **UC21** | **UC21** | **UC21** | **UC21** | **UC21** |
| UC16 | Cập nhật hồ sơ và bậc thợ nhân viên | UC17 | **UC17** | **UC21** | **UC22** | **UC22** | **UC22** | **UC22** | **UC22** |
| UC17 | Quản lý nhân sự | UC18 | **UC18** | **UC22** | **UC23** | **UC23** | **UC23** | **UC23** | **UC22** |
| UC18 | Quản lý tổ | UC21 | **UC22** | **UC26** | **UC27** | **UC27** | **UC27** | **UC26** | **UC25** |
| UC19 | Quản lý KPI | UC22 | **UC23** | **UC27** | **UC28** | **UC28** | **UC28** | **UC27** | **UC26** |
| UC20 | Quản lý thông báo | UC23 | **UC24** | **UC28** | **UC30** | **UC30** | **UC30** | **UC29** | **UC28** |
| UC21 | Theo dõi tiến độ, chất lượng và báo cáo sản xuất | UC24 | **UC25** | **UC29** | **UC31** | **UC31** | **UC31** | **UC30** | **UC29** |
| UC22 | Sửa số liệu sản xuất sau thời hạn (riêng comment "UC22: Admin xem nhật ký thay đổi" trong AuditLogsController là UC21 mới) | UC25 | **UC26** | **UC30** | **UC32** | **UC32** | **UC32** | **UC31** | **UC30** |
| UC23 | Xử lý đơn mua NVL | UC26 | **UC27** | **UC31** | **UC33** | **UC33** | **UC33** | **UC32** | **UC31** |
| UC24 | Xem tồn kho và thẻ kho | UC27 | **UC28** | **UC32** | **UC34** | **UC34** | **UC34** | **UC33** | **UC32** |
| UC25 | Quản lý công đoạn và đơn giá | UC29 | **UC30** | **UC34** | **UC36** | **UC36** | **UC36** | **UC35** | **UC34** |
| UC26 | Duyệt đơn giá công đoạn | UC30 | **UC31** | **UC35** | **UC37** | **UC37** | **UC37** | **UC36** | **UC35** |
| UC27 | Xem doanh thu | UC32 | **UC34** | **UC37** | **UC39** | **UC39** | **UC39** | **UC38** | **UC37** |
| UC28 | Quản lý bảng công | UC33 | **UC36** | **UC39** | **UC41** | **UC41** | **UC41** | **UC40** | **UC39** |
| UC29 | Import file chấm công dự phòng | UC34 | **UC37** | **UC40** | **UC42** | **UC42** | **UC42** | **UC41** | **UC40** |
| UC30 | Quản lý suất ăn | UC35 | **UC38** | **UC41** | **UC43** | **UC43** | **UC43** | **UC42** | **UC41** |
| UC31 | Quản lý bảng lương | UC36 | **UC40** | **UC43** | **UC45** | **UC45** | **UC45** | **UC44** | **UC43** |
| UC32 | Duyệt bảng lương | UC37 | **UC41** | **UC44** | **UC46** | **UC46** | **UC46** | **UC45** | **UC44** |
| UC33 | Nhập dữ liệu chi phí | UC38 | **UC42** | **UC45** | **UC47** | **UC47** | **UC47** | **UC46** | **UC45** |
| UC34 | Xác nhận thanh toán đơn mua NVL | UC39 | **UC43** | **UC46** | **UC48** | **UC48** | **UC48** | **UC47** | **UC46** |
| UC35 | Quản lý chuyến xe và xăng xe | UC40 | **UC44** | **UC47** | **UC49** | **UC49** | **UC49** | **UC48** | **UC47** |
| UC36 | Xem báo cáo kế toán | UC41 | **UC46** | **UC49** | **UC51** | **UC51** | **UC51** | **UC50** | **UC49** |
| UC37 | Quản lý phiếu nhập NVL | UC42 | **UC47** | **UC50** | **UC52** | **UC52** | **UC53** | **UC52** | **UC51** |
| UC38 | Thêm danh mục NVL | UC43 | **UC48** | **UC51** | **UC53** | **UC53** | **UC54** | **UC53** | **UC52** |
| UC39 | Xác nhận phiếu nhập NVL | UC44 | **UC49** | **UC52** | **UC54** | **UC54** | **UC55** | **UC54** | **UC53** |
| UC40 | Cấp phát NVL cho tổ | UC45 | **UC50** | **UC53** | **UC55** | **UC56** | **UC57** | **UC56** | **UC55** |
| UC41 | Xác nhận nhận NVL từ kho | UC46 | **UC51** | **UC54** | **UC56** | **UC57** | **UC58** | **UC57** | **UC56** |
| UC42 | Trả lại NVL thừa về kho | UC47 | **UC52** | **UC55** | **UC57** | **UC59** | **UC60** | **UC59** | **UC58** |
| UC43 | Nhập kho bán thành phẩm | UC48 | **UC53** | **UC56** | **UC58** | **UC60** | **UC61** | **UC60** | **UC59** |
| UC44 | Nhập kho thành phẩm | UC49 | **UC54** | **UC57** | **UC59** | **UC61** | **UC62** | **UC61** | **UC60** |
| UC45 | Quản lý phiếu xuất kho | UC50 | **UC55** | **UC58** | **UC60** | **UC62** | **UC63** | **UC62** | **UC61** |
| UC46 | Xác nhận phiếu xuất kho | UC51 | **UC56** | **UC59** | **UC61** | **UC63** | **UC64** | **UC63** | **UC62** |
| UC47 | Xác nhận giao hàng cho khách | UC52 | **UC57** | **UC60** | **UC62** | **UC64** | **UC65** | **UC64** | **UC63** |
| UC48 | Quản lý phiếu kiểm kê | UC53 | **UC58** | **UC61** | **UC63** | **UC65** | **UC66** | **UC65** | **UC64** |
| UC49 | Duyệt phiếu kiểm kê | UC54 | **UC59** | **UC62** | **UC64** | **UC66** | **UC67** | **UC66** | **UC65** |
| UC50 | Đánh giá bậc thợ tổ viên | UC55 | **UC60** | **UC63** | **UC65** | **UC67** | **UC68** | **UC67** | **UC66** |
| UC51 | Nhập sản lượng cắt theo bàn cắt | UC56 | **UC62** | **UC65** | **UC67** | **UC69** | **UC70** | **UC69** | **UC68** |
| UC52 | Phân công công đoạn cho công nhân | UC57 | **UC63** | **UC66** | **UC68** | **UC70** | **UC71** | **UC70** | **UC69** |
| UC53 | Giao sản lượng công đoạn cho công nhân | UC58 | **UC64** | **UC67** | **UC69** | **UC71** | **UC72** | **UC71** | **UC70** |
| UC54 | Thu hồi sản lượng công đoạn từ công nhân | UC59 | **UC65** | **UC68** | **UC70** | **UC72** | **UC73** | **UC72** | **UC71** |
| UC55 | Nhập sản lượng công đoạn cuối ca | UC60 | **UC66** | **UC69** | **UC71** | **UC73** | **UC74** | **UC73** | **UC72** |
| UC56 | Ghi nhận hàng hỏng và người gây hỏng | UC61 | **UC67** | **UC70** | **UC72** | **UC74** | **UC75** | **UC74** | **UC73** |
| UC57 | Quản lý đợt kiểm hoàn thiện | UC62 | **UC68** | **UC71** | **UC73** | **UC75** | **UC76** | **UC75** | **UC74** |
| UC58 | Xem ngày công và bậc thợ | UC63 | **UC69** | **UC72** | **UC74** | **UC76** | **UC77** | **UC76** | **UC75** |
| UC59 | Xem sản lượng của bản thân | UC64 | **UC70** | **UC73** | **UC75** | **UC77** | **UC78** | **UC77** | **UC76** |
| UC60 | Xác nhận số lượng bàn giao hoặc thu hồi | UC65 | **UC71** | **UC74** | **UC76** | **UC78** | **UC79** | **UC78** | **UC77** |
| UC61 | Đồng bộ chấm công | UC66 | **UC72** | **UC75** | **UC77** | **UC79** | **UC80** | **UC79** | **UC78** |
| UC62 | Nhắc và tự chốt suất ăn | UC67 | **UC73** | **UC76** | **UC78** | **UC80** | **UC81** | **UC80** | **UC79** |

### DEV-ALL-169 · Đơn Sửa máy: tổ cắt / may gửi, Cơ điện xử lý

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC07 / UC08 (đơn từ), bảng `Request` (`CK_Request_Type`); BE `RequestTypes`, `RequestTypePolicies`, `MachineRepairRequestHandler` (cùng `NoLineRequestHandler` với đơn Khác), `Roles.Handlers`; FE `requestTypes.ts`, `features/requests/constants.ts`, `menu.ts`; patch `SQL/patches/2026-11-24_request_machine_repair.sql`
- **Tài liệu gốc ghi:** 12 loại đơn từ; Cơ điện chỉ tạo đơn Linh kiện, Máy mới, Vật tư máy (Admin / Kế toán duyệt), không xử lý đơn nào.
- **Code đang làm:** thêm loại `MACHINE_REPAIR` (nhãn "Sửa máy"): tổ trưởng / tổ phó của tổ cắt và tổ may tạo, vai trò xử lý là Cơ điện, không qua bước duyệt (vào thẳng Chờ xử lý, Cơ điện Hoàn thành hoặc Không hoàn thành kèm lý do). Đơn chỉ có tiêu đề, nội dung, ảnh đính kèm, không có dòng chi tiết. Cơ điện thấy menu "Đơn cần xử lý" và được thông báo khi có đơn mới. Số loại đơn từ lên 13.
- **Lý do:** người dùng yêu cầu Cơ điện có đơn cần xử lý để nhận các đơn sửa lỗi máy móc từ tổ may / cắt.
- **Ảnh hưởng người khác:** Cơ điện (menu mới); tổ trưởng / tổ phó tổ cắt và tổ may (thêm loại đơn khi tạo). Database cũ phải chạy patch trên.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: bảng loại đơn từ (12 thành 13), UC của Cơ điện (thêm xử lý đơn Sửa máy), phân quyền đơn từ
  - [ ] `NX-MTD_AI_Context.md` mục 4.8 (bảng ai tạo / ai xử lý đơn từ)
- **Trạng thái:** Mở

### DEV-ALL-174 · Form mã hàng: chỉ nhập Excel bằng file chung, ba mục thành thẻ trạng thái

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; FE `ProductExcelImports`, `MESSAGES.orders.productExcel.noData`
- **Tài liệu gốc ghi:** DEV-ALL-121 / 122 / 145: khung "Nhập từ Excel" của form mã hàng cho chọn 1 file chung hoặc file riêng từng mục (Thành phần, Định mức NVL, Nhóm bìa).
- **Code đang làm:** form Thêm mới / Sửa mã hàng (cả khi mở từ form đơn hàng) chỉ còn nút "Chọn 1 file chung cho tất cả". Ba mục là thẻ trạng thái chỉ đọc (số dòng đã đọc từ file chung, nút bỏ dữ liệu của mục, viền đỏ khi bắt buộc mà thiếu), không còn nút chọn file riêng. Màn Định mức mã hàng, tab Bìa cắt, NVL của đơn, công đoạn giữ nguyên.
- **Lý do:** người dùng yêu cầu bỏ chọn file riêng và làm khung gọn đẹp hơn.
- **Ảnh hưởng người khác:** Khiêm (mã hàng, đơn hàng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC10 (nhập định mức qua 1 file chung ở form mã hàng)
- **Trạng thái:** Mở

### DEV-ALL-175 · Định mức NVL: báo lỗi từng dòng khi chi tiết cắt có hai vải ở một màu

- **Ngày / Người / Task / PR:** 24/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10; BE `SpecImportBuilder.BuildNorms`, `SpecImportMaterial.IsFabric`
- **Tài liệu gốc ghi:** DEV-ALL-86: mỗi chi tiết PANEL chỉ một vải ở một màu (kiểm ở `ProductSpecService` khi lưu).
- **Code đang làm:** bước kiểm của import chỉ chạy kiểm này ở nút Lưu khi mã hàng đã có và đủ màu, NVL nên popup không báo. Nay kiểm thêm theo từng dòng trong bảng Định mức NVL: mọi dòng vải của cặp (màu, chi tiết PANEL) có hai mã vải khác nhau đều báo lỗi "Chi tiết cắt ... màu ... khai hơn một vải"; NVL chưa có trong danh mục coi như vải. Bảng Nhóm bìa: dòng nhóm có các chi tiết dùng vải khác nhau ở một màu báo lỗi "Nhóm bìa N, màu X: các chi tiết dùng vải khác nhau..." (cặp màu + chi tiết không có trong file thì theo định mức đang có). Bổ sung kiểm từng ô của popup Excel (trước đây bỏ sót khi mã hàng / màu / NVL chưa tạo hoặc khi sửa ô trên popup): Thành phần (tên trống, loại ngoài PANEL / TRIM), Định mức (màu > 50 ký tự, mã NVL sai ký tự hoặc > 30 ký tự, NVL ngừng dùng không còn bị coi là NVL mới), Nhóm bìa (số nhóm < 1, thiếu số nhóm, thiếu chi tiết / màu, màu > 50 ký tự), NVL của đơn (mã sai ký tự / quá dài, tên NVL > 200, đơn vị > 20 khi NVL mới, NVL ngừng dùng).
- **Lý do:** người dùng yêu cầu báo lỗi ở phần Định mức NVL.
- **Ảnh hưởng người khác:** Khiêm (mã hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-176 · Nhập Excel Định mức + bìa của đơn, NVL của đơn: sửa từng ô trước khi nhập (đợt 1)

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; FE `SpecImportModal`, `useSpecImportModal`, `OrderMaterialImportModal`, `ExcelReviewModal` (thêm `scope`); BE `Manager/OrderMarkersController` (`excel/parse`, `excel/check`, `{orderId}/products/{productId}/import-data`), `Manager/OrderMaterialsController` (`import-data`), `IOrderMaterialService` (replace cho dòng đã sửa)
- **Tài liệu gốc ghi:** DEV-ALL-115 / 119: chọn file là xem trước (chỉ đọc), bấm Nhập thì lưu.
- **Code đang làm:** chọn file mở popup kiểm tra như form mã hàng: sửa / thêm / xóa dòng, máy chủ kiểm lại sau mỗi lần sửa, Xác nhận thì nhập bảng đã sửa. Quản đốc dùng API manager (không được thêm NVL mới vào danh mục, báo nhờ Admin). Còn lại chỉ xem trước: Dòng hàng của đơn, Công đoạn (đợt 2, 3). Popup có nút "Nạp dữ liệu đang có": thêm vào bảng sửa các dòng đang có trong hệ thống (thành phần, định mức, nhóm bìa của mã hàng — chỉ Admin đọc được; bìa và NVL của đơn khi có đơn) để sửa trực tiếp mà không cần bật "Thay thế"; dòng trùng khóa với file thì giữ dòng của file. Xóa dòng đã nạp chỉ xóa khỏi DB khi bật "Thay thế". Mỗi nơi nhập chỉ đụng dữ liệu của mình: popup chỉ gửi kiểm / nhập các bảng đang nhập (`restrictBundle`), tab Bìa cắt chỉ nhập bìa của đơn (API Quản đốc `import-data` chỉ nhận `markers`, từ chối nếu thiếu), NVL của đơn chỉ gửi dòng NVL; dòng bìa của mã hàng khác báo lỗi từng dòng (trước đây bỏ qua âm thầm). Khi định mức đổi cùng lúc với bìa của đơn, bước xem trước kiểm sẵn size của bìa theo màu của nhóm (cùng thông báo lúc Nhập).
- **Lý do:** người dùng yêu cầu mọi phần nhập Excel đều sửa được ở chế độ xem trước.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, kho).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-177 · Form đơn: báo mã hàng đã tồn tại và màu chưa có định mức

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09, UC10; FE `ProductFormModal` (kiểm mã trùng), `NormColorWarning` (cảnh báo màu), `useOrderForm` (`stagedNormColors`), `productCodeCheck`, `orderNorms`
- **Tài liệu gốc ghi:** DEV-ALL-151: mã hàng tạo ở form đơn chỉ kiểm trùng với mã đã khai trên đơn; trùng với mã trong hệ thống chỉ báo khi lưu đơn (máy chủ từ chối).
- **Code đang làm:** ô mã hàng của form Thêm mới kiểm mã đã có trong hệ thống (kể cả ngừng sản xuất) khi rời ô và khi Lưu, báo ở ô mã. Khối mã hàng của đơn hiện cảnh báo (không chặn Lưu) khi có màu chưa có định mức NVL: mã có sẵn thì so với định mức trong hệ thống, mã khai trên form thì so với định mức trong file Excel đã chọn.
- **Thêm:** khối mã hàng của đơn có nút bút chì khi mã là mã mới khai trên form (Id âm): mở lại form mã hàng đã điền sẵn (mã, mô tả, ảnh, file Excel đã chọn), Lưu thì cập nhật bản chờ ghi (`updateStagedProduct`), vẫn ghi cùng đơn khi Lưu đơn; đổi sang mã đã có trên đơn thì từ chối.
- **Lý do:** người dùng yêu cầu kiểm mã tồn tại và thông báo khi màu mới chưa có định mức.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng, mã hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-178 · Nhập dòng hàng của đơn: sửa từng ô trước khi áp dụng (đợt 2)

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09; FE `OrderImportModal`, `OrderImportReviewModal`, `useOrderImportDraft`; BE `OrderImportService.PreviewAsync(OrderImportExcelDto)`, `CustomerOrdersController` (`POST import/preview-data`)
- **Tài liệu gốc ghi:** DEV-ALL-118: chọn file là xem trước (chỉ đọc), Áp dụng điền vào form.
- **Code đang làm:** chọn file mở popup kiểm tra có bảng sửa được; máy chủ kiểm lại bản sửa (mã hàng, màu, đơn giá, số lượng từng size, trùng dòng; thêm kiểm: mã / màu trống, size trống hoặc quá 10 ký tự, số lượng không nguyên dương, size lặp). Áp dụng vẫn chỉ điền form, người dùng Lưu như tạo tay.
- **Lý do:** người dùng yêu cầu mọi phần nhập Excel đều sửa được ở chế độ xem trước.
- **Ảnh hưởng người khác:** Khiêm (đơn hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-179 · Nhập công đoạn: sửa từng ô trước khi nhập (đợt 3)

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25; FE `OperationImportModal`, `useOperationImport`, `operationImportEditColumns`, `operationImportDraft`; BE `OperationService` (`PreviewImportAsync` / `ImportAsync` từ `OperationExcelSheetDto`, `EditedRowProblem`), `OperationsController` (`POST import/preview-data`, `POST import-data`)
- **Tài liệu gốc ghi:** DEV-ALL-116 / KI-01: chọn file là xem trước (chỉ đọc), bấm Nhập thì lưu từ file.
- **Code đang làm:** bảng xem trước sửa được từng ô; máy chủ kiểm lại bản sửa (thêm kiểm từng ô như bộ đọc file: tên trống / quá 200, bậc 1–9, TGCT không âm / tối đa 2 số lẻ / không quá giới hạn, TIỀN tương tự, nhóm quá dài; trùng STT, nhiều công đoạn cuối vẫn tính ở kế hoạch). Chưa sửa gì thì nhập thẳng từ file như trước; đã sửa thì nhập từ bảng đã sửa (cùng quy tắc, một giao dịch). Lỗi ô lúc đọc file giữ đến khi sửa dòng đó.
- **Lý do:** người dùng yêu cầu mọi phần nhập Excel đều sửa được ở chế độ xem trước.
- **Ảnh hưởng người khác:** Khiêm (công đoạn, đơn giá).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-180 · Sheet Mã hàng của file chung chỉ nhận một mã

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10; BE `ProductImportService.PlanRowsAsync`, `Messages.ProductImportSingleOnly`; FE `ExcelReviewTabs` / `ExcelReviewTable` (`addDisabled`)
- **Tài liệu gốc ghi:** DEV-ALL-120 / 122: sheet Mã hàng có thể có nhiều dòng (form chỉ lấy dòng đầu, các dòng còn lại không dùng, mã đã có bỏ qua).
- **Code đang làm:** một file chỉ nhập một mã hàng (mã đang tạo ở form). Dòng thứ hai trở đi (kể cả mã hợp lệ hoặc mã đã có) báo lỗi "Chỉ nhập một mã hàng mỗi lần. Xóa dòng này...", nút Xác nhận khóa đến khi xóa; nút Thêm dòng ở tab Mã hàng khóa khi đã có một dòng. Nhập dòng hàng của đơn (nhiều mã hàng) giữ nguyên.
- **Lý do:** người dùng yêu cầu bỏ nhập nhiều mã hàng cùng một file Excel.
- **Ảnh hưởng người khác:** Khiêm (mã hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-181 · Nhập Excel: mở lại NVL ngừng sử dụng ngay trên dòng lỗi

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC10, UC09; FE `ExcelReviewStatusCell`, `excelReviewColumns`, `ExcelReviewTabs`, `ExcelReviewModal`, `materialApi.reopen`; BE `MaterialService.ReopenByCodeAsync`, `Admin/MaterialsController` (`POST reopen`)
- **Tài liệu gốc ghi:** NVL ngừng sử dụng không dùng được ở định mức, NVL của đơn; muốn dùng lại phải vào danh mục NVL đổi trạng thái.
- **Code đang làm:** dòng nhập Excel báo lỗi "NVL đã ngừng sử dụng" có nút "Mở lại NVL" ở cột Kết quả. Bấm thì mở lại NVL theo mã (chỉ Admin; Quản đốc không thấy nút), danh mục làm mới, popup kiểm lại ngay. Không ghi nhật ký riêng (cùng cách với đổi trạng thái NVL ở danh mục).
- **Lý do:** người dùng yêu cầu có thao tác mở lại NVL khi nhập Excel gặp NVL ngừng sử dụng.
- **Ảnh hưởng người khác:** Khiêm (kho, mã hàng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-182 · Tab Phiếu giao / thu hồi của tổ trưởng gộp theo công nhân

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC53 / UC54; FE `AllocationHistory`, `WorkerSlipsTable`, `ConfirmWorkerOnBehalfModal`, `workerSlipColumns`; BE `GetWorkerSummariesAsync`
- **Tài liệu gốc ghi:** danh sách phiếu giao / thu hồi liệt kê từng phiếu một dòng.
- **Code đang làm:** tab của tổ trưởng hiện một dòng mỗi công nhân (số phiếu, tổng giao, tổng thu hồi, thẻ "Chờ CN xác nhận N" cộng cả phiếu giao lẫn thu hồi còn chờ); bấm mở rộng để xem từng phiếu (chỉ xem). Xác nhận hộ làm ở dòng công nhân: một nút, một lý do, BE (`POST /team-leader/work-allocations/workers/{workerId}/confirm-on-behalf`, `ConfirmWorkerOnBehalfAsync`) xác nhận đủ số mọi phiếu đang chờ của công nhân trong tổ trong một transaction; lỗi một phiếu thì không lưu phiếu nào. Không còn xác nhận hộ từng phiếu ở màn này (API từng phiếu giữ nguyên). Danh sách lấy từ `GET /team-leader/work-allocations/workers` (`GetWorkerSummariesAsync`): BE gộp và phân trang theo công nhân (cùng bộ lọc loại / trạng thái), nên mỗi trang đủ số công nhân; phiếu của công nhân chỉ tải khi mở dòng. Số lần thu hồi hiển thị số âm (chỉ hiển thị, dữ liệu và API vẫn lưu số dương). Trang công nhân (UC60) giữ nguyên.
- **Lý do:** người dùng yêu cầu gộp phiếu theo công nhân, hiện số chờ xác nhận và xác nhận hộ theo công nhân thay vì từng dòng.
- **Ảnh hưởng người khác:** Thái (giao việc công đoạn).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-183 · QA/QC thuộc tổ may: bỏ chọn tổ, bàn giao toàn bộ thành phẩm của tổ

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC57 (nhập QC), UC22, UC44 (bàn giao thành phẩm); BE `QcBatchService`, `ProductionGuard.ResolveQcTeam`, `FgHandoverService` (`GetTeamHandoverableAsync`, `CreateAllForTeamAsync`), `QaQc/FgHandoversController` (`GET team-handoverable`, `POST handover-all`); FE `QcCreateModal`, `QcBoard`, `FgHandoverAllModal`; seed `01_people.sql`
- **Tài liệu gốc ghi:** QA/QC là nhân viên văn phòng, khi nhập đợt QC phải chọn tổ may; khi bàn giao thành phẩm phải chọn đơn + mã hàng rồi gom số QC đạt chưa bàn giao.
- **Code đang làm:**
  - QA/QC thuộc một tổ may (`Employee.TeamId` là tổ may). Nhập đợt QC không chọn tổ: BE lấy tổ theo tài khoản, bỏ qua tổ gửi lên; `GET qc-batches/on-line` không cần tổ; danh sách đợt QC của QA/QC chỉ gồm tổ mình, QA/QC chỉ sửa / xóa đợt của tổ mình (đợt tổ khác trả "không tìm thấy"). Quản đốc / Admin vẫn chọn tổ và thấy mọi tổ. QA/QC chưa thuộc tổ may thì bị chặn (403) kèm thông báo nhờ Admin gán tổ.
  - Bàn giao thành phẩm: một nút "Bàn giao toàn bộ" lập phiếu cho toàn bộ thành phẩm đã đạt QC còn chờ bàn giao của tổ mình, trên mọi đơn chưa đóng. Phiếu vẫn một đơn + một mã hàng nên mỗi đơn + mã hàng một phiếu, cùng một transaction (lỗi một phiếu thì không lưu phiếu nào). Số còn bàn giao của dòng đơn = min(QC đạt của tổ, QC đạt mọi tổ − đã bàn giao chờ nhận + đã nhận); dòng đơn thường chỉ thuộc một tổ (chia đơn theo tổ) nên hai số này trùng nhau. Không còn bàn giao một phần / chọn đơn ở giao diện; API cũ `GET handoverable` và `POST fg-handovers` giữ nguyên nhưng giao diện không dùng.
  - Dữ liệu: seed đặt QAQC1 vào MAY1, QAQC2 vào MAY2 (trước là VP); DB đang chạy đã chuyển QAQC1 sang MAY1.
- **Lý do:** người dùng yêu cầu: QA/QC nằm trong tổ may, bỏ chỗ QA/QC phải chọn tổ may; QA/QC của tổ nào bàn giao toàn bộ sản phẩm hoàn thiện của tổ đó vào kho.
- **Ảnh hưởng người khác:** Thái (giao việc, QC), Khiêm (kho thành phẩm).
- **Cần sửa trong tài liệu:** có: UC44, UC57 (QA/QC thuộc tổ may; bàn giao toàn bộ theo tổ).
- **Trạng thái:** Mở

### DEV-ALL-184 · QA/QC thuộc tổ may nhưng không được phân công công đoạn / giao việc / ghi hàng hỏng

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC53 / UC54 (giao việc), giao việc theo ngày, UC56 (hàng hỏng); BE `WorkAllocationService.ValidateReferencesAsync`, `DailyWorkAllocationService` (lưu giao việc theo ngày), `DefectService`
- **Tài liệu gốc ghi:** công nhân của tổ là người được giao việc; không nói rõ vai trò QA/QC (trước đây QA/QC ở tổ văn phòng nên không lẫn vào tổ may).
- **Code đang làm:** QA/QC nay thuộc tổ may (DEV-ALL-183) nên BE chặn gán QA/QC làm người nhận việc (giao / thu hồi việc từng phiếu, giao việc theo ngày) và làm người chịu trách nhiệm hàng hỏng, dù gọi API trực tiếp. Giao diện đã sẵn chỉ hiện công nhân vai trò Worker ở phân công công đoạn, giao việc theo ngày, sản lượng cuối ca và hàng hỏng. Phân công công đoạn (`OperationAssignmentService`) vốn đã chỉ nhận vai trò Worker.
- **Lý do:** người dùng yêu cầu QA/QC không phân công công đoạn, không hiện ở phân công công đoạn và sản lượng.
- **Ảnh hưởng người khác:** Thái (giao việc, sản lượng).
- **Cần sửa trong tài liệu:** không.
- **Trạng thái:** Mở

### DEV-ALL-185 · Giá trị thực tế của đơn mua / đơn hàng: nút riêng, nhập một lần, sửa trong 24 giờ; ô tiền có dấu chấm ngăn nghìn

- **Ngày / Người / Task / PR:** 25/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC34 (thanh toán đơn mua), DEV-ALL-129/137; BE `PurchaseOrderFlowService.SetActualAmountAsync` (`PUT accountant/purchase-payments/{id}/actual-amount`), `OrderPaymentService.SetFinalAmountAsync`; DB `PurchaseOrder.ActualAmountSetAt`, `CustomerOrder.FinalAmountSetAt` (patch `SQL/patches/2026-11-25_actual_amount_entered_at.sql`); FE `ActualAmountModal`, `FinalAmountModal`, `components/common/MoneyInput`
- **Tài liệu gốc ghi:** Kế toán nhập tổng giá trị thực tế của đơn Chốt không bù ngay trong form thanh toán; giá trị chốt đơn hàng bắt buộc lý do mỗi lần đổi.
- **Code đang làm:** giá trị thực tế (đơn mua Chốt không bù) và giá trị chốt (đơn hàng) thành một nút riêng. Nhập lần đầu không cần lý do; sau đó chỉ sửa được trong 24 giờ kể từ lần nhập đầu (không gia hạn khi sửa), bắt buộc lý do; quá 24 giờ khóa. Đơn mua chưa nhập giá trị thực tế thì chưa thanh toán được; form thanh toán không còn ô này. `ConfirmPaymentDto.ActualAmount` bỏ. Mọi ô nhập tiền dùng `MoneyInput` (dấu chấm ngăn nghìn khi quá 3 chữ số, số nguyên VND); ô số lượng đã có `QtyInput`.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (kho, mua hàng).
- **Cần sửa trong tài liệu:** có (UC34, công nợ đơn hàng).
- **Trạng thái:** Mở

### DEV-ALL-186 · Đơn mua NVL: xác nhận khi lưu, sửa trong 24 giờ

- **Ngày / Người / Task / PR:** 26/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC23 (tạo / đặt đơn mua); BE `PurchaseOrderService.UpdateAsync` (`PUT manager/purchase-orders/{id}`), `PurchaseOrderDto.CanEdit`, `PurchaseOrderPermissionsDto.CanEditOrder`; FE `PurchaseOrderFormModal`, `EditOrderModal`
- **Tài liệu gốc ghi:** đơn mua đã đặt hàng thì khóa số lượng, đơn giá, nhà cung cấp (GBR-18).
- **Code đang làm:** bấm lưu khi tạo đơn mua thì hỏi xác nhận kèm tổng tiền. Quản đốc sửa được đơn (nhà cung cấp, ngày đặt, số lần / ngày giao, ghi chú, số lượng, đơn giá) trong 24 giờ kể từ lúc tạo, chỉ khi đơn còn "Đã đặt hàng", chưa thanh toán và chưa có phiếu nhập; bắt buộc lý do, ghi nhật ký, báo Kế toán; bấm lưu cũng hỏi xác nhận. NVL của dòng không đổi. Quá 24 giờ, hoặc đã nhận hàng / thanh toán thì khóa như cũ. Đơn do luồng NVL lỗi (chờ chốt) vẫn đặt qua nút "Chọn NCC và đặt hàng".
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (kho, mua hàng).
- **Cần sửa trong tài liệu:** có (GBR-18, UC23).
- **Trạng thái:** Mở

### DEV-ALL-187 · Nhập Excel tài chính của Kế toán: báo lỗi sai file rõ ràng, popup như nhập đơn / mã hàng

- **Ngày / Người / Task / PR:** 26/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC12 (chi phí tháng), UC31 (bảng lương); BE `ClosedXmlMonthlyCostParser`, `MonthlyCostService` (`PreviewRowsAsync`, `ImportRowsAsync`; `POST accountant/monthly-costs/import/rows[/preview]`), `API/Common/ExcelUploadGuard`; FE `MonthlyCostImportModal`, `PayrollImportModal`
- **Tài liệu gốc ghi:** file chi phí tháng có đúng 6 cột theo thứ tự ở dòng 1 của sheet đầu; nhập qua panel trong trang (chọn file, bấm xem trước, bấm nhập).
- **Code đang làm:** (1) Kiểm file tải lên trước khi đọc (cả chi phí tháng và bảng lương): chưa chọn file, file rỗng, đuôi khác .xlsx (.xls, .csv), quá 10 MB đều báo tiếng Việt; file hỏng báo "không đọc được file .xlsx hợp lệ". (2) Chi phí tháng: cột nhận theo TÊN (đảo thứ tự được, tiêu đề ở 10 dòng đầu, không phân biệt hoa thường / dấu), bỏ sheet ẩn, báo rõ thiếu cột nào; tối đa 500 dòng; kiểm thêm số tiền tối đa 100 tỷ và 2 số lẻ, số lượng 0 đến 1.000.000 và là số nguyên, ghi chú tối đa 300 ký tự (khớp cột DB, trước đây vượt thì lỗi SQL thô). (3) Giao diện: panel đổi thành nút "Nhập từ Excel" mở popup; chọn file là xem trước ngay, chi phí tháng sửa được từng ô, thêm / xóa dòng, máy chủ kiểm lại sau mỗi lần sửa, nhập từ bảng đã sửa. Bảng lương xem trước theo nhân viên, lọc dòng lỗi, lý do hiện khi đưa chuột; không sửa ô vì bảng lương do xưởng tính sẵn (GBR-12).
- **Lý do:** người dùng yêu cầu rà báo lỗi sai định dạng và thiết kế lại import tài chính giống import đơn / mã hàng.
- **Ảnh hưởng người khác:** Khiêm (tài chính).
- **Cần sửa trong tài liệu:** có (UC12 định dạng file, UC31).
- **Trạng thái:** Mở

### DEV-ALL-188 · Nhập công đoạn luôn kèm đơn giá từ cột TIỀN; cột Đơn giá hiện bản chờ duyệt

- **Ngày / Người / Task / PR:** 26/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25 (nhập công đoạn), màn Công đoạn và đơn giá; FE `OperationImportRateOptions`, `useOperationImport`, `operationColumns`; cột Chi tiết của popup chọn từ chi tiết vải (PANEL) của mã hàng trong DB
- **Tài liệu gốc ghi:** nhập kèm đơn giá từ cột TIỀN là tùy chọn (ô chọn); cột Đơn giá chỉ hiện giá đã duyệt.
- **Code đang làm:** bỏ ô chọn "Nhập kèm đơn giá từ cột TIỀN": file có cột TIỀN thì luôn nhập đơn giá (chỉ chọn ngày hiệu lực và có gửi Admin duyệt luôn không); file không có cột TIỀN thì báo không nhập được đơn giá. Cột Đơn giá của công đoạn chưa có giá được duyệt hiện giá chờ duyệt (hoặc Nháp) gần nhất kèm trạng thái và ngày hiệu lực; bản bị từ chối vẫn không hiện.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (công đoạn, đơn giá).
- **Cần sửa trong tài liệu:** có (UC25).
- **Trạng thái:** Mở

### DEV-ALL-189 · Đơn mua: không đổi nhà cung cấp sau khi tạo; mỗi lần thanh toán bắt buộc ảnh chứng từ

- **Ngày / Người / Task / PR:** 26/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC34 (xác nhận thanh toán đơn mua), DEV-ALL-186; BE `PurchaseOrderService.UpdateAsync` (bỏ `SupplierId`), `PurchaseOrderFlowService.ConfirmPaymentAsync`, `PurchaseOrderAttachmentAccess`; FE `EditOrderModal`, `ConfirmPaymentModal`, `utils/paymentProofs`
- **Tài liệu gốc ghi:** ảnh chứng từ thanh toán không bắt buộc (KH-07), tối đa 5 ảnh mỗi đơn mua; Quản đốc sửa được nhà cung cấp trong 24 giờ (DEV-ALL-186).
- **Code đang làm:** sửa đơn mua trong 24 giờ không còn đổi được nhà cung cấp (hiện tên, chỉ xem). Xác nhận thanh toán bắt buộc có ít nhất một ảnh chứng từ tải lên SAU lần thanh toán gần nhất (lần đầu: bất kỳ ảnh nào chưa gỡ), nếu không báo lỗi; ảnh nằm ở đơn mua chứ không gắn riêng từng lần thanh toán (không đổi schema). Khung ảnh nằm ngay trong hộp xác nhận, nút Xác nhận khóa đến khi có ảnh mới. Sửa lần thanh toán đã có không đòi ảnh mới. Trần ảnh nâng từ 5 lên 20 mỗi đơn để đủ cho nhiều lần thanh toán.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (mua hàng, thanh toán).
- **Cần sửa trong tài liệu:** có (KH-07, UC34).
- **Trạng thái:** Mở

### DEV-ALL-190 · Công đoạn bắt buộc đơn giá (nhập Excel và thêm tay); gọn bố cục các popup nhập Excel

- **Ngày / Người / Task / PR:** 26/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25 (công đoạn và đơn giá); BE `OperationService` (`CreateAsync`, `EditedRowProblem`, `PlanRows`), `SaveOperationDto.Rate / RateEffectiveDate`; FE `OperationFormModal`, `OperationImportModal`, `ImportFileBar` (dùng chung cho nhập công đoạn, chi phí tháng, bảng lương)
- **Tài liệu gốc ghi:** đơn giá công đoạn là tùy chọn khi nhập, đặt riêng ở nút Đơn giá.
- **Code đang làm:** mỗi công đoạn phải có đơn giá lớn hơn 0. Nhập Excel: dòng thiếu hoặc bằng 0 ở cột TIỀN báo lỗi từng dòng ("Thiếu đơn giá (cột TIỀN)"); file không có cột TIỀN thì mọi dòng báo lỗi, nhập tay ở cột Đơn giá của bảng sửa được; ngày hiệu lực mặc định hôm nay khi không chọn. Thêm tay: form có ô Đơn giá bắt buộc (và ngày hiệu lực), BE tạo công đoạn kèm đơn giá Nháp trong cùng giao dịch, thiếu / 0 / âm / quá 2 số lẻ / vượt trần thì từ chối. Sau khi tạo không còn tự mở form đơn giá. Sửa công đoạn đã có không đòi đơn giá (đổi giá ở nút Đơn giá). Bố cục: khung kéo thả cao thay bằng một hàng chọn file gọn kèm tên file và liên kết file mẫu.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (công đoạn, đơn giá).
- **Cần sửa trong tài liệu:** có (UC25).
- **Trạng thái:** Mở

### DEV-ALL-191 · Lập lệnh cắt thường khi thiếu vải chỉ cảnh báo, không chặn lưu

- **Ngày / Người / Task / PR:** 27/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC19 (lập lệnh cắt); BE `WorkOrderService.CreateAsync` (bỏ kiểm vải chặn lưu), `WarehouseMessages.WorkOrderFabricShortage` (xóa, hết dùng); test `UTCID347` đổi tên thành `UTCID347_CreateAsync_saves_work_order_when_fabric_shortage_only_warns` và đổi kỳ vọng (thiếu vải thì vẫn lưu, lệnh OPEN) theo yêu cầu của người dùng ngày 27/11/2026.
- **Tài liệu gốc ghi:** DEV-ALL-85, DEV-ALL-32, DEV-ALL-102: kiểm vải khi lập lệnh chỉ cảnh báo, không chặn lưu.
- **Code đang làm:** từ commit c4508f7 (22/11/2026), `CreateAsync` trả lỗi `WAREHOUSE_INSUFFICIENT_STOCK` "Vải không đủ để lập lệnh cắt." khi có vải trạng thái Short. Nay bỏ bước đó: lệnh thường thiếu vải vẫn lưu, giống lệnh cắt bù. Kiểm vải vẫn chạy ở `POST .../work-orders/fabric-check` (form lập lệnh) và ở chi tiết lệnh đang OPEN, cảnh báo số mét cần, đủ / thiếu, bìa nên dùng.
- **Lý do:** người dùng yêu cầu: không đủ vải chỉ cảnh báo, không cho phép chặn lưu (khớp các mục DEV trước).
- **Ảnh hưởng người khác:** Thái (lệnh cắt); test `UTCID347` (khiem1301 thêm ở 99dd618, lệnh chặn do Thai-TTT thêm ở c4508f7 để khớp case này) đã đổi kỳ vọng; QA / Thái cần cập nhật case UTCID347 trong bảng test.
- **Cần sửa trong tài liệu:** có (UC19: luồng lập lệnh cắt, không còn lỗi chặn khi thiếu vải; bảng test case UTCID347).
- **Trạng thái:** Mở
### DEV-ALL-192 · Sheet NVL (đủ thông tin) trong file Excel, kiểm trùng mã; NVL của đơn bắt buộc khi tạo đơn

- **Ngày / Người / Task / PR:** 27/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09, UC10; BE `ExcelBundleDto` (thêm `HasMaterials`, `Materials`), `ExcelBundleCheckResultDto.Materials`, `MissingMaterialDto` (thêm khổ, màu gợi ý), `IExcelMaterialParser` / `ClosedXmlMaterialParser`, `MaterialSheetChecker`, `ExcelBundleService`, `ImportTemplateService` (file mẫu NVL của đơn, Form mã hàng, Định mức + bìa có thêm sheet NVL); FE popup kiểm tra Excel (thêm tab NVL), form tạo / sửa đơn (`OrderExcelImports`, `useOrderForm`, `orderExcelImports`). Không đổi DB.
- **Tài liệu gốc ghi:** DEV-ALL-123: sheet NVL của đơn chỉ có thêm cột tùy chọn Tên NVL, Đơn vị để gợi ý khi thêm NVL chưa có; DEV-ALL-150: Bìa của đơn, NVL của đơn ở form đơn đều không bắt buộc, Bìa đứng trước NVL.
- **Code đang làm:** (1) file Excel nhận thêm sheet NVL (cột Mã NVL, Tên NVL, Loại FABRIC/TRIM, Đơn vị, Màu, Khổ vải (m)). Mã đã có trong hệ thống mà tên, loại, đơn vị (phụ liệu), màu hoặc khổ (vải) khác thì dòng báo lỗi "NVL trùng mã nhưng khác thông tin" kèm tên các thông tin khác; mã trùng ngay trong sheet cũng lỗi. Mã chưa có thì kiểm như thêm NVL tay (tên bắt buộc, vải cần khổ, phụ liệu cần đơn vị, không trùng tên + loại + màu) và được thêm vào danh mục khi lưu, thông tin điền sẵn vào bảng "NVL chưa có" (Admin vẫn sửa được). NVL ở Định mức / NVL của đơn mà không có trong sheet NVL vẫn là cảnh báo NVL mới như trước (Admin tự điền). (2) Form tạo / sửa đơn: NVL của đơn đứng trước Bìa của đơn, popup NVL của đơn có thêm tab NVL; NVL mới của sheet NVL được thêm vào danh mục rồi mới nhập NVL của đơn khi Lưu đơn (trước đây form đơn bỏ qua NVL mới). (3) Tạo đơn mới bắt buộc đã chọn file NVL của đơn, thiếu thì không cho Lưu đơn; sửa đơn vẫn không bắt buộc.
- **Lý do:** người dùng yêu cầu: NVL nhập cùng file, phát hiện NVL trùng mã nhưng khác thông tin, NVL của đơn là bắt buộc lúc tạo đơn.
- **Ảnh hưởng người khác:** Thái (kho, NVL của đơn); Khiêm (mã hàng, định mức). File mẫu Excel đã đổi, cần tải lại file mẫu.
- **Cần sửa trong tài liệu:** có (UC09: form đơn, NVL của đơn bắt buộc khi tạo; UC10: sheet NVL trong file nhập định mức; mô tả file mẫu Excel).
- **Trạng thái:** Mở

### DEV-ALL-193 · Tạo mã hàng trên form đơn kiểm cả NVL đã nhập ở NVL của đơn

- **Ngày / Người / Task / PR:** 27/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09, UC10; BE `ExcelBundleCheckDto.PendingMaterials`, `ExcelBundleService`, `MaterialSheetChecker`, `Messages.MaterialSheetPendingConflict`; FE `usePendingMaterials`, `OrderForm`, `useOrderForm`, `useExcelReview`, `useProductFormImports`, `ExcelReviewModal`, `orderExcelImports`. Không đổi DB.
- **Tài liệu gốc ghi:** DEV-ALL-192: popup Excel chỉ so NVL với danh mục và sheet NVL của chính file đang nhập.
- **Code đang làm:** trên form đơn, sau khi Xác nhận NVL của đơn, popup Excel của mã hàng tạo trên form coi NVL mới của đơn như đã có: định mức dùng mã đó không còn cảnh báo "NVL chưa có", chọn được trong ô Mã NVL; sheet NVL của mã hàng cùng mã mà khác thông tin thì lỗi "trùng mã với NVL đã nhập ở NVL của đơn". Khi Lưu đơn: tạo NVL mới của đơn trước, rồi nhập định mức mã hàng (trước đây NVL của đơn tạo sau nên định mức dùng NVL đó không nhập được), không tạo trùng. Chỉ kiểm theo chiều này: nhập NVL của đơn sau khi đã khai mã hàng thì không kiểm lại mã hàng; khi trùng mã, thông tin ở NVL của đơn được dùng.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Khiêm (mã hàng, định mức); Thái (NVL của đơn).
- **Cần sửa trong tài liệu:** có (UC09: tạo mã hàng trên form đơn).
- **Trạng thái:** Mở

### DEV-ALL-194 · Km lúc đi chỉ gợi ý dưới ô, không điền sẵn

- **Ngày / Người / Task / PR:** 28/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC35; FE `ExportDispatchModal`, `TripStartModal` (Sổ xe, Ghi chuyến mới). Không đổi BE, DB.
- **Tài liệu gốc ghi:** DEV-ALL-127: chọn xe thì ô km lúc đi điền sẵn km cuối chuyến trước.
- **Code đang làm:** ô km lúc đi để trống; km cuối chuyến trước (lấy từ DB) hiện thành chữ xám dưới ô "Km cuối chuyến trước: ...", luôn thấy (không cần rê chuột như gợi ý khác). Thủ kho phải tự nhập, vẫn bắt buộc. Đổi xe thì xóa số đã gõ. Ô km đầu ở Sổ xe > Ghi chuyến mới (trước đây cũng điền sẵn km hiện tại của xe) làm giống vậy.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Thái (xuất hàng); Thảo (sổ xe).
- **Cần sửa trong tài liệu:** có (luồng xuất hàng bằng xe công ty).
- **Trạng thái:** Mở

### DEV-ALL-195 · Giao diện điện thoại cho vai trò xưởng

- **Ngày / Người / Task / PR:** 28/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** FE `MainLayout`, `MobileTabBar`, `mobileNav`, `useWorkshopMobile`, `DataTable`, `cardTable`, `TableToolbar`, `NotificationBell`, `styles/workshop-mobile.css`, bảng ở `TeamMealMemberList`, `WorkerSlipsTable`, `ConfirmBatchModal`, `ConfirmWorkerOnBehalfModal`. Không đổi BE, DB.
- **Tài liệu gốc ghi:** Coding Rules 4.9: dùng được trên màn ≥ 1280px, màn thao tác tại xưởng dùng được trên tablet; DEV-KI-14-1: làm gọn từng màn xưởng cho điện thoại.
- **Code đang làm:** với Worker, TeamLeader, TeamDeputy, QaQc, Electrician trên màn rộng tối đa 767px: (1) thanh lối tắt ở đáy màn gồm Trang chủ, tối đa 3 việc hay làm theo vai trò (lọc theo quyền và loại tổ) và Menu; (2) bảng xếp thành thẻ, mỗi ô một hàng "tên cột — giá trị", không cuộn ngang; (3) hộp thoại (trừ hộp xác nhận) chiếm cả màn, nút ở đáy; (4) nút, ô nhập cao tối thiểu 40px, chữ trong ô 16px; bộ lọc mỗi mục một dòng. Vai trò khác và màn rộng hơn giữ nguyên. Riêng màn Giao sản lượng theo ngày: ô mã hàng, màu - size chỉ hiện khi đã chọn đơn; ô tìm, tình trạng việc (đổi thành nút bấm một chạm, nhãn "Chưa giao" / "Đã giao") và bảng công nhân chỉ hiện khi đã chọn dòng đơn; nút ở dòng công nhân có chữ "Giao việc" (không được giao, VD ngày đã qua: "Xem"); trên điện thoại thẻ công nhân xếp số liệu 3 cột, ẩn tiêu đề lặp. Áp dụng chung cho các màn khác của vai trò xưởng trên điện thoại: hàng bộ lọc mỗi mục một dòng; nút chỉ có biểu tượng ở dòng bảng hiện thêm tên thao tác; trang chỉ có một thẻ thì ẩn tiêu đề lặp, nút chính rộng hết màn. Màn Sản lượng cuối ca: tình trạng nhập đổi từ ô chọn thành nút bấm một chạm (cả máy tính), thẻ công nhân gọn như màn giao theo ngày.
- **Lý do:** người dùng yêu cầu giao diện điện thoại dễ dùng hơn.
- **Ảnh hưởng người khác:** mọi luồng có màn cho các vai trò trên (bảng mới nên dùng `DataTable`, hoặc `CARD_TABLE_CLASS` + `withCardLabels`).
- **Cần sửa trong tài liệu:** có (mô tả giao diện mobile, ảnh màn hình).
- **Trạng thái:** Mở

### DEV-ALL-196 · Báo người gửi khi xác nhận số nhận thấp hơn số gửi

- **Ngày / Người / Task / PR:** 28/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** BE `ShortfallNotice` (mới), `WorkAllocationService`, `CutHandoverService`, `FgHandoverService`, `MaterialIssueService`, `MaterialReturnService`; FE `useViewingId` và 4 màn phiếu (bàn giao BTP, bàn giao thành phẩm, phiếu cấp, phiếu trả). Không đổi DB.
- **Tài liệu gốc ghi:** các luồng xác nhận đã bắt buộc nhập lý do khi số nhận khác số gửi, nhưng không có thông báo riêng cho người gửi.
- **Code đang làm:** người nhận xác nhận ít hơn số gửi thì người gửi nhận thông báo "Số nhận thấp hơn số gửi" ghi từng dòng bị giảm (gửi, nhận, lý do). Người nhận thông báo: công nhân xác nhận → tổ trưởng / tổ phó tổ may; Thủ kho nhận BTP → tổ trưởng / tổ phó tổ cắt; Thủ kho nhận thành phẩm → QA/QC lập phiếu; tổ nhận phiếu cấp → người lập phiếu (Thủ kho); Thủ kho nhận phiếu trả → tổ trưởng / tổ phó tổ trả. Bàn giao BTP, thành phẩm, phiếu cấp, phiếu trả: bấm thông báo mở thẳng phiếu (`?id=`), chi tiết phiếu đã có cột số nhận và lý do lệch. Giao việc cho công nhân: thông báo mở màn Giao sản lượng. Không thông báo khi tổ trưởng xác nhận hộ công nhân.
- **Lý do:** người dùng yêu cầu người gửi biết số bị giảm và xem lại được.
- **Ảnh hưởng người khác:** Thái (kho, cắt), Minh (giao việc, sản lượng), Kiều (QA/QC).
- **Cần sửa trong tài liệu:** có (các UC xác nhận bàn giao, phiếu cấp, phiếu trả, giao việc: thêm bước báo người gửi).
- **Trạng thái:** Mở

### DEV-ALL-197 · Sắp xếp theo cột phía máy chủ cho danh sách phân trang

- **Ngày / Người / Task / PR:** 28/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** mọi màn danh sách phân trang. BE `SortableSelect` (mới), `QueryableExtensions.ToPagedAsync` và các service / repository gọi `ToPagedAsync` (đổi `Select(...).ToPagedAsync(query, ct)` thành `ToPagedAsync(selector, query, ct)`); FE `DataTable`, `useTableQuery`, `utils/tableSort`. Không đổi DB.
- **Tài liệu gốc ghi:** Coding Rules 2.1: phân trang / lọc có tham số `sortBy`, `sortDir`; không nêu cột nào sắp được.
- **Code đang làm:** bấm tiêu đề cột ở bảng thì FE gửi `sortBy` (tên cột DTO, không phân biệt hoa thường) và `sortDir` (`asc` / `desc`); BE sắp theo biểu thức tương ứng trong `Select` của danh sách trước khi phân trang, cột đầu của DTO (thường là Id) làm khóa phụ. Cột không có trong DTO, kiểu không phải số / chữ / ngày, hoặc dùng hàm EF không dịch được thì bỏ qua và giữ thứ tự mặc định. Bảng không phân trang ở máy chủ sắp trong các dòng đang có. Tồn kho (số dư và nhập - xuất - tồn, sắp trong bộ nhớ vì số liệu tính ở C#), bảng công và chấm bù cũng sắp ở máy chủ (`TimesheetQuery`, `AdjustmentQuery` thêm `SortBy`, `SortDir`); cột hiển thị ghép nhiều dữ liệu (NVL, thuộc về) sắp theo mã NVL / mã đơn. Chưa làm: chia dòng đơn cho tổ, bảng lương, thẻ trên điện thoại (không có hàng tiêu đề).
- **Lý do:** người dùng yêu cầu sắp xếp ở phía máy chủ để thứ tự đúng trên mọi trang.
- **Ảnh hưởng người khác:** mọi luồng có danh sách phân trang (Thái, Minh, Khiêm, Kiều, Thảo).
- **Cần sửa trong tài liệu:** có (mô tả bảng danh sách: sắp xếp theo cột).
- **Trạng thái:** Mở

### DEV-ALL-198 · Công nhân chỉ xác nhận số được giao là đúng; lỗi nhập hiện ngay khi gõ

- **Ngày / Người / Task / PR:** 29/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC60 (công nhân xác nhận việc được giao), UC54 (tổ trưởng xác nhận hộ); BE `ConfirmWorkAllocationBatchDto` (nhận danh sách Id), `ConfirmOnBehalfDto` (chỉ lý do, dùng chung cho xác nhận hộ từng phiếu và theo công nhân), bỏ `ConfirmWorkAllocationDto`, `ConfirmWorkAllocationItemDto`, `ConfirmWorkerOnBehalfDto`, endpoint `POST worker/work-allocations/{id}/confirm` không còn body; FE `MyPieceMovementsPage` (xác nhận có hộp xác nhận, bỏ `ConfirmMovementModal`, `ConfirmBatchModal`), `utils/formValidate`; các ô nhập có `validateTrigger="onSubmit"` của thanh toán đơn hàng / đơn mua. Không đổi DB (cột `ConfirmedQty`, `DiscrepancyReason` giữ nguyên; phiếu mới luôn `ConfirmedQty` = `Quantity`, không lý do lệch).
- **Tài liệu gốc ghi:** DEV-ALL-126 / DEV-ALL-109 và UC60: công nhân đếm số thực nhận (từ 1 đến số trên phiếu), lệch số phải ghi lý do; xác nhận hàng loạt có sửa số và lý do chung.
- **Code đang làm:** công nhân chỉ xem số tổ trưởng giao rồi bấm Xác nhận (nhận đúng số trên phiếu) hoặc Từ chối kèm lý do; xác nhận hàng loạt chỉ chọn phiếu rồi xác nhận. Tổ trưởng xác nhận hộ cũng chỉ ghi lý do. Thu hồi: xác nhận đủ số thu hồi, vượt phần công nhân còn giữ thì báo lỗi và công nhân từ chối. Thông báo "Số nhận thấp hơn số gửi" của DEV-ALL-196 không còn áp dụng cho giao việc (chỉ còn bàn giao BTP, thành phẩm, phiếu cấp, phiếu trả). Phiếu cũ đã lệch số vẫn hiện cột số xác nhận và lý do lệch ở danh sách.
- **Lý do:** người dùng yêu cầu công nhân chỉ xác nhận số được giao có đúng hay không.
- **Ảnh hưởng người khác:** Minh (giao việc, sản lượng), Thái (kho: các phiếu bàn giao / cấp / trả vẫn nhập số nhận như cũ).
- **Cần sửa trong tài liệu:** có (UC60: bước công nhân xác nhận, bỏ nhập số nhận và lý do lệch; UC54; bảng test case xác nhận lệch số).
- **Trạng thái:** Mở

### DEV-ALL-199 · Báo cáo kế toán: bỏ giờ tăng ca, thêm bậc thợ, sản lượng, số lượng lỗi

- **Ngày / Người / Task / PR:** 29/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC36; BE `WorkdayOvertimeRowDto`, `WorkdayOvertimeReportDto`, `IAccountingReportRepository` (`GetTimesheetRowsAsync` bỏ giờ tăng ca, thêm bậc thợ; mới `GetProductionTotalsAsync`), `AccountingReportService`, `ClosedXmlAccountingReportWriter` (sheet `CongTangCa`); FE `accounting-reports` (bảng và tab công). Không đổi DB.
- **Tài liệu gốc ghi:** UC36: báo cáo công + tăng ca theo nhân viên trong tháng (công ngày thường, công Chủ nhật, tổng công, giờ tăng ca).
- **Code đang làm:** bỏ cột giờ tăng ca (cả file Excel và màn web); thêm Bậc thợ (bậc hiện tại của nhân viên `Employee.CurrentGradeCode`), Sản lượng (tổng số lượng công đoạn đã báo trong tháng, `OutputRecord`), Số lượng lỗi (tổng số lượng các phiếu hàng hỏng chưa hủy mà nhân viên chịu trách nhiệm, `DefectRecord`). Tên sheet giữ `CongTangCa`; chỉ có nhân viên có công trong tháng mới có dòng. Cột Excel: Mã NV, Họ tên, Tổ, Bậc thợ, Công ngày thường, Công Chủ nhật, Tổng công, Sản lượng, Số lượng lỗi.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Minh (báo cáo kế toán, bảng công); Kiều (sản lượng, hàng hỏng).
- **Cần sửa trong tài liệu:** có (UC36: nội dung báo cáo công; mô tả file Excel).
- **Trạng thái:** Mở

### DEV-ALL-200 · Báo cáo công: sản lượng theo công đoạn × đơn giá theo thời điểm, mỗi tổ một sheet

- **Ngày / Người / Task / PR:** 29/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC36; BE `WorkdayOvertimeRowDto` (thêm `Operations`, `OutputAmount`), `WorkerOperationOutputDto` (mới), `WorkdayOvertimeReportDto` (thêm `TotalOutputAmount`), `IAccountingReportRepository.GetProductionTotalsAsync` (trả `EmployeeProduction`), `AccountingReportService`, `ClosedXmlAccountingReportWriter`; FE `WorkdayOvertimeTable`. Không đổi DB.
- **Tài liệu gốc ghi:** DEV-ALL-199: sheet `CongTangCa` một sheet chung, sản lượng là tổng số lượng của cả tháng.
- **Code đang làm:** sản lượng chia theo công đoạn; mỗi lần báo sản lượng đã gắn mức giá có hiệu lực lúc báo (`OutputRecord.PieceRateId`) nên thành tiền = Σ số lượng × đơn giá của đúng mức giá đó. Giá đổi giữa tháng thì công đoạn đó có nhiều dòng, mỗi dòng một mức giá. File Excel: mỗi tổ một sheet tên `Cong {mã tổ}` (nhân viên chưa có tổ ở sheet `Cong KhongTo`), mỗi nhân viên nhiều dòng theo công đoạn, các ô thông tin của nhân viên (mã, tên, bậc thợ, công, số lượng lỗi) gộp ô theo chiều dọc, thêm cột Tổng tiền (tổng thành tiền của nhân viên, cũng gộp ô), có dòng tổng cộng của tổ; tiền hiển thị số nguyên (có phần lẻ thì hai chữ số lẻ); các bảng trong file (công theo tổ, suất ăn, sổ xe) có viền đen mảnh ở mọi cạnh ô. Màn web: cột Thành tiền và dòng mở rộng xem từng công đoạn. Tổ lấy theo tổ hiện tại của nhân viên. Số lượng lỗi vẫn là tổng của nhân viên, chưa chia theo công đoạn, chưa nhân giá.
- **Lý do:** người dùng yêu cầu. Lưu ý: thành tiền sản lượng chính là lương khoán tạm tính của công nhân, trong khi chú thích cũ của báo cáo này ghi không chứa lương; báo cáo chỉ Kế toán xem.
- **Ảnh hưởng người khác:** Minh (báo cáo kế toán, lương tạm tính); Kiều (sản lượng, đơn giá công đoạn).
- **Cần sửa trong tài liệu:** có (UC36: nội dung báo cáo công và cấu trúc file Excel).
- **Trạng thái:** Mở

### DEV-ALL-201 · Thứ tự mặc định của bảng: mới tạo nhất lên đầu

- **Ngày / Người / Task / PR:** 29/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** các danh sách phân trang: lay cắt, hàng hỏng, QC, đơn giá công đoạn, chuyến xe, xe, nhà cung cấp, NVL, nhân viên, khách hàng, mã hàng, đơn hàng, chấm bù, NVL chờ nhận (tab NVL khách cấp theo đơn mới nhất, tab đơn mua theo đơn mua mới nhất, trong đơn vẫn theo mã NVL), NVL của đơn (kèm sắp xếp theo cột, tính trong bộ nhớ); các danh sách khác đã sắp theo Id giảm dần từ trước. Không đổi DB.
- **Tài liệu gốc ghi:** không nêu thứ tự mặc định; trước đây mỗi bảng một kiểu (theo ngày làm việc, tên, mã, hạn giao...).
- **Code đang làm:** mặc định mọi bảng sắp theo thứ tự tạo giảm dần (Id giảm dần; Id tăng theo thời điểm tạo nên tương đương ngày tạo), người dùng bấm tiêu đề cột để đổi (DEV-ALL-197). Giữ nguyên thứ tự riêng ở: ô chọn / tra cứu (theo chữ cái hoặc hạn giao), lưới chia dòng đơn cho tổ (theo đơn - mã hàng - màu - size), bảng công (theo ngày chấm công), số dư tồn kho và nhập - xuất - tồn (theo mã NVL / mã đơn), bảng tổng hợp công nhân của phiếu giao việc (theo mã công nhân), bảng trạng thái xe (xe đang chạy lên đầu), danh sách tổ (dùng chung cho ô chọn, theo mã tổ), cấu hình công đoạn (theo trình tự), báo cáo doanh thu / hòa vốn (theo mã đơn).
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** mọi luồng có danh sách (Thái, Minh, Khiêm, Kiều, Thảo).
- **Cần sửa trong tài liệu:** có (mô tả các màn danh sách: thứ tự mặc định).
- **Trạng thái:** Mở

### DEV-ALL-202 · Cập nhật thời gian thực và thông báo tới ngay

- **Ngày / Người / Task / PR:** 29/11/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** BE `IRealtimeBroadcaster`, `RealtimeBroadcaster`, `RealtimeSaveChangesInterceptor` (gắn vào `NxMtdDbContext`), `RealtimeController` (`GET api/v1/common/realtime/stream`); FE `services/realtime.ts`, `useRealtimeSync` (gắn ở `MainLayout`), `useUnreadCount`, `useNewNotificationToast`. Không đổi DB. Thêm gói test `Microsoft.EntityFrameworkCore.InMemory` cho `Application.Tests`.
- **Tài liệu gốc ghi:** thông báo chuông và toast được nạp lại mỗi 30 giây (chưa có push thời gian thực); màn hình chỉ cập nhật khi người dùng tự tải lại hoặc thao tác.
- **Code đang làm:** sau mỗi lần lưu dữ liệu thành công, máy chủ đẩy sự kiện `changed` (kèm tên bảng đổi) tới mọi trình duyệt đang mở và sự kiện `notification` riêng cho người nhận thông báo mới. Trình duyệt giữ một kết nối Server-Sent Events (token ở header Authorization, không ở URL; kết nối đóng sau tối đa 10 phút và tự nối lại, mất kết nối thì thử lại tăng dần đến 30 giây). Nhận `changed` thì đợi 0,6 giây rồi nạp lại mọi truy vấn đang hiển thị tại chỗ (trang, bộ lọc, ô đang nhập giữ nguyên); nhận `notification` thì chuông và toast cập nhật ngay. Nối lại được sau khi mất kết nối thì nạp lại một lần để bù. Nạp lại định kỳ của thông báo giữ làm dự phòng, giãn từ 30 giây ra 2 phút. Chỉ chạy một máy chủ API (sự kiện giữ trong bộ nhớ); chạy nhiều bản cần bộ đẩy dùng chung (Redis).
- **Lý do:** người dùng yêu cầu thông báo tới ngay và màn của người kia tự cập nhật khi có dữ liệu mới, không reset trang.
- **Ảnh hưởng người khác:** mọi luồng (mọi màn tự nạp lại khi có thay đổi); người vận hành server (nginx giữ nguyên, đã có header `X-Accel-Buffering: no`).
- **Cần sửa trong tài liệu:** có (mô tả thông báo: tới ngay thay vì định kỳ; các màn danh sách tự cập nhật).
- **Trạng thái:** Mở

### DEV-ALL-203 · Thêm thông báo cho các bước xác nhận / hủy

- **Nội dung:** thông báo tới vai trò đang chờ: Thủ kho khi phiếu nhập NVL được xác nhận và khi phiếu bàn giao BTP / thành phẩm / phiếu trả / phiếu xuất bị hủy; Giám đốc khi bảng lương gửi duyệt; Kế toán khi bảng lương được duyệt, bị từ chối (kèm lý do) hoặc đơn mua bị hủy. Người thao tác không tự nhận thông báo.
- **Lý do:** người dùng yêu cầu thêm thông báo cho các loại như xác nhận NVL.
- **Ảnh hưởng người khác:** Thủ kho, Kế toán, Giám đốc (thêm thông báo, không đổi nghiệp vụ).
- **Cần sửa trong tài liệu:** có (danh sách sự kiện có thông báo).
- **Trạng thái:** Mở

### DEV-ALL-204 · Đơn xin NVL theo lệnh cắt và ô chọn không lặp

- **Nội dung:** chọn lệnh cắt thì tạo đủ dòng cho mọi vải còn xin được (vải chưa tính số cần hoặc đã xin đủ theo số cần xin hết số còn xin được); đổi lệnh thì lỗi số lượng của lệnh trước bị xóa, số còn xin đổi thì ô đang báo lỗi được kiểm lại. Sửa lỗi dòng vừa tự điền bị mất giá trị ở chế độ dev (form `preserve={false}` + StrictMode): ô NVL và số lượng của dòng đặt `preserve`; ô số lượng được kiểm lại ngay khi tự điền. Ô chọn NVL / chi tiết / mã hàng trong danh sách dòng (đơn xin NVL, xuất kho NVL và thành phẩm, trả phế phẩm, cắt bù) không hiện mục đã chọn ở dòng khác.
- **Lý do:** người dùng báo chỉ tạo 1 dòng dù lệnh có 2 vải, lỗi cũ còn khi đổi lệnh, và phải chọn lại mục đã chọn ở trên.
- **Ảnh hưởng người khác:** tổ cắt, thủ kho, tổ trưởng (chỉ thay đổi giao diện).
- **Cần sửa trong tài liệu:** có (mô tả gợi ý dòng theo lệnh cắt).
- **Trạng thái:** Mở

### DEV-ALL-205 · Có thể lấy theo số thực nhận

- **Nội dung:** số vải đã xin của lệnh cắt (cột Có thể lấy = trần − đã xin) trước đây luôn cộng số trên đơn xin. Nay đơn đã Hoàn thành thì cộng số tổ xác nhận nhận ở các phiếu cấp đã nhận; đơn chưa hoàn thành vẫn cộng số xin. Dùng chung cho kiểm khi lưu đơn xin. Cùng quy tắc cho số còn bàn giao được của phiếu bàn giao BTP (tổ cắt) và bàn giao thành phẩm (QA/QC): phiếu đã nhận tính theo số thực nhận, phiếu chờ nhận tính theo số giao. Phiếu trả hàng đã tính theo số thực nhận từ trước.
- **Lý do:** người dùng báo tổ xác nhận nhận thiếu và nhập lại số thực nhận nhưng số có thể lấy không đổi.
- **Ảnh hưởng người khác:** tổ cắt, Thủ kho (số còn xin được tăng khi nhận thiếu).
- **Cần sửa trong tài liệu:** có (cách tính đã xin theo lệnh cắt, DEV-ALL-92).
- **Trạng thái:** Mở

### DEV-ALL-206 · Lệnh cắt đã hoàn thành vẫn làm tiếp được

- **Nội dung:** trước đây lệnh Hoàn thành (tự hoàn thành khi BTP đã vào kho đủ kế hoạch, hoặc Quản đốc đóng lệnh) chỉ xem được bàn cắt, không tạo thêm. Nay lệnh Hoàn thành vẫn tạo / sửa bàn cắt, tạo phiếu bàn giao BTP, xin NVL theo lệnh và cấp vải được; chỉ lệnh Hủy bị khóa (`WorkOrderStatuses.AllowsWork`). Trạng thái lệnh giữ nguyên Hoàn thành.
- **Lý do:** người dùng cần cắt thêm / bù phần thiếu ở lệnh cũ.
- **Ảnh hưởng người khác:** tổ cắt, Thủ kho (cấp vải), Quản đốc.
- **Cần sửa trong tài liệu:** có (điều kiện trạng thái lệnh cắt ở UC51 và các bước liên quan).
- **Trạng thái:** Mở

### DEV-ALL-207 · Vải còn lại tính theo lệnh

- **Nội dung:** trước đây trần số mét ở bàn cắt và cột vải còn lại của lệnh tính theo tổ trên cả đơn (gộp vải đã nhận và các bàn của mọi lệnh cùng đơn). Nay tính riêng từng lệnh: tổ đang giữ = đã nhận theo lệnh − đã trả theo lệnh; đã cắt = số mét các bàn của lệnh. Nhãn đổi thành "Còn lại của lệnh". Phần kiểm vải đủ / thiếu khi lập lệnh (WorkOrderFabricChecker) giữ nguyên theo tổ trên đơn.
- **Lý do:** người dùng muốn trần số mét vải là số vải còn lại của lệnh, không phải của cả tổ trên đơn (màn bàn cắt LC-20261129-001 hiện 780 m do cộng vải của lệnh khác).
- **Ảnh hưởng người khác:** tổ cắt (trần nhập số mét), Quản đốc (số vải còn lại ở lệnh cắt).
- **Cần sửa trong tài liệu:** có (DEV-ALL-90, 93: cách tính vải còn lại).
- **Trạng thái:** Mở

### DEV-ALL-208 · Cấp BTP không vượt đơn xin

- **Nội dung:** DEV-ALL-108 cho Thủ kho cấp vượt số trong đơn xin (chỉ cảnh báo). Với BTP theo đơn xin nay chặn: tổng cấp của từng dòng đơn (các phiếu cấp còn hiệu lực của đơn xin, trừ phiếu bị từ chối, phiếu đã nhận tính số tổ xác nhận, cộng các dòng của phiếu đang lập) không quá số xin; màn cấp báo lỗi đỏ và không lưu. Vải / NVL giữ như DEV-ALL-108 (cảnh báo).
- **Lý do:** người dùng yêu cầu xin bao nhiêu cấp không quá đơn xin, kể cả lập nhiều phiếu.
- **Ảnh hưởng người khác:** Thủ kho (cấp BTP theo đơn xin).
- **Cần sửa trong tài liệu:** có (DEV-ALL-108, luồng cấp BTP).
- **Trạng thái:** Mở

### DEV-ALL-209 · Nút Lưu mờ khi form báo lỗi

- **Nội dung:** hook `useFormErrors` (fe/src/hooks) đọc lỗi đang hiện của form; ~55 form tạo / sửa phiếu và đơn, và các form xác nhận nhận hàng, đặt `disabled` cho nút Lưu / Xác nhận khi còn lỗi. Chưa bấm gì thì nút vẫn bấm được (lỗi hiện khi nhập hoặc khi bấm lưu), cảnh báo (warningOnly) không làm mờ nút.
- **Lý do:** người dùng yêu cầu form báo lỗi không lưu được thì nút lưu / xác nhận mờ và không bấm được.
- **Ảnh hưởng người khác:** mọi vai trò dùng form nhập.
- **Cần sửa trong tài liệu:** có (hành vi nút lưu của form).
- **Trạng thái:** Mở

### DEV-ALL-210 · Kiểm kê: lệch phải ghi lý do, bỏ Phạm vi

- **Nội dung:** dòng có số đếm khác số sổ phải có lý do ở cột Lý do lệch (trước là Ghi chú, tùy chọn); form báo lỗi ngay dưới ô và nút Lưu mờ, BE từ chối phiếu thiếu lý do (số sổ lấy lúc lưu). Dòng khớp sổ hoặc để trống không cần lý do. Phiếu Chờ duyệt cũng sửa được (trước chỉ phiếu Bị trả lại): Thủ kho sửa, số sổ chụp lại lúc lưu, Quản đốc / Admin được báo lại; phiếu Đã duyệt vẫn khóa. Bỏ ô Phạm vi khỏi form lập phiếu, danh sách và chi tiết phiếu (cột Stocktake.Scope giữ nguyên trong DB, không còn nhập).
- **Lý do:** người dùng yêu cầu những dòng lệch bắt buộc ghi lý do; Phạm vi chỉ là ghi chú không có tác dụng lọc nên bỏ.
- **Ảnh hưởng người khác:** Thủ kho (lập phiếu), người duyệt kiểm kê (thấy lý do ở mọi dòng lệch).
- **Cần sửa trong tài liệu:** có (UC48: lý do lệch bắt buộc, bỏ Phạm vi).
- **Trạng thái:** Mở

### DEV-ALL-211 · Hòa vốn chỉ chia theo sản lượng

- **Nội dung:** thay DEV-ALL-171 và DEV-MI-13-1. Mỗi lần tính chỉ ghi một dòng / mã hàng (AllocationBasis = OUTPUT); bỏ phần quy đổi giờ công từ chấm công và sản lượng, bỏ mục "Giờ công" ở popup tính, bỏ nhóm cột và thặng dư "Theo giờ công" ở bảng, thẻ tổng quan, chi tiết và file Excel. Dòng LABOUR_HOURS của các lần tính cũ còn trong DB, bị ẩn khi đọc (schema và ràng buộc giữ nguyên).
- **Lý do:** người dùng yêu cầu bỏ cách tính theo giờ công.
- **Ảnh hưởng người khác:** Admin (màn Hòa vốn & giá trị thặng dư).
- **Cần sửa trong tài liệu:** có (UC11, DEV-MI-13-1).
- **Trạng thái:** Mở

### DEV-ALL-212 · Phiếu QA/QC làm mất SP hoàn thiện

- **Nội dung:** thêm loại phiếu QC_LOSS cạnh Sửa lại / Hàng hủy / Nhập sai sản lượng. Tổ trưởng ghi: ô Công đoạn thành mục cố định "Kiểm hoàn thiện (QA/QC)" (DefectRecord.OperationId = NULL), ô Người gây lỗi chỉ liệt kê QA/QC của tổ, ghi chú lý do bắt buộc, không đơn giá, không trừ tiền, hiệu lực ngay. Phiếu sinh một dòng QcBatch số âm (DefectRecordId) trừ SP hoàn thiện của tổ nên KPI, số còn bàn giao được, tiến độ đơn tự trừ đúng; số trừ không vượt SP hoàn thiện tổ đang giữ = min(QC của tổ, QC mọi tổ − đã bàn giao kho). Hàng làm mất vẫn không quay lại "đang trên chuyền" (tính như Scrap ở các phép tính hàng trên chuyền, trả BTP) và không tính vào tỉ lệ lỗi KPI của tổ. Sửa / hủy phiếu cập nhật / xóa dòng âm; dòng QC âm không sửa / xóa trực tiếp ở màn QC. Chỉ báo cho QA/QC bị ghi lỗi.
- **Lý do:** người dùng yêu cầu ghi lỗi cho QA/QC làm mất SP hoàn thiện và trừ SP hoàn thiện của tổ; chặn nếu vượt số tổ đang giữ sau khi QA/QC kiểm; chỉ báo QA/QC.
- **Thay đổi DB:** SQL/patches/2026-11-29_qc_loss.sql (đã chạy trên NXMTD) và NX-MTD_Database.sql: DefectRecord.OperationId NULL, CK_DR_Type / CK_DR_Rate / CK_DR_Operation, QcBatch.DefectRecordId + UX_QC_Defect, CK_QC_Qty cho số âm khi gắn phiếu, vw_KpiDailyResult bỏ QC_LOSS khỏi số hàng lỗi.
- **Ảnh hưởng người khác:** tổ trưởng may (ghi phiếu), QA/QC (nhận thông báo), Quản đốc (KPI, bàn giao).
- **Cần sửa trong tài liệu:** có (UC56 loại phiếu, UC57 đợt QC âm).
- **Trạng thái:** Mở

---

### DEV-ALL-213 · Nhập công đoạn: chia giá tổng theo TGQĐ, Admin cấu hình hệ số bậc

- **Ngày / Người / Task / PR:** 01/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25, UC26; `OperationService` (nhập Excel), `ClosedXmlOperationParser`, `SkillFactorService`, API `admin/skill-factors` (GET, PUT), tham số `totalPrice` của 4 API nhập công đoạn, `SystemSetting` khóa `TGQD_SKILL_FACTORS` (file migrate `SQL/patches/2026-12-01_tgqd_skill_factors.sql`).
- **Tài liệu gốc ghi:** Kế toán lập công đoạn và đơn giá từng công đoạn (UC25). Code trước đó (DEV-KI-01-4, DEV-ALL-190) đọc đơn giá từ cột TIỀN; (DEV-ALL-116, 146) đọc thêm cột NHÓM CÔNG ĐOẠN, CHI TIẾT, CUỐI.
- **Code đang làm:**
  - Không đọc cột TIỀN và TGQĐ của file. Các cột khác (STT, BƯỚC CÔNG VIỆC, BẬC, TGCT, THIẾT BỊ, NHÓM CÔNG ĐOẠN, CHI TIẾT, CUỐI) đọc như trước (DEV-KI-01-2, DEV-ALL-116, DEV-ALL-146); file mẫu bỏ cột TIỀN.
  - Kế toán nhập giá tổng của toàn bộ công đoạn (vd 32.727). TGQĐ = TGCT × hệ số bậc; đơn giá = giá tổng / tổng TGQĐ × TGQĐ, đúng công thức file Excel của phòng kỹ thuật. Mỗi dòng làm tròn 2 số lẻ nên tổng các đơn giá có thể lệch giá tổng vài phần trăm đồng (file DESERT: 101 công đoạn, tổng TGQĐ 6.154,08, tổng đơn giá 32.727,02); bản xem trước hiện tổng sau làm tròn. Đơn giá trên bảng xem trước không sửa tay được (đổi giá bằng cách đặt giá cả mã hàng, DEV-ALL-215).
  - Bậc và TGCT bắt buộc ở mọi dòng. Còn dòng lỗi thì chưa chia giá và không cho nhập (trước đây bỏ qua dòng lỗi, nay làm vậy sẽ dồn giá tổng sang dòng khác).
  - Admin cấu hình hệ số bậc 1–9 ở màn "Hệ số TGQĐ" trong menu Hệ thống (DEV-ALL-214) (lớn hơn 0, không quá 10, tối đa 4 số lẻ; để trống = bậc chưa dùng, dòng dùng bậc đó báo lỗi). Mặc định theo file Excel: bậc 1 = 1, 2 = 1,07, 3 = 1,14, 4 = 1,21. Đổi hệ số không đổi đơn giá đã nhập; có ghi nhật ký.
- **Lý do:** người dùng yêu cầu chỉ đổi cách tính giá (phần khác giữ như cũ): công đoạn, bậc, TGCT là dữ liệu tính giá, kế toán nhập giá tổng để tính giá từng công đoạn như Excel, Admin cấu hình hệ số nhân TGQĐ.
- **Ảnh hưởng người khác:** Kế toán (cách nhập công đoạn), Admin (thêm cấu hình). Test tích hợp `Batch3/B3OperationImportTests` (và các test B3 dùng chung API nhập công đoạn), test hệ thống `Module3`, `NFR/Group3` còn viết theo cách nhập cũ, cần nhóm QA cập nhật bảng test case.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25 / UC26: cột của file nhập, giá tổng, công thức chia đơn giá, màn cấu hình hệ số
  - [ ] `NX-MTD_Database_Giai_thich.md`: khóa `TGQD_SKILL_FACTORS`
  - [ ] Report 5.2 / 5.3: test case nhập công đoạn
- **Trạng thái:** Mở

---

### DEV-ALL-214 · Gom các màn cấu hình hệ số, thông số vào menu Hệ thống

- **Ngày / Người / Task / PR:** 01/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC16 (mức tiền bậc), cấu hình giờ chốt suất ăn, DEV-ALL-213; `menuGroups.tsx`, màn `/admin/skill-factors` (mới), `/admin/grade-levels` (mới), `/admin/meal-settings`, `/hr/grades`.
- **Tài liệu gốc ghi:** Mức tiền bậc đặt trong màn Bậc thợ (UC16); cấu hình giờ chốt suất ăn thuộc phần Chấm công & suất ăn.
- **Code đang làm:** Menu Hệ thống (Admin) có "Hệ số TGQĐ", "Bậc & mức tiền", "Giờ chốt suất ăn", rồi "Nhật ký thay đổi". Màn Bậc thợ không còn tab "Bậc & mức tiền", chỉ còn đề xuất bậc. Quyền và API không đổi. Màn cấu hình mới sau này cũng đặt ở menu Hệ thống.
- **Lý do:** người dùng yêu cầu mọi cấu hình hệ số, thông số nằm ở mục Hệ thống.
- **Ảnh hưởng người khác:** Admin (đổi chỗ vào màn cấu hình). Khiêm (màn Bậc thợ).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mockup / menu của UC16, cấu hình suất ăn, cấu hình hệ số TGQĐ
- **Trạng thái:** Mở

---

### DEV-ALL-215 · Đơn giá đặt và duyệt theo cả mã hàng

- **Ngày / Người / Task / PR:** 01/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25, UC26; bảng `PieceRate` (không đổi schema); API mới `accountant/product-rates` (GET, GET `items`, PUT, POST `submit`) và `admin/product-rates` (GET, GET `items`, POST `approve`, `reject`); bỏ API tạo / sửa / gửi / duyệt / từ chối từng đơn giá ở `piece-rates` (chỉ còn GET lịch sử); bỏ trường đơn giá khi thêm công đoạn bằng tay.
- **Tài liệu gốc ghi:** AI_Context mục 5 và UC25 / UC26: Kế toán lập đơn giá từng công đoạn (DRAFT → PENDING_APPROVAL → APPROVED / REJECTED), Admin duyệt. Trước đó code còn có DEV-KI-01-3, DEV-KI-01-4 (duyệt nhiều), DEV-ALL-190 (thêm công đoạn bắt buộc đơn giá).
- **Code đang làm:**
  - "Bảng giá của mã hàng" = mọi `PieceRate` của mã hàng cùng một ngày hiệu lực; vòng đời trạng thái giữ nguyên nhưng chuyển cho cả bảng. `PieceRate` vẫn theo từng công đoạn vì sản lượng và hàng hỏng khóa đơn giá vào đó (GBR-11).
  - Kế toán bấm "Đặt giá mã hàng", nhập giá tổng và ngày hiệu lực: chia cho mọi công đoạn may đang dùng theo TGQĐ (DEV-ALL-213), lưu Nháp hoặc gửi duyệt luôn. Công đoạn nào thiếu bậc, TGCT hoặc bậc chưa có hệ số thì không đặt được giá (liệt kê mã). Công đoạn tổ cắt không nằm trong bảng giá.
  - Không đặt bảng mới khi mã hàng còn bảng chờ duyệt, hoặc ngày đó đã có đơn giá được duyệt (đơn giá đã duyệt không sửa được): phải chọn ngày khác. Giá không đổi thì không lập bảng mới. Bản Nháp / bị từ chối cùng ngày được ghi đè.
  - Nhập Excel: giá tổng chia cho mọi công đoạn đang dùng của mã hàng sau lần nhập, kể cả công đoạn đang có không nằm trong file (bản xem trước liệt kê). Vướng điều kiện đặt giá ở trên thì không nhập được cả file.
  - Thêm công đoạn bằng tay không nhập đơn giá (bỏ phần đó của DEV-ALL-190); công đoạn mới chưa có giá cho đến khi đặt lại giá mã hàng và được duyệt.
  - Admin: màn "Duyệt đơn giá mã hàng", mỗi dòng một bảng giá (mã hàng, ngày hiệu lực, số công đoạn, tổng đơn giá), xem được giá từng công đoạn, duyệt hoặc từ chối (bắt buộc lý do) cả bảng. Trang chủ Admin đếm số bảng giá chờ duyệt. Tổng đơn giá là tổng sau làm tròn từng công đoạn nên có thể lệch giá tổng đã nhập vài phần trăm đồng.
- **Lý do:** người dùng yêu cầu không chỉnh giá từng công đoạn mà chỉnh cả mã hàng, Admin duyệt cho cả mã hàng.
- **Ảnh hưởng người khác:** Kế toán, Admin. Tổ trưởng: công đoạn mới thêm chưa giao việc / nhập sản lượng được cho đến khi bảng giá mới được duyệt (đã duyệt giá hôm nay thì bảng mới sớm nhất từ ngày khác). Test tích hợp và test hệ thống dùng API đơn giá từng công đoạn cần nhóm QA cập nhật.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25 / UC26: luồng và mockup đặt, duyệt giá theo mã hàng
  - [ ] `NX-MTD_AI_Context.md` mục 5 (công đoạn + đơn giá)
  - [ ] Report 5.2 / 5.3: test case đơn giá
- **Trạng thái:** Mở

---

### DEV-ALL-216 · Khóa mã, thứ tự, bậc, thời gian chuẩn khi sửa công đoạn; gọn hộp thoại nhập

- **Ngày / Người / Task / PR:** 01/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25; API `PUT accountant/operations/{id}` (mã lỗi mới `OPERATION_IMPORT_ONLY_FIELDS`), form thêm / sửa công đoạn, hộp thoại nhập công đoạn (DEV-ALL-179).
- **Tài liệu gốc ghi:** Kế toán sửa được thông tin công đoạn.
- **Code đang làm:**
  - Sửa công đoạn: mã, thứ tự, bậc, thời gian chuẩn chỉ xem; máy chủ từ chối (409) nếu khác giá trị đang lưu. Chỉ đổi bằng nhập Excel. Vẫn sửa được tên, nhóm, chi tiết vải, công đoạn cuối.
  - Thêm công đoạn bằng tay: vẫn nhập đủ bốn trường; form bắt buộc bậc và thời gian chuẩn vì giá mã hàng chia theo hai ô này.
  - Hộp thoại nhập: bỏ cột Thiết bị (hệ thống không lưu), bỏ ô công đoạn cuối khi mã hàng đã có; tóm tắt một dòng; lỗi liệt kê theo lý do kèm STT; bảng rộng hơn để không phải cuộn ngang mới thấy đơn giá. Cách đọc file và quy tắc kiểm không đổi.
- **Lý do:** người dùng yêu cầu không được sửa mã, thứ tự, bậc, thời gian chuẩn nếu không phải import; tối ưu giao diện, bỏ phần không cần.
- **Ảnh hưởng người khác:** Kế toán. Test tích hợp / hệ thống sửa các trường này qua API cần nhóm QA cập nhật.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25: trường sửa được, mockup hộp thoại nhập
  - [ ] Report 5.2 / 5.3: test case sửa công đoạn
- **Trạng thái:** Mở

---

### DEV-ALL-217 · Hệ số TGQĐ: thêm / xóa bậc, đánh số lại liên tiếp

- **Ngày / Người / Task / PR:** 01/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** DEV-ALL-213 (thay phần "bậc 1–9, để trống = chưa dùng"); API `admin/skill-factors` (PUT) từ chối danh sách bậc không liên tiếp từ 1.
- **Tài liệu gốc ghi:** không có (cấu hình mới của DEV-ALL-213).
- **Code đang làm:** Màn "Hệ số TGQĐ" là danh sách bậc có nút "Thêm bậc" (thêm ở cuối, tối đa 9 theo ràng buộc cột `Operation.SkillLevel`) và nút xóa từng bậc (giữ ít nhất một bậc). Số bậc là vị trí trong danh sách: xóa một bậc ở giữa thì hệ số của các bậc sau lùi lên một số, màn hình cảnh báo trước khi lưu. Chỉ đổi cấu hình: `Operation.SkillLevel` của công đoạn đã có và đơn giá đã nhập giữ nguyên; lần chia giá sau dùng hệ số mới của số bậc đó.
- **Lý do:** người dùng yêu cầu hệ số quy đổi cho thêm hoặc xóa, khi xóa thì xếp lại số bậc 1, 2, 3, 4...
- **Ảnh hưởng người khác:** Admin; Kế toán (công đoạn có bậc cao hơn bậc cuối đã cấu hình báo thiếu hệ số).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: màn cấu hình hệ số TGQĐ
- **Trạng thái:** Mở

---

### DEV-ALL-218 · Cảnh báo tỉ lệ vải dùng so với số lượng đã cắt khi nhập bàn cắt

- **Ngày / Người / Task / PR:** 02/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC51, hộp thoại nhập bàn cắt (bảng "Vải đã dùng"), chỉ phía giao diện.
- **Tài liệu gốc ghi:** không có cảnh báo này; chỉ chặn số mét vượt vải còn lại (DEV-ALL-93).
- **Code đang làm:** thêm cột "Mét/SP (định mức)" cho từng vải: số mét đã dùng (các bàn trước + bàn đang nhập) chia số sản phẩm đã cắt của các dòng dùng vải đó, so với định mức mét / sản phẩm của lệnh (số mét định mức chia kế hoạch; thiếu thì dùng vải tổ đang giữ). Cao hơn định mức quá "tỉ lệ sai lệch" của lệnh thì hiện biểu tượng cảnh báo, không chặn lưu.
- **Lý do:** người dùng yêu cầu cảnh báo tỉ lệ vải sử dụng so với số lượng sản phẩm đã cắt của mỗi lệnh để phát hiện nhập sai số mét hoặc hao vải bất thường.
- **Ảnh hưởng người khác:** Tổ cắt.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC51: mockup và luồng nhập bàn cắt
- **Trạng thái:** Mở

---

### DEV-ALL-219 · Gộp "Duyệt đơn giá mã hàng" vào "Công đoạn và đơn giá"

- **Ngày / Người / Task / PR:** 02/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC25, UC26, DEV-ALL-117, DEV-ALL-215; menu, route `/operations` (bỏ route `/admin/piece-rates`), trang chủ Admin. Chỉ phía giao diện, API giữ nguyên.
- **Tài liệu gốc ghi:** Admin duyệt giá ở màn riêng "Duyệt đơn giá mã hàng"; Kế toán vào "Công đoạn và đơn giá" phải chọn mã hàng mới thấy dữ liệu.
- **Code đang làm:**
  - Một màn "Công đoạn và đơn giá" cho cả Admin và Kế toán. Mới vào hiện bảng giá của các mã hàng (mã hàng, hiệu lực, số công đoạn, tổng giá, trạng thái, ghi chú). Admin duyệt / từ chối ngay trên dòng (không thấy bảng Nháp); Kế toán gửi duyệt bảng Nháp, có ô chọn mã hàng để mở cả mã hàng chưa có bảng giá.
  - Bấm con mắt (hoặc chọn mã hàng) thì vào chi tiết: danh sách công đoạn, nhóm, bảng giá của mã hàng. Kế toán quản lý như cũ; Admin xem đầy đủ, xem đơn giá từng công đoạn của mỗi bảng giá và duyệt / từ chối bảng đang chờ. Nút "Quay lại danh sách mã hàng" về màn đầu.
  - Bỏ mục menu "Duyệt đơn giá mã hàng"; ô "Chờ duyệt đơn giá" trên trang chủ Admin dẫn tới màn này.
- **Lý do:** người dùng yêu cầu gộp hai màn thành một, màn đầu như màn duyệt, chi tiết đầy đủ hơn khi mở từng mã hàng.
- **Ảnh hưởng người khác:** Admin, Kế toán. Test hệ thống (Playwright) vào đường dẫn `/admin/piece-rates` hoặc menu "Duyệt đơn giá mã hàng" cần nhóm QA cập nhật.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC25 / UC26: luồng và mockup màn Công đoạn và đơn giá, duyệt đơn giá
  - [ ] Report 5.3: test case màn duyệt đơn giá
- **Trạng thái:** Mở

---

### DEV-ALL-220 · Chi tiết đơn: NVL đã sử dụng, trạng thái công đoạn mã hàng, thanh tiến độ đơn

- **Ngày / Người / Task / PR:** 02/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC09, UC21; API `GET manager|admin/order-progress/{orderId}` (mới), `OrderMaterialDto.UsedQty`, `OrderDetailDto` / `OrderOverviewDto.ProductOperations`. Không đổi schema.
- **Tài liệu gốc ghi:** màn chi tiết đơn không có các thông tin này; tiến độ chỉ có ở trang chủ (UC21).
- **Code đang làm:**
  - Tab "NVL của đơn": thêm cột **Đã sử dụng**. Vải đã có bàn cắt: tổng số mét các bàn cắt của đơn (bàn cũ chưa có số mét không cộng được). NVL khác: tổng số kho đã xuất cho sản xuất (phiếu cấp tổ đã nhận, số xác nhận).
  - Tab "Màu × size": cạnh mã hàng hiện nhãn Chưa có công đoạn (không có công đoạn đang dùng) / Chưa duyệt đơn giá (có công đoạn nhưng chưa đủ đơn giá được duyệt đang hiệu lực) / Đã duyệt đơn giá (mọi công đoạn đang dùng đã có đơn giá được duyệt).
  - Cột Đã sử dụng hiện dạng đã sử dụng / tổng số cần của NVL.
  - Thanh tiến độ đơn: Tiến độ NVL (số NVL đã nhập đủ cả khách cấp lẫn mua / tổng NVL đơn cần, tính theo phiếu nhập đã xác nhận; % = trung bình đã nhập ÷ cần vì mỗi NVL một đơn vị; API trả `materialCount`, `materialDoneCount`, `materialPct`), Cắt, Vào may (đã cấp tổ may), Hoàn thiện (QC), Giao; các chặng sau là số lượng so với số đặt, dùng cùng nguồn `vw_OrderLineProgress` với trang chủ.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Quản đốc, Thủ kho (xem số NVL đã dùng).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC09: mockup chi tiết đơn
  - [ ] Report 5.2: hợp đồng API order-progress và order-materials
- **Trạng thái:** Mở

---

### DEV-ALL-221 · Đánh dấu ô đã sửa so với file Excel trên popup nhập Excel

- **Ngày / Người / Task / PR:** 02/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** popup kiểm tra Excel nhiều sheet (mã hàng, chi tiết, định mức, nhóm bìa, bìa của đơn, NVL, NVL của đơn), hộp nhập dòng hàng của đơn, hộp nhập công đoạn (DEV-ALL-122, 178, 179). Chỉ phía giao diện.
- **Tài liệu gốc ghi:** các popup cho sửa ô sau khi đọc file nhưng không cho biết ô nào đã khác file.
- **Code đang làm:** sau khi tải file lên, ô nào người dùng sửa khác giá trị đọc từ file thì nền trong ô nhập tím nhạt, có biểu tượng bút trong ô nhập và tooltip (như cảnh báo lỗi) "Đã sửa so với file Excel. Giá trị gốc: ...". Sửa lại đúng như file thì hết đánh dấu. Dòng thêm tay (không có trong file) không đánh dấu. Không ảnh hưởng việc kiểm và lưu.
- **Lý do:** người dùng yêu cầu cảnh báo từng ô đã sửa khác file Excel.
- **Ảnh hưởng người khác:** Admin, Quản đốc, Kế toán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mockup các popup nhập Excel
- **Trạng thái:** Mở

---

### DEV-ALL-222 · Đặt bậc khi tạo công nhân, đổi bậc ngay trên hồ sơ nhân viên

- **Ngày / Người / Task / PR:** 03/12/2026 · AI theo yêu cầu của người dùng · ALL · chưa có PR
- **Ảnh hưởng tới:** UC16 / UC17, GBR-22; API `POST {admin|manager}/employees/from-rj` (thêm `GradeCode`), form sửa nhân viên (Web). Không đổi schema.
- **Tài liệu gốc ghi:** màn nhân viên chỉ đọc bậc thợ (KH-14); đổi bậc đi qua màn đánh giá bậc. Công nhân tạo từ RJ chưa có bậc.
- **Code đang làm:**
  - Tạo công nhân từ nhân viên RJ: hộp thoại có ô Bậc thợ (không bắt buộc), chọn thì công nhân có bậc ngay khi tạo; bậc phải có trong danh mục và đang dùng (máy chủ kiểm lại).
  - Form sửa nhân viên (Admin và Quản đốc): với công nhân, ô Bậc thợ chọn được. Đổi bậc thì bắt buộc nhập lý do; lưu hồ sơ rồi gọi đặt bậc trực tiếp có sẵn (`grade-evaluations/set`): bậc mới có hiệu lực từ hôm nay, ghi dòng `GradeEvaluation` đã áp dụng, đóng các đề xuất đang chờ, báo công nhân và người đề xuất. Nhân viên không phải công nhân thì bậc vẫn chỉ đọc.
  - Nhập nhân viên từ Excel chưa có cột bậc.
- **Lý do:** người dùng yêu cầu Admin / Quản đốc sửa được bậc và đặt bậc khi mới tạo công nhân.
- **Ảnh hưởng người khác:** Admin, Quản đốc; Tổ trưởng (đề xuất đang chờ của công nhân bị đóng khi bậc được đặt trực tiếp, như cách đặt bậc ở màn đánh giá bậc).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 UC16 / UC17: form nhân viên, tạo công nhân từ RJ; GBR-22
- **Trạng thái:** Mở

### DEV-ALL-223 · Danh sách bảng giá không hiện bảng bị từ chối

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC25, UC26, màn đầu "Công đoạn và đơn giá" (Admin và Kế toán). Không đổi schema.
- **Tài liệu gốc ghi:** theo DEV-ALL-215, danh sách gồm bảng giá mọi trạng thái (Admin không thấy Nháp).
- **Code đang làm:** danh sách mọi mã hàng bỏ bảng "Bị từ chối" và bỏ lựa chọn này ở ô lọc trạng thái. Chọn một mã hàng thì vẫn thấy bảng bị từ chối và lý do.
- **Lý do:** người dùng yêu cầu danh sách gọn, chỉ còn bảng đang có hiệu lực hoặc đang xử lý.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: màn Công đoạn và đơn giá (UC25, UC26)
- **Trạng thái:** Mở

---

### DEV-ALL-224 · Ngưỡng chi mua NVL / trả công theo đơn hàng

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC09 (tạo / sửa đơn), tạo đơn mua NVL, UC25 (đặt đơn giá), GBR-02. Cột mới `CustomerOrder.MaterialBudgetPercent`, `CustomerOrder.LaborBudgetPercent`; patch `SQL/patches/2026-12-03_order_budget_percent.sql`. API mới `GET manager/purchase-orders/budget-check`, `GET accountant/product-rates/budget-check`.
- **Tài liệu gốc ghi:** đơn hàng chỉ có đơn giá CMT; đơn mua không có ngưỡng giá.
- **Code đang làm:**
  - Admin đặt cho cả đơn (bắt buộc nhập khi tạo và sửa đơn, 0–100%; cột DB vẫn cho NULL vì đơn cũ), nhập ở thanh đáy form đơn: % NVL trên tổng tiền gia công; % trả công trên đơn giá CMT, áp cho mọi mã hàng của đơn.
  - Kế toán đặt giá tổng của mã hàng cao hơn đơn giá CMT × % trả công (mã ở nhiều đơn chưa đóng: lấy mức thấp nhất) thì hộp xác nhận cảnh báo; vẫn cho lưu. API chỉ trả cờ vượt / không. Chưa cảnh báo khi gửi duyệt bảng nháp và khi Admin duyệt.
  - Tạo đơn mua gắn đơn hàng: tổng các đơn mua của đơn (trừ khách cấp, bị từ chối) cộng đơn mới vượt tỷ lệ NVL thì hộp xác nhận cảnh báo; vẫn cho tạo. API chỉ trả cờ vượt / không, không trả số tiền gia công.
  - Chưa cảnh báo khi sửa đơn mua, đặt hàng đơn mua dựng sẵn (NVL lỗi) hay chốt lại giá.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Quản đốc, Kế toán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09, UC25, UC tạo đơn mua, GBR-02
  - [ ] `NX-MTD_Database_Giai_thich.md`: cột mới của `CustomerOrder`
- **Trạng thái:** Mở

### DEV-ALL-225 · Báo dòng thêm / xóa trong popup nhập Excel

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** popup nhập dòng hàng đơn, kiểm tra Excel mã hàng / NVL của đơn, nhập công đoạn, nhập chi phí tháng.
- **Tài liệu gốc ghi:** popup chỉ cho sửa, thêm, xóa dòng.
- **Code đang làm:** dòng thêm tay có nhãn "Mới thêm"; phía trên bảng báo số dòng đã thêm / đã xóa (kèm số dòng); nút "Hoàn tác xóa" lấy lại dòng xóa gần nhất.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Kế toán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mô tả popup nhập Excel
- **Trạng thái:** Mở

### DEV-ALL-226 · Chốt không bù bắt buộc lý do

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC08 / UC39, `POST short-deliveries/{id}/resolve`, `Request.ResultNote`
- **Tài liệu gốc ghi:** ghi chú khi xử lý là tùy chọn.
- **Code đang làm:** chọn không bù phải nhập lý do (tối đa 500 ký tự); danh sách và chi tiết "Thiếu NVL khi nhập" hiện lý do cho Admin / Quản đốc. Đơn chốt trước đây không có lý do.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Quản đốc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC08, UC39
- **Trạng thái:** Mở

### DEV-ALL-227 · Xem lịch sử cung cấp của nhà cung cấp

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC14, API mới `GET admin/suppliers/{id}/purchase-orders`
- **Tài liệu gốc ghi:** màn nhà cung cấp chỉ thêm / sửa / ngừng hợp tác.
- **Code đang làm:** nút Xem mở danh sách đơn mua (phân trang) kèm trạng thái hàng, thanh toán; mở dòng thấy NVL, số đặt, đã nhận, không bù. Không hiện tiền.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Quản đốc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC14
- **Trạng thái:** Mở

### DEV-ALL-228 · Trần nhập liệu đơn hàng và trần tiền trả công

- **Ngày / Người / Task:** 03/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC09, UC25, khóa mới `SystemSetting` `ORDER_MAX_QTY_PER_SIZE`, `ORDER_MAX_UNIT_PRICE` (không đổi schema), API mới `GET/PUT admin/order-limits`.
- **Tài liệu gốc ghi:** không có trần cấu hình được; giá công không so với đơn giá CMT.
- **Code đang làm:** Admin đặt trần số lượng mỗi dòng màu × size, đơn giá (trống = không giới hạn); vượt thì không lưu được đơn. Khi sửa đơn chỉ chặn phần mới / tăng thêm. Đặt giá tổng mã hàng và nhập công đoạn từ Excel bị chặn khi giá công >= đơn giá CMT thấp nhất trên đơn chưa đóng. Cảnh báo mức chi NVL (đơn mua) và mức trả công (đặt giá tổng, nhập Excel công đoạn) hiện ngay lúc nhập, thay cho hộp hỏi lại khi lưu của DEV-ALL-224. Vượt trần Admin đặt thì ô số lượng / đơn giá báo đỏ ngay khi nhập (form đơn và popup Excel). Chưa kiểm lại khi gửi duyệt bảng nháp, khi duyệt, và khi Admin hạ đơn giá đơn hàng sau đó.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Kế toán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09, UC25
- **Trạng thái:** Mở

### DEV-ALL-229 · AI xét bậc thợ theo mốc %

- **Ngày / Người / Task:** 04/12/2026 · AI theo yêu cầu của người dùng
- **Ảnh hưởng tới:** UC50, DEV-ALL-148, khóa mới `SystemSetting` `GRADE_CRIT_<mã bậc>` (không đổi schema), API mới `GET/PUT admin/grade-criteria`; mốc % nhập ngay trong bảng của màn bậc và mức tiền.
- **Tài liệu gốc ghi:** DEV-ALL-148: AI so sánh với mặt bằng chung của cả tổ.
- **Code đang làm:** Admin đặt hiệu suất tối thiểu, tỉ lệ lỗi tối đa và tỉ lệ nghỉ tối đa cho từng bậc. Tỉ lệ nghỉ tính theo kỳ xét (từ ngày vào làm nếu muộn hơn) trên các ngày trong xưởng có người đi làm, trừ Chủ nhật; mọi ngày không có công đều tính, kể cả nghỉ có phép vì hệ thống không lưu nghỉ phép; prompt yêu cầu AI xét từng người theo mốc, không so với người khác. Gọi AI theo lô 20 công nhân, bỏ trường null và giới hạn token đầu ra. Gemini lỗi máy chủ thì thử lại 2 lần; quá tải và hết hạn mức có câu báo riêng. Màn mốc % cảnh báo (không chặn) giá trị bất thường và bậc thấp khắt khe hơn bậc cao theo thứ tự mã bậc. Bảng gợi ý có dòng tổng và nút "Tạo thêm" chỉ gợi ý người chưa có trong bản đang lưu (cùng kỳ số liệu). Mốc chỉ nằm trong prompt, máy chủ không tự kiểm lại bậc AI trả về. Vẫn giữ quy tắc đổi tối đa 1 bậc mỗi lần và giữ bậc khi ít dữ liệu.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Tổ trưởng.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC50
- **Trạng thái:** Mở


### DEV-ALL-230 · Gộp màn "Thông số hệ thống"

- **Tài liệu gốc:** mỗi cấu hình của Admin là một màn riêng.
- **Code làm:** một màn `/admin/system-settings` chứa ba khối: trần nhập liệu đơn hàng, giờ chốt suất ăn, hệ số TGQĐ theo bậc; mỗi khối lưu riêng. Bỏ ba menu và đường dẫn cũ. API, dữ liệu không đổi.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mô tả màn hình cấu hình của Admin
- **Trạng thái:** Mở

### DEV-ALL-231 · Đơn giá CMT phải lớn hơn 0

- **Tài liệu gốc / code cũ:** cho phép đơn giá CMT bằng 0 (ràng buộc DB `CmtUnitPrice >= 0`).
- **Code làm:** tạo / sửa đơn hàng (nhập tay và Excel) bắt buộc đơn giá CMT > 0, kiểm cả FE và BE. Không đổi schema.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin. Đơn cũ có giá 0 khi sửa phải nhập giá.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09
  - [ ] Report 5.1 / 5.2: biên đơn giá 0
- **Trạng thái:** Mở

### DEV-ALL-232 · Tạo đơn mua NVL: chỉ NVL còn cần mua

- **Code cũ:** điền sẵn mọi NVL có số phải mua > 0, kể cả đã đặt đủ.
- **Code làm:** còn cần mua = số phải mua − số đang đặt trên đơn mua (bỏ đơn mua bị từ chối / chuyển khách cấp và phần chốt không bù). Điền sẵn các NVL còn > 0 với đúng số đó; NVL đã đặt đủ (ghi "đã đặt đủ") vẫn chọn thêm được từ danh sách; thêm cột đơn vị, đơn cần, còn cần mua. `OrderMaterialDto.toBuyQty` mới. Nhập số mua vượt số còn cần thì cảnh báo ngay dưới ô nhưng vẫn cho lưu. Không đổi schema.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Quản đốc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: màn tạo đơn mua NVL
- **Trạng thái:** Mở

### DEV-ALL-233 · Thông báo khi xử lý thiếu NVL

- **Code cũ:** chọn giao bù chỉ báo Thủ kho; chốt không bù không báo riêng.
- **Code làm:** cả hai lựa chọn gửi thông báo cho mọi Quản đốc và Admin; Thủ kho vẫn được báo khi giao bù. Chốt không bù nêu đơn mua / đơn hàng và NVL còn thiếu (tối đa 5 loại); phiếu khách cấp dùng tiêu đề "Khách không cấp bù NVL: cần mua thêm".
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, Quản đốc.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC08 / UC39 (thông báo)
- **Trạng thái:** Mở

### DEV-ALL-234 · Vải thực dùng lấy theo bàn cắt

- **Code cũ:** thực dùng = vải tổ đã nhận − đã trả kho.
- **Code làm:** thực dùng = tổng số mét tổ cắt nhập khi tạo bàn cắt của lệnh (chi tiết lệnh cắt và thông báo lệnh hoàn thành), thống nhất với tab NVL của đơn. Bàn cũ chưa có số mét không cộng được.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Quản đốc, tổ cắt.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC40 / UC51
- **Trạng thái:** Mở


### DEV-ALL-235 · Ảnh chứng từ bắt buộc khi lập phiếu nhập

- **Code cũ:** ảnh chứng từ của phiếu nhập NVL không bắt buộc; form phiếu bổ sung (nhận hàng bù) không có ô tải ảnh.
- **Code làm:** tạo phiếu nhập mới và phiếu bổ sung đều phải chọn ít nhất 1 ảnh chứng từ (tối đa 5), thiếu thì báo "Cần ít nhất 1 ảnh chứng từ." và không lưu. Ảnh tải lên sau khi phiếu được tạo. Sửa phiếu đã có: phiếu phải còn ít nhất 1 ảnh (gỡ hết ảnh thì không lưu được). Ô ảnh có dấu * bắt buộc. Chỉ kiểm tra ở FE, BE chưa chặn. Câu xác nhận "Chốt không bù" rút gọn lại cho ngắn.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Thủ kho, Quản đốc (xác nhận phiếu).
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC37 (lập phiếu nhập), phiếu bổ sung
- **Trạng thái:** Mở

### DEV-ALL-236 · Cột Trạng thái ở màn NVL chờ nhận

- **Code cũ:** tab Khách cấp không có cột trạng thái; tab Mua nhà cung cấp chỉ có "Tình trạng đơn mua".
- **Code làm:** tab Khách cấp thêm cột Trạng thái: Chờ xác nhận (có phiếu nhập chờ Quản đốc xác nhận), Chờ giao bù (có yêu cầu giao bù đang chờ hàng về), Giao thiếu (đã nhận đủ số lần dự kiến mà còn thiếu), Đang nhận, Chờ giao, Chưa khai báo. Tab Mua nhà cung cấp: đơn có phiếu chờ xác nhận hiện "Chờ xác nhận" thay tình trạng đơn mua, đơn có yêu cầu giao bù hiện thêm "Chờ giao bù". Tính ở FE từ danh sách phiếu nhập và yêu cầu thiếu NVL (tối đa 500 dòng mỗi loại).
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Thủ kho.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: màn NVL chờ nhận
- **Trạng thái:** Mở

### DEV-ALL-237 · Nhập công đoạn từ Excel bắt buộc xác định được công đoạn cuối

- **Code cũ (DEV-KI-01-2, DEV-ALL-116):** công đoạn cuối khi nhập là tùy chọn; không chọn thì mã hàng không có công đoạn cuối. Cột CUỐI chỉ để màn hình chọn sẵn.
- **Code làm:** nhập xong mã hàng phải có công đoạn cuối: đang có sẵn, hoặc dòng được chọn trên màn hình, hoặc (khi không chọn) dòng đánh `x` ở cột CUỐI. Không xác định được thì máy chủ từ chối (400 `OPERATION_FINAL_STEP_REQUIRED`), màn hình báo lỗi ở ô "Công đoạn cuối" và khóa nút nhập. Chế độ thay thế xóa mất công đoạn cuối cũ thì phải chọn lại; hệ thống xóa và lưu trước rồi mới ghi công đoạn mới (cùng giao dịch) vì chỉ mục `UX_Operation_FinalStep`.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Kế toán; test tích hợp `B3DeltaTests`, `B3OperationImportTests` phải gửi `finalStt`.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC25 (nhập công đoạn từ Excel)
- **Trạng thái:** Mở

### DEV-ALL-238 · Xem, đổi công đoạn cuối ngay trên hộp thoại nhập

- **Code cũ (DEV-ALL-215, DEV-ALL-237):** mã hàng đã có công đoạn cuối thì ẩn ô "Công đoạn cuối", không xem, không đổi được và không cảnh báo; chọn dòng khác bằng API thì 409.
- **Code làm:** ô "Công đoạn cuối" luôn hiện; chọn sẵn theo cột CUỐI của file (kể cả khi khác công đoạn đang giữ), file không đánh dấu thì giữ công đoạn đã lưu. Công đoạn đã lưu không có trong file thì có lựa chọn "Giữ ...". Các cảnh báo nằm cạnh nhau. Cảnh báo khi file không đánh dấu cột CUỐI, khi file đánh dấu dòng khác công đoạn đang giữ, và khi sắp đổi; hộp xác nhận nhắc việc đổi. Chọn dòng khác thì gửi `moveFinal=true`: máy chủ bỏ cờ cũ rồi gắn cờ mới trong cùng giao dịch, có ghi log. Không gửi `moveFinal` thì vẫn 409 như trước.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Kế toán.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC25 (nhập công đoạn từ Excel)
- **Trạng thái:** Mở

### DEV-ALL-239 · Ảnh chứng từ bắt buộc khi ghi nhận thanh toán đơn hàng

- **Code cũ (DEV-ALL-137):** lần thanh toán đơn hàng không có ảnh.
- **Code làm:** form thêm lần thanh toán bắt buộc 1–5 ảnh; mỗi dòng thanh toán có nút xem ảnh, còn trong 24 giờ thì thêm / gỡ được. Ảnh tải lên sau khi lần thanh toán được tạo (như DEV-ALL-235), nên quy tắc bắt buộc nằm ở giao diện; API vẫn nhận lần thanh toán không ảnh. `POST .../payments` trả mã lần thanh toán. Thêm loại chứng từ `ORDER_PAYMENT` vào `CK_Attachment_Owner` (`SQL/patches/2026-12-12_order_payment_proof.sql`).
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Kế toán. Bản deploy phải chạy patch trước khi chạy BE mới.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: thanh toán đơn hàng
  - [ ] `NX-MTD_Database_Giai_thich.md`: `Attachment.OwnerType`
- **Trạng thái:** Mở

### DEV-ALL-240 · Trần nhập liệu luôn có giá trị, không vượt mức hệ thống

- **Code cũ (DEV-ALL-228):** 0 / để trống = không giới hạn; Admin nhập được số không âm bất kỳ, kể cả lớn hơn mức đơn hàng lưu được.
- **Code làm:** mức hệ thống là 1.000.000 cái mỗi size và 100.000.000 đ đơn giá CMT (mức validator đơn hàng đang nhận, không phải sức chứa của cột DB). Chưa cấu hình, hoặc giá trị cũ bằng 0 / vượt mức, thì áp mức hệ thống; màn cấu hình hiện đúng số đang áp dụng. Lưu cấu hình yêu cầu 0 < trần ≤ mức hệ thống.
- **Lý do:** người dùng yêu cầu.
- **Ảnh hưởng người khác:** Admin, người tạo / sửa đơn. Không đổi DB.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: cấu hình trần nhập liệu
- **Trạng thái:** Mở

### DEV-ALL-241 · Bỏ cột MaterialReceiptLine.OriginalReceiptLineId

- **Ngày / Người / Task:** 13/12/2026 · AI · DEV-ALL-241
- **Ảnh hưởng tới:** bảng `MaterialReceiptLine`, ERD, phiếu nhập bổ sung
- **Tài liệu gốc ghi:** `NX-MTD_Database.sql` có cột `OriginalReceiptLineId` (FK tự tham chiếu `FK_MRL_OrigLine`) trỏ về dòng phiếu gốc.
- **Code làm:** bỏ cột, khóa ngoại và field `originalReceiptLineId` trong DTO dòng phiếu nhập. Dòng gốc suy ra qua `MaterialReceipt.ShortageRequestId` → `RequestLine.MaterialReceiptLineId`. Cách tính số đã nhận / còn phải bù không đổi. Patch: `SQL/patches/2026-12-13_drop_mrl_original_line.sql`.
- **Lý do:** cột thừa, không chỗ nào dùng để tính hay hiển thị; người dùng yêu cầu bỏ.
- **Ảnh hưởng người khác:** DB đang chạy phải chạy patch (BE mới vẫn chạy được trên DB cũ; BE cũ không chạy được trên DB đã patch).
- **Cần sửa trong tài liệu:**
  - [ ] `NX-MTD_Database_Giai_thich.md`, ERD trong Report-3: bỏ quan hệ tự tham chiếu của `MaterialReceiptLine`
  - [ ] Report-5.1 (UTCID104), Report-5.2 và `IT_B6_TestCases`: bỏ kỳ vọng về `OriginalReceiptLine`
- **Trạng thái:** Mở

---

### DEV-ALL-242 · Cảnh báo mất mạng và màn lỗi tải trang

- **Ngày / Người / Task:** 14/12/2026 · AI · DEV-ALL-242
- **Ảnh hưởng tới:** MSG28, mọi màn hình web. Không đổi API, DB.
- **Tài liệu gốc ghi:** chỉ có thông báo MSG28 khi mất kết nối; không mô tả cảnh báo mất mạng hay màn lỗi tải trang.
- **Code đang làm:** (1) máy mất mạng thì hiện cảnh báo nổi ở đầu trang; (2) không tải được trang (mất mạng, vừa deploy bản mới) thì hiện màn lỗi có nút "Tải lại", có mạng thì tự tải lại một lần; (3) mất mạng thì thao tác ghi báo MSG28 ngay, không tự gửi khi có mạng lại.
- **Lý do:** người dùng gặp màn "Unexpected Application Error" tiếng Anh trên bản deploy.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: bổ sung màn lỗi và cảnh báo mất mạng vào phần yêu cầu phi chức năng / MSG
- **Trạng thái:** Mở

---

### DEV-ALL-243 · Cảnh báo nhập giá và gửi duyệt khi thêm công đoạn, đổi bậc / TGCT

- **Ngày / Người / Task:** 18/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC25, UC26; form thêm công đoạn, hộp thoại nhập công đoạn từ Excel. Không đổi API, DB.
- **Tài liệu gốc ghi:** thêm công đoạn xong Kế toán tự đặt lại giá mã hàng khi nhớ ra.
- **Code đang làm:** form thêm công đoạn có cảnh báo; lưu xong tự mở ô "Đặt giá mã hàng" (mặc định tick gửi Admin duyệt). Hộp thoại nhập Excel hiện cảnh báo khi có dòng thêm mới / cập nhật (bậc, TGCT đổi thì đơn giá chia lại). Form sửa công đoạn vẫn khóa bậc, TGCT (DEV-ALL-216), chỉ thêm lời nhắc phải nhập lại giá.
- **Lý do:** bậc, TGCT làm đổi cách chia giá nên đơn giá cũ không còn đúng cho tới khi Admin duyệt bảng giá mới.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC25): thêm bước cảnh báo và mở ô nhập giá sau khi thêm công đoạn
- **Trạng thái:** Mở

---

### DEV-ALL-244 · Thông báo cho Admin khi Kế toán sửa công đoạn

- **Ngày / Người / Task:** 18/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC25; `OperationService.UpdateAsync`, nhập Excel công đoạn. Không đổi DB.
- **Tài liệu gốc ghi:** Admin chỉ nhận thông báo khi có bảng giá chờ duyệt.
- **Code đang làm:** Kế toán đổi bậc, TGCT hoặc đặt / bỏ công đoạn cuối của công đoạn đã có (sửa tay hoặc nhập Excel) thì Admin nhận một thông báo liệt kê công đoạn và chỗ đổi (mã hàng, "bậc 3 → 4", "TGCT 90 → 100 giây", "đặt làm công đoạn cuối"). Thêm mới công đoạn và sửa tên / nhóm / chi tiết không gửi.
- **Lý do:** Admin cần biết công đoạn đổi để theo dõi bảng giá phải chia lại.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC25): thêm thông báo cho Admin sau khi Kế toán sửa công đoạn
- **Trạng thái:** Mở

---

### DEV-ALL-245 · Admin xem được mọi đơn từ

- **Ngày / Người / Task:** 18/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC08, D15; `RequestAccess.CanView`, `RequestQueryService.ListInboxAsync`, ảnh đính kèm đơn, trang "Đơn cần xử lý".
- **Tài liệu gốc ghi:** chỉ người tạo (hoặc tổ của người tạo) và người xử lý xem được đơn.
- **Code đang làm:** Admin xem được danh sách và chi tiết mọi đơn (kể cả ảnh đính kèm). Quyền xử lý không đổi: nút duyệt / từ chối / hoàn thành chỉ hiện ở đơn Admin được xử lý (đơn gửi Quản đốc).
- **Lý do:** Admin cần giám sát đơn của các vai trò khác.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC08, D15): ghi Admin có quyền xem toàn bộ đơn
- **Trạng thái:** Mở

---

### DEV-ALL-246 · Đánh dấu ô khác Excel sau khi Áp dụng file dòng hàng vào form đơn

- **Ngày / Người / Task:** 18/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC09; `mergeOrderImport`, lưới màu × size của form tạo / sửa đơn (DEV-ALL-221). Không đổi API, DB.
- **Tài liệu gốc ghi:** DEV-ALL-221 chỉ đánh dấu ô sửa khác Excel bên trong popup nhập.
- **Code đang làm:** bấm Áp dụng thì form giữ giá trị gốc của file cho các dòng màu vừa nhập (màu, số lượng từng size file ghi, size được điền 0). Sửa tiếp trên form chưa lưu thì ô khác gốc nền tím, bút và tooltip giá trị gốc. Dòng màu không thuộc file và size cũ file không đụng tới thì không so. Nhập lại file thì gốc của dòng đó đổi theo file mới.
- **Lý do:** người dùng sửa số liệu ngoài popup rồi không còn thấy chỗ nào khác với Excel.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC09): bổ sung đánh dấu ô khác Excel trên form đơn
- **Trạng thái:** Mở

---

### DEV-ALL-247 · Giao việc theo ngày: báo lỗi khi hạ số giao dưới số công nhân đã làm

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** màn Giao sản lượng theo ngày, khung "Giao việc" của một công nhân (`DailyWorkerModal`, `dailyModalColumns`, `dailyBoard`). Không đổi API, DB.
- **Tài liệu gốc ghi:** DEV-ALL-108: nhập sai trần phải báo lỗi thay vì âm thầm sửa số; chỉ áp cho trần (số giao tối đa). Số giao tối thiểu vẫn dùng `min` của `InputNumber` nên tự kéo số về mức tối thiểu khi rời ô.
- **Code đang làm:** số giao tối thiểu của công đoạn = số đã làm trừ tồn từ hôm trước (không âm). Gõ nhỏ hơn thì giữ nguyên số gõ, ô viền đỏ, báo "Tối thiểu {n}: tồn từ hôm trước cộng số giao phải đủ {m} công nhân đã làm.", dòng nhóm hiện thẻ "{k} dưới số đã làm" (kể cả khi nhóm đang đóng) và nút Lưu bị khóa. Ô của dòng nhóm vẫn chỉ nâng lên mức tối thiểu như DEV-ALL-108. BE vẫn kiểm (`DailyBelowOutput`).
- **Lý do:** tổ trưởng thu lại phần chưa làm của công nhân làm chậm, gõ số thấp hơn số đã làm thì ô tự nhảy về số đã làm mà không có lời giải thích; phía vượt trần đã báo lỗi nên hai phía khác nhau.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (giao việc theo ngày): ghi số giao không được nhỏ hơn số đã làm và cách báo lỗi
- **Trạng thái:** Mở

---

### DEV-ALL-248 · Đợt kiểm hoàn thiện (QC): hạn sửa 24 giờ từ lúc tạo, sửa phải ghi lý do

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC57, UC22, GBR-09; `QcBatchService` (`ListAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`), hộp "Sửa số hàng đạt" và cột "Hạn sửa" ở màn Hàng hoàn thiện (QC). Không đổi API, DB (cột `QcBatch.EditDeadline` vẫn có, ghi = `CreatedAt` + 24 giờ).
- **Tài liệu gốc ghi:** `QcBatch.EditDeadline` = hết ca (sáng đến đầu nghỉ trưa, chiều đến hết giờ làm, tăng ca đến hết ngày); QA/QC sửa tự do trong hạn, chỉ Quản đốc sửa sau hạn và phải ghi lý do.
- **Code đang làm:** hạn sửa / xóa đợt kiểm = 24 giờ kể từ lúc tạo đợt (`CreatedAt`, hằng `QcEditWindow.Hours`). BE tính hạn từ `CreatedAt` nên đợt tạo trước khi đổi quy tắc cũng theo hạn mới, không cần patch dữ liệu. Sửa số hàng đạt luôn bắt buộc lý do (QA/QC trong hạn, Quản đốc / Admin mọi lúc), thiếu lý do trả 400 `COMMON_VALIDATION` và lý do ghi vào AuditLog. Xóa đợt giữ nguyên: chỉ bắt lý do khi quá hạn (hộp xóa ở FE vẫn đòi lý do). Các kiểm tra khác giữ nguyên: trần hàng trên chuyền (MSG19), không thấp hơn số đã bàn giao kho, kỳ khóa, đợt QC_LOSS không sửa tay, đúng tổ.
- **Lý do:** người dùng yêu cầu: QA/QC được sửa trong 24 giờ từ lúc tạo đợt kiểm và phải nêu lý do khi sửa.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC57, UC22) và `NX-MTD_Database_Mo_ta.md` (`QcBatch.EditDeadline`): đổi "hết ca" thành "24 giờ kể từ lúc tạo"
  - [ ] `Rules/NX-MTD_AI_Context.md` mục 9 (GBR-09): `QcBatch` 24 giờ từ lúc tạo, sửa bắt buộc lý do
  - [ ] Report-5.1 / 5.2 (QcBatchService, IT_B9_146, 154a, 155): kỳ vọng hạn sửa mới
- **Trạng thái:** Mở

---

### DEV-ALL-249 · Đơn Chấm công bù nhiều nhân viên và chấm hộ nhiều người một lần

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC07 (đơn từ của tổ trưởng), UC29 (chấm bù), GBR-25. BE: `AttendanceCorrectionContent`, `AttendanceCorrectionRequestHandler`, `AttendanceService.CreateAdjustmentsAsync` / `GetCorrectionRequestAsync`, `AttendanceController` (POST `adjustments/batch`, GET `correction-requests/{id}`). FE: `AttendanceCorrectionFormModal` (Đơn từ của tôi), `AdjustmentFormModal` + `EmployeeMultiPicker` (tab Chấm công hộ). **Không đổi DB.**
- **Tài liệu gốc ghi:** tổ trưởng gửi đơn `ATTENDANCE_CORRECTION` (chỉ có ngày, tiêu đề, nội dung); Kế toán chấm hộ từng nhân viên một (`CreateAttendanceAdjustmentDto` có `EmployeeId`), bảng `Request` không lưu nhân viên được bù.
- **Code đang làm:**
  1. Màn Đơn từ của tổ trưởng / tổ phó có nút **Tạo đơn chấm công bù** (form riêng, `GENERIC_FORM_TYPES` vẫn không có loại này): chọn ngày (không sau hôm nay), nhiều nhân viên của tổ (có "Chọn cả tổ"), giờ vào / ra **dùng chung** cho cả danh sách, lý do bắt buộc. Sửa đơn (còn chờ duyệt) cũng mở form này.
  2. Không thêm cột / bảng: mã nhân viên, giờ vào / ra và ghi chú ghi thành các dòng có nhãn trong `Request.Content` (`Nhân viên: CN001, CN002` / `Giờ vào: 07:30` / `Giờ ra: 16:30` / `Ghi chú: ...`). BE và FE dùng cùng một định dạng (`AttendanceCorrectionContent` ↔ `attendanceCorrection.ts`); tối đa 100 nhân viên một đơn.
  3. `AttendanceCorrectionRequestHandler` kiểm khi tạo / sửa: không có dòng chi tiết, ngày bắt buộc và không sau hôm nay, có ít nhất một nhân viên, có giờ vào hoặc giờ ra (ra sau vào), mọi mã phải là nhân viên **còn làm việc và thuộc tổ của người tạo**. Nội dung viết tay không có dòng "Nhân viên:" (đơn cũ, hoặc đơn do luồng khác tạo như bộ dữ liệu test hệ thống) vẫn được nhận, không kiểm gì thêm; Kế toán chọn nhân viên tay cho đơn đó.
  4. Tab Chấm công hộ của Kế toán: chọn được **nhiều nhân viên** (chọn theo tổ, "Thêm cả tổ", thẻ nhân viên bỏ được). Chọn một đơn Chấm công bù đã duyệt thì BE đọc nội dung đơn (`GET correction-requests/{id}`) và form tự điền ngày, giờ vào / ra, lý do và danh sách; người đã nghỉ việc, đã có chấm bù ngày đó hoặc mã không còn nhân viên được nêu rõ và chưa đưa vào danh sách.
  5. `POST adjustments/batch` (`CreateAttendanceAdjustmentBatchDto`: `EmployeeIds`, ngày, loại, lý do, đơn, giờ vào / ra chung): kiểm tháng khóa, đơn đã duyệt và **từng** nhân viên trước, rồi ghi tất cả trong một transaction. Một người không hợp lệ thì **không lưu ai** và thông báo nêu từng người. Điểm cần lưu ý: khác với chấm từng người, một lô không cho lưu "một phần". `POST adjustments` (một nhân viên) vẫn còn nhưng FE không dùng nữa. Mỗi người vẫn có một dòng `AttendanceAdjustment` riêng (UNIQUE EmployeeId + WorkDate) gắn cùng `RequestId`; đơn vẫn do Kế toán bấm Hoàn thành tay như cũ.
- **Lý do:** người dùng yêu cầu thêm giao diện đơn điều chỉnh chấm công cho tổ trưởng và cho chấm nhiều người một lúc trong đơn; chốt không sửa DB, mã nhân viên lưu trong nội dung đơn để hệ thống tự đọc và điền cho Kế toán, mọi nhân viên dùng chung giờ vào / ra.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC07 đơn Chấm công bù, UC29 chấm bù): thêm danh sách nhân viên, giờ vào / ra chung và chấm hộ nhiều người một lần
  - [ ] `Rules/NX-MTD_AI_Context.md` mục 4.8 / GBR-25 và `NX-MTD_Database_Mo_ta.md` (`Request.Content` của `ATTENDANCE_CORRECTION`: định dạng các dòng có nhãn; `TargetDate` = ngày cần chấm bù)
  - [ ] Report-5.1 / 5.2: ca kiểm thử `AttendanceCorrectionTests`, `AttendanceServiceTests` (`CreateAdjustmentsAsync`, `GetCorrectionRequestAsync`) và API `adjustments/batch`
- **Trạng thái:** Mở

---

### DEV-ALL-250 · Đơn cắt bù tự điền chi tiết theo công đoạn lỗi, bỏ ngày cần; đơn Sửa máy bỏ ô người xử lý

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** FE `ReplacementCuttingModal`, `RequestFormModal`, `useOrderLineComponents`; BE `GET common/lookups/order-lines/{id}/components` (thêm tham số `operationId`, `ComponentOptionDto.OfOperation`). Không đổi DB, không đổi luật kiểm của `ReplacementCuttingRequestHandler`.
- **Tài liệu gốc ghi:** đơn cắt bù có `TargetDate` (ngày cần, không bắt buộc); tổ trưởng tự chọn từng chi tiết cắt bù.
- **Code đang làm:**
  1. Form đơn cắt bù **không còn ô "Ngày cần"** (đơn tạo mới có `TargetDate` = null). Đơn cũ đã có ngày vẫn giữ nguyên.
  2. Chi tiết cắt bù được **điền sẵn** theo công đoạn của phiếu hàng hỏng: các chi tiết (PANEL) gắn với công đoạn đó qua `OperationComponent` (DEV-ALL-86), số lượng mỗi dòng = số hàng đã hủy. Tổ trưởng bỏ bớt, đổi số lượng hoặc chọn thêm chi tiết khác như cũ. Công đoạn chưa gắn chi tiết nào (hoặc phiếu QC_LOSS không có công đoạn) thì để một dòng trống như trước. Lưu ý: chi tiết có nhiều dòng định mức vải (nhiều NVL) sẽ được điền sẵn đủ các dòng đó.
  3. Đơn **Sửa máy** không còn ô chọn "Người xử lý" (người xử lý cố định là Cơ điện); chỉ đơn Khác (DEV-ALL-91) còn cho chọn.
- **Lý do:** người dùng yêu cầu. Ô người xử lý của đơn Sửa máy trước đó trống vì loại đơn này không có danh sách vai trò chọn được.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3 (UC56 cắt bù): bỏ "ngày cần", thêm "chi tiết tự điền theo công đoạn lỗi"
  - [ ] Report-3 (đơn Sửa máy, DEV-ALL-169): bỏ bước chọn người xử lý
- **Trạng thái:** Mở

---

### DEV-ALL-251 · Cảnh báo và xác nhận khi lưu dữ liệu đã sửa khác file Excel

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** chỉ phía giao diện. `excelEdits.ts` (so dòng với file), `ExcelEditsAlert`, `confirmExcelEdits.tsx`; `ExcelReviewModal` (UC09 / UC10 mã hàng, định mức, NVL, bìa, NVL của đơn), `useOperationImport` (UC25), `useMonthlyCostImport` (DEV-ALL-187), `useOrderForm` + `countImportEdits` (form đơn hàng, DEV-ALL-246). Không đổi API, DB.
- **Tài liệu gốc ghi:** DEV-ALL-221 / 225 / 246 chỉ đánh dấu ô sửa (nền tím), dòng thêm / xóa và ô khác Excel trên form đơn; bấm lưu vẫn lưu thẳng, người dùng không bị nhắc.
- **Code đang làm:** ở bước lưu của các luồng nhập Excel cho sửa được, so dữ liệu đang giữ với dòng gốc đọc từ file: mỗi trường khác gốc là **một ô sửa**, dòng không có trong file là **dòng thêm**, dòng của file không còn là **dòng xóa** (rỗng / null coi như nhau, lỗi đọc file không tính). Có chỗ khác thì hiện hộp xác nhận nêu "bạn đã sửa N ô, thêm M dòng, xóa K dòng… Dữ liệu sẽ lưu theo bản đã sửa, không còn khớp với file" với nút **Vẫn lưu** / **Quay lại kiểm tra**; không khác gì thì lưu như cũ.
  - Popup kiểm tra Excel nhiều sheet: hộp hiện khi bấm **Xác nhận**, sau các kiểm tra lỗi / NVL mới. Chỉ so các bảng có trong file; dòng nạp từ hệ thống bằng nút "Nạp dữ liệu đang có" ở bảng không có trong file không tính. Mã hàng dùng popup này trong form mã hàng / form đơn chỉ được hỏi một lần, ở **Xác nhận** của popup (lúc ghi thật sau Lưu mã hàng / Lưu đơn không hỏi lại).
  - Nhập công đoạn và nhập chi phí tháng: khung cảnh báo nằm trong hộp xác nhận nhập có sẵn (luôn hiện, thêm cảnh báo khi có chỗ khác file).
  - Form đơn hàng: bấm **Lưu** sau khi Áp dụng file dòng hàng mà ô màu / số lượng đã khác file hoặc dòng màu của file bị xóa khỏi form thì hỏi trước khi gửi (so theo gốc của DEV-ALL-246; dòng màu thêm tay không tính vì không có gốc). Sửa trong popup nhập dòng hàng trước khi Áp dụng cũng được tính ở đây vì gốc là giá trị trong file.
  - Không áp dụng cho các popup chỉ xem trước, không cho sửa (nhập nhân viên, bảng lương, NVL của đơn kho, chấm công Excel dự phòng).
- **Lý do:** người dùng yêu cầu mọi chỗ nhập Excel mà dữ liệu bị sửa khác file thì phải cảnh báo và xác nhận khi lưu.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: mockup các popup nhập Excel và form đơn hàng (hộp xác nhận "Dữ liệu đã sửa khác với file Excel")
- **Trạng thái:** Mở

---

### DEV-ALL-252 · Lọc hộp đơn Admin theo người xử lý, cột phiếu nhập NVL, trần đầu vào thanh toán / suất ăn

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** BE `RequestQuery.HandledBy`, `RequestListFilter.ExcludeHandled`, `RequestQueryService.ListInboxAsync`, `RequestRepository.ListAsync`; `MealInputLimits`, `MealDtoValidators`, `OrderPaymentDtoValidators`; FE `RequestFilters` / `RequestInboxPage`, `ReceiptFormModal` / `receiptLineOptions`, `GuestMealForm`, `MealPriceForm`. Không đổi DB.
- **Tài liệu gốc ghi:** (1) UC08 / DEV-ALL-245: Admin thấy mọi đơn, bộ lọc chỉ có từ khóa, loại đơn, trạng thái. (2) UC37: dòng phiếu nhập là một ô chọn NVL (kèm tình trạng nhận) và một ô số đạt. (3) Số thanh toán đơn hàng chỉ kiểm khác 0; suất ăn / đơn giá chỉ kiểm ≥ 0, không nêu trần.
- **Code đang làm:**
  - **Lọc hộp đơn của Admin:** tham số `handledBy` của `GET /request-inbox`: `Me` = đơn Admin được xử lý (loại đơn gửi Quản đốc và đơn Khác gửi Quản đốc, như cách tính của vai trò khác), `Others` = các đơn còn lại (do Kế toán, Thủ kho, Cơ điện, tổ trưởng… xử lý), bỏ trống = tất cả; giá trị lạ trả 400. Chỉ Admin dùng tham số này, vai trò khác bị bỏ qua vì hộp của họ vốn chỉ có đơn mình xử lý. Ô lọc "Người xử lý" chỉ hiện với Admin; số đơn trên tab trạng thái tính theo cùng bộ lọc.
  - **Phiếu nhập NVL:** mỗi dòng tách các cột NVL | Cần nhận (số còn phải nhận, chỉ đọc) | Số đạt | Đơn vị (chỉ đọc); ô chọn NVL chỉ hiện tên NVL, tình trạng nhận nằm trong danh sách thả xuống. Số đạt lớn hơn số cần nhận thì hiện cảnh báo vàng "Vượt số còn phải nhận (N)", nút Lưu **không** bị khóa. Server vẫn từ chối khi lưu / xác nhận phiếu vượt số còn phải nhận (UC37, DEV-ALL-94), không đổi.
  - **Trần đầu vào:** số tiền một lần thanh toán đơn hàng phải trong ±`NumericLimits.MaxMoney` như ô đặt số tiền cuối (trước đây vượt cột DECIMAL(18,2) gây lỗi 500). Suất ăn: số suất tối đa 100.000 (`ConfirmTeamMealDto.MealCount`, `SetGuestMealDto.GuestCount`), đơn giá tối đa 10.000.000 đồng / suất (`SetMealPriceDto.MealPrice`); FE giữ cùng giá trị ở `features/meal/constants.ts` và báo lỗi dưới ô. Hai trần suất ăn do nhóm chọn vì tài liệu không nêu; thành tiền tối đa vẫn nằm trong DECIMAL(18,2).
- **Lý do:** Admin cần tách việc của mình khỏi việc của người khác; Thủ kho cần thấy rõ số còn phải nhận và đơn vị từng dòng, vẫn tự quyết định khi nhập vượt; chặn lỗi 500 do số quá lớn.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: màn Đơn cần xử lý của Admin (ô lọc "Người xử lý"), form Phiếu nhập NVL (các cột), form Suất khách / Đơn giá suất ăn (trần), SRS UC30 / UC37 và API `GET /request-inbox?handledBy=`
- **Trạng thái:** Mở

---

### DEV-ALL-253 · Lập lệnh cắt thì đơn tự chuyển sang Đang sản xuất

- **Ngày / Người / Task:** 19/12/2026 · AI theo yêu cầu của người dùng · ALL
- **Ảnh hưởng tới:** UC09 (trạng thái đơn), UC19 (lập / sửa lệnh cắt); `WorkOrderService`, `OrderProductionStart` (dùng chung với bước tổ may nhận BTP). Không đổi API, DB, giao diện.
- **Tài liệu gốc ghi:** đơn chuyển Mới → Đang sản xuất bằng nút của Admin; code trước đó từ chối lập lệnh cắt cho đơn Mới ("Đơn hàng chưa vào sản xuất").
- **Code đang làm:** đơn Mới có NVL "Có một phần" / "Đủ NVL" thì lập (hoặc sửa sang đơn đó) được lệnh cắt, và đơn chuyển sang Đang sản xuất trong cùng giao dịch, có ghi lịch sử "Đã lập lệnh cắt". Đơn "Chờ NVL" vẫn bị từ chối (BR-ORD-07 giữ nguyên). Nút "Chuyển sang sản xuất" vẫn dùng được. Hủy lệnh cắt không đưa đơn về Mới.
- **Lý do:** người dùng yêu cầu không bắt Admin bấm chuyển sản xuất rồi mới lập được lệnh cắt.
- **Cần sửa trong tài liệu:**
  - [ ] Report-3: UC09 (sơ đồ trạng thái đơn), UC19 (điều kiện lập lệnh cắt)
- **Trạng thái:** Mở
