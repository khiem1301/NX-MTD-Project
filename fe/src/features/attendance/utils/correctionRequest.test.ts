import type { CorrectionEmployee, CorrectionRequest } from '../types';
import { summarizeCorrectionRequest } from './correctionRequest';

const employee = (id: number, patch: Partial<CorrectionEmployee> = {}): CorrectionEmployee => ({
  employeeId: id,
  employeeCode: `CN00${id}`,
  fullName: `Nhân viên ${id}`,
  teamCode: 'MAY1',
  isActive: true,
  alreadyAdjusted: false,
  ...patch,
});

const request = (employees: CorrectionEmployee[], unknownCodes: string[] = []): CorrectionRequest => ({
  requestId: 11,
  requestCode: 'YC261219-001',
  status: 'Approved',
  title: null,
  workDate: '2026-12-18',
  checkIn: '07:30',
  checkOut: '16:30',
  note: null,
  employees,
  unknownCodes,
});

describe('summarizeCorrectionRequest', () => {
  it('người còn làm việc và chưa chấm bù thì đưa vào danh sách chấm, giữ thứ tự trong đơn', () => {
    const { usable, skipped } = summarizeCorrectionRequest(request([employee(2), employee(1)]));

    expect(usable.map((u) => u.employeeId)).toEqual([2, 1]);
    expect(usable[0]?.label).toBe('CN002 - Nhân viên 2');
    expect(skipped).toEqual([]);
  });

  it('người đã nghỉ, đã có chấm bù, mã không còn nhân viên thì bỏ ra và nêu lý do', () => {
    const { usable, skipped } = summarizeCorrectionRequest(
      request(
        [employee(1), employee(2, { isActive: false }), employee(3, { alreadyAdjusted: true })],
        ['CN404'],
      ),
    );

    expect(usable.map((u) => u.employeeId)).toEqual([1]);
    expect(skipped).toEqual([
      'CN002 - Nhân viên 2 (đã nghỉ việc)',
      'CN003 - Nhân viên 3 (đã có chấm bù ngày này)',
      'CN404 (không tìm thấy nhân viên)',
    ]);
  });
});
