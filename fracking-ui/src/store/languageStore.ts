import { create } from 'zustand';

export type Language = 'uk' | 'en';

interface LanguageState {
  lang: Language;
  setLang: (lang: Language) => void;
  toggleLang: () => void;
}

const savedLang = (localStorage.getItem('app_lang') as Language) || 'uk';

export const useLanguageStore = create<LanguageState>((set) => ({
  lang: savedLang,
  setLang: (lang) => {
    localStorage.setItem('app_lang', lang);
    set({ lang });
  },
  toggleLang: () =>
    set((s) => {
      const next: Language = s.lang === 'uk' ? 'en' : 'uk';
      localStorage.setItem('app_lang', next);
      return { lang: next };
    }),
}));
