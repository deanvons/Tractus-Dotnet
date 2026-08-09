-- Hand-written schema for the Tractus exercise catalogue.
--
-- This is the only table phase-02 introduces. Session, SessionEntry, TrainingWeek,
-- User, and UserProfile stay in-memory-only for now — repeating this same scattered
-- pattern five more times would demonstrate the same pain five more times, not teach
-- anything new. One table is enough to feel it.
--
-- Run against SQLite in-memory on every startup (see RunSchema() in Program.cs) — there
-- is no persistence between runs yet. That arrives with Postgres in phase-09.
-- SOLUTION (Challenge 5, stretch): renamed from `category` to `movement_category`.
-- The C# side (Exercise.Category) keeps its original name — only the SQL column moved.
-- See the touch points this required in Program.cs: InsertExercises' column list and
-- parameter name, SelectAllExercises' column list, and MapRowToExercise's GetOrdinal
-- call, plus this file. Four places for a one-table, five-column schema.
CREATE TABLE exercise (
    id TEXT PRIMARY KEY,
    name TEXT NOT NULL,
    movement_category TEXT NOT NULL,
    movement_pattern TEXT NOT NULL,
    primary_muscle TEXT NOT NULL
);

-- NOTE: session only persists the header — id and date. SessionEntry stays in-memory;
-- see the phase-03 README's "What to notice in the code" for why this is a deliberate,
-- called-out scope, not an oversight.
CREATE TABLE session (
    id TEXT PRIMARY KEY,
    date TEXT NOT NULL
);
