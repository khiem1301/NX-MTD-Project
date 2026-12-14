import { act, render, screen } from '@testing-library/react';
import { useRouteError } from 'react-router-dom';
import { MESSAGES } from '@/constants/messages';
import { reloadPage } from '@/utils/chunkReload';
import { RouteErrorScreen } from './RouteErrorScreen';

jest.mock('react-router-dom', () => ({ useRouteError: jest.fn() }));
jest.mock('@/utils/chunkReload', () => ({
  ...jest.requireActual('@/utils/chunkReload'),
  reloadPage: jest.fn(),
}));

const CHUNK_ERROR = new TypeError('Failed to fetch dynamically imported module: /assets/A.js');
const setOnline = (value: boolean) => {
  jest.spyOn(navigator, 'onLine', 'get').mockReturnValue(value);
};

describe('RouteErrorScreen', () => {
  beforeEach(() => {
    jest.clearAllMocks();
    jest.restoreAllMocks();
    sessionStorage.clear();
    (useRouteError as jest.Mock).mockReturnValue(CHUNK_ERROR);
  });

  it('RouteErrorScreen_ChunkErrorOnline_ReloadsOnlyOnce', () => {
    render(<RouteErrorScreen />).unmount();
    render(<RouteErrorScreen />);

    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('RouteErrorScreen_Offline_WaitsThenReloadsWhenOnline', () => {
    setOnline(false);
    render(<RouteErrorScreen />);
    expect(screen.getByText(MESSAGES.common.routeError.offline.title)).toBeInTheDocument();
    expect(reloadPage).not.toHaveBeenCalled();

    setOnline(true);
    act(() => {
      window.dispatchEvent(new Event('online'));
    });

    expect(reloadPage).toHaveBeenCalledTimes(1);
  });

  it('RouteErrorScreen_OtherError_DoesNotReload', () => {
    (useRouteError as jest.Mock).mockReturnValue(new Error('boom'));
    render(<RouteErrorScreen />);

    expect(screen.getByText(MESSAGES.common.routeError.unknown.title)).toBeInTheDocument();
    expect(reloadPage).not.toHaveBeenCalled();
  });
});
