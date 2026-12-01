import { useQuery } from '@tanstack/react-query';
import { productionApi } from '../api/productionApi';
import { pieceRatesKey } from './productionKeys';
import type { PieceRateQuery, PieceRateRole } from '../types';

// ---------- Lịch sử đơn giá của công đoạn ----------

export const usePieceRates = (role: PieceRateRole, query: PieceRateQuery) =>
  useQuery({
    queryKey: [...pieceRatesKey, role, query],
    queryFn: () => productionApi.listPieceRates(role, query),
  });
