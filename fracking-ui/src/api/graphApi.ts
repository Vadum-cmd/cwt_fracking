import apiClient from './client';
import type { GraphResponse } from '../types';

export async function getGraphData(
  fileName: string,
  parameters: string[],
  maxPoints = 200
): Promise<GraphResponse> {
  const res = await apiClient.get<GraphResponse>(
    `/graph/${encodeURIComponent(fileName)}`,
    { params: { parameters: parameters.join(','), maxPoints } }
  );
  return res.data;
}
