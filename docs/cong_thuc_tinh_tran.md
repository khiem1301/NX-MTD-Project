# Hệ thống Công thức Tính Trần Ngân sách Đơn hàng Xưởng May

Tài liệu này tổng hợp phương pháp bóc tách và kiểm soát trần chi phí từng phần cho xưởng may khi nhận đơn hàng từ công ty mẹ dưới hai hình thức: **Gia công thuần (CMT - Công ty mẹ cấp nguyên vật liệu)** và **Trọn gói (FOB - Xưởng tự mua nguyên vật liệu)**.

---

## 1. Bảng Ký hiệu Biến số

| Biến số | Ý nghĩa | Ghi chú thực tế |
| :--- | :--- | :--- |
| $Q$ | Số lượng sản phẩm của đơn hàng | Tính theo số lượng đặt hàng ban đầu (đơn giá chưa VAT) |
| $T$ | Tổng giá trị đơn hàng nhận từ công ty mẹ | $T = Q \times P_{GC}$ (đơn CMT) hoặc $T = Q \times P_{TG}$ (đơn FOB) |
| $P_{GC}$ | Đơn giá gia công thuần / 1 sản phẩm | Mức giá công ty mẹ trả nếu họ cấp đủ nguyên vật liệu (NVL) |
| $P_{TG}$ | Đơn giá trọn gói / 1 sản phẩm | Mức giá công ty mẹ trả nếu xưởng tự mua NVL |
| $P_{BOM}$ | Chi phí mua NVL chuẩn / 1 sản phẩm | Lấy từ Bảng định mức vật tư (BOM), đã gồm hao hụt cho phép |
| $k_{CN}$ | Tỷ lệ khoán tiền công nhân gốc | Tính trên Quỹ gia công thuần (ví dụ: $20\%$) |
| $m_{NVL}$ | Tỷ lệ dự phòng hao hụt & biến động giá NVL | Thường giữ lại từ $5\% - 10\%$ để bù hao hụt cắt vải |
| $\alpha$ | Tỷ trọng phần gia công trong đơn giá trọn gói | $\alpha = P_{GC} / P_{TG}$ |
| $\beta$ | Tỷ trọng phần NVL chuẩn theo dòng hàng | Dùng ước tính nhanh khi chưa có $P_{GC}$ và $P_{BOM}$ |
| $T_{GC}$ | Quỹ gia công thuần của cả đơn hàng | Phần doanh thu chỉ tính riêng công cắt, may, hoàn thiện |
| $T_{NVL}$ | Quỹ vật tư thu về của cả đơn hàng | Phần doanh thu chênh lệch dùng để chi trả NVL |
| $C_{CN}$ | **Trần tiền trả cho công nhân** | Ngân sách tối đa chi cho lương sản phẩm trực tiếp |
| $C_{NVL}$ | **Trần tiền mua nguyên vật liệu** | Ngân sách tối đa cấp cho bộ phận thu mua (Purchasing) |
| $R_{CN}$ | **Trần tỷ lệ tiền công** (% trên tổng đơn) | Dùng quy đổi tỷ lệ trần khi nhận đơn trọn gói |
| $R_{NVL}$ | **Trần tỷ lệ NVL** (% trên tổng đơn) | Dùng quy đổi tỷ lệ trần khi nhận đơn trọn gói |
| $L$ | Quỹ vận hành xưởng & Lợi nhuận còn lại | Ngân sách cho điện nước, khấu hao, quản lý và lãi ròng |

---

## 2. Trường hợp 1: Công ty mẹ cấp Nguyên vật liệu (Đơn hàng CMT)

### 2.1. Công thức theo biến số
*   **Xác định quỹ gốc:**
    $$T = Q \times P_{GC}$$
    $$T_{GC} = T \quad ; \quad T_{NVL} = 0$$
*   **Trần tiền công nhân:**
    $$C_{CN} = T_{GC} \times k_{CN}$$
*   **Trần tiền mua NVL:**
    $$C_{NVL} = 0 \quad \text{(hoặc trích dự phòng phụ liệu lặt vặt: } C_{NVL} = T_{GC} \times 1\% \text{ đến } 2\%\text{)}$$
*   **Quỹ vận hành & Lợi nhuận:**
    $$L = T - C_{CN} - C_{NVL}$$

### 2.2. Mô tả bằng lời
1. **Xác định quỹ gốc:** Toàn bộ tổng giá trị đơn hàng nhận từ công ty mẹ chính là quỹ gia công thuần; tiền vật tư thu về bằng không.
2. **Tính trần tiền công nhân:** Lấy quỹ gia công thuần nhân với tỷ lệ khoán công nhân gốc (ví dụ $20\%$).
3. **Tính trần tiền mua vật tư:** Bằng $0$ đồng vì công ty mẹ đã cấp đủ vải và phụ liệu. Trong thực tế vận hành, xưởng có thể trích sẵn $1\% - 2\%$ từ quỹ gia công thuần làm quỹ dự phòng mua chỉ may, kim, dầu máy hoặc bao bì nếu công ty mẹ cấp thiếu.
4. **Tính quỹ vận hành và lợi nhuận:** Lấy tổng giá trị đơn hàng trừ đi trần tiền công nhân (và quỹ dự phòng vật tư phụ nếu có).

---

## 3. Trường hợp 2: Xưởng tự mua Nguyên vật liệu (Đơn hàng Trọn gói / FOB)

Khi công ty mẹ chỉ báo một mức **đơn giá trọn gói ($P_{TG}$)** cho 1 sản phẩm, xưởng áp dụng một trong hai phương pháp dưới đây tùy theo dữ liệu sẵn có:

### Phương pháp A: Quy đổi từ Đơn giá Gia công chuẩn nội bộ ($P_{GC}$)
*(Áp dụng khi xưởng đã có đơn giá công may chuẩn của mã hàng tương tự hoặc từ dữ liệu lịch sử sản xuất).*

#### 1. Công thức theo biến số
*   **Tính các tỷ lệ trần trên tổng đơn hàng:**
    $$\alpha = \frac{P_{GC}}{P_{TG}}$$
    $$R_{CN} = \alpha \times k_{CN} = \frac{P_{GC}}{P_{TG}} \times k_{CN}$$
    $$R_{NVL} = (1 - \alpha) \times (1 - m_{NVL}) = \left(1 - \frac{P_{GC}}{P_{TG}}\right) \times (1 - m_{NVL})$$
*   **Tính số tiền trần từng phần:**
    $$T = Q \times P_{TG}$$
    $$C_{CN} = T \times R_{CN} \quad \text{(tương đương } Q \times P_{GC} \times k_{CN}\text{)}$$
    $$C_{NVL} = T \times R_{NVL} \quad \text{(tương đương } Q \times (P_{TG} - P_{GC}) \times (1 - m_{NVL})\text{)}$$
    $$L = T - C_{CN} - C_{NVL}$$

#### 2. Mô tả bằng lời
1. **Tìm tỷ trọng gia công:** Lấy đơn giá gia công thuần chuẩn của xưởng chia cho đơn giá trọn gói mà công ty mẹ trả để biết phần công may chiếm bao nhiêu phần trăm trong 1 sản phẩm. Phần phần trăm còn lại chính là tỷ trọng của nguyên vật liệu.
2. **Quy đổi trần tỷ lệ tiền công:** Lấy tỷ trọng gia công vừa tìm được nhân với tỷ lệ khoán công nhân gốc (ví dụ $20\%$). Bước này giúp thu nhỏ tỷ lệ tiền công tương ứng với khối lượng đường may thực tế, tránh việc lương công nhân bị đội lên theo giá vải.
3. **Tính trần tỷ lệ nguyên vật liệu:** Lấy tỷ trọng phần vật tư còn lại trừ đi tỷ lệ dự phòng hao hụt (ví dụ giữ lại $5\%$, tức nhân với $95\%$) để ra tỷ lệ phần trăm tối đa được phép chi cho bộ phận thu mua.
4. **Quy ra tiền trần:** Lấy tổng giá trị đơn hàng nhân lần lượt với trần tỷ lệ tiền công và trần tỷ lệ nguyên vật liệu để khóa ngân sách từng bộ phận.

---

### Phương pháp B: Tính ngược từ Bảng định mức vật tư (BOM)
*(Áp dụng khi đã may mẫu thử, phòng kỹ thuật lập được bảng định mức tiêu hao vật tư chi tiết và thu mua đã lấy báo giá vải thực tế).*

#### 1. Công thức theo biến số
*   **Tính số tiền trần từng phần trước:**
    $$T = Q \times P_{TG}$$
    $$C_{NVL} = Q \times P_{BOM}$$
    $$T_{GC} = T - C_{NVL}$$
    $$C_{CN} = T_{GC} \times k_{CN}$$
    $$L = T - C_{CN} - C_{NVL}$$
*   **Quy đổi ngược ra tỷ lệ trần trên tổng đơn hàng:**
    $$R_{NVL} = \frac{P_{BOM}}{P_{TG}}$$
    $$R_{CN} = (1 - R_{NVL}) \times k_{CN}$$

*(Ghi chú: Ở giai đoạn mới nhận báo giá sơ bộ chưa có bảng BOM chi tiết, có thể thay thế $R_{NVL}$ bằng tỷ trọng vật tư ước tính theo dòng hàng: $R_{NVL} = \beta \times (1 - m_{NVL})$).*

#### 2. Mô tả bằng lời
1. **Khóa trần tiền mua vật tư từ thực tế:** Nhân số lượng sản phẩm với tổng chi phí mua vải, phụ liệu cho 1 sản phẩm (lấy từ bảng BOM đã bao gồm hao hụt). Con số này là trần cứng giao cho bộ phận thu mua.
2. **Xác định quỹ gia công thuần còn lại:** Lấy tổng giá trị đơn hàng trừ đi trần tiền mua vật tư vừa tính được. Nếu phần còn lại này thấp hơn giá công may chuẩn của xưởng, đơn hàng đang bị báo giá lỗ và cần đàm phán lại với công ty mẹ.
3. **Tính trần tiền công nhân:** Lấy quỹ gia công thuần còn lại nhân với tỷ lệ khoán công nhân gốc (ví dụ $20\%$).
4. **Quy đổi tỷ lệ phần trăm (nếu cần theo dõi trên báo cáo):** Lấy chi phí BOM 1 sản phẩm chia cho đơn giá trọn gói để ra trần tỷ lệ nguyên vật liệu; lấy phần trăm còn lại nhân với tỷ lệ khoán gốc để ra trần tỷ lệ tiền công.

---

## 4. Bảng Ví dụ Đối chiếu Số liệu Thực tế

**Giả định thông số đơn hàng:**
*   Số lượng đặt hàng ($Q$): **$1.000\text{ áo}$**
*   Tỷ lệ khoán công nhân gốc ($k_{CN}$): **$20\%$** trên quỹ gia công thuần
*   Tỷ lệ dự phòng hao hụt NVL ($m_{NVL}$): **$5\%$**
*   Đơn giá gia công thuần ($P_{GC}$): **$50.000\text{ đ/áo}$**
*   Đơn giá trọn gói ($P_{TG}$): **$110.000\text{ đ/áo}$**
*   Chi phí định mức vật tư thực tế theo BOM ($P_{BOM}$): **$56.000\text{ đ/áo}$**

| Chỉ tiêu phân bổ | TH1: Công ty mẹ cấp NVL (CMT) | TH2 - Cách A: Quy đổi từ Giá công chuẩn ($P_{GC}$) | TH2 - Cách B: Tính ngược từ Bảng định mức (BOM) |
| :--- | :--- | :--- | :--- |
| **Tổng giá trị đơn hàng ($T$)** | $50.000.000\text{ đ}$ | $110.000.000\text{ đ}$ | $110.000.000\text{ đ}$ |
| **Quỹ gia công thuần ($T_{GC}$)** | $50.000.000\text{ đ}$ | $50.000.000\text{ đ}$ | $54.000.000\text{ đ}$ |
| **Trần tỷ lệ tiền công ($R_{CN}$)** | **$20,00\%$** | **$9,09\%$** | **$9,82\%$** |
| **Trần tiền công nhân ($C_{CN}$)** | **$10.000.000\text{ đ}$** | **$10.000.000\text{ đ}$** | **$10.800.000\text{ đ}$** |
| **Trần tỷ lệ NVL ($R_{NVL}$)** | **$0,00\%$** | **$51,82\%$** | **$50,91\%$** |
| **Trần tiền mua NVL ($C_{NVL}$)** | **$0\text{ đ}$** | **$57.000.000\text{ đ}$** | **$56.000.000\text{ đ}$** |
| **Quỹ vận hành & Lợi nhuận ($L$)** | **$40.000.000\text{ đ}$** | **$43.000.000\text{ đ}$** | **$43.200.000\text{ đ}$** |

---

## 5. Quy tắc Phối hợp Vận hành trong Xưởng

1. **Giai đoạn nhận báo giá & Lập kế hoạch:** Sử dụng **Phương pháp A (Quy đổi từ giá công chuẩn)** để chia ngân sách dự kiến ngay lập tức khi công ty mẹ gửi đơn giá trọn gói.
2. **Giai đoạn may mẫu & Duyệt mua vật tư:** Chuyển sang **Phương pháp B (Tính ngược từ BOM)** sau khi phòng kỹ thuật chốt định mức vải, phụ liệu để làm **trần cứng** kiểm soát xuất tiền thu mua.
3. **Ngưỡng cảnh báo kiểm soát:** Thiết lập cảnh báo vàng (trần mềm) ở mức **$85\% - 90\%$** của $C_{CN}$ và $C_{NVL}$ để quản đốc chuyền may và bộ phận thu mua kịp thời điều chỉnh trước khi chạm trần cứng **$100\%$**.