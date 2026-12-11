# 04 · Cắt

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Lập **lệnh cắt** (ước vải theo **khổ vải × khổ bìa**), cấp vải, **bàn cắt**, **bàn giao BTP**, **trả hàng** theo lệnh. Cắt bù từ phiếu lỗi may.

---

## Chi tiết màn hình

### Lệnh cắt · `/cutting/work-orders`

| Điểm | Chi tiết |
|---|---|
| Cột “Còn lên lệnh được” | Theo dõi phần còn có thể lên lệnh |
| Vượt số còn lên lệnh | **Cảnh báo**, vẫn lưu được |
| Ghép bìa | **Bỏ** bìa rộng hơn khổ vải; không còn bìa vừa → “Chưa tính được” + lý do |
| Bìa song song | k = ⌊khổ vải ÷ khổ bìa⌋ (≥ 2) → một lớp = k lần sản phẩm; mét ước giảm; ghi “× k bìa song song” |
| Cảnh báo hẹp | Khung “Vải không đủ rộng…” liệt kê bìa bị bỏ |

### Bàn cắt · `/cutting/lays` · TT/TP cắt

Nhập số lượng sau cắt theo màu×size + mét từng vải (cắt cả bộ: đủ mọi vải của màu).

### Bàn giao BTP · `/cutting/handovers`

### Trả hàng về kho

Tổ cắt: chọn lệnh cắt + NVL còn trả được; có thể thêm phế phẩm. Chi tiết [03 · Kho](03_kho.md).

---

## Checklist

- [ ] Khổ vải / bìa hợp lệ trước khi lập lệnh  
- [ ] Đã cấp vải / ghi bàn / bàn giao BTP  
- [ ] Trả thừa / phế phẩm nếu có  
