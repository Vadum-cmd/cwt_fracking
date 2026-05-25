import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { runFormationPicking } from '../../api/formationPickingApi';
import type { FormationPickingResponse } from '../../types';
import './FormationPickingPage.css';

export default function FormationPickingPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const [srcFile, setSrcFile] = useState('');
  const [tgtFile, setTgtFile] = useState('');
  const [depthStep, setDepthStep] = useState(0.1);
  const [sigmaFt, setSigmaFt] = useState(3);
  const [maxLagFt, setMaxLagFt] = useState(6);
  const [cuttingFt, setCuttingFt] = useState(2);
  const [drawStep, setDrawStep] = useState(5);
  const [data, setData] = useState<FormationPickingResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showCorrelLines, setShowCorrelLines] = useState(true);

  useEffect(() => {
    if (loadedFiles.length > 0) {
      if (!srcFile) setSrcFile(loadedFiles[0].name);
      if (!tgtFile) setTgtFile(loadedFiles[loadedFiles.length > 1 ? 1 : 0].name);
    }
  }, [loadedFiles, srcFile, tgtFile]);

  async function handleRun() {
    if (!srcFile || !tgtFile) return;
    setLoading(true);
    setError(null);
    try {
      const result = await runFormationPicking({
        sourceFileName: srcFile,
        targetFileName: tgtFile,
        depthStepFt: depthStep,
        sigmaFt,
        maxLagFt,
        cuttingFt,
        drawStep,
      });
      setData(result);
    } catch {
      setError('Помилка кореляції пластів');
    } finally {
      setLoading(false);
    }
  }

  // Build GR chart series: source, target, shifted source
  const grOptions: ApexOptions | null = data ? {
    chart: {
      type: 'line',
      height: '100%',
      toolbar: { show: true },
      animations: { enabled: false },
      background: '#0d0d1a',
    },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: [2, 2, 1] },
    xaxis: {
      type: 'numeric',
      tickAmount: 10,
      title: { text: 'Глибина (ft)', style: { color: '#888' } },
      labels: { formatter: (v) => Number(v).toFixed(1), rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: { labels: { style: { colors: '#aaa' } }, title: { text: 'GR', style: { color: '#888' } } },
    colors: ['#007acc', '#28a745', '#f0a50088'],
    tooltip: { shared: false, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
    annotations: showCorrelLines && data.correlationLines.length > 0
      ? {
          xaxis: data.correlationLines.slice(0, 50).map((pt) => ({
            x: pt.sourceDepth,
            borderColor: '#ffffff22',
            borderWidth: 1,
          })),
        }
      : {},
  } : null;

  const grSeries = data ? [
    { name: `Джерело (${srcFile})`, data: data.sourceDepth.map((x, i) => ({ x, y: data.sourceGr[i] })) },
    { name: `Ціль (${tgtFile})`, data: data.targetDepth.map((x, i) => ({ x, y: data.targetGr[i] })) },
    { name: 'Зміщений джерело', data: data.shiftedDepth.map((x, i) => ({ x, y: data.shiftedGr[i] })) },
  ] : [];

  // Quality chart
  const qualOptions: ApexOptions | null = data && data.qualityX.length > 0 ? {
    chart: { type: 'area', height: '100%', toolbar: { show: false }, animations: { enabled: false }, background: '#0d0d1a' },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: 2 },
    fill: { type: 'gradient', gradient: { shadeIntensity: 1, opacityFrom: 0.4, opacityTo: 0.05 } },
    xaxis: {
      type: 'numeric',
      tickAmount: 8,
      labels: { formatter: (v) => Number(v).toFixed(1), rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: { min: 0, max: 1, labels: { style: { colors: '#aaa' } } },
    colors: ['#17a2b8'],
    tooltip: { shared: false, intersect: false },
    legend: { show: false },
    grid: { borderColor: '#333' },
  } : null;

  const qualSeries = data ? [
    { name: 'Якість', data: data.qualityX.map((x, i) => ({ x, y: data.qualityY[i] })) },
  ] : [];

  if (loadedFiles.length === 0) {
    return (
      <div className="fp-page empty-state">
        <p>Файли не завантажені. Перейдіть на <a href="/">Головну</a>.</p>
      </div>
    );
  }

  return (
    <div className="fp-page">
      <div className="fp-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">Свердловина-джерело</label>
          <select value={srcFile} onChange={(e) => setSrcFile(e.target.value)} className="select">
            {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Свердловина-ціль</label>
          <select value={tgtFile} onChange={(e) => setTgtFile(e.target.value)} className="select">
            {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Параметри кореляції</label>
          <div className="param-grid">
            <NumField label="Крок глибини (ft)" value={depthStep} onChange={setDepthStep} step={0.01} />
            <NumField label="Sigma (ft)" value={sigmaFt} onChange={setSigmaFt} step={0.5} />
            <NumField label="Макс. лаг (ft)" value={maxLagFt} onChange={setMaxLagFt} step={0.5} />
            <NumField label="Відсічення (ft)" value={cuttingFt} onChange={setCuttingFt} step={0.5} />
            <NumField label="Крок малювання" value={drawStep} onChange={setDrawStep} />
          </div>
          <label className="param-item mt-8">
            <input type="checkbox" checked={showCorrelLines} onChange={(e) => setShowCorrelLines(e.target.checked)} />
            <span>Показати лінії кореляції</span>
          </label>
        </div>

        <button className="btn-primary" onClick={handleRun} disabled={loading}>
          {loading ? 'Обчислення...' : 'Корелювати'}
        </button>

        {data && (
          <div className="sidebar-section info-panel">
            <div className="info-row"><span>Точок джерела:</span><span>{data.sourceDepth.length}</span></div>
            <div className="info-row"><span>Точок цілі:</span><span>{data.targetDepth.length}</span></div>
            <div className="info-row"><span>Ліній кореляції:</span><span>{data.correlationLines.length}</span></div>
          </div>
        )}
      </div>

      <div className="fp-main">
        {error && <div className="error-banner">{error}</div>}
        {loading ? (
          <div className="spinner-center"><div className="spinner" /></div>
        ) : data ? (
          <>
            <div className="chart-block">
              <div className="chart-title">Криві ГК (гамма-каротаж)</div>
              <div className="chart-wrap">
                <ReactApexChart options={grOptions!} series={grSeries} type="line" height="100%" />
              </div>
            </div>
            {data.qualityX.length > 0 && (
              <div className="chart-block chart-block-small">
                <div className="chart-title">Якість кореляції</div>
                <div className="chart-wrap-small">
                  <ReactApexChart options={qualOptions!} series={qualSeries} type="area" height="100%" />
                </div>
              </div>
            )}
          </>
        ) : (
          <div className="empty-chart">Оберіть файли та натисніть «Корелювати»</div>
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
