-- Görevler. Tamamlanan görevde completed_at dolar, geri alınınca yeniden NULL olur.
CREATE TABLE tasks (
    id           TEXT NOT NULL PRIMARY KEY,                                      -- UUID
    title        TEXT NOT NULL CHECK (length(title) > 0),
    size         TEXT NOT NULL CHECK (size IN ('small', 'medium', 'large')),
    completed_at TEXT,                                                           -- açıksa NULL
    created_at   TEXT NOT NULL,
    updated_at   TEXT NOT NULL,
    deleted_at   TEXT                                                            -- silinmemişse NULL
);

-- Bire çok ilişki: bir görevin birçok seansı olabilir, bir seansın en fazla bir görevi olur.
-- REFERENCES (foreign key), tasks tablosunda olmayan bir kimliğin yazılmasını engeller.
-- Görevsiz seanslarda ve bu sürümden önceki seanslarda NULL kalır.
ALTER TABLE focus_sessions ADD COLUMN task_id TEXT REFERENCES tasks (id);
