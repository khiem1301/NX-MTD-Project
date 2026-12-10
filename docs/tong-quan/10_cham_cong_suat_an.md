# 10. Chấm công & suất ăn

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**Menu nhóm:** Chấm công & suất ăn  
**FE:** `attendance`, `meal` · **BE:** AttendanceModule · **Agent:** `agent/`

---

## Chấm công

| Chức năng | Mô tả | Vai trò |
|---|---|---|
| Agent Ronald Jack | Đọc `CheckInOut` + `NHANVIEN` → API | Máy xưởng |
| Bảng công | Xem / điều chỉnh; nhập Excel (nếu dùng) | Admin, Quản đốc, Kế toán |
| Công tổ | Theo tổ | TT/TP |
| Công của tôi | Cá nhân | Nhân viên |
| Đơn chấm công bù | Xin sửa công | TT/TP → Kế toán |

### Agent chạy thế nào

1. Lấy cursor (mốc ID + chu kỳ phút) từ API.
2. Sync snapshot nhân viên RJ.
3. Đọc lượt quẹt mới (`ID > mốc`), gửi theo lô (≤ 5000).
4. Chờ chu kỳ; trong lúc chờ poll ~10s — nếu web yêu cầu sync NV thì chạy ngay.

Cấu hình: `Agent__ApiBaseUrl`, `Agent__ApiKey`, `Agent__DbPath` — chi tiết `agent/README.md`.

**Máy xưởng tắt / mất mạng → không sync chấm công mới**; web vẫn dùng dữ liệu đã có.

---

## Suất ăn

| Chức năng | Mô tả | Vai trò |
|---|---|---|
| Xác nhận suất tổ | Trước 08:30; gợi ý từ chấm công | TT/TP |
| Suất của tôi | Đăng ký / bỏ tick trước giờ chốt | Nhân viên |
| Tổng hợp suất | Xem / khách ăn | Kế toán |
| Cài đặt suất ăn | Giá, tham số | Admin |

Job nền: nhắc 08:15, tự chốt 08:30. Sau chốt không sửa đăng ký suất (trigger DB).

---

## Liên kết

- [Nhân sự](09_nhan_su.md) · [Kiến trúc / deploy](01_kien_truc_vai_tro_luong.md)
