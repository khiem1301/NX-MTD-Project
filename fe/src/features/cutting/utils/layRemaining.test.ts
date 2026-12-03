import type { FabricRequirement } from '@/types/workOrder';
import type { CuttingLayLine, WorkOrderLine } from '../types';
import {
  cutBeforeOf,
  fabricUseRatio,
  formatLayFabrics,
  remainingToCut,
  requiredFabricIds,
  teamFabricBalance,
} from './layRemaining';

const line = (over: Partial<WorkOrderLine> = {}): WorkOrderLine => ({
  workOrderLineId: 1,
  orderLineId: 10,
  color: 'Đen',
  sizeCode: 'M',
  productComponentMaterialId: null,
  componentName: '',
  plannedQty: 100,
  cutQty: 60,
  handedQty: 0,
  fabricMaterialIds: [1],
  ...over,
});

const layLine = (over: Partial<CuttingLayLine> = {}): CuttingLayLine => ({
  cuttingLayLineId: 1,
  orderLineId: 10,
  productComponentMaterialId: null,
  componentName: null,
  color: 'Đen',
  sizeCode: 'M',
  actualQty: 20,
  ...over,
});

const fabric = (over: Partial<FabricRequirement> = {}): FabricRequirement => ({
  materialId: 1,
  materialCode: 'V01',
  materialName: 'Kaki',
  unit: 'm',
  materialColor: 'Đen',
  issuedQty: 100,
  availableQty: 0,
  receivedQty: 100,
  returnedQty: 0,
  usedQty: 100,
  heldQty: 100,
  cutQty: 60,
  remainingQty: 40,
  unmeasuredLayCount: 0,
  ...over,
});

describe('teamFabricBalance', () => {
  it('bàn mới: còn lại = đang giữ − đã dùng; sau bàn này trừ tiếp số mét nhập', () => {
    expect(teamFabricBalance(fabric(), null, 15)).toEqual({
      held: 100,
      usedBefore: 60,
      left: 40,
      thisLay: 15,
      after: 25,
      unmeasuredLays: 0,
    });
  });

  it('sửa bàn cũ cùng vải: không tính trùng số mét của chính bàn đó', () => {
    const b = teamFabricBalance(
      fabric(),
      {
        fabrics: [
          { materialId: 1, materialCode: 'V01', materialName: '', materialColor: '', usedM: 20 },
        ],
      },
      50,
    );
    expect([b.usedBefore, b.left, b.after]).toEqual([40, 60, 10]);
  });

  it('sửa bàn cũ nhưng đổi sang vải khác: không trừ bàn đó', () => {
    expect(
      teamFabricBalance(
        fabric(),
        {
          fabrics: [
            { materialId: 2, materialCode: 'V02', materialName: '', materialColor: '', usedM: 20 },
          ],
        },
        0,
      ).left,
    ).toBe(40);
  });

  it('đã dùng nhiều hơn đang giữ: còn lại 0, sau bàn này âm (vượt)', () => {
    const b = teamFabricBalance(fabric({ cutQty: 120 }), null, 5);
    expect([b.left, b.after]).toEqual([0, -5]);
  });
});

describe('cutBeforeOf', () => {
  it('bàn mới: đã cắt trước là toàn bộ số đã cắt của lệnh', () => {
    expect(cutBeforeOf(line())).toBe(60);
  });

  it('sửa bàn cũ: trừ số của chính bàn đó, chỉ đúng dòng (cả bộ khác cắt lẻ)', () => {
    const editing = [
      layLine({ actualQty: 22 }),
      layLine({ productComponentMaterialId: 5, actualQty: 7 }),
    ];

    expect(cutBeforeOf(line(), editing)).toBe(38);
  });
});

describe('remainingToCut', () => {
  it('còn cần cắt = kế hoạch − đã cắt trước − số của bàn này; âm là vượt kế hoạch', () => {
    expect(remainingToCut(100, 60, 0)).toBe(40);
    expect(remainingToCut(100, 60, 30)).toBe(10);
    expect(remainingToCut(100, 60, 45)).toBe(-5);
  });
});

describe('requiredFabricIds', () => {
  it('hợp vải các dòng có số lượng; dòng trống / 0 không tính', () => {
    const lines = [
      line({ orderLineId: 10, fabricMaterialIds: [1, 2] }),
      line({ orderLineId: 11, fabricMaterialIds: [1, 3] }),
      line({ orderLineId: 12, fabricMaterialIds: [4] }),
    ];
    expect(requiredFabricIds(lines, { '10:': 5, '11:': 3, '12:': 0 })).toEqual([1, 2, 3]);
    expect(requiredFabricIds(lines, {})).toEqual([]);
  });

  it('dòng cắt bù chỉ cần vải của chi tiết', () => {
    const lines = [line({ productComponentMaterialId: 7, fabricMaterialIds: [2] })];
    expect(requiredFabricIds(lines, { '10:7': 4 })).toEqual([2]);
  });
});

describe('formatLayFabrics', () => {
  it('liệt kê mã vải và số mét; bàn cũ chưa có số mét ghi —', () => {
    const f = (code: string, usedM: number | null) => ({
      materialId: 1,
      materialCode: code,
      materialName: '',
      materialColor: '',
      usedM,
    });
    expect(formatLayFabrics([f('V01', 66), f('V02', null)], String)).toBe('V01: 66; V02: —');
    expect(formatLayFabrics([], String)).toBe('—');
  });
});

describe('fabricUseRatio', () => {
  // kế hoạch 100 cái, định mức 100 m (1 m/cái), đã cắt 60 cái bằng 60 m ở bàn khác.
  const ratio = (qty: number, usedM: number, tol = 5) =>
    fabricUseRatio(1, [line()], { '10:': qty }, undefined, 60, usedM, 100, tol);

  it('mét / sản phẩm đã cắt đúng định mức thì không cảnh báo', () => {
    const r = ratio(20, 20);
    expect(r?.cutQty).toBe(80);
    expect(r?.perUnitM).toBeCloseTo(1);
    expect(r?.normPerUnitM).toBeCloseTo(1);
    expect(r?.overUsed).toBe(false);
  });

  it('trong sai lệch cho phép thì không cảnh báo, vượt thì cảnh báo', () => {
    expect(ratio(20, 23)?.overUsed).toBe(false);
    expect(ratio(20, 30)?.overUsed).toBe(true);
  });

  it('chưa nhập mét, chưa cắt, hoặc không có định mức thì không so được', () => {
    expect(ratio(20, 0)).toBeNull();
    expect(fabricUseRatio(1, [line({ cutQty: 0 })], {}, undefined, 0, 5, 100, 5)).toBeNull();
    expect(fabricUseRatio(1, [line()], { '10:': 20 }, undefined, 60, 20, 0, 5)).toBeNull();
    expect(fabricUseRatio(9, [line()], { '10:': 20 }, undefined, 60, 20, 100, 5)).toBeNull();
  });
});
