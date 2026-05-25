import { useState, useEffect } from 'react';
import { useSessionStore } from '../../store/sessionStore';
import { getData, getGammaData } from '../../api/dataApi';
import type { WellDataRecordDto, DataResponse, GammaDataResponse } from '../../types';
import './DataViewPage.css';

const COLUMNS: { key: keyof WellDataRecordDto; label: string }[] = [
  { key: 'time', label: 'Час' },
  { key: 'trPress', label: 'TrPress' },
  { key: 'anPress', label: 'AnPress' },
  { key: 'bhPress', label: 'BhPress' },
  { key: 'slurRate', label: 'SlurRate' },
  { key: 'cfldRate', label: 'CfldRate' },
  { key: 'propCon', label: 'PropCon' },
  { key: 'bhPropCon', label: 'BhPropCon' },
  { key: 'netPress', label: 'NetPress' },
  { key: 'tmtB600_3050', label: 'TmtB600' },
  { key: 'tmtProp', label: 'TmtProp' },
  { key: 'tmtCfld', label: 'TmtCfld' },
  { key: 'tmtSlur', label: 'TmtSlur' },
  { key: 'b525Conc', label: 'B525' },
  { key: 'b534Conc', label: 'B534' },
  { key: 'j604Conc', label: 'J604' },
  { key: 'u028Conc', label: 'U028' },
  { key: 'j627Conc', label: 'J627' },
  { key: 'pcmGuarConc', label: 'PcmGuar' },
  { key: 'j475Conc', label: 'J475' },
  { key: 'j218Conc', label: 'J218' },
];

const PAGE_SIZE = 100;

export default function DataViewPage() {
  const loadedFiles = useSessionStore((s) => s.loadedFiles);
  const gammaFiles = useSessionStore((s) => s.gammaFiles);
  const [tab, setTab] = useState<'well' | 'gamma'>('well');
  const [selectedFile, setSelectedFile] = useState('');
  const [selectedGammaFile, setSelectedGammaFile] = useState('');
  const [data, setData] = useState<DataResponse | null>(null);
  const [gammaData, setGammaData] = useState<GammaDataResponse | null>(null);
  const [page, setPage] = useState(1);
  const [gammaPage, setGammaPage] = useState(1);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (loadedFiles.length > 0 && !selectedFile) setSelectedFile(loadedFiles[0].name);
  }, [loadedFiles, selectedFile]);

  useEffect(() => {
    if (gammaFiles.length > 0 && !selectedGammaFile) setSelectedGammaFile(gammaFiles[0].name);
  }, [gammaFiles, selectedGammaFile]);

  useEffect(() => {
    if (tab !== 'well' || !selectedFile) return;
    setLoading(true);
    setError(null);
    getData(selectedFile, page, PAGE_SIZE)
      .then(setData)
      .catch(() => setError('Помилка завантаження даних'))
      .finally(() => setLoading(false));
  }, [tab, selectedFile, page]);

  useEffect(() => {
    if (tab !== 'gamma' || !selectedGammaFile) return;
    setLoading(true);
    setError(null);
    getGammaData(selectedGammaFile, gammaPage, PAGE_SIZE)
      .then(setGammaData)
      .catch(() => setError('Помилка завантаження даних гамма-каротажу'))
      .finally(() => setLoading(false));
  }, [tab, selectedGammaFile, gammaPage]);

  const totalPages = data ? Math.ceil(data.totalRecords / PAGE_SIZE) : 0;
  const gammaTotalPages = gammaData ? Math.ceil(gammaData.totalRecords / PAGE_SIZE) : 0;

  if (loadedFiles.length === 0 && gammaFiles.length === 0) {
    return (
      <div className="data-page empty-state">
        <p>Файли не завантажені. Перейдіть на <a href="/">Головну</a> для завантаження.</p>
      </div>
    );
  }

  return (
    <div className="data-page">
      <div className="data-header">
        <div className="tab-switcher">
          <button className={tab === 'well' ? 'tab active' : 'tab'} onClick={() => setTab('well')}>
            Дані свердловини
          </button>
          <button className={tab === 'gamma' ? 'tab active' : 'tab'} onClick={() => setTab('gamma')}>
            Гамма-каротаж
          </button>
        </div>
        <div className="controls">
          {tab === 'well' ? (
            <>
              <select value={selectedFile} onChange={(e) => { setSelectedFile(e.target.value); setPage(1); }} className="file-select">
                {loadedFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
              </select>
              {data && <span className="record-count">{data.totalRecords.toLocaleString()} записів</span>}
            </>
          ) : (
            <>
              <select value={selectedGammaFile} onChange={(e) => { setSelectedGammaFile(e.target.value); setGammaPage(1); }} className="file-select">
                {gammaFiles.map((f) => <option key={f.name} value={f.name}>{f.name}</option>)}
              </select>
              {gammaData && <span className="record-count">{gammaData.totalRecords.toLocaleString()} записів</span>}
            </>
          )}
        </div>
      </div>

      {error && <div className="error-banner">{error}</div>}

      {loading ? (
        <div className="spinner-center"><div className="spinner" /></div>
      ) : tab === 'well' && data ? (
        <>
          <div className="table-wrapper">
            <table className="data-table">
              <thead>
                <tr>{COLUMNS.map((c) => <th key={c.key}>{c.label}</th>)}</tr>
              </thead>
              <tbody>
                {data.records.map((row, i) => (
                  <tr key={i}>
                    {COLUMNS.map((c) => (
                      <td key={c.key}>
                        {row[c.key] !== null && row[c.key] !== undefined
                          ? typeof row[c.key] === 'number' ? (row[c.key] as number).toFixed(2) : String(row[c.key])
                          : '—'}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {totalPages > 1 && <Pagination page={page} total={totalPages} onChange={setPage} />}
        </>
      ) : tab === 'gamma' && gammaData ? (
        <>
          <div className="table-wrapper">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Глибина (м)</th>
                  <th>GR (API)</th>
                </tr>
              </thead>
              <tbody>
                {gammaData.records.map((row, i) => (
                  <tr key={i}>
                    <td>{row.depthM.toFixed(1)}</td>
                    <td>{row.gammaRayApi.toFixed(3)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {gammaTotalPages > 1 && <Pagination page={gammaPage} total={gammaTotalPages} onChange={setGammaPage} />}
        </>
      ) : null}
    </div>
  );
}

function Pagination({ page, total, onChange }: { page: number; total: number; onChange: (p: number) => void }) {
  return (
    <div className="pagination">
      <button disabled={page === 1} onClick={() => onChange(1)}>«</button>
      <button disabled={page === 1} onClick={() => onChange(page - 1)}>‹</button>
      <span>Стор. {page} / {total}</span>
      <button disabled={page === total} onClick={() => onChange(page + 1)}>›</button>
      <button disabled={page === total} onClick={() => onChange(total)}>»</button>
    </div>
  );
}
