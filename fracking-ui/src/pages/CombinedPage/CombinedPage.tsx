import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { useLanguageStore } from '../../store/languageStore';
import { analyzeBreakdownAdvanced } from '../../api/breakdownAdvancedApi';
import { analyzeWavelet, type WaveletAnalyzeResponse } from '../../api/waveletApi';
import type { BreakdownAdvancedResponse } from '../../types';
import './CombinedPage.css';

const WAVELETS = ['db1', 'db2', 'db4', 'db7'];

export default function CombinedPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const lang = useLanguageStore((s) => s.lang);
  const isUk = lang === 'uk';

  const [selectedFile, setSelectedFile] = useState('');
  const [wavelet, setWavelet] = useState('db7');
  const [dwtLevel, setDwtLevel] = useState(3);
  const [zThreshold, setZThreshold] = useState(4.0);
  const [showDarcy, setShowDarcy] = useState(true);
  const [showDwt, setShowDwt] = useState(true);

  const [darcyData, setDarcyData] = useState<BreakdownAdvancedResponse | null>(null);
  const [dwtData, setDwtData] = useState<WaveletAnalyzeResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (loadedFiles.length > 0 && !selectedFile) {
      setSelectedFile(loadedFiles[0].name);
    }
  }, [loadedFiles, selectedFile]);

  async function handleAnalyze() {
    if (!selectedFile) return;
    setLoading(true);
    setError(null);
    try {
      const [darcyRes, dwtRes] = await Promise.all([
        analyzeBreakdownAdvanced({ fileName: selectedFile, usePermeabilityModel: true }),
        analyzeWavelet({
          fileName: selectedFile,
          parameter: 'TrPress',
          wavelet,
          maxLevel: Math.max(dwtLevel, 5),
          anomalyZThreshold: zThreshold,
        }),
      ]);
      setDarcyData(darcyRes);
      setDwtData(dwtRes);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : (isUk ? 'Помилка аналізу' : 'Analysis error'));
    } finally {
      setLoading(false);
    }
  }

  if (loadedFiles.length === 0) {
    return (
      <div className="combined-page empty-state">
        <p>
          {isUk ? 'Файли не завантажені. Перейдіть на ' : 'No files loaded. Go to '}
          <a href="/">{isUk ? 'Головну' : 'Home'}</a>.
        </p>
      </div>
    );
  }

  const darcyBreakdowns = darcyData?.breakdowns.filter((b) => !b.isTooSmall) ?? [];
  const dwtAnomalies = dwtData?.anomalies.filter((a) => a.level === dwtLevel) ?? [];

  // Map Darcy breakdown startTime (seconds) to nearest category in dwtData.times
  const darcyAnnotations = (showDarcy && darcyData && dwtData)
    ? darcyBreakdowns.map((b) => {
        const ratio = darcyData.times.length > 1
          ? (b.startTime - darcyData.times[0]) / (darcyData.times[darcyData.times.length - 1] - darcyData.times[0])
          : 0;
        const idx = Math.max(0, Math.min(dwtData.times.length - 1, Math.round(ratio * (dwtData.times.length - 1))));
        return {
          x: dwtData.times[idx],
          borderColor: '#dc3545',
          strokeDashArray: 0,
          label: {
            text: isUk ? 'Дарсі' : 'Darcy',
            style: { color: '#fff', background: '#dc3545', fontSize: '10px' },
          },
        };
      })
    : [];

  const dwtAnnotations = (showDwt && dwtData)
    ? dwtAnomalies.map((a) => ({
        x: a.time,
        borderColor: '#4363d8',
        strokeDashArray: 4,
        label: {
          text: `DWT d${a.level}`,
          orientation: 'horizontal',
          position: 'bottom' as const,
          style: { color: '#fff', background: '#4363d8', fontSize: '10px' },
        },
      }))
    : [];

  const detailSeries = dwtData?.details[String(dwtLevel)] ?? [];
  const series = dwtData ? [
    { name: 'TrPress', data: dwtData.originalSignal },
    ...(showDwt && detailSeries.length > 0 ? [{ name: `DWT d${dwtLevel}`, data: detailSeries }] : []),
  ] : [];

  const chartOptions: ApexOptions | null = dwtData ? {
    chart: {
      type: 'line',
      height: '100%',
      toolbar: { show: true },
      animations: { enabled: false },
      background: '#ffffff',
    },
    theme: { mode: 'light' },
    stroke: { curve: 'straight', width: [2, 1.5] },
    colors: ['#000000', '#4363d8'],
    xaxis: {
      categories: dwtData.times,
      tickAmount: 10,
      labels: { rotate: -30, style: { fontSize: '10px', colors: '#333' } },
    },
    yaxis: [
      {
        seriesName: 'TrPress',
        title: { text: isUk ? 'Тиск (PSI)' : 'Pressure (PSI)', style: { color: '#000000' } },
        labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString() },
      },
      ...(showDwt && detailSeries.length > 0 ? [{
        seriesName: `DWT d${dwtLevel}`,
        opposite: true,
        title: { text: `DWT d${dwtLevel}`, style: { color: '#4363d8' } },
        labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#4363d8' } },
      }] : []),
    ],
    annotations: {
      xaxis: [...darcyAnnotations, ...dwtAnnotations],
    },
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#333' } },
    grid: { borderColor: '#d9d9d9' },
  } : null;

  return (
    <div className="combined-page">
      <div className="combined-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Файл' : 'File'}</label>
          <select value={selectedFile} onChange={(e) => setSelectedFile(e.target.value)}>
            {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Вейвлет (Daubechies)' : 'Wavelet (Daubechies)'}</label>
          <select value={wavelet} onChange={(e) => setWavelet(e.target.value)}>
            {WAVELETS.map((w) => <option key={w} value={w}>{w}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Рівень DWT' : 'DWT Level'}</label>
          <input
            type="number"
            min={1}
            max={8}
            value={dwtLevel}
            onChange={(e) => setDwtLevel(Math.max(1, Math.min(8, Number(e.target.value) || 1)))}
          />
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Поріг DWT (Z-score)' : 'DWT Threshold (Z-score)'}</label>
          <input
            type="number"
            min={1}
            max={20}
            step={0.5}
            value={zThreshold}
            onChange={(e) => setZThreshold(Number(e.target.value) || 4)}
          />
        </div>

        <div className="sidebar-section">
          <label className="param-item">
            <input type="checkbox" checked={showDarcy} onChange={(e) => setShowDarcy(e.target.checked)} />
            <span>{isUk ? 'Показати тріщини Дарсі' : 'Show Darcy Fractures'}</span>
          </label>
          <label className="param-item">
            <input type="checkbox" checked={showDwt} onChange={(e) => setShowDwt(e.target.checked)} />
            <span>{isUk ? 'Показати аномалії DWT' : 'Show DWT Anomalies'}</span>
          </label>
        </div>

        <button className="btn-primary" onClick={handleAnalyze} disabled={loading}>
          {loading ? (isUk ? 'Аналіз...' : 'Analyzing...') : (isUk ? 'Аналізувати' : 'Analyze')}
        </button>
      </div>

      <div className="combined-main">
        {error && <div className="error-banner">{error}</div>}
        {dwtData && chartOptions ? (
          <>
            <div className="combined-metrics">
              <div className="metric-card">
                <span className="metric-label">{isUk ? 'Тріщини (Дарсі)' : 'Fractures (Darcy)'}</span>
                <span className="metric-value" style={{ color: '#dc3545' }}>{darcyBreakdowns.length}</span>
              </div>
              <div className="metric-card">
                <span className="metric-label">{isUk ? `Аномалії (DWT d${dwtLevel})` : `Anomalies (DWT d${dwtLevel})`}</span>
                <span className="metric-value" style={{ color: '#4363d8' }}>{dwtAnomalies.length}</span>
              </div>
            </div>
            <div className="combined-chart-wrap">
              <ReactApexChart options={chartOptions} series={series} type="line" width="100%" height="100%" />
            </div>
          </>
        ) : (
          <div className="empty-chart">
            {isUk ? 'Оберіть файл і натисніть «Аналізувати»' : 'Select a file and click "Analyze"'}
          </div>
        )}
      </div>
    </div>
  );
}
