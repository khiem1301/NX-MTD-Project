## BATCH 11 — Cham_cong_Suat_an_Don_xin

**Seed dùng chung (SEED-B11).**

- **Tổ và tài khoản.**
  - Tổ: `TS` (SEWING), `TC` (CUTTING), `TS2` (SEWING).
  - Tài khoản văn phòng: `acc` (Accountant), `adm` (Admin), `mgr` (Manager), `wk` (WarehouseKeeper), `ele` (Electrician), `qa` (QaQc).
  - TeamLeader/TeamDeputy:
    - `tl_s`: TeamLeader tổ TS
    - `dep_s`: TeamDeputy tổ TS
    - `tl_c`: TeamLeader tổ TC
    - `tl_s2`: TeamLeader tổ TS2
    - `tl_nt`: TeamLeader chưa được gán tổ
  - Worker:
    - `w1`: tổ TS, `AttendanceCode` 1001
    - `w2`: tổ TS, `AttendanceCode` 1002
    - `w3`: tổ TS2, `AttendanceCode` 1003
- **Chấm công.**
  - Test host cấu hình `Attendance:AgentApiKey = "IT_AGENT_KEY"`.
  - Kỳ tháng hiện tại `OPEN`; `2026-10` `LOCKED`.
  - `RjEmployeeSnapshot` có 1001, 1002, 1003 (đã map) và 9001 (chưa map).
- **Suất ăn.**
  - Dùng ngày tương lai `D1 = 2026-12-10` để không dính giờ chốt; `D0` = hôm nay sau giờ chốt dùng cho các ca cut-off.
  - `MEAL_CUTOFF_TIME = 08:30`, `MEAL_REMINDER_TIME = 08:15`.
  - JOB-02/03 tắt trên test host `[?]`.
- **Khác.** `RowVer` gửi dạng base64. Input `RequestType`, `HandlerRole` và query `Status` dùng **PascalCase**; DB lưu **UPPER_SNAKE**.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B11_001 | SEED-B11 | `POST /api/v1/agent/attendance-sync/punches`, header `X-Agent-Key: IT_AGENT_KEY`, body `{punches:[{sourceRecordId:5001, attendanceCode:1001, punchTime:"2026-12-07T07:55:00"},{sourceRecordId:5002, attendanceCode:1001, punchTime:"2026-12-07T17:05:00"}], fileName:null}` | [API]: 200, `success=true`.<br>[DB]: 1 `AttendanceSyncSession` có `Source='RJ_SYNC'`, `Status='SUCCEEDED'`, `RecordsReceived=2`, `RecordsInserted=2`, `FinishedAt` khác null; 2 `AttendanceLog` có `EmployeeId`=w1, `WorkDate=2026-12-07`; `DailyTimesheet(w1, 2026-12-07)` có `CheckIn=07:55`, `CheckOut=17:05`, `IsMissingPunch=0`. | Normal |
| IT_B11_002 | SEED-B11 | Body như 001, không có header `X-Agent-Key` | [API]: 401 `AUTH_UNAUTHORIZED`.<br>[DB]: Không INSERT `AttendanceSyncSession` hay `AttendanceLog`. | Abnormal |
| IT_B11_003 | SEED-B11 | Như 001 với `X-Agent-Key: WRONG` | [API]: 401.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_004 | Test host không cấu hình `Attendance:AgentApiKey` | Như 001 với key bất kỳ | [API]: 401.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_005 | SEED-B11; có JWT của `adm` | Như 001 với `Authorization: Bearer <adm>`, không có `X-Agent-Key` | [API]: 401 (JWT không thay được agent key).<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_006 | SEED-B11 | Body có 2 punch trùng hoàn toàn (`attendanceCode:1001, punchTime:"2026-12-07T07:55:00"`), `sourceRecordId` khác nhau | [API]: 200; không trả 500 do `UQ (AttendanceCode, PunchTime)`.<br>[DB]: Chỉ 1 `AttendanceLog`; `RecordsInserted=1`, `RecordsReceived=2`. | Boundary |
| IT_B11_007 | Đã chạy 001 | Gửi lại nguyên body 001 | [API]: 200 (idempotent).<br>[DB]: Không có `AttendanceLog` mới; session mới có `RecordsInserted=0`; `DailyTimesheet` không đổi. | Boundary |
| IT_B11_008 | Đã chạy 001 | Punch `sourceRecordId:5001` (đã có) nhưng `punchTime` khác | [API]: 200 bỏ qua, hoặc 409 `[?]`; không trả 500 do unique filtered `SourceRecordId`.<br>[DB]: Không có log trùng `SourceRecordId`. | Boundary |
| IT_B11_009 | SEED-B11 | Punch `attendanceCode:9999` (chưa map) | [API]: 200.<br>[DB]: `AttendanceLog.EmployeeId IS NULL`; không tạo `DailyTimesheet` cho mã này. | Boundary |
| IT_B11_010 | SEED-B11 | `{punches:[]}` | [API]: 200 với 0 bản ghi, hoặc 400 `[?]`; không trả 500.<br>[DB]: Nếu 200 thì session có `RecordsReceived=0`. | Boundary |
| IT_B11_011 | Kỳ `2026-10` `LOCKED` | Punch `punchTime:"2026-10-10T08:00:00"` của 1001 | [API]: 200 bỏ qua dòng, hoặc 409 `COMMON_DB_RULE` (`trg_AttendanceLog_Guard`) `[?]`; không trả 500.<br>[DB]: Không có log tháng 10 nào; nếu lỗi thì session có `Status='FAILED'` và `ErrorMessage` khác null. | Abnormal |
| IT_B11_012 | SEED-B11 | Punch thiếu `punchTime` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không INSERT `AttendanceLog`. | Boundary |
| IT_B11_013 | SEED-B11 | `fileName` dài 301 ký tự | [API]: 400; không trả 500 do cắt chuỗi.<br>[DB]: Không INSERT session. | Boundary |
| IT_B11_014 | SEED-B11 | 3 punch: hợp lệ, hợp lệ, `attendanceCode` âm `-5` | [API]: 400, hoặc 200 bỏ dòng lỗi `[?]`.<br>[DB]: Nếu 400 thì rollback, không có log nào của batch; nếu 200 thì đúng 2 log. | Abnormal |
| IT_B11_015 | SEED-B11 | Bắn đồng thời 2 request với cùng body 001 | [API]: Cả hai 200, hoặc 1 request 409; không trả 500.<br>[DB]: Đúng 2 `AttendanceLog`; `DailyTimesheet` 1 dòng (`UQ (EmployeeId, WorkDate)`). | Boundary |
| IT_B11_016 | Đã chạy 001 | `GET /api/v1/agent/attendance-sync/cursor` có key | [API]: 200; con trỏ = 5002 (`LastSourceRecordId` của session `SUCCEEDED` mới nhất `[?]`).<br>[DB]: Không đổi. | Normal |
| IT_B11_017 | SEED-B11 | `GET .../attendance-sync/cursor` không có key | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_018 | SEED-B11 (snapshot có 1001, 1002, 1003, 9001) | `POST /api/v1/agent/attendance-sync/employees` có key, `{employees:[{attendanceCode:1001, fullName:"Nguyễn Văn A"},{attendanceCode:2001, fullName:"Lê Thị B", rjEmployeeCode:"RJ2001"}]}` | [API]: 200.<br>[DB]: `RjEmployeeSnapshot` chỉ còn 1001, 2001 (thay toàn bộ); `SyncedAt` mới; cờ `RJ_EMPLOYEE_SYNC_REQUESTED` được xóa `[?]`. | Normal |
| IT_B11_019 | SEED-B11 | Body có `attendanceCode:1001` hai lần | [API]: 400 hoặc 409 `COMMON_DUPLICATE`.<br>[DB]: Rollback: snapshot cũ (1001, 1002, 1003, 9001) giữ nguyên. | Abnormal |
| IT_B11_020 | SEED-B11 | 1 nhân viên có `fullName` dài 201 ký tự | [API]: 400.<br>[DB]: Snapshot cũ giữ nguyên. | Boundary |
| IT_B11_021 | SEED-B11 | `{employees:[]}` | [API]: 400 (chặn xóa sạch) hoặc 200 `[?]`; không trả 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B11_022 | SEED-B11 | `POST /api/v1/agent/attendance-sync/heartbeat` có key | [API]: 200.<br>[DB]: Ghi nhận heartbeat (session/cột thời điểm `[?]`); `GET sync-health` phản ánh thời điểm mới. | Normal |
| IT_B11_023 | Đã có heartbeat và session; token `acc` | `GET /api/v1/accountant/attendance/sync-health` | [API]: 200; có thời điểm đồng bộ cuối và trạng thái cảnh báo theo `ATTENDANCE_ALERT_MINUTES`.<br>[DB]: Không đổi. | Normal |
| IT_B11_024 | Token `mgr` | `GET .../attendance/sync-health` | [API]: 200.<br>[DB]: Không đổi. | Normal |
| IT_B11_025 | Token `adm` | `GET /api/v1/accountant/attendance/sync-sessions?take=10&status=SUCCEEDED` | [API]: 200; tối đa 10 session, đúng trạng thái.<br>[DB]: Không đổi. | Normal |
| IT_B11_026 | Token `acc` | `GET .../attendance/sync-sessions` | [API]: 403 (attribute action Admin cộng dồn với class).<br>[DB]: Không đổi. | Abnormal |
| IT_B11_027 | Token `mgr` | `GET .../attendance/sync-sessions` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_028 | Token `adm` | `GET .../sync-sessions?take=0` | [API]: 400, hoặc 200 với giá trị mặc định `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B11_029 | Snapshot có 9001 chưa map; token `acc` | `GET /api/v1/accountant/attendance/rj-employees?onlyUnmapped=true` | [API]: 200; chỉ có 9001.<br>[DB]: Không đổi. | Normal |
| IT_B11_030 | Token `acc` | `POST /api/v1/accountant/attendance/rj-employees/sync` | [API]: 200.<br>[DB]: `SystemSetting` `RJ_EMPLOYEE_SYNC_REQUESTED` được đặt (INSERT nếu chưa có `[?]`). | Normal |
| IT_B11_031 | Có `DailyTimesheet` của w1, w2, w3; token `acc` | `GET /api/v1/accountant/attendance/timesheets?fromDate=2026-12-01&toDate=2026-12-07` | [API]: 200; mỗi dòng khớp `DailyTimesheet` (`workedHours`, `workdayValue`, `overtimeHours`, `isMissingPunch`).<br>[DB]: Không đổi. | Normal |
| IT_B11_032 | Token `acc` | `GET .../timesheets?toDate=2026-12-07` (thiếu `fromDate`) | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B11_033 | Token `acc` | `GET .../timesheets?fromDate=2026-12-07&toDate=2026-12-01` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B11_034 | Có ngày thiếu chấm công | `GET .../timesheets?fromDate=2026-12-01&toDate=2026-12-07&onlyMissingPunch=true` | [API]: 200; mọi dòng có `isMissingPunch=true`.<br>[DB]: Không đổi. | Normal |
| IT_B11_035 | Token `acc` | `GET .../timesheets?fromDate=...&toDate=...&pageSize=101` | [API]: 200 kẹp về 100, hoặc 400 `[?]` (`TimesheetQuery` không kế thừa `PageQuery`); không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B11_036 | Như 031 | `GET .../timesheets/summary?fromDate=2026-12-01&toDate=2026-12-07&teamId=TS` | [API]: 200; tổng công từng người khớp Σ `WorkdayValue`.<br>[DB]: Không đổi. | Normal |
| IT_B11_037 | w1 thiếu chấm công ngày 2026-12-05; token `acc` | `POST /api/v1/accountant/attendance/adjustments` `{employeeId:w1, workDate:"2026-12-05", adjustmentType:"FORGOT_PUNCH", reason:"Quên chấm ra", checkIn:"07:58", checkOut:"17:00"}` | [API]: 200.<br>[DB]: `AttendanceAdjustment` có `AdjustmentType='FORGOT_PUNCH'`; `DailyTimesheet(w1, 2026-12-05)` có `CheckIn=07:58`, `CheckOut=17:00`, `AttendanceAdjustmentId` khác null, `Source='ADJUSTMENT'`, `IsMissingPunch=0`. | Normal |
| IT_B11_038 | Đã chạy 037 | Gửi lại điều chỉnh cùng w1 / 2026-12-05 | [API]: 409 `COMMON_DUPLICATE`.<br>[DB]: Vẫn 1 `AttendanceAdjustment`. | Abnormal |
| IT_B11_039 | SEED-B11 | `adjustmentType:"APPROVED_REQUEST"`, không có `requestId` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_040 | Đơn AttendanceCorrection `R7` của w1 đã duyệt | `adjustmentType:"APPROVED_REQUEST", requestId:R7`, kèm `reason`, `checkIn`, `checkOut` | [API]: 200.<br>[DB]: Adjustment có `RequestId` liên kết; `Request` R7 cập nhật (hoàn thành `[?]`). | Normal |
| IT_B11_041 | SEED-B11 | `adjustmentType:"forgot_punch"` | [API]: 400/409 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_042 | SEED-B11 | `adjustmentType:"LATE"` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_043 | SEED-B11 | `reason:""` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_044 | SEED-B11 | `reason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B11_045 | SEED-B11 | `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_046 | SEED-B11 | `checkIn:"17:00"`, `checkOut:"08:00"` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_047 | Kỳ `2026-10` `LOCKED` | Điều chỉnh với `workDate:"2026-10-10"` | [API]: 409 `COMMON_DB_RULE` (`trg_AttendanceAdjustment_PeriodLock`) hoặc mã nghiệp vụ.<br>[DB]: Không INSERT; `DailyTimesheet` không đổi. | Abnormal |
| IT_B11_048 | SEED-B11 | `employeeId:999999` | [API]: 400/404 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_049 | SEED-B11 | Thiếu `workDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_050 | SEED-B11 | Bắn đồng thời 2 điều chỉnh cùng w2 / 2026-12-04 | [API]: Đúng 1 request trả 200, request kia 409 `COMMON_DUPLICATE`; không trả 500.<br>[DB]: 1 `AttendanceAdjustment`; `DailyTimesheet` nhất quán với adjustment đó. | Boundary |
| IT_B11_051 | Có 2 điều chỉnh; token `acc` | `GET /api/v1/accountant/attendance/adjustments?fromDate=2026-12-01&toDate=2026-12-31&employeeId=w1` | [API]: 200; chỉ điều chỉnh của w1.<br>[DB]: Không đổi. | Normal |
| IT_B11_052 | Token `adm`; file `.xlsx` hợp lệ 3 dòng chấm công | `POST /api/v1/accountant/attendance/import/preview` (multipart `file`) | [API]: 200; xem trước 3 dòng, trạng thái từng dòng.<br>[DB]: Không INSERT session hay log. | Normal |
| IT_B11_053 | Như 052 | `POST .../attendance/import` | [API]: 200.<br>[DB]: Session có `Source='EXCEL_IMPORT'`, `Status='SUCCEEDED'`, `FileName` đúng; 3 `AttendanceLog`; `DailyTimesheet` được dựng lại. | Normal |
| IT_B11_054 | Token `adm` | `POST .../attendance/import` không có phần `file` | [API]: 400 (`[ApiController]`); không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_055 | Token `adm` | `file` 0 byte | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_056 | Token `adm` | File `.csv` hoặc `.txt` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_057 | Token `adm`; file có dòng 2 sai định dạng thời gian | `POST .../attendance/import` | [API]: 400, hoặc 200 bỏ dòng lỗi `[?]`.<br>[DB]: Nếu 400 thì rollback, không có log nào từ file; nếu 200 thì chỉ dòng hợp lệ được ghi và session ghi rõ số dòng. | Abnormal |
| IT_B11_058 | Các punch trong file đã được RJ đồng bộ trước | Import file | [API]: 200.<br>[DB]: Không có log trùng; `RecordsInserted=0`. | Boundary |
| IT_B11_059 | Token `acc` | `POST .../attendance/import` (file hợp lệ) | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_060 | Token `mgr` | `POST .../attendance/import/preview` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_061 | Có timesheet TS và TS2; token `tl_s` | `GET /api/v1/team-leader/attendance/timesheets?fromDate=2026-12-01&toDate=2026-12-07` | [API]: 200; chỉ thành viên TS (w1, w2).<br>[DB]: Không đổi. | Normal |
| IT_B11_062 | Như 061 | Thêm `teamId=TS2` | [API]: 200 vẫn chỉ TS, hoặc 403; không lộ dữ liệu w3.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_063 | Như 061 | Thêm `employeeId=w3` | [API]: 200 rỗng hoặc 403; không có dữ liệu w3.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_064 | Token `dep_s` | `GET .../team-leader/attendance/timesheets/summary?fromDate=...&toDate=...` | [API]: 200; tổng hợp tổ TS.<br>[DB]: Không đổi. | Normal |
| IT_B11_065 | Token `tl_nt` | `GET .../team-leader/attendance/timesheets?fromDate=...&toDate=...` | [API]: 403, `errorCode=AuthForbidden`, `message` "Tài khoản chưa được gán tổ."<br>[DB]: Không đổi. | Abnormal |
| IT_B11_066 | Token `w1` | `GET /api/v1/team-leader/attendance/timesheets?...` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_067 | Token `w1` | `GET /api/v1/common/my-attendance/timesheets?fromDate=2026-12-01&toDate=2026-12-07` | [API]: 200; chỉ dữ liệu của w1.<br>[DB]: Không đổi. | Normal |
| IT_B11_068 | Token `w1` | Như 067 + `employeeId=w2&teamId=TS` | [API]: 200; vẫn chỉ của w1 (scope theo token).<br>[DB]: Không đổi. | Abnormal |
| IT_B11_069 | Token `acc` | `GET /api/v1/common/my-attendance/timesheets/summary?...` | [API]: 200; dữ liệu của chính acc (có thể rỗng).<br>[DB]: Không đổi. | Normal |
| IT_B11_070 | Token `mgr` | `GET /api/v1/common/rj-employees?onlyUnmapped=true` | [API]: 200.<br>[DB]: Không đổi. | Normal |
| IT_B11_071 | Token `tl_s` | `GET /api/v1/common/rj-employees` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_072 | Token `wk` | `GET /api/v1/common/rj-employees` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_073 | Ngày D1 có đăng ký và xác nhận tổ; token `acc` | `GET /api/v1/accountant/meals/summary?date=2026-12-10` | [API]: 200; `teamTotal`, `totalMeals`, `totalAmount` khớp `vw_DailyMealTotal` của D1.<br>[DB]: `DailyMeal(D1)` có thể được sinh khi đọc `[?]`. | Normal |
| IT_B11_074 | Token `acc` | `GET .../meals/summary` (không có `date`) | [API]: 200; mặc định hôm nay.<br>[DB]: Như 073. | Boundary |
| IT_B11_075 | D1 trước giờ chốt | `POST /api/v1/accountant/meals/guest-count` `{mealDate:"2026-12-10", guestCount:5, guestNote:"Khách đối tác"}` | [API]: 200.<br>[DB]: `DailyMeal(D1)`: `GuestCount=5`, `GuestNote` đúng (INSERT nếu chưa có `[?]`); `MealDate` unique. | Normal |
| IT_B11_076 | Như 075 | `guestCount:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_077 | Như 075 | `guestCount:0` | [API]: 200.<br>[DB]: `GuestCount=0`. | Boundary |
| IT_B11_078 | Như 075 | `guestNote` dài 301 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B11_079 | `D0` đã qua `MEAL_CUTOFF_TIME` | Guest-count cho `D0` | [API]: 409 `COMMON_DB_RULE` (`trg_DailyMeal_GuestCutoff`); không trả 500.<br>[DB]: `GuestCount` không đổi. | Boundary |
| IT_B11_080 | Như 075 | `POST /api/v1/accountant/meals/price` `{mealDate:"2026-12-10", mealPrice:30000}` | [API]: 200.<br>[DB]: `DailyMeal.MealPrice=30000.00`; `vw_DailyMealTotal.TotalAmount` = `TotalMeals × 30000`. | Normal |
| IT_B11_081 | Như 075 | `mealPrice:0` | [API]: 200.<br>[DB]: `MealPrice=0.00`. | Boundary |
| IT_B11_082 | Như 075 | `mealPrice:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_083 | Như 075 | `mealPrice:1e17` (vượt `decimal(18,2)`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B11_084 | Token `adm` | `POST /api/v1/accountant/meals/price` | [API]: 403 (prefix meals chỉ Accountant).<br>[DB]: Không đổi. | Abnormal |
| IT_B11_085 | Token `mgr` | `GET /api/v1/accountant/meals/summary` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_086 | Có chấm công hôm nay của tổ TS; token `tl_s` | `GET /api/v1/team-leader/meals/suggestion?date=2026-12-10` | [API]: 200; số suất gợi ý theo đăng ký/chấm công.<br>[DB]: Không ghi, hoặc sinh dữ liệu khi đọc `[?]`. | Normal |
| IT_B11_087 | Token `tl_s` | `GET .../team-leader/meals/members?date=2026-12-10` | [API]: 200; chỉ thành viên TS kèm `willEat`.<br>[DB]: `MealRegistration` có thể được sinh `[?]`. | Normal |
| IT_B11_088 | D1 trước giờ chốt; w1 `WillEat=1`, w2 `WillEat=0` | `POST /api/v1/team-leader/meals/confirmation` `{mealDate:"2026-12-10"}` | [API]: 200.<br>[DB]: `TeamMealConfirmation(D1, TS)`: `MealCount=1`, `Source='CONFIRMED'`, `ConfirmedAt` khác null. | Normal |
| IT_B11_089 | Như 088 | `{mealDate:"2026-12-10", mealCount:10}` | [API]: 200.<br>[DB]: `MealCount` = 1 (lấy từ `WillEat`, bỏ qua giá trị gửi) hoặc 10 `[?]`. | Boundary |
| IT_B11_090 | Đã chạy 088 | Gọi confirmation lần nữa | [API]: 200.<br>[DB]: Vẫn 1 dòng (`UQ (DailyMealId, TeamId)`), được UPDATE. | Boundary |
| IT_B11_091 | Như 088 | `mealCount:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_092 | `D0` đã qua giờ chốt | Confirmation cho `D0` | [API]: 409 `COMMON_DB_RULE` (`trg_TeamMeal_Cutoff`).<br>[DB]: Không đổi. | Boundary |
| IT_B11_093 | D1 trước giờ chốt | `PATCH /api/v1/team-leader/meals/members` `{mealDate:"2026-12-10", employeeId:w2, willEat:true}` | [API]: 200.<br>[DB]: `MealRegistration(D1, w2)`: `WillEat=1`, `UpdatedByEmployeeId`=tl_s, `UpdatedAt` khác null; `TeamMealConfirmation.MealCount` được cập nhật `[?]`. | Normal |
| IT_B11_094 | Như 093 | `employeeId:w3` (tổ TS2) | [API]: 403/404.<br>[DB]: Đăng ký của w3 không đổi. | Abnormal |
| IT_B11_095 | `D0` đã qua giờ chốt | PATCH members cho `D0` | [API]: 409 `COMMON_DB_RULE` (`trg_MealRegistration_Cutoff`).<br>[DB]: Không đổi. | Boundary |
| IT_B11_096 | Token `tl_nt` | `GET /api/v1/team-leader/meals/members?date=2026-12-10` | [API]: 403 `AuthForbidden` "Tài khoản chưa được gán tổ."<br>[DB]: Không đổi. | Abnormal |
| IT_B11_097 | Token `w1` | `GET /api/v1/common/my-meals/today` | [API]: 200; trạng thái suất ăn của w1 hôm nay.<br>[DB]: Có thể sinh `MealRegistration` `[?]`. | Normal |
| IT_B11_098 | D1 trước giờ chốt | `PATCH /api/v1/common/my-meals/today` `{mealDate:"2026-12-10", willEat:false}` (token `w1`) | [API]: 200.<br>[DB]: `MealRegistration(D1, w1)`: `WillEat=0`, `UpdatedByEmployeeId`=w1. | Normal |
| IT_B11_099 | Như 098 | Thêm `employeeId:w2` vào body | [API]: 200 (trường thừa bị bỏ qua).<br>[DB]: Chỉ đăng ký của w1 đổi; w2 không đổi. | Abnormal |
| IT_B11_100 | `D0` đã qua giờ chốt | `PATCH .../my-meals/today` `{willEat:false}` | [API]: 409 `COMMON_DB_RULE`.<br>[DB]: Không đổi. | Boundary |
| IT_B11_101 | D1 trước giờ chốt | Đồng thời `w1` PATCH my-meals (`false`) và `tl_s` PATCH members w1 (`true`) | [API]: Cả hai 200, hoặc 1 request 409; không trả 500.<br>[DB]: Đúng 1 dòng `MealRegistration(D1, w1)` (`UQ`); giá trị theo request ghi sau. | Boundary |
| IT_B11_102 | Token `adm` | `GET /api/v1/admin/meal-settings` | [API]: 200 `{reminderTime:"08:15", cutoffTime:"08:30"}`.<br>[DB]: Không đổi. | Normal |
| IT_B11_103 | Token `adm` | `PUT /api/v1/admin/meal-settings` `{reminderTime:"08:00", cutoffTime:"08:45"}` | [API]: 200.<br>[DB]: `SystemSetting` `MEAL_REMINDER_TIME='08:00'`, `MEAL_CUTOFF_TIME='08:45'`, `UpdatedAt` mới. | Normal |
| IT_B11_104 | Token `adm` | `{reminderTime:"25:00", cutoffTime:"08:30"}` | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_105 | Token `adm` | `{reminderTime:"8:5", cutoffTime:"08:30"}` | [API]: 400 (không đúng dạng `HH:mm`) `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B11_106 | Token `adm` | `{reminderTime:"09:00", cutoffTime:"08:30"}` (nhắc sau giờ chốt) | [API]: 400 `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B11_107 | Token `mgr` | `PUT /api/v1/admin/meal-settings` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_108 | Token `ele` | `GET /api/v1/common/requests/types` | [API]: 200; có SpareParts, NewMachine, MachineSupplies, Other; không có MaterialRequisition.<br>[DB]: Không đổi. | Normal |
| IT_B11_109 | Token `ele` | `POST /api/v1/common/requests` `{requestType:"SpareParts", title:"Thay kim máy 12", content:"Máy 12 gãy kim", lines:[{itemDescription:"Kim DBx1 #14", quantity:20}]}` | [API]: 200, có `requestCode`.<br>[DB]: `Request` có `RequestTypeCode='SPARE_PARTS'`, `Status='PENDING_APPROVAL'`, `CreatedBy`=ele, `RowVer` khác null; 1 `RequestLine` `Quantity=20`; `AuditLog` INSERT; `Notification` `[?]`. | Normal |
| IT_B11_110 | Token `w1` | Tạo đơn `requestType:"SpareParts"` như 109 | [API]: 403 hoặc 400 (policy chỉ Electrician).<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_111 | Token `tl_s` | `{requestType:"MachineRepair", title:"Máy 5 kêu", content:"..."}` | [API]: 200.<br>[DB]: `Status='PENDING_PROCESSING'` (loại không cần duyệt). | Normal |
| IT_B11_112 | Token `tl_c` (CUTTING) | `{requestType:"ReplacementCutting", ...}` (chỉ dành cho SEWING) | [API]: 403/400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_113 | Token `tl_s` (SEWING) | `{requestType:"DefectiveMaterial", ...}` (chỉ dành cho CUTTING) | [API]: 403/400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_114 | Token `mgr` | `{requestType:"ShortDelivery", ...}` | [API]: 403/400 (chỉ hệ thống tạo).<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_115 | Token `w1` | `{requestType:"Other", title:"Xin đổi ca", content:"...", handlerRole:"Accountant"}` | [API]: 200.<br>[DB]: `RequestTypeCode='OTHER'`, `HandlerRoleCode='ACCOUNTANT'`, `HandlerTeamId IS NULL`, `Status='PENDING_APPROVAL'`. | Normal |
| IT_B11_116 | Token `w1` (tổ TS) | `{requestType:"Other", ..., handlerRole:"TeamLeader"}` | [API]: 200.<br>[DB]: `HandlerRoleCode='TEAM_LEADER'`, `HandlerTeamId=TS` `[?]`. | Normal |
| IT_B11_117 | Token `acc` (không có tổ) | `{requestType:"Other", ..., handlerRole:"TeamLeader"}` | [API]: 400 (không xác định được tổ); không trả 500 do CHECK `HandlerTeamId`.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_118 | Token `w1` | `{requestType:"Other", title:"x", content:"y"}` (không có `handlerRole`) | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_119 | Token `w1` | `{requestType:"Other", ..., handlerRole:"Electrician"}` (không nằm trong danh sách được chọn) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_120 | Token `ele` | `{requestType:"SpareParts", ..., handlerRole:"Manager"}` | [API]: 400, hoặc 200 bỏ qua `handlerRole` `[?]`.<br>[DB]: Nếu 200 thì `HandlerRoleCode IS NULL`. | Boundary |
| IT_B11_121 | Token `ele` | `requestType:"SPARE_PARTS"` (dạng HOA) | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_122 | Token `ele` | `requestType:"Spaceship"` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_123 | Token `ele` | Như 109 với `title` dài 201 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_124 | Token `ele` | Như 109 với `content` dài 2001 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_125 | Token `ele` | Như 109 với `content` dài 2000 ký tự | [API]: 200.<br>[DB]: Lưu đủ 2000 ký tự. | Boundary |
| IT_B11_126 | Token `tl_s` | `{requestType:"MaterialRequisition", orderId:O1, lines:[{materialId:M1, orderLineId:OL1, quantity:5}]}` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (`trg_RequestLine_Check`: `MaterialId`/`OrderLineId` không đi cùng lúc).<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_127 | Token `tl_s` | MaterialRequisition với dòng `{quantity:5}` (không có khóa mặt hàng nào) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_128 | Token `tl_s` | MaterialRequisition với dòng `{materialId:M1, quantity:0}` | [API]: 400/409.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_129 | Token `tl_s` | Dòng `{itemDescription:<301 ký tự>, quantity:1}` | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_130 | M1 còn khả dụng 50 cho O1 | MaterialRequisition `{materialId:M1, quantity:51}` | [API]: 400 (vượt `AvailableQty`, DEV-ALL-110) `[?]`.<br>[DB]: Không INSERT. | Boundary |
| IT_B11_131 | Lỗi D1 đã có đơn DefectiveMaterial `R3` gắn `DefectRecordId=D1` | `tl_c` tạo đơn mới với `defectRecordId:D1` | [API]: 409 `COMMON_DUPLICATE` (unique filtered).<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_132 | Token `tl_s` | MaterialRequisition: dòng 1 hợp lệ, dòng 2 `materialId:999999` | [API]: 4xx.<br>[DB]: Rollback: không có `Request`, không có `RequestLine` dòng 1, không có `AuditLog`. | Abnormal |
| IT_B11_133 | Token `ele` | Bắn đồng thời 5 request tạo đơn hợp lệ | [API]: 200, hoặc 409 `COMMON_DUPLICATE` nếu trùng mã; không trả 500.<br>[DB]: Mọi `RequestCode` khác nhau. | Boundary |
| IT_B11_134 | Có đơn của `ele` và `w1`; token `ele` | `GET /api/v1/common/requests?requestType=SpareParts&status=PendingApproval` | [API]: 200; chỉ đơn của ele khớp bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B11_135 | Token `ele` | `GET .../common/requests?status=PENDING_APPROVAL` (dạng HOA) | [API]: 200 lọc đúng, hoặc 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B11_136 | Đơn `R1` của `ele`; token `w1` | `GET /api/v1/common/requests/{R1}` | [API]: 403/404; không lộ nội dung.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_137 | R1 `PENDING_APPROVAL`, RowVer V1; token `ele` | `PUT /api/v1/common/requests/{R1}` `{title:"Thay kim + suốt", content:"...", lines:[{itemDescription:"Suốt", quantity:10}], rowVer:V1}` | [API]: 200.<br>[DB]: `Request` có `Title` mới, `UpdatedAt` khác null, `RowVer` đổi; dòng cũ bị thay `[?]`; INSERT `AuditLog`. | Normal |
| IT_B11_138 | R1 có RowVer ≠ V1 | PUT với V1 | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_139 | R1 đã được duyệt | PUT R1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_140 | R1 của `ele`; token `w1` | `PUT /api/v1/common/requests/{R1}` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_141 | R1 `PENDING_APPROVAL` | PUT có thêm `requestType:"NewMachine"` | [API]: 200 (trường thừa bị bỏ qua) hoặc 400.<br>[DB]: `RequestTypeCode` vẫn `'SPARE_PARTS'`. | Boundary |
| IT_B11_142 | R1 `PENDING_APPROVAL`; token `ele` | `POST /api/v1/common/requests/{R1}/cancel` `{reason:"Không cần nữa", rowVer}` | [API]: 200.<br>[DB]: `Status='CANCELLED'`; INSERT `AuditLog`. | Normal |
| IT_B11_143 | R1 `COMPLETED` | Cancel R1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_144 | R1 của `ele`; token `w1` | Cancel R1 | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_145 | R1 SpareParts `PENDING_APPROVAL`; token `adm` | `GET /api/v1/common/request-inbox` | [API]: 200; có R1.<br>[DB]: Không đổi. | Normal |
| IT_B11_146 | Như 145; token `mgr` | `GET .../common/request-inbox` | [API]: 200; không có R1 (người xử lý là Admin).<br>[DB]: Không đổi. | Normal |
| IT_B11_147 | R1 `PENDING_APPROVAL`; token `adm` | `POST /api/v1/common/request-inbox/{R1}/approve` `{note:"Đồng ý", rowVer}` | [API]: 200.<br>[DB]: `Status` chuyển sang `APPROVED` hoặc `PENDING_PROCESSING` `[?]`, `DecidedAt` khác null; INSERT `AuditLog`; `Notification` `[?]`. | Normal |
| IT_B11_148 | R1 `PENDING_APPROVAL`; token `mgr` | Approve R1 | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_149 | R1 `PENDING_APPROVAL` | Approve với `note` dài 1001 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B11_150 | R1 `PENDING_APPROVAL` | `POST .../request-inbox/{R1}/reject` `{rowVer}` (không có `reason`) | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_151 | R1 `PENDING_APPROVAL` | Reject `{reason:"Không có ngân sách", rowVer}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `DecisionNote` đúng, `DecidedAt` khác null. | Normal |
| IT_B11_152 | R1 `PENDING_APPROVAL` | Reject với `reason` dài 1001 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B11_153 | R1 `REJECTED` | Approve R1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_154 | R1 `PENDING_APPROVAL`, RowVer cũ | Approve với RowVer cũ | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_155 | R1 `PENDING_APPROVAL` | Đồng thời `adm` approve và `adm` (phiên khác) reject, cùng RowVer | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: `Status` là đúng một trong hai; `DecisionNote` khớp. | Boundary |
| IT_B11_156 | R1 `PENDING_APPROVAL` | Đồng thời `ele` cancel và `adm` approve | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Trạng thái cuối nhất quán. | Boundary |
| IT_B11_157 | R5 MachineRepair `PENDING_PROCESSING`; token `ele` | `POST .../request-inbox/{R5}/complete` `{resultNote:"Đã thay dây curoa", rowVer}` | [API]: 200.<br>[DB]: `Status='COMPLETED'`, `ResultNote` đúng, `CompletedAt` khác null. | Normal |
| IT_B11_158 | R5 `PENDING_PROCESSING` | `POST .../{R5}/not-complete` `{rowVer}` (không có `reason`) | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_159 | R5 `PENDING_PROCESSING` | Not-complete `{reason:"Thiếu linh kiện", rowVer}` | [API]: 200.<br>[DB]: `Status='NOT_COMPLETED'`, `ResultNote='Thiếu linh kiện'`. | Normal |
| IT_B11_160 | R5 `COMPLETED` | Complete lại | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_161 | R1 SpareParts `PENDING_APPROVAL` (chưa duyệt) | `adm` complete R1 | [API]: 409 (phải duyệt trước).<br>[DB]: Không đổi. | Abnormal |
| IT_B11_162 | Đơn Other R8 với handler TeamLeader tổ TS | `tl_s` GET inbox; `tl_s2` GET inbox | [API]: `tl_s` thấy R8; `tl_s2` không thấy.<br>[DB]: Không đổi. | Normal |
| IT_B11_163 | R8 (TS); token `tl_s2` | `POST .../request-inbox/{R8}/approve` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_164 | Đơn MaterialSupplement R9 (người xử lý Manager); token `adm` | Approve R9 | [API]: 200 nếu Admin được xử lý thay, hoặc 403/404 `[?]`.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B11_165 | Token `w1` | `GET /api/v1/common/request-inbox` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_166 | Token `qa` | `GET /api/v1/common/request-inbox` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_167 | Không có token | `POST /api/v1/common/requests` | [API]: 401.<br>[DB]: Không INSERT. | Abnormal |
| IT_B11_168 | Không có token | `GET /api/v1/accountant/attendance/timesheets?fromDate=...&toDate=...` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B11_169 | Kết nối DB trực tiếp | INSERT `DailyTimesheet` với `WorkdayValue=1.6` | [API]: —<br>[DB]: Vi phạm CHECK `0..1.5`; không có dòng mới. | Boundary |
| IT_B11_170 | Kết nối DB trực tiếp | UPDATE `Request` sang `Status='REJECTED'` với `DecisionNote=NULL` | [API]: —<br>[DB]: Vi phạm CHECK; giá trị không đổi. | Abnormal |
