-- Ayarlar. Her ayar bir satırdır (key-value), yeni bir ayar için tablo değişmez.
-- Satırı olmayan ayarın varsayılanı koddadır.
CREATE TABLE settings (
    id         TEXT NOT NULL PRIMARY KEY,   -- UUID
    key        TEXT NOT NULL UNIQUE,        -- 'daily_goal_minutes' gibi
    value      TEXT NOT NULL,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    deleted_at TEXT                         -- silinmemişse NULL
);
