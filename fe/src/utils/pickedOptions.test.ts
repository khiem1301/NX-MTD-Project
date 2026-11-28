import { withoutPicked } from './pickedOptions';

describe('withoutPicked', () => {
  const options = [{ value: 1 }, { value: 2 }, { value: 3 }];

  it('bỏ mục đã chọn ở dòng khác, giữ mục của chính dòng', () => {
    expect(withoutPicked(options, [1, 2, undefined], 2)).toEqual([{ value: 2 }, { value: 3 }]);
  });

  it('dòng chưa chọn thì chỉ bỏ các mục đã chọn nơi khác', () => {
    expect(withoutPicked(options, [3], undefined)).toEqual([{ value: 1 }, { value: 2 }]);
  });
});
