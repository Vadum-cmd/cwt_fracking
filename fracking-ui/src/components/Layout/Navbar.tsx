import { NavLink } from 'react-router-dom';
import { useSessionStore } from '../../store/sessionStore';
import { useLanguageStore } from '../../store/languageStore';
import { useT } from '../../i18n/translations';
import './Navbar.css';

export default function Navbar() {
  const fileCount = useSessionStore((s) => s.loadedFiles.length);
  const { lang, toggleLang } = useLanguageStore();
  const t = useT(lang).nav;

  return (
    <nav className="navbar">
      <div className="navbar-brand">{t.brand}</div>
      <div className="navbar-links">
        <NavLink to="/" end className={({ isActive }) => isActive ? 'active' : ''}>
          {t.home} {fileCount > 0 && <span className="badge">{fileCount}</span>}
        </NavLink>
        <NavLink to="/data" className={({ isActive }) => isActive ? 'active' : ''}>
          {t.data}
        </NavLink>
        <NavLink to="/graph" className={({ isActive }) => isActive ? 'active' : ''}>
          {t.graph}
        </NavLink>
        <NavLink to="/breakdown" className={({ isActive }) => isActive ? 'active' : ''}>
          {t.breakdown}
        </NavLink>
        <NavLink to="/wavelet" className={({ isActive }) => isActive ? 'active' : ''}>
          {t.wavelet}
        </NavLink>
        <NavLink to="/combined" className={({ isActive }) => isActive ? 'active' : ''}>
          {t.combined}
        </NavLink>
      </div>
      <button
        type="button"
        className="navbar-lang-btn"
        onClick={toggleLang}
        title={lang === 'uk' ? 'Switch to English' : 'Перемкнути на українську'}
      >
        {t.langBtn}
      </button>
    </nav>
  );
}
