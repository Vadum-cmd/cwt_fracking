import { useState } from 'react';
import ReactApexChart from 'react-apexcharts';
import type { ApexOptions } from 'apexcharts';
import { useSessionStore } from '../../store/sessionStore';
import { analyzeFavorable, applyConditions } from '../../api/compareApi';
import type { AnalyzeFavorableResponse, CompareResponse } from '../../types';
import './ComparePage.css';

export default function ComparePage() {
  const { loadedFiles, setFavorableConditions } = useSessionStore();

  const [trainingFiles, setTrainingFiles] = useState<string[]>([]);
  const [targetFile, setTargetFile] = useState('');
  const [favorable, setFavorable] = useState<AnalyzeFavorableResponse | null>(null);
  const [result, setResult] = useState<CompareResponse | null>(null);
  const [loadingFav, setLoadingFav] = useState(false);
  const [loadingApply, setLoadingApply] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function toggleTraining(name: string) {
    setTrainingFiles((prev) =>
      prev.includes(name) ? prev.filter((x) => x !== name) : [...prev, name]
    );
  }

  async function handleAnalyze() {
    if (trainingFiles.length === 0) return;
    setLoadingFav(true);
    setError(null);
    try {
      const res = await analyzeFavorable(trainingFiles);
      setFavorable(res);
      setFavorableConditions(res.favorableConditions);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Помилка аналізу');
    } finally {
      setLoadingFav(false);
    }
  }

  async function handleApply() {
    if (!targetFile) return;
    setLoadingApply(true);
    setError(null);
    try {
      const res = await applyConditions(targetFile);
      setResult(res);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Помилка застосування');
    } finally {
      setLoadingApply(false);
    }
  }

  const chartOptions: ApexOptions | null = result ? {
    chart: {
      type: 'line',
      height: '100%',
      toolbar: { show: true },
      animations: { enabled: false },
      background: '#0d0d1a',
    },
    theme: { mode: 'dark' },
    stroke: { curve: 'smooth', width: [2, 2, 0, 0] },
    xaxis: {
      categories: result.resampledData.times,
      tickAmount: 10,
      labels: { rotate: -30, style: { fontSize: '10px', colors: '#aaa' } },
    },
    yaxis: [
      { seriesName: 'TrPress', labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#007acc' } } },
      { seriesName: 'SlurRate', opposite: true, labels: { formatter: (v: number) => parseFloat(v.toPrecision(4)).toString(), style: { colors: '#28a745' } } },
      { seriesName: 'Darcy', show: false },
      { seriesName: 'Trend', show: false },
    ],
    colors: ['#007acc', '#28a745', '#dc3545', '#fd7e14'],
    markers: { size: [0, 0, 6, 6] },
    legend: { position: 'top', labels: { colors: '#ccc' } },
    grid: { borderColor: '#333' },
    tooltip: { shared: false },
    annotations: {
      xaxis: [
        ...result.breakdownsDarcy.map((t) => ({
          x: t,
          borderColor: '#dc3545',
          borderWidth: 2,
          strokeDashArray: 4,
          label: { text: 'D', style: { color: '#dc3545', background: 'rgba(220,53,69,0.2)' } },
        })),
        ...result.breakdownsTrend.map((t) => ({
          x: t,
          borderColor: '#fd7e14',
          borderWidth: 2,
          strokeDashArray: 4,
          label: { text: 'T', style: { color: '#fd7e14', background: 'rgba(253,126,20,0.2)' } },
        })),
      ],
    },
  } : null;

  const chartSeries = result ? [
    { name: 'TrPress', type: 'line', data: result.resampledData.trPress },
    { name: 'SlurRate', type: 'line', data: result.resampledData.slurRate },
  ] : [];

  if (loadedFiles.length === 0) {
    return (
      <div className="compare-page empty-state">
        <p>Файли не завантажені. Перейдіть на <a href="/">Головну</a>.</p>
      </div>
    );
  }

  return (
    <div className="compare-page">
      <div className="compare-sidebar">

        {/* Крок 1: навчальні файли */}
        <div className="compare-step">
          <div className="step-title">
            <span className="step-num">1</span>
            Навчальні файли
          </div>
          <div className="file-check-list">
            {loadedFiles.map((f) => (
              <label key={f.name} className="file-check-item">
                <input
                  type="checkbox"
                  checked={trainingFiles.includes(f.name)}
                  onChange={() => toggleTraining(f.name)}
                />
                <span>{f.name}</span>
              </label>
            ))}
          </div>
          <button
            className="btn-primary"
            onClick={handleAnalyze}
            disabled={trainingFiles.length === 0 || loadingFav}
          >
            {loadingFav ? 'Аналізую...' : 'Аналізувати умови'}
          </button>

          {favorable && (
            <div className="favorable-status">
              ✓ Умови проаналізовано: {favorable.trainingFileCount} файлів,{' '}
              {favorable.parameterCount} параметрів
            </div>
          )}
        </div>

        {/* Крок 2: цільовий файл */}
        <div className="compare-step">
          <div className="step-title">
            <span className="step-num">2</span>
            Цільовий файл
          </div>
          <select
            value={targetFile}
            onChange={(e) => setTargetFile(e.target.value)}
            className="select"
          >
            <option value="">— Оберіть файл —</option>
            {loadedFiles.map((f) => (
              <option key={f.name} value={f.name}>{f.name}</option>
            ))}
          </select>
          <button
            className="btn-primary"
            onClick={handleApply}
            disabled={!targetFile || !favorable || loadingApply}
          >
            {loadingApply ? 'Аналізую...' : 'Порівняти методи'}
          </button>
        </div>

        {/* Результати */}
        {result && (
          <div className="compare-results">
            <div className="hausdorff-badge">
              <div className="hausdorff-label">Відстань Хаусдорфа</div>
              <div className="hausdorff-value">
                {result.hausdorffDistanceSeconds !== null
                  ? `${result.hausdorffDistanceSeconds.toFixed(1)} сек`
                  : 'N/A'}
              </div>
            </div>
            <div className="breakdown-stats">
              <div className="stat darcy">
                <span className="stat-label">Darcy</span>
                <span className="stat-count">{result.darcyCount}</span>
              </div>
              <div className="stat trend">
                <span className="stat-label">Trend</span>
                <span className="stat-count">{result.trendCount}</span>
              </div>
            </div>
          </div>
        )}
      </div>

      <div className="compare-main">
        {error && <div className="error-banner">{error}</div>}
        {loadingApply ? (
          <div className="spinner-center"><div className="spinner" /></div>
        ) : chartOptions ? (
          <ReactApexChart
            options={chartOptions}
            series={chartSeries}
            type="line"
            height="100%"
          />
        ) : (
          <div className="empty-chart">
            Виконайте аналіз сприятливих умов та оберіть цільовий файл
          </div>
        )}
      </div>
    </div>
  );
}
