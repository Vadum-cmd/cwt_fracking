import { NavLink } from 'react-router-dom';
import { useSessionStore } from '../../store/sessionStore';
import './Navbar.css';

export default function Navbar() {
  const fileCount = useSessionStore((s) => s.loadedFiles.length);

  return (
    <nav className="navbar">
      <div className="navbar-brand">Fracking Аналізатор</div>
      <div className="navbar-links">
        <NavLink to="/" end className={({ isActive }) => isActive ? 'active' : ''}>
          Головна {fileCount > 0 && <span className="badge">{fileCount}</span>}
        </NavLink>
        <NavLink to="/data" className={({ isActive }) => isActive ? 'active' : ''}>
          Дані
        </NavLink>
        <NavLink to="/graph" className={({ isActive }) => isActive ? 'active' : ''}>
          Графіки
        </NavLink>
        <NavLink to="/compare" className={({ isActive }) => isActive ? 'active' : ''}>
          Порівняння
        </NavLink>
        <NavLink to="/breakdown" className={({ isActive }) => isActive ? 'active' : ''}>
          Тріщини+
        </NavLink>
        <NavLink to="/depth-shifting" className={({ isActive }) => isActive ? 'active' : ''}>
          Зсув глибин
        </NavLink>
        {/* <NavLink to="/formation-picking" className={({ isActive }) => isActive ? 'active' : ''}>
          Кореляція пластів
        </NavLink> */}
      </div>
    </nav>
  );
}
