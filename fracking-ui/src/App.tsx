import { BrowserRouter, Routes, Route } from 'react-router-dom';
import Navbar from './components/Layout/Navbar';
import MainPage from './pages/MainPage/MainPage';
import DataViewPage from './pages/DataViewPage/DataViewPage';
import GraphPage from './pages/GraphPage/GraphPage';
import ComparePage from './pages/ComparePage/ComparePage';
import BreakdownAdvancedPage from './pages/BreakdownAdvancedPage/BreakdownAdvancedPage';
import DepthShiftingPage from './pages/DepthShiftingPage/DepthShiftingPage';
// import FormationPickingPage from './pages/FormationPickingPage/FormationPickingPage';
import './App.css';

function App() {
  return (
    <BrowserRouter>
      <Navbar />
      <Routes>
        <Route path="/" element={<MainPage />} />
        <Route path="/data" element={<DataViewPage />} />
        <Route path="/graph" element={<GraphPage />} />
        <Route path="/compare" element={<ComparePage />} />
        <Route path="/breakdown" element={<BreakdownAdvancedPage />} />
        <Route path="/depth-shifting" element={<DepthShiftingPage />} />
        {/* <Route path="/formation-picking" element={<FormationPickingPage />} /> */}
      </Routes>
    </BrowserRouter>
  );
}

export default App;
