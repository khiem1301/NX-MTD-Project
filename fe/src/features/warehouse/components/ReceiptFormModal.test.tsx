import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { ReceiptFormModal } from './ReceiptFormModal';

const upload = jest.fn().mockResolvedValue({});
const mutate = jest.fn();

const mockSavedPhotos = { data: undefined };
jest.mock('@/hooks/useAttachments', () => ({
  attachmentApi: { upload: (...args: unknown[]) => upload(...args) },
  useAttachments: () => mockSavedPhotos,
}));
jest.mock('../hooks/useReceipts', () => ({
  useSaveReceipt: () => ({ mutate, isPending: false }),
}));
// Dữ liệu trả về phải cùng một đối tượng giữa các lần render, nếu không effect điền dòng NVL chạy lại mãi.
const mockOrderMaterials = {
  data: [
    {
      orderMaterialId: 5,
      orderId: 1,
      materialCode: 'V1',
      materialName: 'Vải',
      materialColor: null,
      unit: 'm',
      customerQty: 10,
      receivedQty: 0,
    },
  ],
};
const mockPurchaseOrders = { data: { items: [] } };
const mockNoPurchaseOrder = { data: undefined };
jest.mock('../hooks/useOrderMaterials', () => ({ useOrderMaterials: () => mockOrderMaterials }));
jest.mock('../hooks/usePurchaseOrders', () => ({
  usePurchaseOrders: () => mockPurchaseOrders,
  usePurchaseOrder: () => mockNoPurchaseOrder,
}));
jest.mock('@/components/common/OrderSelect', () => ({ OrderSelect: () => null }));

describe('ReceiptFormModal: ảnh chứng từ khi lập phiếu mới', () => {
  beforeAll(() => {
    // jsdom không có hai hàm này mà ô tải ảnh dùng để xem trước.
    window.URL.createObjectURL = jest.fn(() => 'blob:preview');
    window.URL.revokeObjectURL = jest.fn();
  });

  it('tải ảnh đã chọn lên ngay sau khi phiếu được tạo', async () => {
    const onClose = jest.fn();
    mutate.mockImplementation((_vars: unknown, opts: { onSuccess: (r: unknown) => void }) =>
      opts.onSuccess({ materialReceiptId: 9 }),
    );
    const { container } = render(
      <ReceiptFormModal
        open
        receipt={null}
        preset={{ source: 'CUSTOMER', orderId: 1, orderMaterialId: 5, acceptedQty: 3 }}
        onClose={onClose}
      />,
    );
    const input = container.ownerDocument.querySelector('input[type=file]') as HTMLInputElement;
    const file = new File([new Uint8Array([0xff, 0xd8, 0xff, 0xe0, 1])], 'a.jpg', {
      type: 'image/jpeg',
    });
    fireEvent.change(input, { target: { files: [file] } });
    // antd xử lý file chọn bất đồng bộ: đợi ảnh vào danh sách rồi mới lưu (kiểm tra bắt buộc có ảnh).
    await waitFor(() =>
      expect(container.ownerDocument.querySelector('.ant-upload-list-item')).not.toBeNull(),
    );
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() => expect(mutate).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(upload).toHaveBeenCalledTimes(1));
    expect(upload.mock.calls[0]?.[1]).toBe(9);
    expect(upload.mock.calls[0]?.[2]).toBeInstanceOf(File);
  });

  it('chưa chọn ảnh thì báo thiếu và không lưu phiếu', async () => {
    mutate.mockClear();
    render(
      <ReceiptFormModal
        open
        receipt={null}
        preset={{ source: 'CUSTOMER', orderId: 1, orderMaterialId: 5, acceptedQty: 3 }}
        onClose={jest.fn()}
      />,
    );
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    expect(await screen.findByText('Cần ít nhất 1 ảnh chứng từ.')).toBeInTheDocument();
    expect(mutate).not.toHaveBeenCalled();
  });
});

describe('ReceiptFormModal: cột NVL / cần nhận / số đạt / đơn vị', () => {
  const preset = (acceptedQty: number) => ({
    source: 'CUSTOMER' as const,
    orderId: 1,
    orderMaterialId: 5,
    acceptedQty,
  });

  it('tách NVL, số cần nhận và đơn vị ra các cột riêng', () => {
    render(<ReceiptFormModal open receipt={null} preset={preset(3)} onClose={jest.fn()} />);

    expect(screen.getByText('Cần nhận')).toBeInTheDocument();
    expect(screen.getByText('Đơn vị')).toBeInTheDocument();
    expect(screen.getByLabelText('Cần nhận')).toHaveValue('10');
    expect(screen.getByLabelText('Đơn vị')).toHaveValue('m');
    // Ô chọn chỉ hiện NVL, không kèm đơn vị hay tình trạng nhận.
    expect(screen.getByTitle('V1 Vải')).toBeInTheDocument();
  });

  it('số đạt vượt số cần nhận thì chỉ cảnh báo (vàng), không báo lỗi chặn lưu', async () => {
    render(<ReceiptFormModal open receipt={null} preset={preset(30)} onClose={jest.fn()} />);

    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    const warning = await screen.findByText('Vượt số còn phải nhận (10).');
    const item = warning.closest('.ant-form-item');
    expect(item).toHaveClass('ant-form-item-has-warning');
    expect(item).not.toHaveClass('ant-form-item-has-error');
  });

  it('số đạt không vượt thì không có cảnh báo', async () => {
    render(<ReceiptFormModal open receipt={null} preset={preset(10)} onClose={jest.fn()} />);

    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));
    await screen.findByText('Cần ít nhất 1 ảnh chứng từ.');
    expect(screen.queryByText(/Vượt số còn phải nhận/)).not.toBeInTheDocument();
  });
});
