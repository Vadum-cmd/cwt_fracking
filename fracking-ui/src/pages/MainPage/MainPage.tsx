import { useRef, useState, useEffect } from 'react';
import type { DragEvent } from 'react';
import { useSessionStore } from '../../store/sessionStore';
import { useLanguageStore } from '../../store/languageStore';
import { useT } from '../../i18n/translations';
import { uploadFiles, deleteFile, clearSession, getFiles } from '../../api/filesApi';
import './MainPage.css';

export default function MainPage() {
  const { loadedFiles, addFiles, removeFile, setLoadedFiles, clearAll } = useSessionStore();
  const lang = useLanguageStore((s) => s.lang);
  const t = useT(lang).main;
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [dragging, setDragging] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    getFiles().then((wellRes) => {
      setLoadedFiles(wellRes.files.map((f) => ({ name: f.name, recordCount: f.recordCount, firstTime: f.firstTime, lastTime: f.lastTime })));
    }).catch(() => {
      setLoadedFiles([]);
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
      setError(e instanceof Error ? e.message : t.uploadError);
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

  async function handleDelete(name: string) {
    try {
      await deleteFile(name);
      removeFile(name);
    } catch {
      setError(t.deleteError);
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
      <h1>{t.title}</h1>
      <p className="subtitle">{t.subtitle}</p>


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
              {t.dropText} <span className="link">{t.dropLink}</span>
            </div>
          </>
        )}
      </div>

      {error && <div className="error-banner">{error}</div>}

      {loadedFiles.length > 0 && (
        <div className="file-list-section">
          <div className="file-list-header">
            <h2>{t.loadedFiles} ({loadedFiles.length})</h2>
            <button className="btn-danger" onClick={handleClear}>{t.clearAll}</button>
          </div>
          <div className="file-list">
            {loadedFiles.map((f) => (
              <div key={f.name} className="file-item">
                <div className="file-info">
                  <span className="file-name">{f.name}</span>
                  <span className="file-meta">{f.recordCount.toLocaleString()} {t.records}</span>
                </div>
                <button className="btn-icon" onClick={() => handleDelete(f.name)} title={t.delete}>✕</button>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
