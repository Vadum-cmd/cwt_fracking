import apiClient from './client';

export interface WaveletAnalyzeRequest {
  fileName: string;
  parameter?: string;
  wavelet?: string;
  maxLevel?: number;
  anomalyZThreshold?: number;
}

export interface WaveletAnomalyDto {
  index: number;
  time: string;
  level: number;
  value: number;
  zScore: number;
}

export interface WaveletAnalyzeResponse {
  times: string[];
  originalSignal: number[];
  approximation: number[];
  details: Record<string, number[]>;
  anomalies: WaveletAnomalyDto[];
}

export async function analyzeWavelet(req: WaveletAnalyzeRequest): Promise<WaveletAnalyzeResponse> {
  const res = await apiClient.post<WaveletAnalyzeResponse>('/wavelet/analyze', req);
  return res.data;
}
