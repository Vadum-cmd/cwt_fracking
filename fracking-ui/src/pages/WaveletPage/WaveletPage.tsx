import { useState, useEffect } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { useLanguageStore } from '../../store/languageStore';
import { analyzeWavelet, type WaveletAnalyzeResponse } from '../../api/waveletApi';
import './WaveletPage.css';

const WAVELETS = ['db1', 'db2', 'db4', 'db7'];
const PARAMS = ['TrPress', 'BhPress', 'NetPress', 'AnPress', 'SlurRate'];
const LEVEL_COLORS: Record<number, string> = {
  1: '#e6194b',
  2: '#3cb44b',
  3: '#4363d8',
  4: '#f58231',
  5: '#911eb4',
  6: '#42d4f4',
  7: '#f032e6',
  8: '#bfef45',
};

export default function WaveletPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const lang = useLanguageStore((s) => s.lang);
  const isUk = lang === 'uk';

  const [selectedFile, setSelectedFile] = useState('');
  const [parameter, setParameter] = useState('TrPress');
  const [wavelet, setWavelet] = useState('db7');
  const [maxLevel, setMaxLevel] = useState(5);
  const [zThreshold, setZThreshold] = useState(4.0);

  const [showOriginal, setShowOriginal] = useState(true);
  const [showApprox, setShowApprox] = useState(false);
  const [selectedLevels, setSelectedLevels] = useState<number[]>([3]);

  const [data, setData] = useState<WaveletAnalyzeResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (loadedFiles.length > 0 && !selectedFile) {
      setSelectedFile(loadedFiles[0].name);
    }
  }, [loadedFiles, selectedFile]);

  function toggleLevel(lvl: number) {
    setSelectedLevels((prev) =>
      prev.includes(lvl) ? prev.filter((x) => x !== lvl) : [...prev, lvl].sort((a, b) => a - b)
    );
  }

  async function handleAnalyze() {
    if (!selectedFile) return;
    setLoading(true);
    setError(null);
    try {
      const res = await analyzeWavelet({
        fileName: selectedFile,
        parameter,
        wavelet,
        maxLevel,
        anomalyZThreshold: zThreshold,
      });
      setData(res);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : (isUk ? 'Помилка вейвлет-аналізу' : 'Wavelet analysis error'));
    } finally {
      setLoading(false);
    }
  }

  if (loadedFiles.length === 0) {
    return (
      <div className="wavelet-page empty-state">
        <p>
          {isUk ? 'Файли не завантажені. Перейдіть на ' : 'No files loaded. Go to '}
          <a href="/">{isUk ? 'Головну' : 'Home'}</a>.
        </p>
      </div>
    );
  }

  const series: { name: string; data: number[] }[] = [];
  const colors: string[] = [];

  if (data) {
    if (showOriginal) {
      series.push({ name: `${parameter} (s)`, data: data.originalSignal });
      colors.push('#000000');
    }
    if (showApprox) {
      series.push({ name: `a${maxLevel}`, data: data.approximation });
      colors.push('#007acc');
    }
    for (const lvl of selectedLevels) {
      const key = String(lvl);
      if (data.details[key]) {
        series.push({ name: `d${lvl}`, data: data.details[key] });
        colors.push(LEVEL_COLORS[lvl] ?? '#dc3545');
      }
    }
  }

  const visibleAnomalies = data
    ? data.anomalies.filter((a) => selectedLevels.includes(a.level))
    : [];

  const chartOptions: ApexOptions | null = data && series.length > 0 ? {
    chart: {
      type: 'line',
      height: '100%',
      toolbar: { show: true },
      animations: { enabled: false },
      background: '#ffffff',
    },
    theme: { mode: 'light' },
    stroke: { curve: 'straight', width: 1.5 },
    colors,
    xaxis: {
      categories: data.times,
      tickAmount: 10,
      labels: { rotate: -30, style: { fontSize: '10px', colors: '#333' } },
    },
    yaxis: series.map((s, idx) => ({
      seriesName: s.name,
      opposite: idx > 0 && (showOriginal || showApprox),
      show: idx < 2,
      labels: {
        formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(),
        style: { colors: colors[idx] },
      },
    })),
    tooltip: { shared: true, intersect: false },
    legend: { position: 'top', labels: { colors: '#333' } },
    grid: { borderColor: '#d9d9d9' },
  } : null;

  return (
    <div className="wavelet-page">
      <div className="wavelet-sidebar">
        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Файл' : 'File'}</label>
          <select value={selectedFile} onChange={(e) => setSelectedFile(e.target.value)}>
            {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Параметр' : 'Parameter'}</label>
          <select value={parameter} onChange={(e) => setParameter(e.target.value)}>
            {PARAMS.map((p) => <option key={p} value={p}>{p}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Вейвлет (Daubechies)' : 'Wavelet (Daubechies)'}</label>
          <select value={wavelet} onChange={(e) => setWavelet(e.target.value)}>
            {WAVELETS.map((w) => <option key={w} value={w}>{w}</option>)}
          </select>
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Макс. рівень DWT' : 'Max DWT Level'}</label>
          <input
            type="number"
            min={1}
            max={8}
            value={maxLevel}
            onChange={(e) => setMaxLevel(Math.max(1, Math.min(8, Number(e.target.value) || 1)))}
          />
        </div>

        <div className="sidebar-section">
          <label className="sidebar-label">{isUk ? 'Поріг аномалій (Z-score)' : 'Anomaly Threshold (Z-score)'}</label>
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
          <label className="sidebar-label">{isUk ? 'Рівні DWT на графіку' : 'DWT Levels on Graph'}</label>
          <div className="dwt-level-list">
            <label className="dwt-level-item">
              <input type="checkbox" checked={showOriginal} onChange={(e) => setShowOriginal(e.target.checked)} />
              <span className="dwt-color-dot" style={{ background: '#000000' }} />
              <span>{isUk ? 'Оригінал (s)' : 'Original (s)'}</span>
            </label>
            <label className="dwt-level-item">
              <input type="checkbox" checked={showApprox} onChange={(e) => setShowApprox(e.target.checked)} />
              <span className="dwt-color-dot" style={{ background: '#007acc' }} />
              <span>{isUk ? `Апроксимація (a${maxLevel})` : `Approximation (a${maxLevel})`}</span>
            </label>
            {Array.from({ length: maxLevel }, (_, i) => i + 1).map((lvl) => (
              <label key={lvl} className="dwt-level-item">
                <input
                  type="checkbox"
                  checked={selectedLevels.includes(lvl)}
                  onChange={() => toggleLevel(lvl)}
                />
                <span className="dwt-color-dot" style={{ background: LEVEL_COLORS[lvl] ?? '#dc3545' }} />
                <span>{isUk ? `Деталі d${lvl}` : `Details d${lvl}`}</span>
              </label>
            ))}
          </div>
        </div>

        <button className="btn-primary" onClick={handleAnalyze} disabled={loading}>
          {loading ? (isUk ? 'Аналіз...' : 'Analyzing...') : (isUk ? 'Аналізувати' : 'Analyze')}
        </button>
      </div>

      <div className="wavelet-main">
        {error && <div className="error-banner">{error}</div>}
        {chartOptions && series.length > 0 ? (
          <>
            <div className="wavelet-chart-wrap">
              <ReactApexChart options={chartOptions} series={series} type="line" width="100%" height="100%" />
            </div>
            {visibleAnomalies.length > 0 && (
              <div className="wavelet-anomalies">
                <table>
                  <thead>
                    <tr>
                      <th>{isUk ? 'Час' : 'Time'}</th>
                      <th>{isUk ? 'Рівень DWT' : 'DWT Level'}</th>
                      <th>{isUk ? 'Значення' : 'Value'}</th>
                      <th>Z-score</th>
                    </tr>
                  </thead>
                  <tbody>
                    {visibleAnomalies.map((a, idx) => (
                      <tr key={`${a.level}-${a.index}-${idx}`}>
                        <td>{a.time}</td>
                        <td>d{a.level}</td>
                        <td>{a.value}</td>
                        <td>{a.zScore}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        ) : (
          <div className="empty-chart">
            {isUk ? 'Оберіть файл, рівні DWT та натисніть «Аналізувати»' : 'Select a file, DWT levels, and click "Analyze"'}
          </div>
        )}
      </div>
    </div>
  );
}
