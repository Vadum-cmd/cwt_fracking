import { useRef, useState, useEffect } from 'react';
import type { DragEvent } from 'react';
import { useSessionStore } from '../../store/sessionStore';
import { uploadFiles, deleteFile, clearSession, uploadGammaFiles, deleteGammaFile, getFiles, getGammaFiles } from '../../api/filesApi';
import './MainPage.css';

export default function MainPage() {
  const { loadedFiles, addFiles, removeFile, setLoadedFiles, gammaFiles, addGammaFiles, removeGammaFile, setGammaFiles, clearAll } = useSessionStore();
  const [uploading, setUploading] = useState(false);
  const [uploadingGamma, setUploadingGamma] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [dragging, setDragging] = useState(false);
  const [draggingGamma, setDraggingGamma] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const gammaInputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    Promise.all([getFiles(), getGammaFiles()]).then(([wellRes, gammaRes]) => {
      setLoadedFiles(wellRes.files.map((f) => ({ name: f.name, recordCount: f.recordCount, firstTime: f.firstTime, lastTime: f.lastTime })));
      setGammaFiles(gammaRes.map((f) => ({ name: f.name, recordCount: f.recordCount })));
    }).catch(() => {
      setLoadedFiles([]);
      setGammaFiles([]);
    });
  }, []);

  async function handleUpload(files: File[]) {
    if (!files.length) return;
    setUploading(true);
    setError(null);
    try {
      const res = await uploadFiles(files);
      addFiles(res.uploadedFiles.map((f) => ({
        name: f.name,
        recordCount: f.recordCount,
        firstTime: null,
        lastTime: null,
      })));
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Помилка завантаження');
    } finally {
      setUploading(false);
    }
  }

  function onInputChange(e: React.ChangeEvent<HTMLInputElement>) {
    const files = Array.from(e.target.files ?? []);
    handleUpload(files);
    e.target.value = '';
  }

  function onDrop(e: DragEvent<HTMLDivElement>) {
    e.preventDefault();
    setDragging(false);
    const files = Array.from(e.dataTransfer.files).filter((f) => f.name.endsWith('.txt') || f.name.endsWith('.csv'));
    handleUpload(files);
  }

  async function handleGammaUpload(files: File[]) {
    if (!files.length) return;
    setUploadingGamma(true);
    setError(null);
    try {
      const res = await uploadGammaFiles(files);
      addGammaFiles(res.uploadedFiles.map((f) => ({ name: f.name, recordCount: f.recordCount })));
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Помилка завантаження гамма-каротажу');
    } finally {
      setUploadingGamma(false);
    }
  }

  function onGammaInputChange(e: React.ChangeEvent<HTMLInputElement>) {
    const files = Array.from(e.target.files ?? []);
    handleGammaUpload(files);
    e.target.value = '';
  }

  function onGammaDrop(e: DragEvent<HTMLDivElement>) {
    e.preventDefault();
    setDraggingGamma(false);
    const files = Array.from(e.dataTransfer.files).filter((f) => f.name.endsWith('.txt') || f.name.endsWith('.csv'));
    handleGammaUpload(files);
  }

  async function handleGammaDelete(name: string) {
    try {
      await deleteGammaFile(name);
      removeGammaFile(name);
    } catch {
      setError('Помилка видалення файлу гамма-каротажу');
    }
  }

  async function handleDelete(name: string) {
    try {
      await deleteFile(name);
      removeFile(name);
    } catch {
      setError('Помилка видалення файлу');
    }
  }

  async function handleClear() {
    try {
      await clearSession();
      clearAll();
    } catch {
      setError('Помилка очищення сесії');
    }
  }

  return (
    <div className="main-page">
      <h1>Завантаження файлів свердловин</h1>
      <p className="subtitle">Завантажте .txt файли з даними вимірювань (формат TSV)</p>


      <div
        className={`drop-zone ${dragging ? 'dragging' : ''} ${uploading ? 'loading' : ''}`}
        onClick={() => inputRef.current?.click()}
        onDragOver={(e) => { e.preventDefault(); setDragging(true); }}
        onDragLeave={() => setDragging(false)}
        onDrop={onDrop}
      >
        <input
          ref={inputRef}
          type="file"
          multiple
          accept=".txt"
          onChange={onInputChange}
          style={{ display: 'none' }}
        />
        {uploading ? (
          <div className="spinner" />
        ) : (
          <>
            <div className="drop-icon">📂</div>
            <div className="drop-text">
              Перетягніть .txt файли сюди або <span className="link">натисніть для вибору</span>
            </div>
          </>
        )}
      </div>

      {error && <div className="error-banner">{error}</div>}

      <h2 className="section-title">Гамма-каротаж (глибина + GR)</h2>
      <p className="subtitle">Завантажте .txt або .csv файли з двома колонками: глибина (м) та GR (API)</p>
      <div
        className={`drop-zone ${draggingGamma ? 'dragging' : ''} ${uploadingGamma ? 'loading' : ''}`}
        onClick={() => gammaInputRef.current?.click()}
        onDragOver={(e) => { e.preventDefault(); setDraggingGamma(true); }}
        onDragLeave={() => setDraggingGamma(false)}
        onDrop={onGammaDrop}
      >
        <input
          ref={gammaInputRef}
          type="file"
          multiple
          accept=".txt,.csv"
          onChange={onGammaInputChange}
          style={{ display: 'none' }}
        />
        {uploadingGamma ? (
          <div className="spinner" />
        ) : (
          <>
            <div className="drop-icon">📡</div>
            <div className="drop-text">
              Перетягніть файли гамма-каротажу сюди або <span className="link">натисніть для вибору</span>
            </div>
          </>
        )}
      </div>

      {gammaFiles.length > 0 && (
        <div className="file-list-section">
          <div className="file-list-header">
            <h2>Файли гамма-каротажу ({gammaFiles.length})</h2>
          </div>
          <div className="file-list">
            {gammaFiles.map((f) => (
              <div key={f.name} className="file-item">
                <div className="file-info">
                  <span className="file-name">{f.name}</span>
                  <span className="file-meta">{f.recordCount.toLocaleString()} записів</span>
                </div>
                <button className="btn-icon" onClick={() => handleGammaDelete(f.name)} title="Видалити">✕</button>
              </div>
            ))}
          </div>
        </div>
      )}

      {loadedFiles.length > 0 && (
        <div className="file-list-section">
          <div className="file-list-header">
            <h2>Завантажені файли ({loadedFiles.length})</h2>
            <button className="btn-danger" onClick={handleClear}>Очистити все</button>
          </div>
          <div className="file-list">
            {loadedFiles.map((f) => (
              <div key={f.name} className="file-item">
                <div className="file-info">
                  <span className="file-name">{f.name}</span>
                  <span className="file-meta">{f.recordCount.toLocaleString()} записів</span>
                </div>
                <button className="btn-icon" onClick={() => handleDelete(f.name)} title="Видалити">✕</button>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
