# 8. Đơn từ

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**Menu nhóm:** Đơn từ (của tôi + hộp thư xử lý)  
**FE:** `requests` · **BE:** RequestModule (+ handlers Warehouse/Production)  
**Policy:** `RequestTypePolicies.cs`  
**Cập nhật:** 2026-11-17

---

## Loại đơn từ

| Loại | Người tạo | Người xử lý | Cần duyệt |
|---|---|---|---|
| Linh kiện | Cơ điện | Admin | Có |
| Máy mới | Cơ điện | Admin | Có |
| Vật tư máy | Cơ điện | Kế toán | Có |
| Chấm công bù | TT/TP Cắt\|May | Kế toán | Có |
| Bổ sung NVL | TT/TP, Thủ kho | Quản đốc | Có |
| NVL lỗi | TT/TP cắt | Quản đốc | Có |
| Cắt bù | TT/TP may | Quản đốc | Có |
| Thiếu hàng khi nhập | **Hệ thống** | Quản đốc | Không |
| Xin NVL | TT/TP Cắt\|May | Thủ kho | Có |
| Xin BTP | TT/TP may | Thủ kho | Có |
| Mua NVL | **Hệ thống** | Quản đốc | Không |
| Khác | Mọi người | Chọn khi tạo | Có |

---

## Trạng thái

- Chờ duyệt → Đã duyệt → Hoàn thành  
- hoặc Chờ xử lý → Hoàn thành (một số loại hệ thống)  
- Từ chối / Hủy  
- **Không hoàn thành** (`NOT_COMPLETED`): đã duyệt nhưng xử lý không làm được (bắt buộc lý do)

Mọi đơn **tạo tay** đều cần duyệt.

### Xin NVL / Xin BTP (DEV-ALL-109, 110)

- Form: chọn đơn / dòng hàng; cột **Khả dụng**; không vượt tồn.
- **Hoàn thành** khi tổ **nhận** phiếu cấp (không phải lúc kho lập phiếu).
- Tổ từ chối phiếu → đơn vẫn Đã duyệt; đang chờ nhận → không lập thêm phiếu theo đơn đó.

---

## Liên kết

- [Kho](04_kho.md) · [Cắt](05_cat.md) · [May](06_may_qc.md) · Handbook: [07_don_tu.md](../huong-dan-nghiep-vu/07_don_tu.md)
