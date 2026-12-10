# IT Round 1 — Triage toàn bộ ca Failed (Batch 1–12)

2001 ca, 1584 Passed, **417 Failed** (gồm các ca chập chờn đã khóa Failed). Mỗi ca xuất hiện đúng 1 lần.

- **Giỏ 1** = sửa code ứng dụng (hoặc DB). **Giỏ 2** = giữ hành vi app, QA sửa Spec rồi mới cập nhật ca test.
- Cột Quyết định **đã chốt** cho Nhóm A (Giỏ 1 - Fix Code), Nhóm B và C (Giỏ 2 - Update Spec). Nhóm D, E chưa chốt, vẫn là đề xuất.
- Phân loại dựa trên file Failed, thông báo lỗi và bảng ca test; chưa đọc code ứng dụng, chưa chạy lại.

| Nhóm | Nội dung | Số ca | Giỏ 1 | Giỏ 2 | Chưa xếp |
|---|---|---|---|---|---|
| Nhóm A | Lỗi nghiêm trọng (đề xuất sửa code) | 86 | 86 | 0 | 0 |
| Nhóm B | Nghi ngờ nghiệp vụ chủ ý (cần chốt Spec) | 130 | 0 | 130 | 0 |
| Nhóm C | Lệch quy ước mã HTTP / mã lỗi (đề xuất chốt một quy ước chung) | 137 | 0 | 137 | 0 |
| Nhóm D | Ngoài 3 nhóm trên: response, audit, lọc / sắp xếp, side effect | 37 | 24 | 12 | 1 |
| Nhóm E | Chưa kết luận được: soát lại file test / seed trước khi chốt | 27 | 0 | 0 | 27 |
| **Tổng** | | **417** | **110** | **279** | **28** |

## Câu hỏi nên chốt trước (giải quyết nhiều ca nhất)

1. Lỗi nghiệp vụ trả **409** hay 400/404? (nhóm C1)
2. Chấp nhận **mã lỗi riêng** thay cho `COMMON_DB_RULE` / `COMMON_DUPLICATE`? (C4)
3. `materialBudgetPercent` / `laborBudgetPercent` có **bắt buộc** không? (B1, 21 ca)
4. Import Excel: **tất cả hoặc không** hay nhập dòng hợp lệ? (A5, B5)
5. Chặn phiếu nhập **trùng đang chờ** có đúng không? (B4, `RECEIPT_DUPLICATE_PENDING`)

## Nhóm A — Lỗi nghiêm trọng (đề xuất sửa code)

### A1. Trả 500 Internal Server Error

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_198, IT_B12_016, IT_B12_057 | B1, B12 | Mức lương bậc thợ; thanh toán đơn; import bảng lương | Số tiền vượt decimal(18,2) → 500 (spec 400) | Giỏ 1 - Fix Code |
| IT_B5_036, IT_B5_037, IT_B5_038, IT_B5_067 | B5 | Tạo đơn mua, đặt hàng (place) | Số lượng / đơn giá biên hoặc tràn → 500 | Giỏ 1 - Fix Code |
| IT_B5_132, IT_B5_163 | B5 | Delta 07/12: API nhận `reason` | `reason` 501 ký tự → 500 (spec 400) | Giỏ 1 - Fix Code |
| IT_B3_084, IT_B11_020, IT_B12_058 | B3, B11, B12 | AC/operations; đồng bộ nhân viên chấm công; import lương | Chuỗi vượt độ dài cột → 500 | Giỏ 1 - Fix Code |
| IT_B6_076 | B6 | Xử lý thiếu giao (resolve) | `ExpectedDeliveryCount` 1 hoặc 99 → 500 | Giỏ 1 - Fix Code |
| IT_B11_044 | B11 | Chấm bù (adjustments) | `reason` 500 ký tự (hợp lệ) → 500 | Giỏ 1 - Fix Code |

### A2. Race condition / đồng thời

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_151 | B1 | Bổ nhiệm Leader | Chập chờn: 2/6 lần có 500 | Giỏ 1 - Fix Code |
| IT_B6_043 | B6 | PUT và confirm phiếu nhập | Có response 5xx khi chạy đồng thời | Giỏ 1 - Fix Code |
| IT_B6_047, IT_B6_048 | B6 | Confirm phiếu nhập NVL | Cả 2 request 409 `RECEIPT_DELIVERY_COUNT_REACHED`, không request nào thắng (047 chập chờn) | Giỏ 1 - Fix Code |
| IT_B6_119, IT_B6_125 | B6 | Upload Attachment | 3 upload song song → 3 ảnh cùng `IsCurrent=1` | Giỏ 1 - Fix Code |
| IT_B7_042, IT_B7_133 | B7 | Tạo lệnh cắt | 2×200, tổng kế hoạch vượt số đặt | Giỏ 1 - Fix Code |
| IT_B7_057 | B7 | Hủy lệnh cắt ↔ tạo bàn cắt | 2×200: lệnh đã hủy vẫn có bàn cắt mới | Giỏ 1 - Fix Code |
| IT_B7_062 | B7 | Lệnh cắt bù | 2×200: tạo 2 lệnh bù cho 1 đơn xin | Giỏ 1 - Fix Code |
| IT_B7_109, IT_B7_125 | B7 | Bàn giao BTP: hủy / xác nhận / từ chối | Hai thao tác loại trừ nhau đều 200 | Giỏ 1 - Fix Code |
| IT_B9_025 | B9 | Phân công công đoạn | 2×200 cùng trả một id (spec 1×200 + 1×409); có thể là idempotent chủ ý | Giỏ 1 - Fix Code |
| IT_B9_080 | B9 | Xác nhận giao việc (công nhân ↔ tổ trưởng) | 2×200, spec chỉ 1 request thắng | Giỏ 1 - Fix Code |
| IT_B10_137 | B10 | Kết thúc chuyến xe | 2×200, spec chỉ 1 request thắng | Giỏ 1 - Fix Code |
| IT_B11_050 | B11 | Chấm bù đồng thời | Chập chờn (đã khóa Failed; không còn log lỗi) | Giỏ 1 - Fix Code |
| IT_B12_031 | B12 | Thanh toán đơn hàng | Chập chờn: có lần 2×200, **ghi trùng thanh toán** | Giỏ 1 - Fix Code |
| IT_B12_077 | B12 | Duyệt bảng lương | 2 request đồng thời → 2 dòng AuditLog APPROVE | Giỏ 1 - Fix Code |

### A3. Bảo mật: IDOR, lộ dữ liệu, lộ thông báo DB

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_089 | B1 | Chi tiết nhân viên (Manager) | Trả đầy đủ `Account` (spec null) | Giỏ 1 - Fix Code |
| IT_B10_020 | B10 | FG handoverable?orderId | Thấy số liệu QC của tổ may khác (IDOR) | Giỏ 1 - Fix Code |
| IT_B3_045, IT_B3_115, IT_B5_047, IT_B5_072, IT_B5_100, IT_B6_049, IT_B6_050, IT_B6_086, IT_B6_120, IT_B7_043, IT_B7_088, IT_B7_106, IT_B7_121 | B3, B5, B6, B7 | Mọi endpoint ghi khi DB/trigger lỗi (`COMMON_DB_RULE`) | Body trả nguyên văn message của trigger. Một nguyên nhân chung, sửa một chỗ | Giỏ 1 - Fix Code |

### A4. Ngày `0001-01-01` hoặc ngày sai lọt qua

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_072 | B1 | Tạo nhân viên | Thiếu `StartDate` → 200 | Giỏ 1 - Fix Code |
| IT_B1_141 | B1 | Chuyển tổ | `0001-01-01` → 200; ngày mai → 409 | Giỏ 1 - Fix Code |
| IT_B5_043, IT_B5_069 | B5 | Tạo đơn mua; place | Ngày giao / ngày đặt không hợp lệ → 200 | Giỏ 1 - Fix Code |
| IT_B5_095 | B5 | Xác nhận thanh toán đơn mua | `PaymentDate` không hợp lệ → 200 | Giỏ 1 - Fix Code |
| IT_B6_077 | B6 | Lịch giao bù | Ngày thiếu / trùng / 0001 / quá khứ → 200 | Giỏ 1 - Fix Code |
| IT_B9_049 | B9 | work-allocations/daily | Thiếu `workDate` → 200 trả dữ liệu ngày 0001-01-01 | Giỏ 1 - Fix Code |
| IT_B12_027 | B12 | Thanh toán đơn hàng | Thiếu `paymentDate` → 200 | Giỏ 1 - Fix Code |

### A5. Thiếu rollback: file lỗi vẫn ghi một phần

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B2_165, IT_B2_197, IT_B3_064 | B2, B3 | Import Excel định mức | File lẫn dòng lỗi → 200, vẫn ghi dòng hợp lệ (sheet Hướng dẫn ghi “còn lỗi thì không lưu gì”) | Giỏ 1 - Fix Code |
| IT_B3_058, IT_B3_169 | B3 | Import bìa của đơn | Có bìa bị chặn (WidthM=4) vẫn 200 và ghi bìa còn lại | Giỏ 1 - Fix Code |

### A6. Thiếu validation → sai dữ liệu DB

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_197 | B1 | Mức lương bậc thợ | `MonthlyAmount=0` được lưu | Giỏ 1 - Fix Code |
| IT_B1_117 | B1 | Reset mật khẩu | Cấp mật khẩu tạm cho người đã nghỉ | Giỏ 1 - Fix Code |
| IT_B2_174, IT_B3_057, IT_B3_061 | B2, B3 | Import bìa của đơn | Ratio / Status / kích thước sai vẫn 200 và ghi | Giỏ 1 - Fix Code |
| IT_B3_074, IT_B3_075 | B3 | AC/operations | Đặt công đoạn cuối thứ hai → 200 (spec 409/400, DB giữ đúng 1) | Giỏ 1 - Fix Code |
| IT_B3_186 | B3 | Import công đoạn + đơn giá | Thiếu `effectiveDate` vẫn tạo 3 đơn giá | Giỏ 1 - Fix Code |
| IT_B4_143 | B4 | Sửa NVL của đơn | Đổi vật tư / hạ dưới số đã nhận → 200 | Giỏ 1 - Fix Code |
| IT_B4_163 | B4 | Import NVL của đơn | Dòng trùng / thiếu số lượng → 200 | Giỏ 1 - Fix Code |
| IT_B5_030 | B5 | Tạo đơn mua | Dòng có cả `MaterialId` và `NewMaterialName` → 200 | Giỏ 1 - Fix Code |
| IT_B5_136 | B5 | Đơn mua (Delta 07/12) | Số đợt giao 2 nhưng chỉ 1 ngày → 200 | Giỏ 1 - Fix Code |
| IT_B6_057 | B6 | Trả lại phiếu nhập | `Reason` 501 ký tự → 200 | Giỏ 1 - Fix Code |
| IT_B6_080 | B6 | Resolve REPLENISH | Thiếu dòng số lượng vẫn 200 | Giỏ 1 - Fix Code |
| IT_B6_109 | B6 | Upload Attachment | Ảnh cũ vẫn `IsCurrent=1` | Giỏ 1 - Fix Code |
| IT_B7_027, IT_B7_078 | B7 | Lệnh cắt; bàn cắt | Vượt số đặt / vượt kế hoạch → 200 | Giỏ 1 - Fix Code |
| IT_B7_091 | B7 | Sửa bàn cắt | Hạ dưới số đã bàn giao → 200 | Giỏ 1 - Fix Code |
| IT_B7_038 | B7 | Lập lệnh cắt | Đơn NEW vẫn lập được lệnh | Giỏ 1 - Fix Code |
| IT_B9_129 | B9 | Sửa phiếu lỗi | Tổ trưởng sửa được (spec 409/400) | Giỏ 1 - Fix Code |
| IT_B9_151 | B9 | Đợt QC | `finishedQty` vượt hàng đã may → 200 | Giỏ 1 - Fix Code |
| IT_B10_114 | B10 | Mở chuyến xe | Gửi cả `driverName` và `driverEmployeeId` → 200 | Giỏ 1 - Fix Code |
| IT_B11_019 | B11 | Đồng bộ chấm công | Mã chấm công trùng → 200 | Giỏ 1 - Fix Code |
| IT_B11_046 | B11 | Chấm bù | `checkOut` trước `checkIn` → 200 | Giỏ 1 - Fix Code |
| IT_B11_091 | B11 | Báo suất ăn tổ | `mealCount=-1` → 200 | Giỏ 1 - Fix Code |
| IT_B12_017 | B12 | Chốt giá trị đơn | Đơn chưa giao xong vẫn chốt được | Giỏ 1 - Fix Code |

## Nhóm B — Nghi ngờ nghiệp vụ chủ ý (cần chốt Spec)

### B1. App bắt buộc nhập, spec cho để trống

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B4_018, IT_B4_023, IT_B4_025, IT_B4_029, IT_B4_030, IT_B4_031, IT_B4_032, IT_B4_037, IT_B4_038, IT_B4_041, IT_B4_042, IT_B4_043, IT_B4_045, IT_B4_046, IT_B4_050, IT_B4_062, IT_B4_169, IT_B4_170, IT_B4_171, IT_B4_173, IT_B4_182 | B4 | Tạo / sửa đơn hàng khách | Bắt buộc `materialBudgetPercent` / `laborBudgetPercent` → 400. **Một quyết định giải quyết 21 ca**; các ca này chưa kiểm được ý chính, phải chạy lại | Giỏ 2 - Update Spec |
| IT_B2_025, IT_B2_026, IT_B2_034, IT_B2_055, IT_B2_056, IT_B5_017 | B2, B5 | Khách hàng, Nhà cung cấp | Bắt buộc SĐT và email | Giỏ 2 - Update Spec |
| IT_B4_055, IT_B6_130 | B4, B6 | Hủy đơn; chốt không bù | Bắt buộc lý do | Giỏ 2 - Update Spec |
| IT_B8_101, IT_B8_104, IT_B8_109, IT_B8_122 | B8 | Kiểm kê | Dòng lệch số sổ bắt buộc lý do | Giỏ 2 - Update Spec |
| IT_B9_114, IT_B9_115 | B9 | Ghi lỗi may | Mã lý do đang gửi bị coi là “Khác”, bắt buộc ghi chú | Giỏ 2 - Update Spec |
| IT_B10_105 | B10 | Xác nhận khách đã nhận | Bắt buộc ảnh biên bản (409) | Giỏ 2 - Update Spec |
| IT_B3_106, IT_B3_107, IT_B3_108 | B3 | Import công đoạn | Bắt buộc nhập giá tổng | Giỏ 2 - Update Spec |

### B2. Giới hạn độ dài / miền giá trị chặt hơn DB

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_027, IT_B2_028 | B1, B2 | Số điện thoại | Chỉ nhận 10 số / +84 | Giỏ 2 - Update Spec |
| IT_B1_171 | B1 | Mã chấm công | Giới hạn 1–99.999.999 | Giỏ 2 - Update Spec |
| IT_B2_083, IT_B2_182, IT_B2_180 | B2 | NVL, xe | Khổ vải ≤ 3,5 m; định mức dầu ≤ 9999; biển số theo mẫu | Giỏ 2 - Update Spec |
| IT_B2_133 | B2 | Upload ảnh mã hàng | Giới hạn 5 MB (spec 6 MiB) | Giỏ 2 - Update Spec |
| IT_B6_081, IT_B6_132, IT_B7_039 | B6, B7 | Note xử lý thiếu giao, lệnh cắt | Tối đa 500 / 600 ký tự (spec 1000) | Giỏ 2 - Update Spec |
| IT_B4_133, IT_B8_009 | B4, B8 | NVL của đơn, cấp NVL | Trần 100 triệu; tối thiểu 0,01 (spec 0,001) | Giỏ 2 - Update Spec |
| IT_B3_021, IT_B7_070 | B3, B7 | Phân trang | PageSize ngoài khoảng → 400 (spec tự kẹp) | Giỏ 2 - Update Spec |
| IT_B3_192 | B3 | Hệ số bậc thợ | Bắt buộc đủ bậc liên tiếp từ 1 | Giỏ 2 - Update Spec |

### B3. Thao tác lặp / idempotent: app trả 200, spec chờ lỗi

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_130, IT_B2_044, IT_B2_046, IT_B2_067, IT_B2_068, IT_B2_104, IT_B2_189, IT_B5_022 | B1, B2, B5 | Ngừng / mở lại tổ, khách, NCC, NVL, xe | Đã ở trạng thái đích vẫn 200 | Giỏ 2 - Update Spec |
| IT_B1_038 | B1 | Đổi mật khẩu | Mật khẩu mới trùng cũ → 200 | Giỏ 2 - Update Spec |
| IT_B3_094 | B3 | Ngừng / mở lại công đoạn | → 200 (spec 400/409) | Giỏ 2 - Update Spec |
| IT_B9_002, IT_B9_013 | B9 | Phân công | Gửi lại / thay bằng chính người cũ → 200 | Giỏ 2 - Update Spec |
| IT_B9_021 | B9 | Chép phân công sang đơn tổ khác | 200 “Đã chép 0” (spec 400/403) | Giỏ 2 - Update Spec |

### B4. Quy tắc app có, spec không có (hoặc ngược lại)

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_142, IT_B1_143, IT_B1_147, IT_B1_210 | B1 | Bổ nhiệm Leader / Deputy | Tự thay người giữ chức | Giỏ 2 - Update Spec |
| IT_B1_017 | B1 | Refresh token | Còn dùng được sau hạn do ClockSkew 1 phút | Giỏ 2 - Update Spec |
| IT_B1_037 | B1 | Đổi mật khẩu | Không có độ dài tối thiểu | Giỏ 2 - Update Spec |
| IT_B1_049 | B1 | Tra cứu thiếu `teamId` | 200 rỗng (spec 400) | Giỏ 2 - Update Spec |
| IT_B1_196, IT_B1_200 | B1 | Mức lương bậc thợ | Cho tạo cho bậc ngừng dùng / lùi ngày | Giỏ 2 - Update Spec |
| IT_B2_041 | B2 | Ngừng khách | Không cần lý do (DTO ghi bắt buộc) | Giỏ 2 - Update Spec |
| IT_B2_142, IT_B3_026, IT_B3_035 | B2, B3 | PUT spec mã hàng | Một bìa một vải; một chi tiết một vải | Giỏ 2 - Update Spec |
| IT_B3_028 | B3 | PUT spec bỏ chi tiết đang gắn công đoạn | 400 (spec 200/409) | Giỏ 2 - Update Spec |
| IT_B3_062, IT_B3_089 | B3 | Import spec; sửa công đoạn | Chi tiết phải nằm trong nhóm bìa; công đoạn chỉ gắn PANEL | Giỏ 2 - Update Spec |
| IT_B3_077 | B3 | Ngừng công đoạn cuối duy nhất | 409 `OPERATION_FINAL_STEP_REQUIRED` | Giỏ 2 - Update Spec |
| IT_B3_131 | B3 | Gán nhóm công đoạn | Id trùng → 400 (spec gán 1 lần) | Giỏ 2 - Update Spec |
| IT_B4_009, IT_B4_082, IT_B4_090, IT_B4_094, IT_B4_095, IT_B4_096 | B4 | Phân tổ may | 409 `TEAM_ORDER_BUSY` (đơn cũ chưa đạt 90%) | Giỏ 2 - Update Spec |
| IT_B4_116 | B4 | Sửa bìa của đơn | Size không có trong đơn → 409 | Giỏ 2 - Update Spec |
| IT_B4_151 | B4 | Lịch giao NVL của đơn | Nhận ngày giao sai (response cho thấy 2 đợt cùng 1 ngày) | Giỏ 2 - Update Spec |
| IT_B5_081, IT_B5_084, IT_B5_109, IT_B5_110, IT_B5_120 | B5 | Reprice / trả lại thanh toán đơn mua | 409 `PURCHASE_ORDER_INVALID_STATUS` ở luồng spec cho 200 | Giỏ 2 - Update Spec |
| IT_B5_111 | B5 | Trả lại đơn mua | 200 ở trạng thái spec cấm | Giỏ 2 - Update Spec |
| IT_B6_013, IT_B6_014, IT_B6_023, IT_B6_026, IT_B6_030, IT_B6_037, IT_B6_038, IT_B6_123 | B6 | Lập / sửa phiếu nhập NVL | 409 `RECEIPT_DUPLICATE_PENDING`; che mất ý cần kiểm, phải chạy lại sau khi chốt | Giỏ 2 - Update Spec |
| IT_B6_051 | B6 | Phiếu nhập thứ hai | 409 `RECEIPT_DELIVERY_COUNT_REACHED` | Giỏ 2 - Update Spec |
| IT_B7_051 | B7 | Đóng thiếu lệnh cắt | Chặn khi còn phiếu BTP chờ | Giỏ 2 - Update Spec |
| IT_B8_002 | B8 | Cấp NVL kèm đơn xin | 409 `WAREHOUSE_INVALID_REQUEST` (kiểm lại seed R1) | Giỏ 2 - Update Spec |
| IT_B8_060, IT_B8_066 | B8 | Tổ cắt trả NVL | Bắt buộc chọn lệnh cắt | Giỏ 2 - Update Spec |
| IT_B8_061 | B8 | Tổ may trả BTP | 409 “chưa nhận hoặc không còn gì để trả” | Giỏ 2 - Update Spec |
| IT_B8_116 | B8 | Duyệt kiểm kê | 409 `WAREHOUSE_INSUFFICIENT_STOCK` (đúng cấm tồn âm, khác mã spec) | Giỏ 2 - Update Spec |
| IT_B9_099 | B9 | Sửa sản lượng quá hạn | 403 kể cả khi có lý do | Giỏ 2 - Update Spec |
| IT_B9_094 | B9 | Ghi sản lượng | `shiftCode` chữ thường được nhận | Giỏ 2 - Update Spec |
| IT_B10_015, IT_B10_022 | B10 | Bàn giao thành phẩm | Gọi lại → 409; QA/QC chưa có tổ → 403 | Giỏ 2 - Update Spec |
| IT_B11_080, IT_B11_081 | B11 | Nhập giá suất ăn | 409 `MEAL_NOT_CLOSED_YET` | Giỏ 2 - Update Spec |
| IT_B11_121 | B11 | Tạo đơn xin | `requestType` dạng HOA được nhận | Giỏ 2 - Update Spec |

### B5. Import một phần có thông báo (xung đột với quy tắc rollback)

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B12_054, IT_B12_055, IT_B12_056, IT_B12_108, IT_B12_127 | B12 | Import bảng lương, chi phí tháng | 200 “Chỉ các dòng hợp lệ được nhập” (spec 400 + rollback). **Nếu không chủ ý thì chuyển A5** | Giỏ 2 - Update Spec |

### B6. Mảng rỗng / cấu trúc thay vì null

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B2_156, IT_B2_158, IT_B4_120 | B2, B4 | excel/parse, excel/check không có sheet NVL | `materials: []` (spec null) | Giỏ 2 - Update Spec |
| IT_B2_161 | B2 | Preview import spec | `CrossErrors=[]`, lỗi nằm ở dòng | Giỏ 2 - Update Spec |

## Nhóm C — Lệch quy ước mã HTTP / mã lỗi (đề xuất chốt một quy ước chung)

### C1. 409 thay vì 400 / 404

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_034, IT_B1_035, IT_B1_071, IT_B1_080, IT_B1_105, IT_B1_113, IT_B1_137, IT_B1_140, IT_B1_146, IT_B1_150, IT_B1_154 | B1 | Mật khẩu, nhân viên, tài khoản, tổ | 409 theo mã nghiệp vụ | Giỏ 2 - Update Spec |
| IT_B2_172, IT_B3_059, IT_B3_087, IT_B3_092, IT_B3_130 | B2, B3 | Import bìa, công đoạn, nhóm công đoạn | 409 | Giỏ 2 - Update Spec |
| IT_B4_085, IT_B4_086, IT_B4_088, IT_B4_092, IT_B4_118, IT_B4_135 | B4 | Phân tổ, bìa, NVL của đơn | 409 (`ORDER_LINE_TEAM_INVALID`…) | Giỏ 2 - Update Spec |
| IT_B5_033, IT_B5_034, IT_B5_035, IT_B5_064, IT_B5_065, IT_B5_066, IT_B5_068, IT_B5_083, IT_B5_085 | B5 | Đơn mua | 409 | Giỏ 2 - Update Spec |
| IT_B6_015, IT_B6_018, IT_B6_019, IT_B6_020, IT_B6_028, IT_B6_029, IT_B6_065, IT_B6_066, IT_B6_078, IT_B6_079, IT_B6_124 | B6 | Phiếu nhập, thiếu giao | 409 (015, 020: kiểm trùng phiếu chờ chạy trước validate) | Giỏ 2 - Update Spec |
| IT_B7_034, IT_B7_035, IT_B7_036, IT_B7_037, IT_B7_081, IT_B7_083, IT_B7_084, IT_B7_103, IT_B7_112, IT_B7_113, IT_B7_115, IT_B7_116 | B7 | Lệnh cắt, bàn cắt, bàn giao BTP | 409 `WAREHOUSE_INVALID_REFERENCE` dùng cho cả lỗi đầu vào | Giỏ 2 - Update Spec |
| IT_B8_014, IT_B8_028, IT_B8_034, IT_B8_035, IT_B8_065, IT_B8_102 | B8 | Cấp / trả NVL, kiểm kê | 409 `WAREHOUSE_INVALID_REFERENCE` | Giỏ 2 - Update Spec |
| IT_B9_003, IT_B9_006, IT_B9_007, IT_B9_051, IT_B9_125 | B9 | Phân công, giao việc | 409 | Giỏ 2 - Update Spec |
| IT_B10_007, IT_B10_008, IT_B10_031, IT_B10_036, IT_B10_063, IT_B10_101 | B10 | Thành phẩm, phiếu xuất | 409 `WAREHOUSE_INVALID_REFERENCE` | Giỏ 2 - Update Spec |
| IT_B11_083 | B11 | Giá suất ăn 1e17 | 409 `MEAL_NOT_CLOSED_YET` (chưa tới bước kiểm tràn số) | Giỏ 2 - Update Spec |
| IT_B12_107, IT_B12_109, IT_B12_110, IT_B12_112, IT_B12_113, IT_B12_114, IT_B12_115, IT_B12_125, IT_B12_126 | B12 | Import chi phí tháng | 409 `MONTHLY_COST_EXCEL_EMPTY` (spec 400) | Giỏ 2 - Update Spec |

### C2. 400 / 404 / 403 / 415 / 401 lệch nhau

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B1_135 | B1 | Thêm người đã nghỉ vào tổ | 404 (spec 400) | Giỏ 2 - Update Spec |
| IT_B2_023, IT_B2_024, IT_B2_035, IT_B2_054, IT_B5_016 | B2, B5 | Trùng SĐT / email đối tác | 400 / 200≠201 thay vì 409, 201 (016: kiểm lại ca con trùng) | Giỏ 2 - Update Spec |
| IT_B3_098, IT_B4_166, IT_B5_071, IT_B5_152, IT_B6_107 | B3, B4, B5, B6 | Tham số thiếu / sai | Đảo 400 ↔ 404 | Giỏ 2 - Update Spec |
| IT_B6_115, IT_B7_063 | B6, B7 | Đính ảnh; lệnh cắt bù | 404 thay vì 400/403/409 | Giỏ 2 - Update Spec |
| IT_B6_010 | B6 | GET Attachments của phiếu nhập | 404 cho Accountant / TeamLeader / Worker (spec 200); app siết quyền xem | Giỏ 2 - Update Spec |
| IT_B4_006 | B4 | Import NVL (sai role) | 415 trước khi kiểm quyền (spec 403) | Giỏ 2 - Update Spec |
| IT_B4_012, IT_B4_013 | B4 | Role Electrician / tổ hợp role | 401 thay vì 403 / 200 (kiểm lại token seed) | Giỏ 2 - Update Spec |
| IT_B7_052, IT_B7_123 | B7 | close-short, reject không body | 415 (spec 400) | Giỏ 2 - Update Spec |
| IT_B9_017, IT_B9_098, IT_B9_155, IT_B11_094 | B9, B11 | Đóng phân công; sửa quá hạn; suất ăn tổ khác | 404 / 403 / 400 thay vì 409 / 403 | Giỏ 2 - Update Spec |
| IT_B10_019 | B10 | handoverable thiếu orderId | 404 (spec 400 hoặc 200 rỗng) | Giỏ 2 - Update Spec |

### C3. 200 thay vì 201 / 400

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B5_015, IT_B5_018, IT_B5_023, IT_B5_032, IT_B5_044, IT_B5_046 | B5 | Tạo NCC, đơn mua | 200 thay vì 201 | Giỏ 2 - Update Spec |
| IT_B4_065, IT_B4_081, IT_B10_140 | B4, B10 | Phân trang, lọc sai tham số | 200 (rỗng) thay vì 400 | Giỏ 2 - Update Spec |

### C4. Đúng mã HTTP, khác `errorCode`

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B8_018, IT_B8_021, IT_B8_039 | B8 | Cấp NVL | Mã riêng thay vì `COMMON_VALIDATION` / `COMMON_DB_RULE` | Giỏ 2 - Update Spec |
| IT_B9_004, IT_B9_034, IT_B9_055, IT_B9_087, IT_B9_126, IT_B9_148, IT_B9_153, IT_B9_161 | B9 | Giao việc, sản lượng, QC | Mã riêng thay vì `COMMON_DB_RULE` / `COMMON_DUPLICATE` | Giỏ 2 - Update Spec |
| IT_B10_003, IT_B10_054, IT_B10_089, IT_B10_118 | B10 | Thành phẩm, xuất kho, chuyến xe | Mã riêng | Giỏ 2 - Update Spec |
| IT_B11_038, IT_B11_079, IT_B11_092, IT_B11_095, IT_B11_100, IT_B11_126 | B11 | Chấm bù, suất ăn, đơn xin | Mã riêng; 126 trả `COMMON_CONSTRAINT_VIOLATION` | Giỏ 2 - Update Spec |
| IT_B12_052, IT_B12_075 | B12 | Import lương; khóa kỳ | `PAYROLL_EXCEL_INVALID`, `ATTENDANCE_PERIOD_LOCKED` | Giỏ 2 - Update Spec |

## Nhóm D — Ngoài 3 nhóm trên: response, audit, lọc / sắp xếp, side effect

### D1. Audit log / lịch sử

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B2_070, IT_B2_093, IT_B2_100, IT_B2_103 | B2 | Material | Không ghi AuditLogs | Giỏ 1 |
| IT_B1_075, IT_B1_208 | B1 | Import RJ; History nhân viên | Ghi 2 dòng; thiếu thao tác tài khoản | Giỏ 1 |
| IT_B11_109 | B11 | Tạo đơn xin | Không thấy AuditLog | Giỏ 1 |

### D2. Dữ liệu / side effect không đúng spec

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B2_167, IT_B3_063 | B2, B3 | Import spec replace=true | `Removed=1`, chi tiết đang dùng không bị ngừng | Giỏ 2 |
| IT_B2_171, IT_B3_053, IT_B3_060 | B2, B3 | Import bìa của đơn | Không ghi bìa / từ chối “không có thay đổi hợp lệ” | Giỏ 1 |
| IT_B6_045, IT_B6_073, IT_B7_110 | B6, B7 | Confirm / resolve | Thiếu `shortDeliveryRequestId`, `confirmedByName`; `ResultNote` không lưu | Giỏ 1 |
| IT_B6_087 | B6 | UX_Request_Receipt | DB cho chèn SHORT_DELIVERY trùng (schema) | Giỏ 1 |
| IT_B2_115 | B2 | ProductImage SortOrder | DB **có** CHECK, spec ghi không có | Giỏ 2 |
| IT_B8_040 | B8 | Từ chối phiếu cấp | Đơn xin vẫn COMPLETED, không mở lại | Giỏ 2 |
| IT_B11_040 | B11 | Chấm bù theo đơn xin | Đơn xin vẫn APPROVED | Giỏ 2 |
| IT_B11_057 | B11 | Import chấm công có dòng lỗi | Tập log ghi vào khác mong đợi (thừa 1 mã) | Giỏ 1 |
| IT_B12_059, IT_B12_105 | B12 | Import lương, chi phí | Không giữ Attachment cũ / không lưu file IMPORT_FILE | Giỏ 1 |

### D3. Cấu trúc response, lọc, sắp xếp, view

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B2_020 | B2 | Tạo khách hàng | `data` là số, không phải object | Giỏ 2 |
| IT_B2_170 | B2 | import-data | Không trả `Notes` | Giỏ 2 |
| IT_B2_205 | B2 | Lịch sử đơn mua của NCC | Gồm cả đơn chưa đặt | Giỏ 1 |
| IT_B3_022, IT_B4_067, IT_B5_057 | B3, B4, B5 | Danh sách products, orders, PO | `SortDir=ASC` không có tác dụng | Giỏ 1 |
| IT_B3_015, IT_B5_013 | B3, B5 | Route viết hoa không gạch nối | 404 | Giỏ 2 |
| IT_B4_017 | B4 | next-code đơn hàng | Định dạng `DH2611-002` | Giỏ 2 |
| IT_B4_071 | B4 | OrderLookups/orders | Bộ lọc đơn mặc định khác spec | Giỏ 2 |
| IT_B7_066 | B7 | fabric-needs | Thiếu dòng vải MA1 | Giỏ 1 |
| IT_B7_127 | B7 | vw_WorkOrderLineProgress | `HandedQty` không tính phiếu chờ như API | Giỏ 2 |
| IT_B6_088 | B6 | IncomingMaterials | Thiếu phần tử mong đợi | Chưa xếp — kiểm tra lại |
| IT_B9_122 | B9 | defect-records/limit | Trả trần 100 (spec ≤ 30) | Giỏ 1 |
| IT_B11_025 | B11 | sync-sessions?status= | Bộ lọc `status` bị bỏ qua | Giỏ 1 |

## Nhóm E — Chưa kết luận được: soát lại file test / seed trước khi chốt

### Chỉ có thông báo assert, chưa đủ để quy lỗi cho app

| Mã Test Case | Batch | Endpoint / Chức năng | Sai lệch thực tế so với Spec | Quyết định (Giỏ 1 / Giỏ 2) |
|---|---|---|---|---|
| IT_B3_049, IT_B3_050, IT_B3_052 | B3 | check / preview import định mức | `action` trả khác mong đợi (Error / New) | Chưa xếp — kiểm tra lại |
| IT_B3_165, IT_B3_167, IT_B3_179 | B3 | PieceRates, operations, preview đơn giá | Dữ liệu thừa / thiếu so với assert (165 có thể do dữ liệu DEMO trong DB) | Chưa xếp — kiểm tra lại |
| IT_B4_123, IT_B4_125, IT_B4_155, IT_B4_158, IT_B4_162 | B4 | Preview / import Excel bìa và NVL | Mọi dòng `Error` hoặc không có thay đổi (nghi file mẫu) | Chưa xếp — kiểm tra lại |
| IT_B4_150, IT_B7_033 | B4, B7 | Lịch giao; tạo lệnh cắt | Assert `OnlyContain` trên danh sách rỗng | Chưa xếp — kiểm tra lại |
| IT_B5_050, IT_B5_112 | B5 | Danh sách PO; trả lại thanh toán | Exception EF ngay trong test (INSERT / concurrency), nghi seed | Chưa xếp — kiểm tra lại |
| IT_B5_089 | B5 | Xác nhận thanh toán | `Payments[]` rỗng sau confirm | Chưa xếp — kiểm tra lại |
| IT_B8_069, IT_B8_096 | B8 | returnable, team-holdings | Trả `[]` (có thể seed chưa tạo hàng tổ đang giữ) | Chưa xếp — kiểm tra lại |
| IT_B9_032, IT_B9_047, IT_B9_069, IT_B9_082, IT_B9_084 | B9 | Giao việc | Bản ghi / danh sách khác mong đợi; 047 cần xem mã trả của request bị từ chối | Chưa xếp — kiểm tra lại |
| IT_B11_065, IT_B11_096 | B11 | Tổ trưởng chưa gán tổ | Không dựng được tiền đề: DB chặn | Chưa xếp — kiểm tra lại |
| IT_B11_087, IT_B11_101 | B11 | Suất ăn tổ | Danh sách rỗng / `MEAL_NO_ATTENDANCE` (nghi thiếu seed chấm công) | Chưa xếp — kiểm tra lại |

## Mã Defect Đợt 1 (Batch 1–6)

| Defect | Nguyên nhân gốc | Test Case | Trạng thái |
|---|---|---|---|
| DF_IT_001 | Response lộ nguyên văn lỗi DB / trigger (COMMON_DB_RULE) | IT_B3_045, IT_B3_115, IT_B5_047, IT_B5_072, IT_B5_100, IT_B6_049, IT_B6_050, IT_B6_086, IT_B6_120 | Đã sửa |
| DF_IT_002 | Số tiền / số lượng vượt cột decimal → 500 | IT_B1_198, IT_B5_036, IT_B5_037, IT_B5_038, IT_B5_067, IT_B5_084 | Đã sửa |
| DF_IT_003 | Lý do quá dài khi sửa đơn mua → 500 | IT_B5_132, IT_B5_163 | Đã sửa |
| DF_IT_004 | Mã công đoạn dài hơn cột VARCHAR(30) → 500 | IT_B3_084 | Đã sửa |
| DF_IT_005 | Nội dung thông báo dài hơn cột → 500, hỏng nghiệp vụ chính | IT_B6_076 | Đã sửa |
| DF_IT_006 | Bổ nhiệm tổ trưởng đồng thời → 500 | IT_B1_151 | Đã sửa |
| DF_IT_007 | Sửa / xác nhận / trả phiếu nhập đồng thời không được khóa | IT_B6_043, IT_B6_047, IT_B6_048 | Đã sửa |
| DF_IT_008 | Ảnh đính kèm phiếu nhập: nhiều ảnh cùng IsCurrent=1 | IT_B6_109, IT_B6_119, IT_B6_125 | Mở — chờ chốt (thiết kế cho tối đa 5 ảnh) |
| DF_IT_009 | Manager nhận đủ thông tin Account của nhân viên | IT_B1_089 | Mở — chờ chốt (màn hình Manager đang dùng Account) |
| DF_IT_010 | Thiếu / sai ngày vẫn được nhận (vào làm, chuyển tổ) | IT_B1_072, IT_B1_141 | Đã sửa |
| DF_IT_011 | Ngày đặt / giao / thanh toán đơn mua không hợp lệ vẫn lưu | IT_B5_043, IT_B5_069, IT_B5_095 | Đã sửa |
| DF_IT_012 | Lịch và số lượng giao bù không được kiểm tra | IT_B6_077, IT_B6_080 | Đã sửa |
| DF_IT_013 | Import còn dòng lỗi vẫn ghi một phần | IT_B2_165, IT_B2_197, IT_B3_064, IT_B3_058 | Đã sửa |
| DF_IT_014 | Import bìa của đơn nhận tỷ lệ / trạng thái / kích thước sai | IT_B2_174, IT_B3_057, IT_B3_061 | Đã sửa |
| DF_IT_015 | Mức lương bậc thợ = 0 được lưu | IT_B1_197 | Đã sửa |
| DF_IT_016 | Cấp mật khẩu tạm cho người đã nghỉ | IT_B1_117 | Đã sửa |
| DF_IT_017 | Đặt công đoạn cuối thứ hai được chấp nhận (app chuyển cờ) | IT_B3_074, IT_B3_075, IT_B3_169 | Mở — chờ chốt (app cố ý chuyển cờ) |
| DF_IT_018 | Import đơn giá thiếu ngày hiệu lực vẫn tạo | IT_B3_186 | Đã sửa |
| DF_IT_019 | Hạ số cần NVL của đơn dưới số đã nhận | IT_B4_143 | Đã sửa |
| DF_IT_020 | Import NVL của đơn nhận dòng trùng / thiếu số lượng | IT_B4_163 | Đã sửa |
| DF_IT_021 | Dòng đơn mua có cả MaterialId và NewMaterialName | IT_B5_030 | Đã sửa |
| DF_IT_022 | Số đợt giao lệch số ngày giao | IT_B5_136 | Đã sửa |
| DF_IT_023 | Phân tổ may đồng thời bị trộn hai tập tổ | IT_B4_095 | Đã sửa |
| DF_IT_024 | Import công đoạn replace=true cố xóa công đoạn có đơn giá đã duyệt, bị trigger chặn | IT_B3_107 | Mở — chờ chốt (ca đang ở Nhóm B/C) |

Ghi chú:
- IT_B6_057 (Nhóm A) không phải lỗi ứng dụng: chuỗi test 501 ký tự kết thúc bằng dấu cách nên còn 500 sau khi cắt. Đã sửa dữ liệu test, giữ kỳ vọng 400.
- IT_B5_084 và IT_B4_095 (đang ở Nhóm B/C) lộ lỗi thật (500, race) khi chạy tới được đoạn sau: đã sửa code, giữ Failed ở Round 1.

## Mã Defect Đợt 2 (Batch 7–12)

| Defect | Nguyên nhân gốc | Test Case | Trạng thái |
|---|---|---|---|
| DF_IT_001 | Response lộ nguyên văn lỗi DB / trigger (đã sửa ở Đợt 1) | IT_B7_043, IT_B7_088, IT_B7_106, IT_B7_121 | Đã sửa (Đợt 1) |
| DF_IT_025 | Lệnh cắt: tổng kế hoạch vượt số đặt | IT_B7_027, IT_B7_042, IT_B7_133 | Mở — chờ chốt (cố ý theo DEV-ALL-108) |
| DF_IT_026 | Đơn NEW vẫn lập được lệnh cắt | IT_B7_038 | Mở — chờ chốt (đơn chỉ sang IN_PRODUCTION khi tổ may nhận BTP) |
| DF_IT_027 | Cắt vượt kế hoạch trong ngưỡng CUT_SURPLUS_PERCENT=3 vẫn nhận | IT_B7_078 | Mở — chờ chốt (ngưỡng chưa chốt với xưởng) |
| DF_IT_028 | Hủy lệnh cắt đồng thời với tạo bàn cắt | IT_B7_057 | Đã sửa |
| DF_IT_029 | Tạo 2 lệnh cắt bù cho 1 đơn xin | IT_B7_062 | Đã sửa |
| DF_IT_030 | Hủy / xác nhận / từ chối phiếu BTP đồng thời đều thành công | IT_B7_109, IT_B7_125 | Đã sửa |
| DF_IT_031 | Sửa bàn cắt hạ dưới số đã bàn giao | IT_B7_091 | Đã sửa |
| DF_IT_032 | Phân công công đoạn đồng thời: 2×200 cùng một id | IT_B9_025 | Mở — chờ chốt (cố ý idempotent, khớp IT_B9_002) |
| DF_IT_033 | Xác nhận giao việc đồng thời: 2×200 | IT_B9_080 | Đã sửa |
| DF_IT_034 | work-allocations/daily thiếu workDate vẫn 200 | IT_B9_049 | Đã sửa |
| DF_IT_035 | finishedQty vượt hàng đã may | IT_B9_151 | Mở — chờ chốt (trần QC = hàng trên chuyền, DEV-KI-06-1) |
| DF_IT_036 | FG handoverable lộ số liệu tổ may khác (IDOR) | IT_B10_020 | Đã sửa |
| DF_IT_037 | Mở chuyến xe nhận cả driverName và driverEmployeeId | IT_B10_114 | Đã sửa |
| DF_IT_038 | Kết thúc chuyến xe đồng thời: 2×200 | IT_B10_137 | Đã sửa |
| DF_IT_039 | Đồng bộ nhân viên chấm công: chuỗi quá dài → 500 | IT_B11_020 | Đã sửa |
| DF_IT_040 | Đồng bộ chấm công nhận mã trùng | IT_B11_019 | Mở — chờ chốt (repository cố ý khử trùng mã RJ) |
| DF_IT_041 | Chấm bù reason 500 ký tự → 500 (DailyTimesheet.Note 300) | IT_B11_044 | Đã sửa (patch SQL 2026-12-08) |
| DF_IT_042 | Chấm bù checkOut trước checkIn | IT_B11_046 | Đã sửa |
| DF_IT_043 | Chấm bù đồng thời: lỗi trùng không đúng mã | IT_B11_050 | Đã sửa |
| DF_IT_044 | Báo suất ăn mealCount âm | IT_B11_091 | Đã sửa |
| DF_IT_045 | Thanh toán đơn: số tiền vượt cột → 500 | IT_B12_016 | Đã sửa |
| DF_IT_046 | Import bảng lương: số / chuỗi vượt cột → 500 | IT_B12_057, IT_B12_058 | Đã sửa |
| DF_IT_047 | Thanh toán thiếu paymentDate vẫn 200 | IT_B12_027 | Đã sửa |
| DF_IT_048 | Thanh toán đơn đồng thời ghi trùng | IT_B12_031 | Đã sửa |
| DF_IT_049 | Duyệt bảng lương đồng thời ghi 2 AuditLog | IT_B12_077 | Đã sửa |
| DF_IT_050 | Chốt giá trị đơn khi chưa giao xong | IT_B12_017 | Mở — chờ chốt (cần giá chốt trước giao để ghi tạm ứng) |
| DF_IT_051 | Sửa được phiếu kiểm kê đang chờ duyệt | IT_B8_124 | Mở — chờ chốt (code cố ý cho sửa khi chưa duyệt) |
| DF_IT_052 | Sửa phiếu lỗi quá hạn trả 403 (spec 409/400) | IT_B9_129 | Mở — chờ chốt (403 khớp IT_B9_099 đã đồng bộ) |

Ghi chú:
- IT_B9_129 (Nhóm A): triệu chứng "tổ trưởng sửa được" là do dữ liệu mồi đặt RecordedAt không khớp hạn sửa 24 giờ (đã sửa seed). App chặn đúng nhưng trả 403, giữ kỳ vọng 409/400.
- Lộ ra khi ca chạy tới được đoạn sau, hoặc ca trước đây Passed nhầm; giữ Failed, chờ chốt: IT_B7_070 (`SortDir=ASC` không có tác dụng, cùng loại IT_B3_022), IT_B8_124 (trước bị chặn vì thiếu lý do lệch), IT_B9_165 (trước khớp ":17" trùng với id; API trả số liệu chuyền, không trả số đã may).
- IT_B12_077: câu truy vấn của test đếm cả dòng AuditLog LOCK của kỳ; đã lọc đúng `Action = APPROVE` theo spec, giữ kỳ vọng 1 dòng.
- IT_B8 không có ca Nhóm A.
