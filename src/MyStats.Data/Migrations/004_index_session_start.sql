-- İstatistikler seansları tarih aralığıyla okur. Index, başlangıçları sıralı tutar:
-- SQLite bütün tabloyu değil, yalnızca aralıktaki satırları okur.
CREATE INDEX ix_focus_sessions_started_at ON focus_sessions (started_at);
