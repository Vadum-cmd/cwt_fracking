import apiClient from './client';
import type { DepthShiftingRequest, DepthShiftingResponse } from '../types';

export async function runDepthShifting(
  req: DepthShiftingRequest
): Promise<DepthShiftingResponse> {
  const res = await apiClient.post<DepthShiftingResponse>(
    '/depth-shifting/shift',
    req
  );
  return res.data;
}
