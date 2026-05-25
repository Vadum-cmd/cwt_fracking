import apiClient from './client';
import type { AnalyzeFavorableResponse, CompareResponse } from '../types';

export async function analyzeFavorable(
  trainingFileNames: string[]
): Promise<AnalyzeFavorableResponse> {
  const res = await apiClient.post<AnalyzeFavorableResponse>(
    '/compare/analyze-favorable',
    { trainingFileNames }
  );
  return res.data;
}

export async function applyConditions(
  targetFileName: string
): Promise<CompareResponse> {
  const res = await apiClient.post<CompareResponse>('/compare/apply', {
    targetFileName,
  });
  return res.data;
}
