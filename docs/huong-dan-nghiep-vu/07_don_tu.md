# 07 · Đơn từ

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Yêu cầu nội bộ qua đơn từ. **Mọi đơn tạo tay đều cần duyệt** (kể cả Xin NVL / Xin BTP). Xin NVL/BTP chỉ **Hoàn thành** khi tổ **nhận phiếu cấp** (không phải lúc kho lập phiếu).

---

## Màn hình

| Menu | Path | Role |
|---|---|---|
| Đơn từ của tôi | `/requests` | hầu hết role |
| Đơn cần xử lý | `/requests/inbox` | Admin, QD, KT, Thủ kho, TT, TP |

---

## Xin NVL / Xin BTP (điểm mới)

| Quy tắc | Chi tiết |
|---|---|
| Xin BTP | Chọn **đơn hàng** + dòng **mã–màu–size** (không gõ tên tự do) |
| Xin NVL tổ may | Bắt buộc chọn đơn hàng; chỉ NVL đã khai trong **NVL của đơn** |
| Trần số | Không vượt **khả dụng kho** (cột Khả dụng trên form); BE chặn |
| Sau duyệt | Thủ kho lập phiếu cấp → tổ nhận → đơn **Hoàn thành** |
| Tổ từ chối phiếu | Đơn vẫn **Đã duyệt** → kho cấp lại |
| Đang chờ nhận | Không lập thêm phiếu cấp theo cùng đơn xin |
| Trạng thái khác | **Không hoàn thành** (`NOT_COMPLETED`): đã duyệt nhưng xử lý không làm được (bắt buộc lý do) |

---

## Loại đơn thường gặp

| Loại | Tạo / xử lý (điển hình) |
|---|---|
| Xin NVL / Xin BTP | Tổ → duyệt → Thủ kho cấp → tổ nhận |
| Cắt bù | TT may → Quản đốc |
| Chấm công bù | TT/TP → Kế toán → chấm hộ |
| Thiếu hàng khi nhập | Hệ thống → Quản đốc (giao bù / chốt) |
| Máy / linh kiện / vật tư | Cơ điện → Admin / Kế toán |
| Khác | Mọi user → handler theo form |

Chi tiết policy: `RequestTypePolicies` ở BE.

---

## Checklist

- [ ] Đúng loại + đủ duyệt  
- [ ] Xin NVL/BTP không vượt khả dụng  
- [ ] Tổ đã nhận phiếu trước khi coi đơn xong  
