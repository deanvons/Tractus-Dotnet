-- Hand-written schema for the Tractus exercise catalogue.
--
-- This is the only table phase-02 introduces. Session, SessionEntry, TrainingWeek,
-- User, and UserProfile stay in-memory-only for now — repeating this same scattered
-- pattern five more times would demonstrate the same pain five more times, not teach
-- anything new. One table is enough to feel it.
--
-- Run against SQLite in-memory on every startup (see RunSchema() in Program.cs) — there
-- is no persistence between runs yet. That arrives with Postgres in phase-09.
CREATE TABLE exercise (
    id TEXT PRIMARY KEY,
    name TEXT NOT NULL,
    category TEXT NOT NULL,
    movement_pattern TEXT NOT NULL,
    primary_muscle TEXT NOT NULL
);
