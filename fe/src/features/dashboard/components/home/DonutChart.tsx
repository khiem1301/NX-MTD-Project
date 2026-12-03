import { Cell, Pie, PieChart, Tooltip } from 'recharts';
import { PIE_COLOR, type PieSlice } from '../../utils/orderPie';

const DONUT_SIZE = 96;
const INNER_RADIUS = 30;
const OUTER_RADIUS = 46;
const TOOLTIP_Z_INDEX = 10;

type DonutChartProps = {
  /** Tên đọc cho trình đọc màn hình. */
  label: string;
  slices: PieSlice[];
  names: Record<PieSlice['stage'], string>;
};

/** Biểu đồ vòng tiến độ: rê chuột vào một phần để xem số lượng và phần trăm. */
export function DonutChart({ label, slices, names }: DonutChartProps) {
  const filled = slices.filter((s) => s.qty > 0);
  // Chưa có số lượng thì vẽ một vòng xám trơn.
  const data = filled.length > 0 ? filled : [{ stage: 'rest' as const, qty: 1, percent: 0 }];
  return (
    <div aria-label={label} style={{ flex: 'none' }}>
      <PieChart width={DONUT_SIZE} height={DONUT_SIZE}>
        <Pie
          data={data}
          dataKey="qty"
          nameKey="stage"
          innerRadius={INNER_RADIUS}
          outerRadius={OUTER_RADIUS}
          startAngle={90}
          endAngle={-270}
          stroke="#fff"
          strokeWidth={2}
        >
          {data.map((s) => (
            <Cell key={s.stage} fill={PIE_COLOR[s.stage]} />
          ))}
        </Pie>
        {filled.length > 0 && (
          <Tooltip
            allowEscapeViewBox={{ x: true, y: true }}
            // Mặc định chữ lấy màu của phần đang trỏ, phần xám nhạt sẽ không đọc được.
            itemStyle={{ color: '#0f172a' }}
            contentStyle={{ borderRadius: 8, border: '1px solid #e8ebf2', padding: '6px 10px' }}
            wrapperStyle={{ zIndex: TOOLTIP_Z_INDEX, whiteSpace: 'nowrap', fontSize: 12 }}
            formatter={(value, name) => {
              const stage = name as PieSlice['stage'];
              const percent = filled.find((s) => s.stage === stage)?.percent ?? 0;
              return [`${Number(value).toLocaleString('vi-VN')} (${percent}%)`, names[stage]];
            }}
          />
        )}
      </PieChart>
    </div>
  );
}
