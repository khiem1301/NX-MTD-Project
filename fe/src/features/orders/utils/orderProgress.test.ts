import { orderProgressStages, materialProgress } from './orderProgress';

const progress = {
  orderedQty: 2000,
  cutQty: 1200,
  issuedToSewingQty: 600,
  finishedQty: 0,
  deliveredQty: 200,
  materialCount: 4,
  materialDoneCount: 1,
  materialPct: 62.5,
};

describe('materialProgress', () => {
  it('số NVL đã nhập đủ trên số NVL cần, % theo mức đã nhập', () => {
    expect(materialProgress(progress)).toEqual({ done: 1, total: 4, percent: 63 });
  });

  it('chưa nhập đủ thì không hiện 100%, đủ hết thì 100%', () => {
    expect(materialProgress({ ...progress, materialPct: 99.8 })?.percent).toBe(99);
    expect(materialProgress({ ...progress, materialDoneCount: 4 })?.percent).toBe(100);
  });

  it('đơn chưa khai NVL thì không có tiến độ NVL', () => {
    expect(materialProgress({ ...progress, materialCount: 0 })).toBeNull();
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
