jest.mock('@/services/env', () => ({ env: { apiBaseUrl: 'http://localhost' } }));

import { parseSseChunk } from './realtime';

describe('parseSseChunk', () => {
  it('tách các sự kiện đã nhận đủ, bỏ dòng chú thích, giữ phần dở cho lần sau', () => {
    const first = parseSseChunk(
      ': connected\n\nevent: changed\ndata: {"entities":["Team"]}\n\nevent: noti',
    );

    expect(first.events).toEqual(['changed']);
    expect(first.rest).toBe('event: noti');

    const second = parseSseChunk(`${first.rest}fication\ndata: {}\n\n: ping\n\n`);

    expect(second.events).toEqual(['notification']);
    expect(second.rest).toBe('');
  });

  it('chấp nhận xuống dòng kiểu CRLF', () => {
    expect(parseSseChunk('event: changed\r\ndata: {}\r\n\r\n').events).toEqual(['changed']);
  });
});
