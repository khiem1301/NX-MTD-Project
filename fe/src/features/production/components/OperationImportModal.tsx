import { Alert, Button, Flex, Modal, Table, Typography } from 'antd';
import { markEditedColumns, useOriginalRows } from '@/components/common/editedCells';
import { PlusOutlined, UndoOutlined } from '@ant-design/icons';
import { HintTip } from '@/components/common/HintTip';
import { ImportFileBar } from '@/components/common/ImportFileBar';
import { ImportTemplateLink } from '@/components/common/ImportTemplateLink';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { ReplaceImportOption } from '@/components/common/ReplaceImportOption';
import { RowChangeNotice } from '@/components/common/RowChangeNotice';
import { markAddedColumns } from '@/components/common/rowChanges';
import { MESSAGES } from '@/constants/messages';
import { PRODUCTION_TEXT } from '../constants';
import { useOperationImport } from '../hooks/useOperationImport';
import { usePanelComponentOptions } from '../hooks/usePanelComponentOptions';
import type { OperationDraftRow } from '../utils/operationImportDraft';
import { operationImportEditColumns } from './operationImportEditColumns';
import { OperationImportIssues } from './OperationImportIssues';
import { OperationImportOptions } from './OperationImportOptions';
import { OperationImportSummary } from './OperationImportSummary';
import { RateBudgetAlert } from './RateBudgetAlert';

type Props = {
  open: boolean;
  productId: number;
  productLabel: string;
  onClose: () => void;
};

const text = PRODUCTION_TEXT.operations.import;

/** Chiều cao vùng cuộn của bảng xem trước. */
const TABLE_SCROLL_Y = 360;

/**
 * KI-01 (UC25) — Kế toán nhập công đoạn của một mã hàng từ file Excel quy trình công nghệ (DEV-ALL-117: Admin không nhập): chọn
 * file là xem trước ngay. DEV-ALL-116: cột NHÓM CÔNG ĐOẠN, CHI TIẾT, CUỐI (tùy chọn) được nhập kèm. DEV-ALL-213: không đọc cột
 * TIỀN; Kế toán nhập giá tổng, máy chủ chia thành đơn giá từng công đoạn. DEV-ALL-179: bảng sửa được, thêm / xóa dòng; máy chủ
 * kiểm lại sau mỗi lần sửa. Trang chỉ gắn hộp thoại khi đang mở nên state tự reset mỗi lần mở.
 */
export function OperationImportModal({ open, productId, productLabel, onClose }: Props) {
  const state = useOperationImport(productId, onClose);
  const componentOptions = usePanelComponentOptions(open ? productId : undefined);
  const { data, file, preview, isImporting } = state;
  const originals = useOriginalRows(state.originalRows);

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.xl}
      style={{ top: 24 }}
      title={
        <Flex gap={8} align="center">
          {`${text.title} — ${productLabel}`}
          <HintTip text={text.hint} />
        </Flex>
      }
      okText={text.confirm}
      cancelText={MESSAGES.common.cancel}
      okButtonProps={{ disabled: !state.canImport, loading: isImporting }}
      onOk={state.handleConfirm}
      onCancel={onClose}
      destroyOnHidden
    >
      <Flex vertical gap={8}>
        <ImportFileBar
          fileName={file?.name}
          emptyText={text.chooseFile}
          hint={text.chooseFileHint}
          loading={preview.isPending}
          onPick={(nextFile) => {
            state.setFile(nextFile);
            state.runPreview(nextFile);
          }}
          extra={<ImportTemplateLink kind="operations" productId={productId} />}
        />
        <ReplaceImportOption
          checked={state.replace}
          onChange={state.setReplace}
          disabled={preview.isPending || isImporting}
          removed={data?.removed}
          blocked={data?.blocked}
          unit="công đoạn"
        />

        {preview.error && <Alert type="error" showIcon message={preview.error.message} />}

        {data && file && (
          <>
            {data.productText && (
              <Typography.Text type="secondary">
                {`${text.productInFile}: ${data.productText}`}
              </Typography.Text>
            )}
            <OperationImportOptions
              data={data}
              totalPrice={state.totalPrice}
              effectiveDate={state.effectiveDate}
              submitRates={state.submitRates}
              finalStt={state.finalStt}
              finalOptions={state.finalOptions}
              onSheetChange={(sheetName) => state.runPreview(file, sheetName)}
              onFinalSttChange={state.setFinalStt}
              onTotalPriceChange={state.setTotalPrice}
              onEffectiveDateChange={state.setEffectiveDate}
              onSubmitRatesChange={state.setSubmitRates}
            />
            <RateBudgetAlert productId={productId} totalPrice={state.totalPrice} />
            <OperationImportSummary data={data} />
            <OperationImportIssues data={data} checkError={state.checkError} />
            <RowChangeNotice
              addedCount={state.rows.filter((r) => state.rowChanges.added.has(r.rowNumber)).length}
              removed={state.rowChanges.removed}
              onUndo={state.rowChanges.onUndo}
            />
            <Table<OperationDraftRow>
              rowKey="rowNumber"
              size="small"
              pagination={false}
              columns={markAddedColumns(
                markEditedColumns(
                  operationImportEditColumns({
                    data,
                    update: state.update,
                    remove: state.remove,
                    componentOptions,
                  }),
                  originals,
                ),
                state.rowChanges.added,
              )}
              dataSource={state.rows}
              scroll={{ x: 'max-content', y: TABLE_SCROLL_Y }}
              onRow={(r) => {
                const failed =
                  data.rows.find((x) => x.rowNumber === r.rowNumber)?.action === 'Error';
                return { style: failed ? { background: 'var(--ant-color-error-bg)' } : undefined };
              }}
            />
            <Flex gap={12} align="center" wrap>
              <Button icon={<PlusOutlined />} size="small" onClick={state.add}>
                {text.addRow}
              </Button>
              {state.edited && (
                <Button size="small" icon={<UndoOutlined />} onClick={state.reset}>
                  {text.resetEdits}
                </Button>
              )}
              {state.checking && (
                <Typography.Text type="secondary">{text.checking}</Typography.Text>
              )}
            </Flex>
          </>
        )}
      </Flex>
    </Modal>
  );
}
