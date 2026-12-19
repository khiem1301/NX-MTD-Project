import { Fragment, useState } from 'react';
import { PlusOutlined } from '@ant-design/icons';
import { Alert, Button, Form, Space, message } from 'antd';
import { PageCard } from '@/components/common/PageCard';
import { StatusTag } from '@/components/common/StatusTag';
import { UnsavedChangesModal } from '@/components/common/UnsavedChangesModal';
import { MESSAGES } from '@/constants/messages';
import { ORDER_STATUS_TAG } from '@/constants/orderStatus';
import { fill } from '@/utils/format';
import { ROUTES } from '@/constants/routes';
import { newBlock } from '../utils/orderGrid';
import { useOrderForm, type HeaderValues } from '../hooks/useOrderForm';
import { useBudgetTotalError } from '../hooks/useBudgetTotalError';
import { CustomerFormModal } from './CustomerFormModal';
import { OrderHeaderFields } from './OrderHeaderFields';
import { BUDGET_FIELD_NAMES, type BudgetErrors } from '../utils/budgetFields';
import { OrderBudgetFields } from './OrderBudgetFields';
import { NormColorWarning } from './NormColorWarning';
import { ProductBlockEditor } from './ProductBlockEditor';
import { OrderImportButton } from './OrderImportButton';
import { OrderExcelImports } from './OrderExcelImports';
import { OrderFormFooter } from './OrderFormFooter';
import { ProductFormModal } from './ProductFormModal';
import { PendingMaterialsContext } from '../hooks/usePendingMaterials';
import { pendingMaterialsOf } from '../utils/orderExcelImports';
import type { OrderDetail } from '../types';

export type OrderFormProps = {
  orderId: number | null;
  detail: OrderDetail | undefined;
  /** Đơn nguồn khi tạo bằng Sao chép đơn (không phải chế độ sửa). */
  copyFrom?: OrderDetail;
};

export function OrderForm({ orderId, detail, copyFrom }: OrderFormProps) {
  const {
    isEdit,
    navigate,
    customers,
    create,
    update,
    locked,
    editable,
    totals,
    changeBlocks,
    handleFinish,
    handleSave,
    leaveGuard,
    fillAddressFromCustomer,
    initialValues,
    form,
    blocks,
    blockErrors,
    labels,
    setLabels,
    importBaseline,
    setImportBaseline,
    lineError,
    setDirty,
    customerOpen,
    setCustomerOpen,
    productBlock,
    setProductBlock,
    stageProduct,
    stagedProducts,
    stagedNormColors,
    stageOntoBlock,
    stagedOfBlock,
    updateStagedProduct,
    unstageProduct,
    orderImports,
    orderMaterialsMissing,
  } = useOrderForm({ orderId, detail, copyFrom });
  // Khối đang mở lại mã hàng mới khai (chưa lưu) để xem / sửa.
  const [editStagedBlock, setEditStagedBlock] = useState<string>();
  const editingStaged = editStagedBlock === undefined ? undefined : stagedOfBlock(editStagedBlock);
  const [budgetErrors, setBudgetErrors] = useState<BudgetErrors>({});
  const syncBudgetErrors = () =>
    setBudgetErrors((prev) => {
      const next: BudgetErrors = {};
      for (const name of BUDGET_FIELD_NAMES) next[name] = form.getFieldError(name)[0];
      return BUDGET_FIELD_NAMES.every((n) => prev[n] === next[n]) ? prev : next;
    });
  const saving = create.isPending || update.isPending;
  const budgetError = useBudgetTotalError(form);
  const goBack = () => navigate(isEdit ? ROUTES.orderDetail(orderId as number) : ROUTES.orders);
  const saveError =
    lineError ??
    (Object.keys(blockErrors).length > 0 ? MESSAGES.orders.validation.fixLines : undefined);
  const pageDescription = locked && editable ? MESSAGES.orders.lockedEditHint : undefined;

  return (
    <PageCard
      onBack={goBack}
      title={
        isEdit
          ? `${MESSAGES.orders.editOrder} ${detail?.orderCode ?? ''}`
          : MESSAGES.orders.createOrder
      }
      description={pageDescription}
      extra={detail && <StatusTag status={detail.status} labels={ORDER_STATUS_TAG} />}
    >
      <div>
        {!editable && (
          <Alert
            type="warning"
            showIcon
            message={MESSAGES.orders.notEditable}
            style={{ marginBottom: 12 }}
          />
        )}
        {copyFrom && (
          <Alert
            type="info"
            showIcon
            message={MESSAGES.orders.copyOrderHint.replace('{0}', copyFrom.orderCode)}
            style={{ marginBottom: 12 }}
          />
        )}
        <Form<HeaderValues>
          form={form}
          layout="vertical"
          disabled={!editable || saving}
          initialValues={initialValues}
          onValuesChange={() => setDirty(true)}
          // Lỗi của hai ô tỷ lệ % hiện ở thanh đáy; antd không còn gọi onMetaChange truyền vào Form.Item nên đọc lỗi tại đây.
          onFieldsChange={syncBudgetErrors}
          onFinish={handleFinish}
          scrollToFirstError
        >
          <OrderHeaderFields
            customers={customers.data ?? []}
            currentCustomerId={detail?.customerId ?? copyFrom?.customerId}
            locked={locked}
            onAddCustomer={() => setCustomerOpen(true)}
            onCustomerChange={fillAddressFromCustomer}
          />
          {/* Ô nhập nằm ở thanh đáy (OrderBudgetFields); field ẩn giữ giá trị trong form. */}
          {BUDGET_FIELD_NAMES.map((name) => (
            <Form.Item
              key={name}
              name={name}
              hidden
              noStyle
              rules={[{ required: true, message: MESSAGES.orders.budgetPercentRequired }]}
            >
              <input type="hidden" />
            </Form.Item>
          ))}
        </Form>

        {editable && (
          <OrderExcelImports
            orderId={orderId}
            imports={orderImports}
            disabled={saving}
            materialsRequired={!isEdit}
            materialsMissing={orderMaterialsMissing}
          />
        )}
        {/* Chỉ bọc phần tạo mã hàng: popup NVL của đơn ở trên không được so với chính nó. */}
        <PendingMaterialsContext.Provider value={pendingMaterialsOf(orderImports.selection)}>
          {blocks.map((block, index) => (
            <Fragment key={block.key}>
              <ProductBlockEditor
                block={block}
                locked={locked}
                productLabels={labels}
                imported={importBaseline}
                errors={blockErrors[block.key]}
                usedProductIds={blocks
                  .filter((b) => b.key !== block.key && b.productId !== null)
                  .map((b) => b.productId as number)}
                onChange={(next) => changeBlocks(blocks.map((b, i) => (i === index ? next : b)))}
                onRemove={() => changeBlocks(blocks.filter((_b, i) => i !== index))}
                onCreateProduct={() => setProductBlock(block.key)}
                onEditStagedProduct={() => setEditStagedBlock(block.key)}
              />
              <NormColorWarning
                block={block}
                productLabel={block.productId === null ? undefined : labels[block.productId]}
                stagedNormColors={
                  block.productId === null ? undefined : stagedNormColors[block.productId]
                }
              />
            </Fragment>
          ))}
          {editable && (
            <Space.Compact block>
              <Button
                block
                type="dashed"
                icon={<PlusOutlined />}
                onClick={() => changeBlocks([...blocks, newBlock()])}
              >
                {MESSAGES.orders.addProductBlock}
              </Button>
              {/* DEV-ALL-118: đơn đã bắt đầu sản xuất thì khóa dòng hàng nên không nhập Excel. */}
              {!locked && (
                <OrderImportButton
                  orderId={orderId}
                  blocks={blocks}
                  onStageProduct={(body, selection) => stageProduct(body, selection)}
                  stagedProducts={stagedProducts}
                  onUnstageProduct={unstageProduct}
                  onApply={(next, newLabels, baseline) => {
                    setLabels((l) => ({ ...l, ...newLabels }));
                    setImportBaseline((b) => ({ ...b, ...baseline }));
                    changeBlocks(next);
                  }}
                />
              )}
            </Space.Compact>
          )}
          <OrderFormFooter
            saveError={saveError}
            totals={totals}
            editable={editable}
            saving={saving}
            onCancel={goBack}
            onSave={budgetError ? () => void message.error(budgetError) : handleSave}
            budgetFields={
              <OrderBudgetFields
                form={form}
                disabled={!editable || saving}
                onDirty={() => setDirty(true)}
                errors={budgetErrors}
                totalError={editable ? budgetError : undefined}
              />
            }
          />

          <UnsavedChangesModal
            open={leaveGuard.open}
            onLeave={leaveGuard.leave}
            onStay={leaveGuard.stay}
          />
          <CustomerFormModal
            open={customerOpen}
            customer={null}
            onClose={() => setCustomerOpen(false)}
            onSaved={(customerId) => {
              form.setFieldValue('customerId', customerId);
              setDirty(true);
            }}
          />
          {editingStaged && (
            // Gắn riêng mỗi lần mở: form đọc dữ liệu đã khai (mã, mô tả, ảnh, file Excel) lúc gắn.
            <ProductFormModal
              key={editingStaged.tempId}
              open
              product={null}
              allowImports
              title={fill(MESSAGES.orders.editStagedTitle, editingStaged.body.productCode)}
              initialValues={editingStaged.body}
              initialImports={editingStaged.selection}
              autoReviewImports={false}
              onStage={(body, selection) =>
                editStagedBlock !== undefined &&
                updateStagedProduct(editStagedBlock, body, selection)
              }
              onClose={() => setEditStagedBlock(undefined)}
            />
          )}
          <ProductFormModal
            open={productBlock !== undefined}
            product={null}
            allowImports
            onStage={(body, selection) =>
              productBlock !== undefined && stageOntoBlock(productBlock, body, selection)
            }
            onClose={() => setProductBlock(undefined)}
          />
        </PendingMaterialsContext.Provider>
      </div>
    </PageCard>
  );
}
