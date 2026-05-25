import apiClient from './client';
import type { FormationPickingRequest, FormationPickingResponse } from '../types';

export async function runFormationPicking(
  req: FormationPickingRequest
): Promise<FormationPickingResponse> {
  const res = await apiClient.post<FormationPickingResponse>(
    '/formation-picking/correlate',
    req
  );
  return res.data;
}
