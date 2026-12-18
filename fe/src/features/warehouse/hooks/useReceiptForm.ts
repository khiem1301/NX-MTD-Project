import { useEffect, useRef } from 'react';
import { Form, type UploadFile } from 'antd';
import dayjs from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { MAX_PAGE_SIZE } from '@/constants/pagination';
import { API_DATE } from '@/utils/format';
import { useAttachments } from '@/hooks/useAttachments';
import { ATTACHMENT_OWNER, ATTACHMENT_PURPOSE } from '@/types/attachment';
import { photoRequiredRule } from '@/components/common/attachments';
import { uploadReceiptPhotos } from '../utils/uploadReceiptPhotos';
import { LABELS, MATERIAL_SOURCE } from '../constants';
import { useOrderMaterials } from './useOrderMaterials';
import { usePurchaseOrder, usePurchaseOrders } from './usePurchaseOrders';
import { useSaveReceipt } from './useReceipts';
import type { SaveReceiptPayload } from '../types';
import {
  addableLineOptions,
  customerLineOptions,
  optionsForRow,
  purchaseLineOptions,
} from '../utils/receiptLineOptions';
import type { ReceiptFormModalProps } from '../components/ReceiptFormModal';
import { type Dayjs } from 'dayjs';

/** Trạng thái và xử lý của ReceiptFormModal; component chỉ lo giao diện. */
export function useReceiptForm(
  props: Pick<ReceiptFormModalProps, 'open' | 'receipt' | 'preset' | 'onClose'>,
) {
  const { open, receipt, preset, onClose } = props;
  const [form] = Form.useForm<FormValues>();
  const save = useSaveReceipt();
  const source = Form.useWatch('source', form) ?? MATERIAL_SOURCE.CUSTOMER;
  const orderId = Form.useWatch('orderId', form);
  const purchaseOrderId = Form.useWatch('purchaseOrderId', form);
  const isSupplier = source === MATERIAL_SOURCE.SUPPLIER;
  const orderMaterials = useOrderMaterials(isSupplier ? undefined : orderId);
  const purchaseOrders = usePurchaseOrders({ receivable: true, page: 1, pageSize: MAX_PAGE_SIZE });
  const purchaseOrder = usePurchaseOrder(isSupplier ? purchaseOrderId : undefined);
  const lines = Form.useWatch('lines', form);
  /** Sửa phiếu: ảnh đã lưu của phiếu (tải xong mới kiểm tra, tránh báo thiếu khi đang tải). */
  const savedPhotos = useAttachments(
    ATTACHMENT_OWNER.MaterialReceipt,
    receipt?.materialReceiptId ?? null,
  );
  const hasSavedPhoto = (savedPhotos.data ?? []).some(
    (a) => a.purpose === ATTACHMENT_PURPOSE.DocumentPhoto,
  );
  /** Tạo mới: phải chọn ảnh; sửa phiếu: phiếu phải còn ít nhất một ảnh. */
  const photoRule = receipt
    ? {
        validator: async () => {
          if (savedPhotos.data && !hasSavedPhoto) throw new Error(MESSAGES.attachments.required);
        },
      }
    : photoRequiredRule;
  /** Vừa chọn lại đơn: khi dữ liệu đơn tải xong thì điền sẵn mọi dòng NVL còn phải nhận. */
  const fillPending = useRef(false);

  useEffect(() => {
    if (!open) return;
    form.resetFields();
    form.setFieldsValue(
      receipt
        ? {
            source: receipt.source,
            orderId: receipt.orderId ?? undefined,
            purchaseOrderId: receipt.purchaseOrderId ?? undefined,
            note: receipt.note ?? undefined,
            receiptDate: dayjs(receipt.receiptDate),
            lines: receipt.lines.map((l) => ({
              orderMaterialId: l.orderMaterialId ?? undefined,
              purchaseOrderLineId: l.purchaseOrderLineId ?? undefined,
              acceptedQty: l.acceptedQty,
            })),
          }
        : preset
          ? {
              source: preset.source,
              orderId: preset.orderId,
              purchaseOrderId: preset.purchaseOrderId,
              receiptDate: dayjs(),
              lines: preset.purchaseLines ??
                preset.customerLines ?? [
                  {
                    orderMaterialId: preset.orderMaterialId,
                    purchaseOrderLineId: preset.purchaseOrderLineId,
                    acceptedQty: preset.acceptedQty,
                  },
                ],
            }
          : { source: MATERIAL_SOURCE.CUSTOMER, receiptDate: dayjs(), lines: [EMPTY_LINE] },
    );
  }, [open, receipt, preset, form]);

  const resetLines = () => {
    fillPending.current = true;
    form.setFieldValue('lines', [EMPTY_LINE]);
  };

  // Chọn đơn mua / đơn hàng → điền sẵn các dòng NVL còn phải nhận, Thủ kho chỉ sửa số nhận và bỏ dòng chưa về.
  useEffect(() => {
    if (!fillPending.current) return;
    const fill = (rows: { [key: string]: number }[]) => {
      fillPending.current = false;
      form.setFieldValue('lines', rows.length > 0 ? rows : [EMPTY_LINE]);
    };
    if (isSupplier) {
      const po = purchaseOrder.data;
      if (!po || po.purchaseOrderId !== purchaseOrderId) return;
      fill(
        purchaseLineOptions(po.lines, po.expectedDeliveryCount, po.receivedCount)
          .filter((o) => !o.disabled)
          .map((o) => ({ purchaseOrderLineId: o.value, acceptedQty: o.outstanding })),
      );
    } else {
      const rows = orderMaterials.data;
      if (!rows || orderId === undefined || rows.some((om) => om.orderId !== orderId)) return;
      fill(
        customerLineOptions(rows)
          .filter((o) => !o.disabled)
          .map((o) => ({ orderMaterialId: o.value, acceptedQty: o.outstanding })),
      );
    }
  }, [isSupplier, purchaseOrder.data, purchaseOrderId, orderMaterials.data, orderId, form]);

  const handleClose = onClose;

  const handleFinish = (values: FormValues) => {
    const supplier = values.source === MATERIAL_SOURCE.SUPPLIER;
    const body: SaveReceiptPayload = {
      source: values.source,
      orderId: supplier ? undefined : values.orderId,
      purchaseOrderId: supplier ? values.purchaseOrderId : undefined,
      note: values.note,
      receiptDate: values.receiptDate.format(API_DATE),
      lines: values.lines.map((l) => ({
        orderMaterialId: supplier ? undefined : l.orderMaterialId,
        purchaseOrderLineId: supplier ? l.purchaseOrderLineId : undefined,
        acceptedQty: l.acceptedQty,
      })),
    };
    save.mutate(
      { id: receipt?.materialReceiptId, body },
      {
        onSuccess: async (saved) => {
          if (!receipt) await uploadReceiptPhotos(saved.materialReceiptId, values.photos);
          handleClose();
        },
      },
    );
  };

  const purchaseOrderOptions = (purchaseOrders.data?.items ?? []).map((po) => ({
    value: po.purchaseOrderId,
    label: `${po.poCode} · ${po.orderCode ?? LABELS.stockPurchaseTag} · ${po.supplierName ?? '—'}`,
  }));
  const required = [{ required: true, message: MESSAGES.common.required }];

  // Chỉ NVL thuộc lần giao này: khách cấp thì NVL khách có cấp, NCC thì dòng của đơn mua đã chọn;
  // NVL đã có ở dòng khác của phiếu thì không chọn lại.
  const lineOptions = isSupplier
    ? purchaseLineOptions(
        purchaseOrder.data?.lines ?? [],
        purchaseOrder.data?.expectedDeliveryCount,
        purchaseOrder.data?.receivedCount,
      )
    : customerLineOptions(orderMaterials.data ?? []);
  const chosen = (lines ?? []).map((l) => (isSupplier ? l.purchaseOrderLineId : l.orderMaterialId));
  const rowOptions = (rowIndex: number) => optionsForRow(lineOptions, chosen, rowIndex);
  /** Dòng NVL đang chọn ở dòng `rowIndex` (để hiện số cần nhận và đơn vị); undefined khi chưa chọn. */
  const optionOfRow = (rowIndex: number) => lineOptions.find((o) => o.value === chosen[rowIndex]);
  // Dòng NVL còn phải nhận mà phiếu chưa có: chọn thêm từ danh sách thay vì thêm dòng trống.
  const addableOptions = addableLineOptions(lineOptions, chosen);

  return {
    handleClose,
    addableOptions,
    save,
    source,
    orderId,
    purchaseOrderId,
    isSupplier,
    purchaseOrders,
    resetLines,
    handleFinish,
    rowOptions,
    optionOfRow,
    purchaseOrderOptions,
    required,
    photoRule,
    form,
  };
}

/** photos: ảnh chứng từ chọn trước khi lưu (cần Id phiếu nên chỉ tải lên sau khi phiếu mới được tạo). */
type FormValues = Omit<SaveReceiptPayload, 'receiptDate'> & {
  receiptDate: Dayjs;
  photos?: UploadFile[];
};

export const EMPTY_LINE = { acceptedQty: 0 };
