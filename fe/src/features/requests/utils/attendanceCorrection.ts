/**
 * Nội dung đơn Chấm công bù (DEV-ALL-249). Bảng Request không có cột nhân viên nên mã nhân viên, giờ vào / ra chung và ghi chú
 * được ghi thành các dòng có nhãn trong `content`; Kế toán mở đơn thì BE đọc lại để điền sẵn form chấm hộ.
 * Khớp AttendanceCorrectionContent ở BE — đổi nhãn phải đổi cả hai.
 *
 *   Nhân viên: CN001, CN002
 *   Giờ vào: 07:30
 *   Giờ ra: 16:30
 *   Ghi chú: Quên quẹt thẻ
 */
export const CORRECTION_LABEL = {
  employees: 'Nhân viên:',
  checkIn: 'Giờ vào:',
  checkOut: 'Giờ ra:',
  note: 'Ghi chú:',
} as const;

/** Số nhân viên tối đa một đơn, khớp AttendanceCorrectionContent.MaxEmployees ở BE. */
export const CORRECTION_MAX_EMPLOYEES = 100;

const TIME_PATTERN = /^([01]\d|2[0-3]):[0-5]\d$/;

export type CorrectionContent = {
  employeeCodes: string[];
  checkIn: string | null;
  checkOut: string | null;
  note: string;
};

export const buildCorrectionContent = (c: CorrectionContent): string =>
  [
    `${CORRECTION_LABEL.employees} ${c.employeeCodes.join(', ')}`,
    c.checkIn && `${CORRECTION_LABEL.checkIn} ${c.checkIn}`,
    c.checkOut && `${CORRECTION_LABEL.checkOut} ${c.checkOut}`,
    c.note.trim() && `${CORRECTION_LABEL.note} ${c.note.trim()}`,
  ]
    .filter(Boolean)
    .join('\n');

const valueOf = (line: string, label: string): string | null =>
  line.toLowerCase().startsWith(label.toLowerCase()) ? line.slice(label.length).trim() : null;

/** Đọc lại nội dung đơn; null khi không có dòng "Nhân viên:" (đơn viết tay kiểu cũ). */
export const parseCorrectionContent = (content: string | null | undefined): CorrectionContent | null => {
  if (!content?.trim()) return null;
  const lines = content.replace(/\r\n/g, '\n').split('\n');
  let codes: string[] | null = null;
  let checkIn: string | null = null;
  let checkOut: string | null = null;
  let note = '';

  for (const [i, raw] of lines.entries()) {
    const line = raw.trim();
    const employees = valueOf(line, CORRECTION_LABEL.employees);
    const inTime = valueOf(line, CORRECTION_LABEL.checkIn);
    const outTime = valueOf(line, CORRECTION_LABEL.checkOut);
    const noteText = valueOf(line, CORRECTION_LABEL.note);
    if (employees !== null) {
      const seen = new Set<string>();
      codes = employees
        .split(/[,; ]+/)
        .map((c) => c.trim())
        .filter((c) => c && !seen.has(c.toUpperCase()) && seen.add(c.toUpperCase()));
    } else if (inTime !== null) checkIn = TIME_PATTERN.test(inTime) ? inTime : null;
    else if (outTime !== null) checkOut = TIME_PATTERN.test(outTime) ? outTime : null;
    else if (noteText !== null) {
      // Ghi chú là phần cuối, có thể nhiều dòng.
      note = [noteText, ...lines.slice(i + 1)].join('\n').trim();
      break;
    }
  }
  return codes === null ? null : { employeeCodes: codes, checkIn, checkOut, note };
};
