import { KEEP_CURRENT_STT, resolveFinalStep } from './operationImportFinal';
import type { OperationImportPreview } from '../types';

const options = [
  { value: 1, label: '1. May' },
  { value: 2, label: '2. Đóng gói' },
];
const preview = (patch: Partial<OperationImportPreview>) =>
  ({
    productHasFinalStep: true,
    currentFinalStep: 'OP02 Đóng gói',
    currentFinalStt: 2,
    ...patch,
  }) as OperationImportPreview;

describe('resolveFinalStep', () => {
  it('mã hàng đã có, file không đánh dấu: giữ công đoạn cuối và cảnh báo', () => {
    const final = resolveFinalStep(preview({}), null, undefined, options);

    expect(final).toMatchObject({ shownStt: 2, stt: undefined, isMoved: false });
    expect(final.notice).toContain('đang giữ OP02 Đóng gói');
  });

  it('chọn dòng khác công đoạn cuối đang có: gửi dòng đó và đánh dấu đổi', () => {
    const final = resolveFinalStep(preview({}), 2, 1, options);

    expect(final).toMatchObject({ shownStt: 1, stt: 1, isMoved: true });
    expect(final.notice).toContain('sang STT 1');
  });

  it('file đánh dấu dòng khác công đoạn đã lưu: chọn theo file và cảnh báo đổi', () => {
    const final = resolveFinalStep(preview({}), 1, undefined, options);

    expect(final).toMatchObject({ shownStt: 1, stt: 1, isMoved: true });
    expect(final.notice).toContain('sang STT 1');
  });

  it('công đoạn đã lưu không có trong file: vẫn chọn giữ lại được', () => {
    const data = preview({ currentFinalStt: null });

    const final = resolveFinalStep(data, 1, KEEP_CURRENT_STT, options);

    expect(final).toMatchObject({ shownStt: KEEP_CURRENT_STT, stt: undefined, isMoved: false });
  });

  it('mã hàng chưa có: lấy theo cột CUỐI, không có thì để trống và cảnh báo', () => {
    const data = preview({
      productHasFinalStep: false,
      currentFinalStep: null,
      currentFinalStt: null,
    });

    expect(resolveFinalStep(data, 1, undefined, options).stt).toBe(1);
    const missing = resolveFinalStep(data, null, undefined, options);
    expect(missing.stt).toBeUndefined();
    expect(missing.notice).toContain('không đánh dấu');
  });
});
