import {
  buildCorrectionContent,
  parseCorrectionContent,
  type CorrectionContent,
} from './attendanceCorrection';

const sample: CorrectionContent = {
  employeeCodes: ['CN001', 'CN002'],
  checkIn: '07:30',
  checkOut: '16:30',
  note: 'Quên quẹt thẻ',
};

describe('attendanceCorrection', () => {
  it('dựng nội dung theo từng dòng có nhãn', () => {
    expect(buildCorrectionContent(sample)).toBe(
      'Nhân viên: CN001, CN002\nGiờ vào: 07:30\nGiờ ra: 16:30\nGhi chú: Quên quẹt thẻ',
    );
  });

  it('bỏ dòng giờ hoặc ghi chú khi không nhập', () => {
    expect(
      buildCorrectionContent({ ...sample, checkOut: null, note: '  ' }),
    ).toBe('Nhân viên: CN001, CN002\nGiờ vào: 07:30');
  });

  it('dựng rồi đọc lại ra đúng nội dung ban đầu', () => {
    expect(parseCorrectionContent(buildCorrectionContent(sample))).toEqual(sample);
  });

  it('đọc mã ngăn bằng dấu phẩy / chấm phẩy / khoảng trắng và bỏ mã trùng', () => {
    const parsed = parseCorrectionContent('Nhân viên: CN001, cn001;CN002  CN003\nGiờ vào: 07:30');

    expect(parsed?.employeeCodes).toEqual(['CN001', 'CN002', 'CN003']);
  });

  it('ghi chú nhiều dòng được giữ đủ', () => {
    const parsed = parseCorrectionContent('Nhân viên: CN001\r\nGiờ ra: 16:30\r\nGhi chú: dòng 1\r\ndòng 2');

    expect(parsed?.note).toBe('dòng 1\ndòng 2');
    expect(parsed?.checkIn).toBeNull();
  });

  it('giờ sai định dạng coi như chưa nhập', () => {
    expect(parseCorrectionContent('Nhân viên: CN001\nGiờ vào: 25:99')?.checkIn).toBeNull();
  });

  it.each([null, undefined, '', '   ', 'Quên quẹt thẻ ngày 18'])(
    'nội dung viết tay (%p) không có danh sách nhân viên thì trả null',
    (content) => {
      expect(parseCorrectionContent(content)).toBeNull();
    },
  );
});
