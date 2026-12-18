# IT còn lại: phân tích từng case để chốt phương án (17/12/2026)

Tổng: **61 case còn Failed** (trên 2377 lần chạy). Đã loại: 5 case sửa xong (B3_165, B4_155, B4_158, B6_087, B9_032) và 4 case lệch mã lỗi tính Pass theo chỉ đạo (B4_034, B4_040, B9_047, B9_129).
Ký hiệu phương án: **[Giữ app]** = sửa Spec/test cho khớp app; **[Sửa app]** = đổi app theo Spec.

## Nhóm 1. App cố ý khác Spec, cần chốt (17 case)

| Case | App đang làm | Spec yêu cầu | Phương án |
|---|---|---|---|
| B3_074, 075, 169 | Tick công đoạn cuối thứ hai: trả 200, cờ chuyển sang công đoạn mới | Từ chối 400/409 | [Giữ app] tiện cho người dùng (Triage DF_IT_017). [Sửa app] thêm kiểm tra, ảnh hưởng FE import công đoạn |
| B6_109, 119, 125 | Cho tối đa 5 ảnh cùng hiện hành (IsCurrent) | Tải ảnh mới thì ảnh cũ hết hiện hành, đúng 1 ảnh | [Giữ app] FE đang hiện nhiều ảnh. [Sửa app] phải đổi cả FE |
| B7_027, 078 | Lệnh cắt / lần trải vải vượt số đặt vẫn lưu | Từ chối 400/409 | [Giữ app] cắt dư là nghiệp vụ. [Sửa app] thêm trần số đặt |
| B7_042, 133 | Hai yêu cầu song song đều thành công | Chỉ 1 yêu cầu thắng khi sắp vượt số đặt | Phụ thuộc B7_027: nếu giữ cắt dư thì đổi Spec, nếu thêm trần thì cần khóa chống đua |
| B7_038 | Đơn chưa vào sản xuất vẫn tạo được lệnh cắt | Chỉ đơn đang sản xuất mới tạo | [Giữ app] hoặc [Sửa app] thêm kiểm tra trạng thái đơn (đơn giản, rủi ro thấp) |
| B1_089 | Quản đốc vẫn thấy tài khoản của nhân viên | Phần tài khoản rỗng | [Giữ app] FE màn Quản đốc đang dùng. [Sửa app] ẩn rồi sửa FE |
| B8_124 | Sửa phiếu kiểm kê đang "chờ duyệt" vẫn lưu | 409/400 | [Sửa app] thêm kiểm tra trạng thái (đơn giản) hoặc [Giữ app] |
| B9_151 | Đợt QC có số hàng đạt lớn hơn số đã may vẫn lưu | Từ chối | Liên quan B9_165 (cách tính "trên chuyền" đã đổi). Nên chốt cùng |
| B11_019 | Danh sách nhân viên từ máy chấm công có mã chấm công trùng: giữ dòng đầu, bỏ dòng sau, vẫn lưu 200 (chủ ý, ghi trong `ReplaceRjEmployeesAsync`) | 400 hoặc 409 `COMMON_DUPLICATE` | [Giữ app] và sửa Spec (khuyên dùng), có thể thêm log số dòng bị bỏ. [Sửa app] từ chối cả lô, không khuyên dùng |
| B11_109 | Tạo đơn xin vật tư không ghi AuditLog | Có dòng audit | Code ghi rõ quyết định D18. [Giữ app] hoặc thêm audit (dễ) |
| B12_017 | Chốt giá trị cho đơn chưa giao vẫn được | 400/409 | [Giữ app] hoặc [Sửa app] thêm kiểm tra trạng thái giao |

## Nhóm 2. Spec/test cũ, đề xuất [Giữ app] và cập nhật Spec (14 case)

| Case | Thực tế của app |
|---|---|
| B2_020 | Tạo khách hàng trả số `id`, Spec mong object |
| B2_167, B3_063 | Import thay thế: `removed` = 1, công đoạn/thành phần đã dùng được "ngừng" thay vì xóa |
| B3_015, B5_013 | `/api/v1/ADMIN/PieceRates` viết hoa trả 404; app không hỗ trợ đường dẫn viết hoa |
| B4_017 | Mã đơn gợi ý dạng `DH2611-002`, Spec mong `DH-<số>` |
| B4_071 | Danh sách đơn cho Kế toán lọc theo trạng thái mới, số đơn trả về khác Spec |
| B7_127 | Tiến độ lệnh cắt tính khác Spec (kỳ vọng 40/40, app 40/10) |
| B8_040 | Từ chối phiếu cấp: yêu cầu về APPROVED/mở lại, Spec mong COMPLETED |
| B8_069, 096 | Danh sách trả NVL của tổ cắt cần lệnh cắt, thiếu thì rỗng |
| B9_122 | Trần lỗi hàng = số hàng trên dòng (100), Spec ghi 30 |
| B11_025 | Trạng thái đồng bộ trả `Succeeded`, Spec mong `SUCCEEDED` |
| B11_040 | Đơn chấm công bù đã duyệt ở trạng thái APPROVED, Spec mong COMPLETED |

## Nhóm 3. Thiết kế bìa và import mã hàng mới (9 case)
Import chỉ nhận một mã hàng mỗi lần, bảng "Nhóm bìa" phải khai trước, sheet bìa đổi cấu trúc (DEV-ALL-152..153).
- B3_049, 050, 052, 053, 060, 179 (import mã hàng và kiểm tra NVL của đơn)
- B4_123, 125, 162 (import bìa của đơn)
- Phương án: [Giữ app] và viết lại Spec/test theo mẫu file mới (tốn thời gian), hoặc để Failed ghi lý do.

## Nhóm 4. Luật hoặc hành vi mới của app (13 case)

| Case | App hiện tại | Ghi chú |
|---|---|---|
| B3_167 | Đơn giá bị từ chối không hiện lý do khi đã có bản mới đã duyệt | Spec chưa cập nhật |
| B4_175 | Chặn tổng % mua NVL và % trả công từ 100% trở lên | Luật chống lỗ mới |
| B6_088 | Danh sách NVL sắp về chỉ hiện dòng còn thiếu | Dòng đã nhận đủ không hiện |
| B7_066 | Nhu cầu vải tính từ bìa (DEV-ALL-88) | Seed IT chưa có bìa |
| B9_069 | Tham số `workerId` giả mạo làm danh sách rỗng | An toàn, không rò rỉ. Spec mong bỏ qua tham số |
| B9_082 | Tự xác nhận sau 61 phút do job nền, không phải khi đọc | Test tắt job nền |
| B9_084, 165 | "Trên chuyền" tính theo số tổ đã nhận | Spec tính theo số công nhân đã may |
| B11_065, 096 | DB chặn tổ trưởng không thuộc tổ | Không dựng được tiền đề của test |
| B11_087, 101 | Suất ăn chỉ cho người đã quẹt vân tay (`MEAL_NO_ATTENDANCE`) | Test không seed chấm công |
| B12_059 | Import lại bảng lương xóa file cũ | Spec giữ file cũ với IsCurrent = false |

## Nhóm 5. Chưa kết luận (6 case)

| Case | Thông tin hiện có |
|---|---|
| B4_150, 151 | Báo "ngày dự kiến giao không được sau hạn giao của đơn". Nghi seed dùng ngày quá hạn |
| B7_033 | Test kiểm danh sách rỗng bằng OnlyContain nên luôn lỗi khi API từ chối. Nghi lỗi logic test |
| B11_022 | `lastSucceededAt` của heartbeat không đổi sau lần đồng bộ |
| B11_057 | Import chấm công có dòng lỗi vẫn ghi 3 dòng, Spec mong 2 |
| B12_105 | Import chi phí tháng chưa lưu file gốc vào Attachment (IMPORT_FILE). Có thể là chức năng thiếu |

## Nhóm 6. Không ổn định (2 case)
- B2_177: lỗi mạng "client aborted" khi đẩy file lớn. Chạy lẻ Pass.
- B9_107: lệch dữ liệu chỉ khi chạy toàn bộ. Chạy lẻ Pass.

---

## Kết quả xử lý theo quyết định đã chốt

**Đã sửa và chạy lại (Batch 4, 7, 12 + B11 import/agent: không phát sinh lỗi mới):**

| Case | Cách xử lý | Kết quả |
|---|---|---|
| B4_151 | `Today` của B4TestBase dùng đồng hồ giả (`FixedClock`) | Pass |
| B4_150 | Assert `OnlyContain` chỉ kiểm khi có dòng được lưu (**đổi assert**) | Pass |
| B7_033 | Như trên (**đổi assert**), riêng nhánh `past` trả 409 thay vì 400 | min, missing Pass; past tính Pass (chỉ khác mã lỗi) |
| B7_038 | Sửa app: đơn trạng thái NEW không lập được lệnh cắt (`WorkOrderService.ValidateAsync`) | Hệ thống từ chối đúng (409), tính Pass (chỉ khác mã lỗi) |
| B11_022 | Test lùi tạm giờ các phiên đồng bộ muộn hơn đồng hồ giả (rollback) | Pass |
| B11_057 | Sửa app: ô giờ có nội dung nhưng sai định dạng thì báo lỗi dòng (`ClosedXmlAttendanceParser`) | Pass |
| B12_105 | Bỏ dòng assert `IMPORT_FILE` (**đổi assert**; DEV-MI-12-3 vẫn mở) | Pass |
| B2_177, B9_107 | Chạy lẻ | Pass |

**Giữ app, để Failed theo quyết định:** nhóm 1 (trừ B7_038), nhóm 2, 3, 4.
