import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { analyzeBreakdownAdvanced } from '../../api/breakdownAdvancedApi';
import type { BreakdownAdvancedResponse, BreakdownAdvancedRequest } from '../../types';
import './BreakdownAdvancedPage.css';

const DEFAULT_PARAMS: Omit<BreakdownAdvancedRequest, 'fileName'> = {
  averageIntervalSlurryRate: 10,
  averageIntervalTreatingPressure: 10,
  propConMinThreshold: 0.01,
  volumeLeapsScanInterval: 5,
  wellBoreVolumeCoefficient: 1,
  outputVolumeBreakdownThreshold: 0.001,
  maxTimeoutBetweenBreakdowns: 15,
  rateAndPressureDerAverageInterval: 5,
  slurRateDerThreshold: 0.05,
  treatingPressureDerThreshold: 1,
  rateAndPressureAverageInterval: 5,
  averageRateBreakdownFilterThreshold: 10,
  averagePressureBreakdownFilterThreshold: 3000,
  breakdownCapacityThreshold: 0.2,
  fppTimeInterval: 10,
  fppVolumePerSecondThreshold: 0.02,
  fppAveragePressureThreshold: 100,
  propantPumpingInterval: 10,
  propantPumpingRateThreshold: 0.5,
  perforationsDepth: 8450,
  filtrationArea: 100,
  reservoirPressure: 4000,
  fracturingFluidViscosity: 15,
  fracturingFluidDensity: 1020,
  intervalAveragingPermeability: 20,
  permeabilityDerivativeAveragingInterval: 10,
  permeabilityDerivativeThreshold: 0.02,
  usePermeabilityModel: true,
  applyFilters: true,
};

const PHASE_COLORS: Record<string, string> = {
  FPP: '#28a745',
  ISIP: '#17a2b8',
  Proppant: '#f0a500',
};

export default function BreakdownAdvancedPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const [selectedFile, setSelectedFile] = useState('');
  const [params, setParams] = useState(DEFAULT_PARAMS);
  const [data, setData] = useState<BreakdownAdvancedResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showLog, setShowLog] = useState(false);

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
      const result = await analyzeBreakdownAdvanced({ ...params, fileName: selectedFile });
      setData(result);
    } catch {
      setError('Помилка аналізу');
    } finally {
      setLoading(false);
    }
  }

  function setParam<K extends keyof typeof DEFAULT_PARAMS>(
    key: K,
    value: (typeof DEFAULT_PARAMS)[K]
  ) {
    setParams((p) => ({ ...p, [key]: value }));
  }

  const phaseAnnotations = data?.phases.map((ph) => ({
    x: ph.time,
    borderColor: PHASE_COLORS[ph.name] ?? '#aaa',
    borderWidth: 2,
    strokeDashArray: 4,
    label: {
      text: ph.name,
      style: { color: PHASE_COLORS[ph.name] ?? '#aaa', background: 'transparent', fontSize: '11px' },
    },
  })) ?? [];

  const breakdownAnnotations = data?.breakdowns
    .filter((b) => !b.isTooSmall)
    .map((b) => ({
      x: b.startTime,
      x2: b.endTime,
      fillColor: b.isLarge ? '#dc354540' : '#fd7e1440',
      borderColor: b.isLarge ? '#dc3545' : '#fd7e14',
      label: {
        text: b.isLarge ? '★' : '▼',
        style: { color: b.isLarge ? '#dc3545' : '#fd7e14', background: 'transparent' },
      },
    })) ?? [];

  const mainOptions: ApexOptions | null = data ? {
    chart: { type: 'line', height: '100%', toolbar: { show: true }, animations: { enabled: false }, background: '#0d0d1a' },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: [2, 2, 2] },
    xaxis: { categories: data.times.map((t) => t.toFixed(1)), tickAmount: 10, labels: { rotate: -30, style: { fontSize: '10px', colors: '#aaa' } } },
    yaxis: [
      { seriesName: 'TrPress', labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#007acc' } }, title: { text: 'Тиск (PSI)', style: { color: '#007acc' } } },
      { seriesName: 'SlurRate', opposite: true, labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#28a745' } }, title: { text: 'Витрата (bpm)', style: { color: '#28a745' } } },
      { seriesName: 'Проникність', opposite: false, show: false, labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#f0a500' } } },
    ],
    colors: ['#007acc', '#28a745', '#f0a500'],
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
    annotations: {
      xaxis: [...phaseAnnotations, ...breakdownAnnotations],
    },
  } : null;

  const mainSeries = data ? [
    { name: 'TrPress', data: data.treatingPressure },
    { name: 'SlurRate', data: data.slurryRate },
    { name: 'Проникність', data: data.permeabilitySmoothed.map((v) => v ?? null) as number[] },
  ] : [];

  const dvOptions: ApexOptions | null = data && data.deltaVTimes.length > 0 ? {
    chart: { type: 'line', height: '100%', toolbar: { show: false }, animations: { enabled: false }, background: '#0d0d1a' },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: 2 },
    xaxis: { categories: data.deltaVTimes.map((t) => t.toFixed(1)), tickAmount: 8, labels: { rotate: -30, style: { fontSize: '10px', colors: '#aaa' } } },
    yaxis: { labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#aaa' } } },
    colors: ['#dc3545', '#17a2b8', '#f0a500'],
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
  } : null;

  const dvSeries = data ? [
    { name: 'ΔV тиск', data: data.deltaVPressure },
    { name: 'ΔV вхід', data: data.deltaVInput },
    { name: 'ΔV вихід', data: data.deltaVOutput },
  ] : [];

  if (loadedFiles.length === 0) {
    return (
      <div className="bda-page empty-state">
        <p>Файли не завантажені. Перейдіть на <a href="/">Головну</a>.</p>
      </div>
    );
  }

  return (
    <div className="bda-page">
      <div className="bda-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">Файл</label>
          <select value={selectedFile} onChange={(e) => setSelectedFile(e.target.value)} className="select">
            {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Параметри свердловини</label>
          <div className="param-grid">
            <NumField label="Глибина перфорацій (ft)" value={params.perforationsDepth!} onChange={(v) => setParam('perforationsDepth', v)} />
            <NumField label="Площа фільтрації (ft²)" value={params.filtrationArea!} onChange={(v) => setParam('filtrationArea', v)} />
            <NumField label="Пл. тиск (PSI)" value={params.reservoirPressure!} onChange={(v) => setParam('reservoirPressure', v)} />
            <NumField label="В'язкість рідини (cP)" value={params.fracturingFluidViscosity!} onChange={(v) => setParam('fracturingFluidViscosity', v)} />
            <NumField label="Густина рідини (kg/m³)" value={params.fracturingFluidDensity!} onChange={(v) => setParam('fracturingFluidDensity', v)} />
          </div>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">Алгоритм</label>
          <div className="param-grid">
            <NumField label="Інтервал avg SlurRate (с)" value={params.averageIntervalSlurryRate!} onChange={(v) => setParam('averageIntervalSlurryRate', v)} />
            <NumField label="Інтервал avg TrPress (с)" value={params.averageIntervalTreatingPressure!} onChange={(v) => setParam('averageIntervalTreatingPressure', v)} />
            <NumField label="Крок сканування об'ємів" value={params.volumeLeapsScanInterval!} onChange={(v) => setParam('volumeLeapsScanInterval', v)} />
            <NumField label="Коеф. об'єму свердловини" value={params.wellBoreVolumeCoefficient!} onChange={(v) => setParam('wellBoreVolumeCoefficient', v)} step={0.1} />
            <NumField label="Поріг dV виходу" value={params.outputVolumeBreakdownThreshold!} onChange={(v) => setParam('outputVolumeBreakdownThreshold', v)} step={0.0001} />
            <NumField label="Макс. пауза між тріщинами (с)" value={params.maxTimeoutBetweenBreakdowns!} onChange={(v) => setParam('maxTimeoutBetweenBreakdowns', v)} />
            <NumField label="Інтервал похідної швидкості (с)" value={params.rateAndPressureDerAverageInterval!} onChange={(v) => setParam('rateAndPressureDerAverageInterval', v)} />
            <NumField label="Поріг похідної SlurRate" value={params.slurRateDerThreshold!} onChange={(v) => setParam('slurRateDerThreshold', v)} step={0.001} />
            <NumField label="Поріг похідної TrPress" value={params.treatingPressureDerThreshold!} onChange={(v) => setParam('treatingPressureDerThreshold', v)} step={0.1} />
            <NumField label="Інтервал середнього значення (с)" value={params.rateAndPressureAverageInterval!} onChange={(v) => setParam('rateAndPressureAverageInterval', v)} />
            <NumField label="Мін. сер. швидкість (bpm)" value={params.averageRateBreakdownFilterThreshold!} onChange={(v) => setParam('averageRateBreakdownFilterThreshold', v)} step={0.1} />
            <NumField label="Мін. сер. тиск (PSI)" value={params.averagePressureBreakdownFilterThreshold!} onChange={(v) => setParam('averagePressureBreakdownFilterThreshold', v)} />
            <NumField label="Поріг ємності тріщини" value={params.breakdownCapacityThreshold!} onChange={(v) => setParam('breakdownCapacityThreshold', v)} step={0.01} />
            <NumField label="Поріг проникн. похідна" value={params.permeabilityDerivativeThreshold!} onChange={(v) => setParam('permeabilityDerivativeThreshold', v)} step={0.001} />
          </div>
          <div className="check-row">
            <label className="param-item">
              <input type="checkbox" checked={params.usePermeabilityModel} onChange={(e) => setParam('usePermeabilityModel', e.target.checked)} />
              <span>Модель проникності</span>
            </label>
            <label className="param-item">
              <input type="checkbox" checked={params.applyFilters} onChange={(e) => setParam('applyFilters', e.target.checked)} />
              <span>Застосувати фільтри</span>
            </label>
          </div>
        </div>

        <button className="btn-primary" onClick={handleAnalyze} disabled={loading}>
          {loading ? 'Аналіз...' : 'Аналізувати'}
        </button>

        {data && (
          <div className="sidebar-section info-panel">
            <div className="info-row"><span>Фаз:</span><span>{data.phases.length}</span></div>
            <div className="info-row"><span>Тріщин:</span><span>{data.breakdowns.filter((b) => !b.isTooSmall).length}</span></div>
            <div className="info-row"><span>Великих:</span><span>{data.breakdowns.filter((b) => b.isLarge).length}</span></div>
            <button className="btn-log" onClick={() => setShowLog((v) => !v)}>
              {showLog ? 'Сховати лог' : 'Показати лог'}
            </button>
          </div>
        )}
      </div>

      <div className="bda-main">
        {error && <div className="error-banner">{error}</div>}
        {loading ? (
          <div className="spinner-center"><div className="spinner" /></div>
        ) : data ? (
          <>
            <div className="chart-block">
              <div className="chart-title">Тиск / Витрата / Проникність</div>
              <div className="chart-wrap">
                <ReactApexChart options={mainOptions!} series={mainSeries} type="line" height="100%" />
              </div>
            </div>
            <div className="chart-block chart-block-small">
              <div className="chart-title">Дельта-об'єми</div>
              <div className="chart-wrap-small">
                {dvOptions && <ReactApexChart options={dvOptions} series={dvSeries} type="line" height="100%" />}
              </div>
            </div>
            {showLog && (
              <div className="log-block">
                <pre>{data.log}</pre>
              </div>
            )}
          </>
        ) : (
          <div className="empty-chart">Оберіть файл і натисніть «Аналізувати»</div>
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
