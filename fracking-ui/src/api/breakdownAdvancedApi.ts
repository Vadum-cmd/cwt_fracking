import apiClient from './client';
import type { BreakdownAdvancedRequest, BreakdownAdvancedResponse } from '../types';

export async function analyzeBreakdownAdvanced(
  req: BreakdownAdvancedRequest
): Promise<BreakdownAdvancedResponse> {
  const res = await apiClient.post<BreakdownAdvancedResponse>(
    '/breakdown-advanced/analyze',
    req
  );
  return res.data;
}
