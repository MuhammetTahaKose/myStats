-- XP hareketleri. Bankadaki hesap hareketleri gibi yalnızca satır eklenir (append-only),
-- yazılmış satır değiştirilmez. Toplam XP saklanmaz, SUM(amount) ile hesaplanır.
CREATE TABLE xp_events (
    id          TEXT    NOT NULL PRIMARY KEY,             -- UUID
    source_type TEXT    NOT NULL,                         -- 'focus_session' veya 'streak'
    source_id   TEXT    NOT NULL,                         -- seansın kimliği, seride gün
    day         TEXT    NOT NULL,                         -- kullanıcının yerel günü: 2026-12-30
    amount      INTEGER NOT NULL CHECK (amount <> 0),     -- geri almada eksi
    created_at  TEXT    NOT NULL,
    updated_at  TEXT    NOT NULL,
    deleted_at  TEXT                                      -- silinmemişse NULL
);

-- Bir kaynağın net XP'si her ödülde sorulur. Index, bütün tabloyu okumadan bulmayı sağlar.
CREATE INDEX ix_xp_events_source ON xp_events (source_type, source_id, day);
