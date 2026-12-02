import { orderProgressStages, purchaseProgress } from './orderProgress';

const progress = {
  orderedQty: 2000,
  cutQty: 1200,
  issuedToSewingQty: 600,
  finishedQty: 0,
  deliveredQty: 200,
  purchaseCount: 4,
  purchaseDoneCount: 1,
  purchasePct: 62.5,
};

describe('purchaseProgress', () => {
  it('số NVL đã mua đủ trên số NVL cần mua, % theo mức đã mua về', () => {
    expect(purchaseProgress(progress)).toEqual({ done: 1, total: 4, percent: 63 });
  });

  it('chưa mua đủ thì không hiện 100%, mua đủ hết thì 100%', () => {
    expect(purchaseProgress({ ...progress, purchasePct: 99.8 })?.percent).toBe(99);
    expect(purchaseProgress({ ...progress, purchaseDoneCount: 4 })?.percent).toBe(100);
  });

  it('đơn không có NVL phải mua thì không có tiến độ mua', () => {
    expect(purchaseProgress({ ...progress, purchaseCount: 0 })).toBeNull();
  });
});

describe('orderProgressStages', () => {
  it('tính số lượng và % từng chặng so với số đặt', () => {
    expect(orderProgressStages(progress)).toEqual([
      { stage: 'cut', qty: 1200, percent: 60 },
      { stage: 'sew', qty: 600, percent: 30 },
      { stage: 'qc', qty: 0, percent: 0 },
      { stage: 'ship', qty: 200, percent: 10 },
    ]);
  });

  it('chặng gần đủ không làm tròn lên 100%, đủ rồi thì 100%', () => {
    expect(orderProgressStages({ ...progress, cutQty: 1999 })[0]?.percent).toBe(99);
    expect(orderProgressStages({ ...progress, cutQty: 2000 })[0]?.percent).toBe(100);
  });

  it('đơn chưa có số lượng thì 0%', () => {
    const stages = orderProgressStages({ ...progress, orderedQty: 0 });
    expect(stages.every((s) => s.percent === 0)).toBe(true);
  });
});
