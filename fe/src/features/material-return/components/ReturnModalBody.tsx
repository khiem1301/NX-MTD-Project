import { REASON_MAX_LENGTH } from '@/constants/limits';
import { useFormErrors } from '@/hooks/useFormErrors';
import { useState } from 'react';
import { Alert, Button, Descriptions, Form, Input } from 'antd';
import { ConfirmAction } from '@/components/common/ConfirmAction';
import { ReasonModal } from '@/components/common/ReasonModal';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { ROLES } from '@/constants/roles';
import { usePermission } from '@/hooks/usePermission';
import { formatDateTime, formatQty } from '@/utils/format';
import {
  RETURN_KIND_LABEL,
  RETURN_LABELS,
  RETURN_MESSAGES,
  RETURN_STATUS,
  RETURN_STATUS_LABEL,
  qtyDecimalsRule,
} from '../constants';
import { useCancelReturn, useConfirmReturn, useRejectReturn } from '../hooks/useMaterialReturn';
import type { MaterialReturn, MaterialReturnLine } from '../types';
import { DetailDescriptions, ModalActions } from '@/components/common/DetailModal';
import { DataTable } from '@/components/common/DataTable';
import { QtyInput } from '@/components/common/QtyInput';
import { MAX_MATERIAL_QTY } from '@/constants/quantity';
import { maxQtyRule } from '@/utils/qtyLimit';
import { revalidate } from '@/utils/formValidate';
import { decimalsOfUnit } from '../utils/returnLines';

type FormValues = { counts: Record<string, { confirmedQty: number; discrepancyReason?: string }> };

export function ReturnModalBody({ ret: r, onClose }: { ret: MaterialReturn; onClose: () => void }) {
  const { hasRole } = usePermission();
  const confirm = useConfirmReturn();
  const reject = useRejectReturn();
  const cancel = useCancelReturn();
  const [rejecting, setRejecting] = useState(false);
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const pending = r.status === RETURN_STATUS.PENDING;
  const canReceive = hasRole(ROLES.WarehouseKeeper) && pending;
  const canCancel = hasRole(ROLES.TeamLeader, ROLES.TeamDeputy) && pending;

  const reasonRule = (lineId: number, returned: number) => ({
    validator: async (_rule: unknown, value?: string) => {
      const qty = form.getFieldValue(['counts', String(lineId), 'confirmedQty']) as
        number | undefined;
      if (qty !== returned && !value?.trim())
        throw new Error(RETURN_MESSAGES.discrepancyReasonRequired);
    },
  });

  const handleFinish = ({ counts }: FormValues) =>
    confirm.mutate(
      {
        id: r.materialReturnId,
        body: {
          lines: r.lines.map((l) => ({
            materialReturnLineId: l.materialReturnLineId,
            confirmedQty: counts[String(l.materialReturnLineId)]?.confirmedQty ?? l.returnedQty,
            discrepancyReason: counts[String(l.materialReturnLineId)]?.discrepancyReason,
          })),
        },
      },
      { onSuccess: onClose },
    );

  return (
    <>
      <ModalActions>
        {canReceive && (
          <>
            <Button danger onClick={() => setRejecting(true)}>
              {RETURN_LABELS.reject}
            </Button>
            <ConfirmAction title={RETURN_MESSAGES.confirmReceive} onConfirm={() => form.submit()}>
              <Button type="primary" loading={confirm.isPending} disabled={formErrors.hasError}>
                {RETURN_LABELS.receive}
              </Button>
            </ConfirmAction>
          </>
        )}
        {canCancel && (
          <ConfirmAction
            title={RETURN_MESSAGES.confirmCancel}
            onConfirm={() => cancel.mutate(r.materialReturnId, { onSuccess: onClose })}
          >
            <Button danger loading={cancel.isPending}>
              {RETURN_LABELS.cancel}
            </Button>
          </ConfirmAction>
        )}
      </ModalActions>
      {r.rejectReason && (
        <Alert
          type="warning"
          showIcon
          message={`${RETURN_LABELS.rejectReason}: ${r.rejectReason}`}
          style={{ marginBottom: 16 }}
        />
      )}
      <DetailDescriptions>
        <Descriptions.Item label={RETURN_LABELS.kind}>
          {RETURN_KIND_LABEL[r.warehouseType]}
        </Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.team}>{r.teamCode}</Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.order}>{r.orderCode ?? '—'}</Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.workOrder}>
          {r.workOrderCode ?? '—'}
        </Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.createdAt}>
          {formatDateTime(r.createdAt)}
        </Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.status}>
          <StatusTag status={r.status} labels={RETURN_STATUS_LABEL} />
        </Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.confirmedBy}>
          {r.confirmedByName ? `${r.confirmedByName} · ${formatDateTime(r.confirmedAt)}` : '—'}
        </Descriptions.Item>
        <Descriptions.Item label={RETURN_LABELS.note} span={2}>
          {r.note ?? '—'}
        </Descriptions.Item>
      </DetailDescriptions>
      <Form
        form={form}
        onFieldsChange={formErrors.onFieldsChange}
        disabled={confirm.isPending}
        style={{ marginTop: 16 }}
        initialValues={{
          counts: Object.fromEntries(
            r.lines.map((l) => [String(l.materialReturnLineId), { confirmedQty: l.returnedQty }]),
          ),
        }}
        onFinish={handleFinish}
      >
        <DataTable<MaterialReturnLine>
          rowKey="materialReturnLineId"
          size="small"
          pagination={false}
          dataSource={r.lines}
          columns={[
            {
              title: RETURN_LABELS.material,
              key: 'material',
              render: (_, l) =>
                `${l.itemCode} ${l.itemName}${l.materialId !== null && l.itemColor ? ` - ${l.itemColor}` : ''}${l.isScrap ? ` (${RETURN_LABELS.scrapTag})` : ''}`,
            },
            { title: RETURN_LABELS.unit, dataIndex: 'unit' },
            {
              title: RETURN_LABELS.totalQty,
              dataIndex: 'returnedQty',
              align: 'right',
              render: formatQty,
            },
            {
              title: RETURN_LABELS.confirmedQty,
              key: 'confirmed',
              render: (_, l) =>
                canReceive ? (
                  <Form.Item
                    name={['counts', String(l.materialReturnLineId), 'confirmedQty']}
                    style={{ marginBottom: 0 }}
                    rules={[
                      { required: true, message: MESSAGES.common.required },
                      qtyDecimalsRule,
                      maxQtyRule(l.returnedQty),
                    ]}
                  >
                    <QtyInput
                      decimals={decimalsOfUnit(l.unit)}
                      min={0}
                      max={MAX_MATERIAL_QTY}
                      onChange={() =>
                        revalidate(form, [
                          'counts',
                          String(l.materialReturnLineId),
                          'discrepancyReason',
                        ])
                      }
                    />
                  </Form.Item>
                ) : l.confirmedQty === null ? (
                  '—'
                ) : (
                  formatQty(l.confirmedQty)
                ),
            },
            {
              title: RETURN_LABELS.discrepancyReason,
              key: 'reason',
              render: (_, l) =>
                canReceive ? (
                  <Form.Item
                    name={['counts', String(l.materialReturnLineId), 'discrepancyReason']}
                    dependencies={[['counts', String(l.materialReturnLineId), 'confirmedQty']]}
                    rules={[reasonRule(l.materialReturnLineId, l.returnedQty)]}
                    style={{ marginBottom: 0 }}
                  >
                    <Input maxLength={REASON_MAX_LENGTH} />
                  </Form.Item>
                ) : (
                  (l.discrepancyReason ?? '—')
                ),
            },
          ]}
        />
      </Form>
      <ReasonModal
        open={rejecting}
        title={RETURN_LABELS.rejectTitle}
        loading={reject.isPending}
        onCancel={() => setRejecting(false)}
        onSubmit={(reason) =>
          reject.mutate(
            { id: r.materialReturnId, reason },
            {
              onSuccess: () => {
                setRejecting(false);
                onClose();
              },
            },
          )
        }
      />
    </>
  );
}
