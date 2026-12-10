# 09 · Chấm công & suất ăn

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

**Chấm công:** Máy **Ronald Jack Pro** → **Agent** trên PC nhà máy → server. Xem/chỉnh trên **Chấm công** / **Chấm công tổ** / **Ngày công của tôi**.

**Suất ăn:** Tổ tick suất; cá nhân xem/bỏ tick; Kế toán xem **Suất ăn hôm nay**; Admin cấu hình **Giờ chốt suất ăn**.

> Tắt PC xưởng / mất mạng → agent không sync công mới cho đến khi chạy lại.

---

## Chi tiết màn hình — Chấm công

### Chấm công

| Menu | Path | Role |
|---|---|---|
| Chấm công | `/attendance` | Admin, Quản đốc, Kế toán |

Dữ liệu từ máy RJ; có thể chấm hộ, gán mã, nhập Excel dự phòng (theo UI).

### Chấm công tổ

| Menu | Path | Role |
|---|---|---|
| Chấm công tổ | `/team/attendance` | TT, TP |

### Ngày công của tôi

| Menu | Path | Role |
|---|---|---|
| Ngày công của tôi | `/my/attendance` | QD, KT, Thủ kho, TT, TP, QA, Cơ điện, CN |

Admin (Giám đốc) **không** có trang này — không chấm công theo ngày.

---

## Chi tiết màn hình — Suất ăn

### Suất ăn của tổ

| Menu | Path | Role |
|---|---|---|
| Suất ăn của tổ | `/team/meals` | TT, TP |

TT/TP tick suất cả tổ (kể cả suất của mình trên màn này).

### Suất ăn của tôi

| Menu | Path | Role |
|---|---|---|
| Suất ăn của tôi | `/my/meals` | QD, KT, Thủ kho, QA, Cơ điện, CN |

Bỏ tick nếu hôm nay không ăn. Chỉ hiện khi đã quẹt vân tay (theo subtitle UI).

### Suất ăn hôm nay

| Menu | Path | Role |
|---|---|---|
| Suất ăn hôm nay | `/meals/summary` | Kế toán |

Nhập suất khách, tổng hợp theo tổ, đơn giá suất ăn.

### Giờ chốt suất ăn

| Menu | Path | Role |
|---|---|---|
| Giờ chốt suất ăn | `/admin/meal-settings` | Admin |

---

## Checklist

- [ ] Agent RJ đang chạy khi cần sync  
- [ ] Mã chấm công khớp  
- [ ] Công kỳ đã đối soát trước lương  
- [ ] Suất ăn đã chốt đúng giờ  
