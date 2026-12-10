# Hướng dẫn nghiệp vụ & chức năng NX-MTD

> **Cập nhật: 2026-11-19** theo codebase `main` (gồm DEV-ALL-114…139: nhập Excel, thanh toán đơn hàng/mua hàng, bỏ nhóm NVL, xuất kho chọn xe, xác nhận giao việc hàng loạt, hồ sơ tự sửa…).  
> Code còn đổi — sửa chương trong `docs/huong-dan-nghiep-vu/` và dòng mục lục này.

Tài liệu dành cho người muốn **hiểu xưởng chạy thế nào trên phần mềm**: nghiệp vụ bằng lời thường, rồi chi tiết từng chức năng / màn hình.

---

## Đọc thế nào?

1. Đọc **[Câu chuyện đơn hàng](#câu-chuyện-một-đơn-hàng)**.  
2. Xem **[Thay đổi gần đây](#thay-đổi-gần-đây-cần-biết)** nếu đã biết bản cũ.  
3. Xem **[Ai làm gì?](#ai-làm-gì)** theo vai trò.  
4. Mở **từng chương** khi cần chi tiết màn hình.

Kỹ thuật: [`TONG_QUAN_HE_THONG.md`](TONG_QUAN_HE_THONG.md) · [`tong-quan/`](tong-quan/).  
Tra cứu menu: [`00 · Danh mục màn hình`](huong-dan-nghiep-vu/00_danh_muc_man_hinh.md).

---

## Câu chuyện một đơn hàng

1. **Admin** tạo **khách hàng** (SĐT/email không trùng với khách/NCC khác) và **mã hàng** — thường chọn **file Excel** (thành phần, định mức, nhóm bìa, bìa cắt…). **Quản đốc** có thể nhập định mức/bìa qua Excel từ đơn; **Kế toán** chủ yếu **xem** định mức.  
2. Tạo **đơn hàng** (có thể nhập ma trận màu×size từ Excel; màu gợi ý theo đúng mã hàng). Khai **NVL của đơn** (Excel hoặc tay) + **N ngày giao**.  
3. **Đơn mua** + NCC → đặt hàng (N ngày giao). **Kế toán** thanh toán **nhiều lần** (có “Thanh toán nốt”); Chốt không bù thì nhập **Tổng giá trị thực tế**.  
4. Hàng về → **NVL chờ nhận** → phiếu nhập. Thiếu → giao bù / chốt không bù.  
5. **Lệnh cắt** (ước vải theo khổ) → bàn cắt → bàn giao BTP.  
6. Chia tổ + KPI + duyệt đơn giá. Tổ may xin BTP → **giao việc ngày** → CN xác nhận (có thể **nhiều phiếu một lần**; quá 60 phút tự xác nhận) → sản lượng cuối ca.  
7. Phiếu lỗi / cắt bù; QC → bàn giao TP; trả hàng/phế phẩm về kho.  
8. **Phiếu xuất** → Thủ kho chọn **khách tự lấy** hoặc **xe công ty** (tạo luôn chuyến xe) → Kế toán xác nhận / sổ xe.  
9. **Kế toán** chốt **giá trị đơn hàng** và ghi **thanh toán đơn hàng** (nhiều lần, có thể âm khi đền hợp đồng).  
10. Song song: chấm công RJ, suất ăn, lương Excel, chi phí, hòa vốn. Mọi người tự sửa **ngày sinh / SĐT / mật khẩu** trong Hồ sơ của tôi.

---

## Thay đổi gần đây (cần biết)

| Chủ đề | Nay (2026-11-19) |
|---|---|
| Nhập Excel | Định mức+bìa, đơn hàng, NVL đơn, công đoạn (+ nhóm); file mẫu theo từng chức năng; popup sửa sheet trước khi lưu |
| Quyền định mức / công đoạn | KT **xem** định mức; QD nhập Excel định mức/bìa; Admin xem công đoạn + **duyệt đơn giá** |
| Thanh toán đơn hàng | Màn mới **Thanh toán đơn hàng** (KT): chốt giá trị + nhiều lần trả (âm/dương) |
| Thanh toán đơn mua | Nhiều lần (`PurchasePayment`); Chốt không bù → nhập **ActualAmount**; nút **Thanh toán nốt** |
| Danh mục NVL | Bỏ **nhóm (Category)**; chọn thẳng **Loại** FABRIC / TRIM / SCRAP |
| Định mức NVL | Xóa dòng chưa dùng = xóa hẳn; đã dùng = **ẩn (Status)** |
| Xuất kho | Chọn cách giao; xe công ty → chọn xe/tài xế/km → tạo chuyến |
| Xác nhận giao việc | CN xác nhận **hàng loạt** (tối đa 100) |
| Hồ sơ | Tự sửa ngày sinh, SĐT; đổi mật khẩu trong cùng hộp Sửa |
| Khách / NCC | Không trùng SĐT hoặc email (kể cả chéo hai bảng) |

*(Các thay đổi DEV-ALL-100…113 trước đó — lịch N ngày, khổ vải/bìa, trả hàng/phế phẩm, phiếu lỗi 24h… — vẫn giữ.)*

---

## Ai làm gì?

| Vai trò | Việc chính |
|---|---|
| **Admin** | Đơn hàng, mã hàng (+ Excel), khách/NCC, duyệt đơn giá/lương, hòa vốn, nhân sự |
| **Quản đốc** | Nhập định mức/bìa Excel, mua hàng, thiếu NVL, lệnh cắt, chia tổ, KPI, xuất hàng, sửa sau hạn |
| **Kế toán** | Xem định mức; thanh toán **đơn mua** + **đơn hàng**; chấm công; suất ăn; lương; doanh thu; xe |
| **Thủ kho** | Nhận/nhập/cấp/trả; xuất kho **chọn cách giao / xe** |
| **TT/TP cắt · may** | Như trước (cắt / may / trả hàng) |
| **QA/QC · Cơ điện · CN** | Như trước; CN xác nhận giao việc hàng loạt; mọi role tự sửa hồ sơ cơ bản |

---

## Mục lục chương

| Chương | Nội dung |
|---|---|
| [00 · Danh mục màn hình](huong-dan-nghiep-vu/00_danh_muc_man_hinh.md) | Menu → path → role |
| [01 · Đơn hàng & mã hàng](huong-dan-nghiep-vu/01_don_hang.md) | Excel, quyền, NVL đơn, lịch giao, khổ bìa |
| [02 · Mua hàng](huong-dan-nghiep-vu/02_mua_hang.md) | NCC, đơn mua, thanh toán nhiều lần |
| [03 · Kho](huong-dan-nghiep-vu/03_kho.md) | Loại NVL, chờ nhận, cấp, trả, tồn |
| [04 · Cắt](huong-dan-nghiep-vu/04_cat.md) | Lệnh cắt, ước vải, bàn cắt, BTP |
| [05 · May & QC](huong-dan-nghiep-vu/05_may_qc.md) | Chia tổ, giao việc hàng loạt, SL, lỗi, QC |
| [06 · Giao hàng](huong-dan-nghiep-vu/06_giao_hang.md) | Xuất kho + cách giao/xe, sổ xe |
| [07 · Đơn từ](huong-dan-nghiep-vu/07_don_tu.md) | Xin NVL/BTP, duyệt, nhận phiếu |
| [08 · Nhân sự](huong-dan-nghiep-vu/08_nhan_su.md) | NV, tổ, bậc thợ |
| [09 · Chấm công & suất ăn](huong-dan-nghiep-vu/09_cham_cong_suat_an.md) | RJ, công, suất ăn |
| [10 · Lương & tài chính](huong-dan-nghiep-vu/10_luong_tai_chinh.md) | Lương, **thanh toán đơn hàng**, chi phí, hòa vốn |
| [11 · Của tôi & hệ thống](huong-dan-nghiep-vu/11_cua_toi_he_thong.md) | Hồ sơ tự sửa, thông báo, audit |

---

## Ghi chú bảo trì

1. Sửa chương khi đổi menu / quy tắc.  
2. Phân hệ mới → file mới + mục lục.  
3. Đầu chương: `Cập nhật: yyyy-mm-dd`.  
4. Chi tiết lệch thiết kế: [`CODE_DEVIATIONS.md`](CODE_DEVIATIONS.md).
