import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import type { FileInfoDto, GammaRayFileInfo } from '../types';

interface SessionStore {
  sessionId: string;
  loadedFiles: FileInfoDto[];
  gammaFiles: GammaRayFileInfo[];
  favorableConditions: Record<string, number> | null;
  setLoadedFiles: (files: FileInfoDto[]) => void;
  addFiles: (files: FileInfoDto[]) => void;
  removeFile: (name: string) => void;
  addGammaFiles: (files: GammaRayFileInfo[]) => void;
  removeGammaFile: (name: string) => void;
  setGammaFiles: (files: GammaRayFileInfo[]) => void;
  setFavorableConditions: (conds: Record<string, number>) => void;
  clearAll: () => void;
}

export const useSessionStore = create<SessionStore>()(
  persist(
    (set) => ({
      sessionId: crypto.randomUUID(),
      loadedFiles: [],
      gammaFiles: [],
      favorableConditions: null,

      setLoadedFiles: (files) => set({ loadedFiles: files }),

      addFiles: (files) =>
        set((state) => {
          const existing = new Map(state.loadedFiles.map((f) => [f.name, f]));
          files.forEach((f) => existing.set(f.name, f));
          return { loadedFiles: Array.from(existing.values()) };
        }),

      removeFile: (name) =>
        set((state) => ({
          loadedFiles: state.loadedFiles.filter((f) => f.name !== name),
        })),

      addGammaFiles: (files) =>
        set((state) => {
          const existing = new Map(state.gammaFiles.map((f) => [f.name, f]));
          files.forEach((f) => existing.set(f.name, f));
          return { gammaFiles: Array.from(existing.values()) };
        }),

      removeGammaFile: (name) =>
        set((state) => ({
          gammaFiles: state.gammaFiles.filter((f) => f.name !== name),
        })),

      setGammaFiles: (files) => set({ gammaFiles: files }),

      setFavorableConditions: (conds) => set({ favorableConditions: conds }),

      clearAll: () =>
        set({ loadedFiles: [], gammaFiles: [], favorableConditions: null }),
    }),
    { name: 'fracking-session' }
  )
);
