# Tractus.NET

> **Phase 02 — ADO.NET and Raw SQL** | Tractus.NET · Web Dev Bootcamp

Persists the exercise catalogue for the first time — by hand, with no framework help,
so you feel exactly what a framework will later take off your plate.

Every object built in `phase-01` lives only in memory. Restart the app and the entire
exercise catalogue, every session, everything — gone. This branch fixes that for one table
(`exercise`) using ADO.NET directly: you open a connection yourself, write the SQL yourself,
and map every row back into an `Exercise` object yourself. Nothing here is elegant on
purpose. The point of this phase isn't the code you write — it's the pain you're about to
feel, because that pain is exactly what `phase-03` through `phase-06` progressively take
away from you.

> **A note on scope.** This phase deliberately persists only `Exercise`. `Session`,
> `SessionEntry`, `TrainingWeek`, `User`, and `UserProfile` all stay in-memory, same as
> `phase-01`. Scattering the same hand-written SQL pattern across five more tables wouldn't
> teach you anything new — it would just be more of the same pain, repeated. One table is
> enough to feel it.

---

## 🗺️ Contents

- [Branch sequence](#-branch-sequence)
- [Solutions to previous challenges and thought pieces](#-solutions-to-previous-challenges-and-thought-pieces)
- [Why we made this decision](#-why-we-made-this-decision)
- [What we're doing in this branch](#-what-were-doing-in-this-branch)
- [Learning goals](#-learning-goals)
- [Key concepts](#-key-concepts)
- [What to notice in the code](#-what-to-notice-in-the-code)
- [What this phase revealed](#-what-this-phase-revealed)
- [Running this branch](#-running-this-branch)
- [Challenges for students](#-challenges-for-students)
- [Thought pieces for the next branch](#-thought-pieces-for-the-next-branch)

---

## 📍 Branch sequence

| Branch | What it introduces | Abstraction level |
|---|---|---|
| `main` | Base ASP.NET Core shell, no domain yet | Scaffold only |
| `phase-01_domain_plain-csharp-classes` | POCOs, object relationships, in-memory only | None |
| `📌 phase-02_persistence_ado-raw-sql` | **current phase** — ADO.NET, `DbCommand`, `DbDataReader`, SQL by hand | None — the pain is the point |
| `phase-03_persistence_repo-pattern-ado` | Repository pattern, interface + impl, manual DI | Repository pattern |
| `phase-04_persistence_di-container-registration` | Built-in DI container, `AddScoped`, constructor injection | DI container |
| `phase-05_orm_efcore-entities-dbcontext` | EF Core entities, `DbContext`, Data Annotations + Fluent API | ORM |
| `phase-06_orm_generic-repository-base` | Generic `IRepository<T>` / `EfRepository<T>` base | Generic repository |
| `phase-07_architecture_service-layer-console` | Service layer, three-tier architecture | Service layer |
| `phase-08_api_controllers-dtos` | MVC controllers, DTOs, Mapster, validation | REST API |
| `phase-09_api_swagger-postgres` | Swashbuckle/Swagger UI, Postgres via Npgsql, EF Core Migrations | API docs + migrations |
| `phase-10_domain_remaining-entities` | `TrainingWeek`, `User`, `UserProfile` promoted to EF Core entities | Persistence completeness |
| `phase-11_api_remaining-model-endpoints` | Full vertical slice for `User`, `UserProfile`, `TrainingWeek` | API completeness |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-01` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — the four pillars of OOP in phase-01's domain model

Two of the four pillars show up directly: **encapsulation** — every field in `Tractus/Domain/`
is `private`/`readonly`, with mutation only possible through a constructor or an explicit
method like `AddEntry()` — and a light form of **abstraction** — `Session.Entries` exposes
*what* you can do (read the list) without exposing *how* it's stored (a private, mutable
`List<T>`). **Inheritance** and **polymorphism** are absent, and that's not a gap — nothing in
the domain has needed a shared base type or a virtual method yet. Forcing a class hierarchy
in before anything calls for one would be the "reaching for structure this phase hasn't
earned" mistake this whole repo is trying to avoid.

### Challenge 2 — what the `IReadOnlyList` wrapper actually prevents

If `Session.Entries` returned the underlying `List<SessionEntry>` directly, any caller
holding that reference could call `.Add()`, `.Remove()`, or `.Clear()` on it and silently
change the session's state without ever going through `AddEntry()`. That matters the moment
`AddEntry()` needs to do more than append — validate an entry, raise an event, whatever a
later phase adds — because a caller bypassing it would skip that logic entirely, with no
compiler error to catch the mistake. `IReadOnlyList<T>` doesn't clone the list — it's still
a live view over the same data — but its type simply has no mutating members, so the
compiler rules out the bypass instead of a code reviewer having to catch it.

### Challenge 4 — should `TotalVolume` be stored or computed?

Computed, not stored. `SessionEntry.Sets`, `.Reps`, and `.Resistance` are all legitimately
mutable — correcting a logged value is a normal operation. If a session's total volume were
a stored field, every one of those corrections would need to remember to keep it in sync,
and the moment one code path forgets, the domain is silently holding a wrong number with
nothing flagging it. Computing it on demand from the fields that already exist costs a
trivial bit of arithmetic and is *always* correct relative to current state. This is the same
reasoning `phase-08` uses for `SiRisk`: derived values belong in behavior, not storage.

### Thought piece — how do we persist it?

This entire branch is the answer: ADO.NET, directly. See `Program.cs` and `schema.sql`.

### Thought piece — what's the cost of persistence without framework help?

Now visible in the code: you open and close every connection yourself, you write every
`INSERT`/`SELECT` statement by hand, and you map every `DbDataReader` row back into an
`Exercise` object field by field, yourself. Nothing here is wrong — it's just entirely
manual, and it's about to get repetitive the moment you add a second table. That repetition
is exactly what `phase-03`'s repository pattern exists to contain, and what `phase-05`'s ORM
eventually removes outright.

---

## 💡 Why we made this decision

**Raw ADO.NET first, on purpose.** It would be easy to reach straight for EF Core and skip
this phase entirely — nothing about the final product needs you to have written a
`SqliteConnection`/`DbCommand` pair by hand. But if EF Core is the first thing you ever see,
"`DbContext.Add()` persists an object" is just something you're told, not something you
understand. This phase exists so that later, when `phase-05` introduces `DbContext`, you
know *exactly* what it's replacing — a connection, a parameterized command, a manual
row-to-object mapping — because you wrote all three yourself first.

**Parameterized commands, never string concatenation.** Every value in this phase's SQL
goes in through a `DbParameter` (`@id`, `@name`, `@category`, ...), never through string
interpolation into the SQL text itself. This isn't a style preference — building
`$"INSERT INTO exercise VALUES ('{name}', ...)"` from user-controllable input is exactly
how SQL injection happens. A parameterized command sends the SQL text and the values
separately; the database driver, not string concatenation, is what puts them together
safely.

**A note on SQLite vs. Java's H2.** If you've worked through the Java branch of this repo,
it uses H2 as its zero-config dev database — this repo uses SQLite in-memory for the same
role (see `phase-plan.md`'s "Open questions" section for why). They play the same
pedagogical part, but they aren't the same engine: SQLite's type affinity is looser than
H2's, meaning SQLite is more forgiving about what you can shove into a `TEXT` or `INTEGER`
column than a stricter engine would be. That difference doesn't bite in *this* phase — but
it's worth knowing about now, because `phase-09`'s move to Postgres (a genuinely strict
engine) may surface a validation gap here that a stricter dev database would have caught
earlier. See [What this phase revealed](#-what-this-phase-revealed) below.

---

## 🎯 What we're doing in this branch

- Add [`Tractus/schema.sql`](Tractus/schema.sql) — a hand-written `CREATE TABLE exercise`
  statement, the only schema this phase needs.
- Add the `Microsoft.Data.Sqlite` package to `Tractus.csproj` and open a `SqliteConnection`
  (via the `DbConnection` base type) against an in-memory SQLite database at startup.
- Run `schema.sql` against that connection with a plain `DbCommand.ExecuteNonQuery()` —
  no migration tool, just a SQL file executed directly.
- Seed the exercise catalogue with parameterized `INSERT` statements — one `DbCommand` per
  row, values bound via `DbParameter`, never string-concatenated into the SQL text.
- Read the catalogue back with a parameterless `SELECT` and a hand-written
  `MapRowToExercise(DbDataReader)` function that constructs an `Exercise` from each row.
- Wrap every connection, command, and reader in a `using` declaration, and catch
  `DbException` around the whole seed-and-read sequence.
- Everything above lives directly in [`Program.cs`](Tractus/Program.cs) — no repository, no
  service, no separation at all yet. That's next phase's problem, not this one's.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** what ADO.NET is and how it enables an application to talk to a database —
  `DbConnection`, `DbCommand`, and `DbDataReader` are the three types doing all the work in
  this phase.
- **Identify** these three core ADO.NET types by name and role: `DbConnection` (the open
  channel to the database), `DbCommand` (a SQL statement plus its parameters), and
  `DbDataReader` (a forward-only cursor over a result set).
- **Describe** what a parameterized `DbCommand` is and why it's preferred over building SQL
  through string concatenation.
- **Discuss** what's actually happening when `Program.cs` calls `connection.Open()` — a real
  network/file-level connection is established to the SQLite engine before a single query
  can run.

### Apply
- **Demonstrate** opening a connection via `DbConnection`/`SqliteConnection` against an
  in-memory SQLite database.
- **Construct** and execute parameterized `INSERT` and `SELECT` statements using `DbCommand`.
- **Map** a `DbDataReader` row back to an `Exercise` object by hand, column by column.
- **Handle** database exceptions and connection lifecycle correctly using `using` — C#'s
  deterministic-disposal mechanism, the direct equivalent of Java's try-with-resources.

### Analyze
- **Identify** the points in `Program.cs` where database logic (opening connections,
  building SQL, mapping rows) is tangled directly with application logic (building the
  in-memory domain wiring demo) — there's no separation between them anywhere in this file.
- **Examine** what would need to change across this codebase if the `exercise` table, or
  one of its columns, were renamed — see the thought piece below.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **`DbConnection`** | An open channel to the database. Nothing else in ADO.NET works until one of these is open. |
| **`DbCommand`** | A single SQL statement, plus any parameters it needs, ready to execute against an open connection. |
| **Parameterized query** | A `DbCommand` whose values are supplied through `DbParameter` objects (`@name`), not by building the SQL string yourself. Prevents SQL injection and lets the driver handle type conversion correctly. |
| **`DbDataReader`** | A forward-only, read-only cursor over the rows a `SELECT` returned. You read it one row at a time, one column at a time. |
| **Deterministic disposal (`using`)** | Guarantees a connection, command, or reader is closed and its resources released as soon as the `using` block ends — even if an exception is thrown partway through. The direct C# equivalent of Java's try-with-resources. |

---

## 🔍 What to notice in the code

**[`Tractus/schema.sql`](Tractus/schema.sql)**
The entire schema this phase needs — one table, five columns, no foreign keys yet (there's
nothing to reference; `Session` and the rest aren't persisted). Read directly from disk at
startup via `File.ReadAllText` — no migration tool runs it, nothing versions it beyond git
itself.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
Everything from `phase-01`'s domain-wiring demo is still here, but the exercise catalogue
it uses no longer comes straight from an in-memory `List<Exercise>` — it's seeded into
SQLite, then read back out through `SelectAllExercises()`, so the objects the rest of the
demo uses have genuinely round-tripped through a database. Look at `RunSchema()`,
`InsertExercises()`, `SelectAllExercises()`, and `MapRowToExercise()` in particular — every
one of them is a small, self-contained piece of what an ORM will later do for you in a
single line. Notice, too, that all four of these functions live in the same file as the
domain-wiring demo, with nothing keeping database concerns separate from application
concerns — that's deliberate, and it's exactly what `phase-03` fixes.

**[`Tractus/Tractus.csproj`](Tractus/Tractus.csproj)**
Two additions: the `Microsoft.Data.Sqlite` package reference, and a `CopyToOutputDirectory`
setting on `schema.sql` so it's sitting next to the built `.dll` at runtime, where
`Program.cs` expects to find it. Project file changes like this aren't a learning goal for
this phase — they're build plumbing — but you'll see this pattern (adding a package,
copying a non-code file to the output) recur throughout the rest of this repo.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** SQLite's type affinity is looser than a strict engine's. SQLite will
> generally let you store a value in a column whose declared type doesn't match — a `TEXT`
> column can quietly hold an integer, for instance — where a stricter engine rejects that at
> insert time. Nothing in this phase's schema or data triggers that behavior (every column
> here really is `TEXT`, and every value really is a string), but it's worth knowing about
> now: Java's equivalent phase uses H2, a stricter dev database, so a type mismatch there
> tends to surface immediately, right where it was introduced. In this repo, the same class
> of mistake might not surface until `phase-09`'s move to Postgres — a genuinely strict
> engine — turns a validation gap that SQLite quietly tolerated into a real migration
> failure, several phases after the mistake was actually made.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

You'll see the exercise catalogue seeded into SQLite and read back out, followed by the same
session/training-week/profile wiring demo from `phase-01` — except now the `Exercise`
objects it's built from genuinely passed through a database round-trip first, not just an
in-memory list. It looks like this:

```
Tractus.NET — phase-02 domain wiring demo (Exercise catalogue round-tripped through SQLite)
Exercise catalogue:
  Exercise{Id=..., Name='Half Kneel Press', Category='Vertical Push', ...}
  Exercise{Id=..., Name='Trap Bar Deadlift', Category='Hinge Power', ...}
  ...

Session [2026-08-09]
  [done]     Half Kneel Press        SetRepPerSide   Left       3 sets  8 reps  20 kg
  ...
TrainingWeek{WeekNumber=1, StartDate=2026-08-09, Sessions=2}
TrainingWeek summary: 2 sessions, 6 total entries
UserProfile{DisplayName='Dean', User=dean, Sessions=2}
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5298
```

Every `Exercise` in that catalogue exists only because it was inserted into SQLite and read
back through `SelectAllExercises()` — delete the `INSERT` calls in `InsertExercises()` and
the catalogue printed above comes back empty, even though `seedCatalogue` in `Program.cs`
still builds the same six objects in memory.

```
dotnet test
```

No external services are needed — SQLite in-memory requires no setup, no connection string,
and no running database process. Everything in this phase is self-contained.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`InsertExercises()` builds every `INSERT` with a parameterized `DbCommand`. Rewrite one call
in your head (don't actually change the code) using string interpolation directly into
`CommandText` instead — `$"INSERT INTO exercise VALUES ('{exercise.Name}', ...)"`. What
`Exercise.Name` value, however unrealistic, would break that version or let it do something
it shouldn't?

**Challenge 2 — Analytical**
Every connection, command, and reader in `Program.cs` is opened inside a `using` declaration.
Pick one — say, the `DbConnection` in `DemoDomainWiring()` — and explain what would go wrong,
concretely, if the `using` were removed and the connection were never explicitly closed.

**Challenge 3 — Additive**
Add a parameterized `UPDATE` statement — a new function, `UpdateExerciseCategory(DbConnection
connection, Guid exerciseId, string newCategory)` — that changes a single exercise's
`category` column by `id`. Call it once in `DemoDomainWiring()` after the catalogue is seeded,
and confirm the change shows up when you `SelectAllExercises()` again.

**Challenge 4 — Analytical**
Find the exact lines in `Program.cs` where SQL text, connection management, and the
in-memory domain-wiring demo are all sitting in the same function. If you had to explain to
someone why that's a problem — not just that "it's messy" — what specifically would you
point to?

**Challenge 5 — Additive (stretch)**
Rename the `category` column to `movement_category` — in `schema.sql`, and everywhere in
`Program.cs` that needs to change to keep the app working. Count how many places you had to
touch. Keep that number in mind for the next branch's thought piece.

---

## 💭 Thought pieces for the next branch

1. All the SQL lives directly in `Program.cs`. Rename the `exercise` table itself (not just
   a column, this time) — how many places do you have to hunt through, and how confident are
   you that you found every one of them?
2. Every query in this phase reads or writes one specific type, `Exercise`, by hand. If a
   second table needed the exact same pattern — open a connection, build a command, map a
   reader — what part of that pattern could be written once and reused, instead of retyped?

---

*Previous branch: `phase-01_domain_plain-csharp-classes`*
*Next branch: `phase-03_persistence_repo-pattern-ado`*
