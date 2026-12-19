import { useState } from 'react';
import { Alert, Button, Typography } from 'antd';
import { ArrowLeftOutlined } from '@ant-design/icons';
import { QueryError } from '@/components/common/QueryError';
import { useProductLookup } from '@/hooks/useOrderLookups';
import { fill } from '@/utils/format';
import { OperationFilterBar } from '../components/OperationFilterBar';
import { OperationFormModal } from '../components/OperationFormModal';
import { OperationGroupModal } from '../components/OperationGroupModal';
import { OperationImportModal } from '../components/OperationImportModal';
import { OperationPageActions } from '../components/OperationPageActions';
import { OperationTable } from '../components/OperationTable';
import { ProductRateList } from '../components/ProductRateList';
import { ProductRateModal } from '../components/ProductRateModal';
import { ProductRatePanel } from '../components/ProductRatePanel';
import { operationColumns } from '../components/operationColumns';
import { PieceRateHistoryModal } from '../components/PieceRateHistory';
import { PRODUCTION_TEXT } from '../constants';
import { useOperationBoard } from '../hooks/useOperationBoard';
import { useOperationRole } from '../hooks/useOperationRole';
import { useOperationGroups, useOperations, useToggleOperation } from '../hooks/useOperations';
import type { Operation } from '../types';
import { countOperations, filterOperations, nextOperationDefaults } from '../utils/operationBoard';
import { PageCard } from '@/components/common/PageCard';

const text = PRODUCTION_TEXT.operations;

/**
 * UC25 / UC26 (KI-01) — Công đoạn và đơn giá. Màn đầu là bảng giá của mọi mã hàng (Admin duyệt / từ chối, Kế toán gửi duyệt);
 * chọn một mã hàng để vào chi tiết: Kế toán quản lý công đoạn, nhóm công đoạn, nhập Excel và đặt đơn giá (gửi Admin duyệt),
 * tích nhiều dòng để xếp nhóm một lần. Admin xem đầy đủ và duyệt bảng giá của mã hàng (DEV-ALL-219).
 */
export function OperationsPage() {
  /** Kế toán: quản lý công đoạn và đơn giá. Admin: chỉ xem. */
  const role = useOperationRole();
  const canManageRates = role === 'accountant';
  const { productId, selected, setSelected, filters, pagination, changeProduct, changeFilter } =
    useOperationBoard();
  const [editing, setEditing] = useState<Operation | null>(null);
  const [viewing, setViewing] = useState<Operation | null>(null);
  const [creating, setCreating] = useState(false);
  /** Vừa thêm công đoạn: mở luôn ô nhập giá tổng để gửi Admin duyệt lại (công đoạn mới làm đổi cách chia giá). */
  const [pricing, setPricing] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [groupsOpen, setGroupsOpen] = useState(false);
  const operations = useOperations(productId);
  const groups = useOperationGroups(productId);
  const products = useProductLookup();
  const toggle = useToggleOperation();

  const all = operations.data ?? [];
  const groupList = groups.data ?? [];
  /** Dòng tóm tắt chỉ tính công đoạn đang dùng; số trên bộ lọc theo trạng thái đang chọn để khớp số dòng hiện ra. */
  const activeCounts = countOperations(filterOperations(all, { status: 'Active' }));
  const counts = countOperations(filterOperations(all, { status: filters.status }));
  const product = products.data?.items.find((p) => p.productId === productId);
  const productLabel = product ? `${product.productCode}` : '';
  const showNoFinalHint =
    operations.isSuccess &&
    activeCounts.active > 0 &&
    !all.some((o) => o.isFinalStep && o.status === 'Active');
  const visible = filterOperations(all, filters);

  const columns = operationColumns({
    onView: setViewing,
    onEdit: setEditing,
    onToggle: (row, discontinue) => toggle.mutate({ id: row.operationId, discontinue }),
    canManageRates,
  });

  if (productId === null) {
    return (
      <PageCard title={text.title}>
        <Typography.Text type="secondary">{text.listHint}</Typography.Text>
        <ProductRateList role={role} onOpenProduct={changeProduct} />
      </PageCard>
    );
  }

  return (
    <PageCard
      title={`${text.title} · ${productLabel}`}
      extra={
        canManageRates && (
          <OperationPageActions
            onManageGroups={() => setGroupsOpen(true)}
            onImport={() => setImportOpen(true)}
            onAdd={() => setCreating(true)}
          />
        )
      }
    >
      <Button icon={<ArrowLeftOutlined />} onClick={() => changeProduct(undefined)}>
        {text.backToList}
      </Button>
      <OperationFilterBar
        productId={productId}
        onProductChange={changeProduct}
        filter={filters}
        onFilterChange={changeFilter}
        groups={groupList}
        counts={counts}
      />

      {showNoFinalHint && <Alert type="info" showIcon message={text.noFinalStep} />}
      {all.length > 0 && (
        <Typography.Text type="secondary">
          {fill(text.summary, activeCounts.active, activeCounts.ungrouped, activeCounts.missing)}
        </Typography.Text>
      )}

      <QueryError error={operations.error} onRetry={() => void operations.refetch()} />
      <QueryError error={groups.error} onRetry={() => void groups.refetch()} />

      <ProductRatePanel role={role} productId={productId} productLabel={productLabel} />
      <OperationTable
        productId={productId}
        columns={columns}
        rows={visible}
        loading={operations.isFetching}
        pagination={pagination(visible.length)}
        selected={selected}
        onSelect={setSelected}
        groups={groupList}
        readOnly={!canManageRates}
      />

      <PieceRateHistoryModal operation={viewing} onClose={() => setViewing(null)} />

      {canManageRates && (
        <>
          <OperationFormModal
            open={editing !== null || creating}
            productId={productId}
            operation={editing}
            groups={groupList.map((g) => g.groupName)}
            hasOtherFinal={all.some(
              (o) =>
                o.isFinalStep && o.status === 'Active' && o.operationId !== editing?.operationId,
            )}
            defaults={nextOperationDefaults(all)}
            onCreated={() => setPricing(true)}
            onClose={() => {
              setEditing(null);
              setCreating(false);
            }}
          />
          {pricing && (
            <ProductRateModal
              productId={productId}
              productLabel={productLabel}
              onClose={() => setPricing(false)}
            />
          )}
          {importOpen && (
            <OperationImportModal
              open
              productId={productId}
              productLabel={productLabel}
              onClose={() => setImportOpen(false)}
            />
          )}
          {groupsOpen && (
            <OperationGroupModal
              productId={productId}
              productLabel={productLabel}
              onClose={() => setGroupsOpen(false)}
            />
          )}
        </>
      )}
    </PageCard>
  );
}
