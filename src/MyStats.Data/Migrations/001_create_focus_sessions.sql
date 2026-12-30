-- Odak seansları. Her satır bir seanstır.
-- Süreler "tick" ile saklanır: 1 saniye = 10.000.000 tick. Yuvarlanmadıkları için
-- okunan seans, yazılan seansla birebir aynı olur.
-- Anlar (_at ile biten sütunlar) UTC olarak, metin biçiminde saklanır.
CREATE TABLE focus_sessions (
    id                 TEXT    NOT NULL PRIMARY KEY,                       -- UUID
    planned_ticks      INTEGER NOT NULL CHECK (planned_ticks > 0),         -- seçilen süre
    started_at         TEXT    NOT NULL,
    paused_at          TEXT,                                               -- duraklatılmamışsa NULL
    total_paused_ticks INTEGER NOT NULL CHECK (total_paused_ticks >= 0),   -- bitmiş duraklamaların toplamı
    ended_at           TEXT,                                               -- seans sürüyorsa NULL
    created_at         TEXT    NOT NULL,
    updated_at         TEXT    NOT NULL,
    deleted_at         TEXT,                                               -- silinmemişse NULL

    -- Seans aynı anda hem duraklatılmış hem bitmiş olamaz.
    CHECK (paused_at IS NULL OR ended_at IS NULL)
);
