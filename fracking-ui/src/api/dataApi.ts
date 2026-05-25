import apiClient from './client';
import type { DataResponse, GammaDataResponse } from '../types';

export async function getData(
  fileName: string,
  page = 1,
  pageSize = 100
): Promise<DataResponse> {
  const res = await apiClient.get<DataResponse>(
    `/data/${encodeURIComponent(fileName)}`,
    { params: { page, pageSize } }
  );
  return res.data;
}

export async function getGammaData(
  fileName: string,
  page = 1,
  pageSize = 100
): Promise<GammaDataResponse> {
  const res = await apiClient.get<GammaDataResponse>(
    `/data/gamma/${encodeURIComponent(fileName)}`,
    { params: { page, pageSize } }
  );
  return res.data;
}
