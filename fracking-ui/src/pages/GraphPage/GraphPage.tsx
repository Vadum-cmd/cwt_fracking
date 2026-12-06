import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { useLanguageStore } from '../../store/languageStore';
import { useT } from '../../i18n/translations';
import { getGraphData } from '../../api/graphApi';
import type { GraphResponse } from '../../types';
import './GraphPage.css';

const ALL_PARAMS = [
  'TrPress','AnPress','BhPress','SlurRate','CfldRate',
  'PropCon','BhPropCon','NetPress','TmtB600_3050',
  'TmtProp','TmtCfld','TmtSlur','B525Conc','B534Conc',
  'J604Conc','U028Conc','J627Conc','PcmGuarConc','J475Conc','J218Conc',
];

// SlurRate та CfldRate — на правій осі
const RIGHT_AXIS_PARAMS = new Set(['SlurRate', 'CfldRate']);

const COLORS = [
  '#007acc','#f0a500','#28a745','#dc3545','#17a2b8',
  '#6610f2','#fd7e14','#20c997','#e83e8c','#6c757d',
];

export default function GraphPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const lang = useLanguageStore((s) => s.lang);
  const t = useT(lang).graph;
  const [selectedFile, setSelectedFile] = useState('');
  const [selectedParams, setSelectedParams] = useState<string[]>(['TrPress', 'SlurRate']);
  const [showFractures, setShowFractures] = useState(true);
  const [data, setData] = useState<GraphResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (loadedFiles.length > 0 && !selectedFile) {
      setSelectedFile(loadedFiles[0].name);
    }
  }, [loadedFiles, selectedFile]);

  useEffect(() => {
    if (!selectedFile || selectedParams.length === 0) return;
    setLoading(true);
    setError(null);
    getGraphData(selectedFile, selectedParams)
      .then(setData)
      .catch(() => setError('Помилка завантаження даних графіку'))
      .finally(() => setLoading(false));
  }, [selectedFile, selectedParams]);

  function toggleParam(p: string) {
    setSelectedParams((prev) =>
      prev.includes(p) ? prev.filter((x) => x !== p) : [...prev, p]
    );
  }

  function selectAll() { setSelectedParams([...ALL_PARAMS]); }
  function clearAll() { setSelectedParams([]); }

  const chartOptions: ApexOptions | null = data && selectedParams.length > 0 ? {
    chart: {
      type: 'line',
      height: '100%',
      toolbar: { show: true, tools: { download: true, zoom: true, pan: true, reset: true } },
      animations: { enabled: false },
      background: '#ffffff',
    },
    theme: { mode: 'light' },
    stroke: { curve: 'smooth', width: 2 },
    xaxis: {
      categories: data.times,
      tickAmount: 10,
      labels: { rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: selectedParams.map((p, i) => ({
      seriesName: p,
      opposite: RIGHT_AXIS_PARAMS.has(p),
      show: i === 0 || (RIGHT_AXIS_PARAMS.has(p) && !RIGHT_AXIS_PARAMS.has(selectedParams[0])),
      labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: COLORS[i % COLORS.length] } },
    })),
    colors: selectedParams.map((_, i) => COLORS[i % COLORS.length]),
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
    annotations: showFractures ? {
      xaxis: data.fractureMoments.map((t) => ({
        x: t,
        borderColor: '#dc3545',
        borderWidth: 2,
        strokeDashArray: 4,
        label: { text: '▼', style: { color: '#dc3545', background: 'transparent' } },
      })),
    } : {},
  } : null;

  const chartSeries = data
    ? selectedParams
        .filter((p) => data.series[p])
        .map((p) => ({ name: p, data: data.series[p] }))
    : [];

  if (loadedFiles.length === 0) {
    return (
      <div className="graph-page empty-state">
        <p>Файли не завантажені. Перейдіть на <a href="/">Головну</a>.</p>
      </div>
    );
  }

  return (
    <div className="graph-page">
      <div className="graph-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">{t.fileLabel}</label>
          <select value={selectedFile} onChange={(e) => setSelectedFile(e.target.value)} className="select">
            {loadedFiles.map((f) => (
              <option key={f.name} value={f.name}>{f.name}</option>
            ))}
          </select>
        </div>

        <div className="sidebar-section">
          <div className="sidebar-label-row">
            <label className="sidebar-label">{t.paramsLabel}</label>
            <div className="param-btns">
              <button onClick={selectAll}>{t.all}</button>
              <button onClick={clearAll}>{t.clear}</button>
            </div>
          </div>
          <div className="param-list">
            {ALL_PARAMS.map((p) => (
              <label key={p} className="param-item">
                <input
                  type="checkbox"
                  checked={selectedParams.includes(p)}
                  onChange={() => toggleParam(p)}
                />
                <span style={{ color: COLORS[selectedParams.indexOf(p) % COLORS.length] || '#aaa' }}>
                  {p}
                </span>
              </label>
            ))}
          </div>
        </div>

        <div className="sidebar-section">
          <label className="param-item">
            <input
              type="checkbox"
              checked={showFractures}
              onChange={(e) => setShowFractures(e.target.checked)}
            />
            <span>{t.showFractures}</span>
          </label>
        </div>

        {data && (
          <div className="sidebar-section info-panel">
            <div className="info-row"><span>{t.records}</span><span>{data.dataInfo.recordCount.toLocaleString()}</span></div>
            <div className="info-row"><span>{t.start}</span><span>{data.dataInfo.startTime}</span></div>
            <div className="info-row"><span>{t.end}</span><span>{data.dataInfo.endTime}</span></div>
            <div className="info-row"><span>{t.duration}</span><span>{data.dataInfo.durationMinutes.toFixed(1)} {t.min}</span></div>
            <div className="info-row fractures"><span>{t.fractures}</span><span>{data.dataInfo.fractureCount}</span></div>
          </div>
        )}
      </div>

      <div className="graph-main">
        {error && <div className="error-banner">{error}</div>}
        {loading ? (
          <div className="spinner-center"><div className="spinner" /></div>
        ) : chartOptions && chartSeries.length > 0 ? (
          <ReactApexChart
            options={chartOptions}
            series={chartSeries}
            type="line"
            width="100%"
            height="100%"
          />
        ) : (
          <div className="empty-chart">{t.emptyChart}</div>
        )}
      </div>
    </div>
  );
}
