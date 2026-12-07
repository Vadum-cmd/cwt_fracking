import { BrowserRouter, Routes, Route } from 'react-router-dom';
import Navbar from './components/Layout/Navbar';
import MainPage from './pages/MainPage/MainPage';
import DataViewPage from './pages/DataViewPage/DataViewPage';
import GraphPage from './pages/GraphPage/GraphPage';
import BreakdownAdvancedPage from './pages/BreakdownAdvancedPage/BreakdownAdvancedPage';
import WaveletPage from './pages/WaveletPage/WaveletPage';
import CombinedPage from './pages/CombinedPage/CombinedPage';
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
        <Route path="/breakdown" element={<BreakdownAdvancedPage />} />
        <Route path="/wavelet" element={<WaveletPage />} />
        <Route path="/combined" element={<CombinedPage />} />
        {/* <Route path="/formation-picking" element={<FormationPickingPage />} /> */}
      </Routes>
    </BrowserRouter>
  );
}

export default App;
