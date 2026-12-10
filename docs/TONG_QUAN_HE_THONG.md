# NX-MTD — Tổng quan hệ thống theo nghiệp vụ

> Cập nhật mục lục / phân hệ: **2026-11-19** (khớp DEV-ALL-114…139 trên `main`: Excel, thanh toán đơn hàng/mua, xuất kho+xe, NVL không Category…).

Tài liệu mục lục kỹ thuật theo phân hệ. Chi tiết nằm trong [`docs/tong-quan/`](tong-quan/).

**Muốn đọc nghiệp vụ dễ hiểu + chi tiết từng màn hình** → bắt đầu từ  
[`HUONG_DAN_NGHIEP_VU.md`](HUONG_DAN_NGHIEP_VU.md) (`docs/huong-dan-nghiep-vu/`) — có mục **Thay đổi gần đây**.

Nguồn: code `fe/`, `be/`, `agent/`, `SQL/` và các tài liệu trong `docs/`. Lệch thiết kế: [`CODE_DEVIATIONS.md`](CODE_DEVIATIONS.md).

---

## Phân hệ

| # | Phân hệ | File |
|---|---|---|
| 1 | Kiến trúc, vai trò & luồng sản xuất | [01_kien_truc_vai_tro_luong.md](tong-quan/01_kien_truc_vai_tro_luong.md) |
| 2 | Đơn hàng & mã hàng | [02_don_hang_ma_hang.md](tong-quan/02_don_hang_ma_hang.md) |
| 3 | Mua hàng | [03_mua_hang.md](tong-quan/03_mua_hang.md) |
| 4 | Kho NVL / BTP / TP | [04_kho.md](tong-quan/04_kho.md) |
| 5 | Cắt | [05_cat.md](tong-quan/05_cat.md) |
| 6 | May & QC | [06_may_qc.md](tong-quan/06_may_qc.md) |
| 7 | Giao hàng & vận chuyển | [07_giao_hang.md](tong-quan/07_giao_hang.md) |
| 8 | Đơn từ | [08_don_tu.md](tong-quan/08_don_tu.md) |
| 9 | Nhân sự | [09_nhan_su.md](tong-quan/09_nhan_su.md) |
| 10 | Chấm công & suất ăn | [10_cham_cong_suat_an.md](tong-quan/10_cham_cong_suat_an.md) |
| 11 | Lương & tài chính | [11_luong_tai_chinh.md](tong-quan/11_luong_tai_chinh.md) |
| 12 | Hệ thống dùng chung & module kỹ thuật | [12_he_thong_module.md](tong-quan/12_he_thong_module.md) |

---

## Swimlane nhanh

```
Đơn hàng + định mức
  → Nhập NVL (khách / mua)
  → Cắt → BTP
  → May (chia tổ, KPI, sản lượng, lỗi)
  → QC → TP
  → Xuất hàng
```

Chi tiết các bước: [01_kien_truc_vai_tro_luong.md](tong-quan/01_kien_truc_vai_tro_luong.md).

---

## Tài liệu gốc khác

| File | Nội dung |
|---|---|
| [DEMO_SCRIPT.md](DEMO_SCRIPT.md) | Demo end-to-end |
| [NX-MTD_Database_Mo_ta.md](NX-MTD_Database_Mo_ta.md) | Mô tả schema |
| [CODE_DEVIATIONS.md](CODE_DEVIATIONS.md) | Lệch tài liệu (DEV-*) |
| [../agent/README.md](../agent/README.md) | Agent Ronald Jack |

---

*Khi thêm nghiệp vụ mới: cập nhật file phân hệ tương ứng và dòng trong bảng mục lục này.*
