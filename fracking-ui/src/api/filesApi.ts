import apiClient from './client';
import type { FileListResponse, UploadResponse } from '../types';

export async function uploadFiles(files: File[]): Promise<UploadResponse> {
  const form = new FormData();
  files.forEach((f) => form.append('files', f));
  const res = await apiClient.post<UploadResponse>('/files/upload', form, {
    headers: { 'Content-Type': 'multipart/form-data' },
  });
  return res.data;
}

export async function getFiles(): Promise<FileListResponse> {
  const res = await apiClient.get<FileListResponse>('/files');
  return res.data;
}

export async function deleteFile(name: string): Promise<void> {
  await apiClient.delete(`/files/${encodeURIComponent(name)}`);
}

export async function clearSession(): Promise<void> {
  await apiClient.delete('/files');
}

export async function getParameters(): Promise<string[]> {
  const res = await apiClient.get<{ parameters: string[] }>('/files/parameters');
  return res.data.parameters;
}
