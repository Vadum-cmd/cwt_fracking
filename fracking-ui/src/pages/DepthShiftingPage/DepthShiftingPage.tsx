import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { runDepthShifting } from '../../api/depthShiftingApi';
import type { DepthShiftingResponse } from '../../types';
import './DepthShiftingPage.css';

export default function DepthShiftingPage() {
  const gammaFiles = useSessionStore((s) => s.gammaFiles);
  const [srcFile, setSrcFile] = useState('');
  const [tgtFile, setTgtFile] = useState('');
  const [betaMax, setBetaMax] = useState(20);
  const [betaStep, setBetaStep] = useState(5);
  const [betaDerivativeMax, setBetaDerivativeMax] = useState(0.5);
  const [betaLocalHalf, setBetaLocalHalf] = useState(3);
  const [betaValueStep, setBetaValueStep] = useState(5);
  const [betaStepCount, setBetaStepCount] = useState(1);
  const [isReverse, setIsReverse] = useState(false);
  const [maxPoints, setMaxPoints] = useState(300);
  const [data, setData] = useState<DepthShiftingResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (gammaFiles.length > 0) {
      if (!srcFile) setSrcFile(gammaFiles[0].name);
      if (!tgtFile) setTgtFile(gammaFiles[gammaFiles.length > 1 ? 1 : 0].name);
    }
  }, [gammaFiles, srcFile, tgtFile]);

  async function handleRun() {
    if (!srcFile || !tgtFile) return;
    setLoading(true);
    setError(null);
    try {
      const result = await runDepthShifting({
        sourceFileName: srcFile,
        targetFileName: tgtFile,
        betaMax,
        betaStep,
        betaDerivativeMax,
        betaLocalHalfIntervalCount: betaLocalHalf,
        betaValueStepCount: betaValueStep,
        betaStepCount,
        isReverse,
        maxPoints,
      });
      setData(result);
    } catch {
      setError('Помилка зсуву глибини');
    } finally {
      setLoading(false);
    }
  }

  const mainOptions: ApexOptions | null = data ? {
    chart: { type: 'line', height: '100%', toolbar: { show: true }, animations: { enabled: false }, background: '#0d0d1a' },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: [2, 2, 2] },
    xaxis: {
      type: 'numeric',
      tickAmount: 10,
      labels: { formatter: (v) => Number(v).toFixed(1), rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: { labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#aaa' } } },
    colors: ['#007acc', '#28a745', '#f0a500'],
    tooltip: { shared: false, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
  } : null;

  const mainSeries = data ? [
    { name: `Джерело GR`, data: data.sourceX.map((x, i) => ({ x, y: data.sourceY[i] })) },
    { name: `Ціль GR`, data: data.targetX.map((x, i) => ({ x, y: data.targetY[i] })) },
    { name: `Зміщений GR`, data: data.shiftedX.map((x, i) => ({ x, y: data.sourceY[i] })) },
  ] : [];

  const betaOptions: ApexOptions | null = data && data.betaX.length > 0 ? {
    chart: { type: 'line', height: '100%', toolbar: { show: false }, animations: { enabled: false }, background: '#0d0d1a' },
    theme: { mode: 'dark' },
    stroke: { curve: 'straight', width: [2, 2] },
    xaxis: {
      type: 'numeric',
      tickAmount: 8,
      labels: { formatter: (v) => Number(v).toFixed(0), rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: [
      { seriesName: 'Beta', labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#17a2b8' } }, title: { text: 'Зсув (м)', style: { color: '#17a2b8' } } },
      { seriesName: 'dBeta/dx', opposite: true, labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#dc3545' } }, title: { text: 'Похідна', style: { color: '#dc3545' } } },
    ],
    colors: ['#17a2b8', '#dc3545'],
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
  } : null;

  const betaSeries = data ? [
    { name: 'Beta', data: data.betaX.map((x, i) => ({ x, y: data.betaY[i] })) },
    { name: 'dBeta/dx', data: data.betaDerivativeX.map((x, i) => ({ x, y: data.betaDerivativeY[i] })) },
  ] : [];

  if (gammaFiles.length === 0) {
    return (
      <div className="ds-page empty-state">
        <p>Файли гамма-каротажу не завантажені. Перейдіть на <a href="/">Головну</a>.</p>
      </div>
    );
  }

  return (
    <div className="ds-page">
      <div className="ds-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">Джерело</label>
          <select value={srcFile} onChange={(e) => setSrcFile(e.target.value)} className="select">
            {gammaFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Ціль</label>
          <select value={tgtFile} onChange={(e) => setTgtFile(e.target.value)} className="select">
            {gammaFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Параметри зсуву</label>
          <div className="param-grid">
            <NumField label="Макс. зсув (м)" value={betaMax} onChange={setBetaMax} />
            <NumField label="Крок сітки зсуву (м)" value={betaStep} onChange={setBetaStep} />
            <NumField label="Макс. похідна зсуву" value={betaDerivativeMax} onChange={setBetaDerivativeMax} step={0.01} />
            <NumField label="Напів-інтервал локалізації" value={betaLocalHalf} onChange={setBetaLocalHalf} />
            <NumField label="Кроків перебору зсуву" value={betaValueStep} onChange={setBetaValueStep} />
            <NumField label="Крок оптимізації" value={betaStepCount} onChange={setBetaStepCount} />
            <NumField label="Макс. точок графіку" value={maxPoints} onChange={setMaxPoints} />
          </div>
          <label className="param-item mt-8">
            <input type="checkbox" checked={isReverse} onChange={(e) => setIsReverse(e.target.checked)} />
            <span>Зворотний напрям</span>
          </label>
        </div>

        <button className="btn-primary" onClick={handleRun} disabled={loading}>
          {loading ? 'Обчислення...' : 'Запустити'}
        </button>
      </div>

      <div className="ds-main">
        {error && <div className="error-banner">{error}</div>}
        {loading ? (
          <div className="spinner-center"><div className="spinner" /></div>
        ) : data ? (
          <>
            <div className="chart-block">
              <div className="chart-title">Криві до та після зсуву</div>
              <div className="chart-wrap">
                <div className="chart-rotate-wrapper">
                  <ReactApexChart options={mainOptions!} series={mainSeries} type="line" height="100%" />
                </div>
              </div>
            </div>
            {data.betaX.length > 0 && (
              <div className="chart-block chart-block-small">
                <div className="chart-title">Функція зсуву Beta(x)</div>
                <div className="chart-wrap-small">
                  <ReactApexChart options={betaOptions!} series={betaSeries} type="line" height="100%" />
                </div>
              </div>
            )}
          </>
        ) : (
          <div className="empty-chart">Оберіть файли та натисніть «Запустити»</div>
        )}
      </div>
    </div>
  );
}

function NumField({
  label, value, onChange, step = 1,
}: {
  label: string; value: number; onChange: (v: number) => void; step?: number;
}) {
  return (
    <label className="num-field">
      <span>{label}</span>
      <input
        type="number"
        value={value}
        step={step}
        onChange={(e) => onChange(parseFloat(e.target.value) || 0)}
      />
    </label>
  );
}
