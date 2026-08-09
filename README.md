# Tractus.NET

> **Phase 03 — Repository Pattern with ADO.NET** | Tractus.NET · Web Dev Bootcamp

Pulls every SQL statement out of `Program.cs` and behind an interface — same ADO.NET
underneath, but application code no longer knows or cares that SQL is involved at all.

`phase-02` proved persistence works, at the cost of every connection, command, and reader
living directly inside `Program.cs`, tangled with the domain-wiring demo that has nothing to
do with databases. That code was impossible to reuse and effectively untestable in
isolation — there was no seam anywhere to substitute a fake data source for a test, and no
single place to look when the schema changed. This branch introduces that seam: a repository
interface per entity, and an ADO.NET-backed implementation behind it. The SQL doesn't get any
prettier. It just stops being anyone else's problem.

---

## 🗺️ Contents

- [Branch sequence](#-branch-sequence)
- [Solutions to previous challenges and thought pieces](#-solutions-to-previous-challenges-and-thought-pieces)
- [Why we made this decision](#-why-we-made-this-decision)
- [What we're doing in this branch](#-what-were-doing-in-this-branch)
- [The abstraction we earned](#-the-abstraction-we-earned)
- [Learning goals](#-learning-goals)
- [Key concepts](#-key-concepts)
- [What to notice in the code](#-what-to-notice-in-the-code)
- [Running this branch](#-running-this-branch)
- [Challenges for students](#-challenges-for-students)
- [Thought pieces for the next branch](#-thought-pieces-for-the-next-branch)

---

## 📍 Branch sequence

| Branch | What it introduces | Abstraction level |
|---|---|---|
| `main` | Base ASP.NET Core shell, no domain yet | Scaffold only |
| `phase-01_domain_plain-csharp-classes` | POCOs, object relationships, in-memory only | None |
| `phase-02_persistence_ado-raw-sql` | ADO.NET, `DbCommand`, `DbDataReader`, SQL by hand | None — the pain is the point |
| `📌 phase-03_persistence_repo-pattern-ado` | **current phase** — Repository pattern, interface + impl, manual DI | Repository pattern |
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

Additive challenges from `phase-02` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — what would break with string-interpolated SQL

An `Exercise.Name` containing a single quote followed by SQL — something like
`O'Brien'; DROP TABLE exercise; --` — would break a string-interpolated `INSERT` in two
ways. First, the stray `'` alone would produce invalid SQL and throw at execution time.
Second, and worse, if it happened to parse, the trailing `DROP TABLE exercise;` would
execute as a second statement — the exact SQL-injection shape parameterized commands exist
to prevent. A `DbParameter` never lets user-controllable text become part of the SQL
grammar; it's always treated as a value, no matter what characters it contains.

### Challenge 2 — what breaks without `using` on the connection

Without `using`, the `SqliteConnection` created in `DemoDomainWiring()` is never explicitly
closed. For this phase's SQLite in-memory database that mostly means the connection (and
the entire in-memory database behind it) stays alive until the garbage collector eventually
finalizes it — unpredictable, and wasteful in a long-running process. For a real network
database (Postgres, from `phase-09` onward), it's worse: an unclosed connection holds a
server-side connection slot indefinitely. Enough of those and the connection pool exhausts,
and every *other* part of the app that needs a database connection starts failing — a
resource leak in one function taking down something unrelated.

### Challenge 4 — where database logic and application logic were tangled

In `phase-02`'s `Program.cs`, `DemoDomainWiring()` built the exercise catalogue, opened a
`SqliteConnection`, ran `schema.sql`, called `InsertExercises()` and `SelectAllExercises()`
— then, in the very same function, went straight on to build `Session`, `TrainingWeek`, and
`UserProfile` objects that have nothing to do with a database at all. The concrete problem
isn't "it's messy" — it's that there was no way to test the domain-wiring logic without
also standing up a real SQLite connection, and no way to test the SQL logic without also
constructing the entire in-memory demo around it. Two concerns with no reason to depend on
each other were forced to live in the same function.

### Thought piece — renaming the `exercise` table

`phase-02`'s Challenge 5 already made you count the touch points for renaming a *column* —
four places, in one file. Renaming the table itself would have hit the same four places
plus `schema.sql`'s `CREATE TABLE` line. This branch's repository pattern doesn't reduce
that count for `AdoExerciseRepository` itself — the SQL still names the table five times
internally. What it *does* do is guarantee those touch points live in exactly one file
(`AdoExerciseRepository.cs`) instead of being scattered through `Program.cs` alongside
unrelated code. A rename is still manual, but now it's a search within one class, not a
hunt across a whole file that also does other things.

### Thought piece — what part of the pattern could be written once and reused

`RunSchema()`, `AddParameter()`, and the connection-lifecycle `using` pattern were all
identical regardless of which entity they served. This branch reuses that insight
narrowly — a private `MapRow()` per repository, written once and called by every query in
that class — without yet generalizing further. Whether `AddParameter()` and the CRUD shape
itself can be shared *across* repositories, not just within one, is exactly what
`phase-06`'s generic repository base takes on.

---

## 💡 Why we made this decision

**Program to an interface, not an implementation.** `IExerciseRepository` and
`ISessionRepository` declare *what* the application layer needs — get everything, insert
one, update a category — without saying anything about *how*. `AdoExerciseRepository` and
`AdoSessionRepository` are the only two classes in the whole codebase that know SQL exists.
Everything else — `DomainWiringDemo`, and every future controller or service — depends on
the interface, never the ADO.NET class directly. That's the entire trade this phase makes:
one more file per entity, in exchange for a single, named seam where the data-access
strategy could change without anything above it noticing.

**This is plumbing. The pattern is automating tedious repetition.** Without it, every
caller that needs the exercise catalogue would need to know how to open a `SqliteConnection`,
build a `SELECT`, and map a `DbDataReader` row — the exact code `phase-02` wrote directly in
`Program.cs`. `IExerciseRepository.GetAll()` is what that caller gets to write instead: one
line, no SQL in sight. Make sure you know what it's doing — read
[`AdoExerciseRepository.cs`](Tractus/Persistence/AdoExerciseRepository.cs) — before you let
a repository do it for you every day for the rest of this repo.

**Manual dependency injection, on purpose.** `DomainWiringDemo`'s constructor takes
`IExerciseRepository` and `ISessionRepository` as parameters — nobody hands it a connection
string or builds a repository for it. `Program.cs` constructs the concrete `Ado*`
repositories once, then passes them in by hand. This is dependency injection in its most
literal form: a dependency, injected, via a constructor. `phase-04` automates the "by hand"
part with a container. It doesn't change *what* is happening here, only *who* does the
wiring.

```mermaid
flowchart LR
    Program["Program.cs"] -->|constructs, passes in| Demo["DomainWiringDemo"]
    Demo -->|depends on interface only| IEx["IExerciseRepository"]
    Demo -->|depends on interface only| ISe["ISessionRepository"]
    IEx -.implemented by.-> AdoEx["AdoExerciseRepository"]
    ISe -.implemented by.-> AdoSe["AdoSessionRepository"]
    AdoEx -->|ADO.NET| DB[(SQLite in-memory)]
    AdoSe -->|ADO.NET| DB
```

---

## 🎯 What we're doing in this branch

- Add [`Tractus/Persistence/IExerciseRepository.cs`](Tractus/Persistence/IExerciseRepository.cs)
  and [`ISessionRepository.cs`](Tractus/Persistence/ISessionRepository.cs) — the data-access
  contracts, with no ADO.NET types anywhere in either interface.
- Add [`AdoExerciseRepository.cs`](Tractus/Persistence/AdoExerciseRepository.cs) and
  [`AdoSessionRepository.cs`](Tractus/Persistence/AdoSessionRepository.cs) — the ADO.NET
  implementations, each with its own private `MapRow(DbDataReader)` method written once and
  called by every query in that class.
- Extend `schema.sql` with a `session` table (`id`, `date` only — `SessionEntry` stays
  in-memory; see "What to notice in the code" for why this isn't a gap).
- Add [`DomainWiringDemo.cs`](Tractus/DomainWiringDemo.cs) — a class whose constructor takes
  `IExerciseRepository` and `ISessionRepository`, demonstrating manual dependency injection.
  All the domain-wiring logic from `phase-01`/`phase-02` moves here from `Program.cs`.
- Reduce `Program.cs` to: open a connection, run the schema, construct the two `Ado*`
  repositories, construct `DomainWiringDemo` with them, and call `Run()`. No SQL, no
  `DbCommand`, no `DbDataReader` — all of that now lives behind the interfaces.

---

## 🏆 The abstraction we earned

> All SQL for a given entity now lives in exactly one class. A schema change — a renamed
> column, a new query — touches one file, not a function that also builds unrelated domain
> objects. `DomainWiringDemo` could be tested today with a hand-written fake
> `IExerciseRepository` that never touches a real database, something that was flatly
> impossible when the SQL lived directly inside the function under test. The cost is real —
> two more files per entity than `phase-02` needed — and that cost compounds as more
> entities are added. Whether the compounding cost is itself a problem worth solving is
> exactly what `phase-06` picks up.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** the repository pattern and the specific problem it solves — untestable,
  unreusable data-access code tangled with application logic.
- **Discuss** what it means to program to an interface rather than an implementation, using
  `DomainWiringDemo`'s dependency on `IExerciseRepository` (never `AdoExerciseRepository`
  directly) as the concrete example.

### Apply
- **Construct** a repository interface defining the data-access contract for an entity —
  `IExerciseRepository` and `ISessionRepository`.
- **Implement** each interface with an ADO.NET-backed class, moving all SQL out of the
  application layer — `AdoExerciseRepository` and `AdoSessionRepository`.
- **Demonstrate** manual dependency injection by passing a repository instance via a
  constructor — `DomainWiringDemo(IExerciseRepository, ISessionRepository)`.

### Analyze
- **Compare** `Program.cs` before this branch (SQL and domain logic in one function) and
  after (a five-line composition root with no SQL at all).
- **Assess** the trade-off this phase makes: more files and more structure, in exchange for
  a single point of change per entity — and how that trade compounds as entity count grows.

### Evaluate
- **Justify** when the repository pattern is worth its added complexity, and when it would
  be over-engineering — think about the smallest app you'd still reach for it in, and the
  smallest one where you wouldn't.
- **Critique** `phase-02`'s `Program.cs` by pointing to the specific lines where a single
  function had more than one reason to change — the textbook definition of a single
  responsibility principle violation.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Repository pattern** | An interface that describes the data operations an entity supports, with a separate class doing the actual work behind it. Callers depend on the interface. |
| **Program to an interface** | Depending on `IExerciseRepository`, never `AdoExerciseRepository`, anywhere outside the one line that constructs it. The dependency is the contract, not the implementation. |
| **Manual dependency injection** | Passing an already-constructed dependency into a class through its constructor, instead of the class building or looking up that dependency itself. |
| **Composition root** | The one place — here, `Program.cs` — where concrete implementations get constructed and wired together. Everything else in the app only ever sees interfaces. |

---

## 🔍 What to notice in the code

**[`Tractus/Persistence/IExerciseRepository.cs`](Tractus/Persistence/IExerciseRepository.cs) and [`ISessionRepository.cs`](Tractus/Persistence/ISessionRepository.cs)**
Neither interface mentions `DbConnection`, `DbCommand`, or SQL anywhere. That's the whole
point — a caller reading these two files learns exactly what operations exist and nothing
about how they're carried out.

**[`Tractus/Persistence/AdoExerciseRepository.cs`](Tractus/Persistence/AdoExerciseRepository.cs)**
This is `phase-02`'s `InsertExercises()`, `SelectAllExercises()`, `MapRowToExercise()`, and
`UpdateExerciseCategory()` moved here almost unchanged, now as methods on a class holding a
`DbConnection` field set once in the constructor. `MapRow()` is private — nothing outside
this class needs to know a `DbDataReader` exists.

**[`Tractus/Persistence/AdoSessionRepository.cs`](Tractus/Persistence/AdoSessionRepository.cs)**
Only persists `Session.Id` and `Session.Date` — `SessionEntry` objects stay entirely
in-memory. This isn't an oversight: adding full entry persistence here would mean designing
a foreign-key relationship and a second `MapRow()` shape before you've even seen the
repository pattern applied once. `GetAll()` reconstructs each `Session` with an *empty*
entries list — a real gap, called out on purpose, not hidden.

**[`Tractus/DomainWiringDemo.cs`](Tractus/DomainWiringDemo.cs)**
Everything `phase-02`'s `DemoDomainWiring()` did, minus every line of SQL. Its constructor
signature — `DomainWiringDemo(IExerciseRepository exerciseRepository, ISessionRepository
sessionRepository)` — is the "manual dependency injection" code goal made literal.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
Compare this file's length to `phase-02`'s version. It now does exactly five things: open a
connection, run the schema, construct the two `Ado*` repositories, construct
`DomainWiringDemo`, and run it. This file is what a *composition root* looks like — the one
place concrete types get named at all.

**[`Tractus/schema.sql`](Tractus/schema.sql)**
Gains a `session` table — `id` and `date` only, matching `AdoSessionRepository`'s narrower
scope described above.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

You'll see the same exercise-catalogue and session-wiring output as `phase-02`, plus a new
block proving the session headers round-tripped through their own table — `Id` and `Date`
only, with an empty entries count, confirming `AdoSessionRepository`'s scope is exactly what
this README says it is, not silently more:

```
Tractus.NET — phase-03 domain wiring demo (via repositories, no SQL in this file)
Exercise catalogue:
  Exercise{Id=..., Name='Half Kneel Press', Category='Vertical Push', ...}
  ...

Session [2026-08-09]
  ...
TrainingWeek summary: 2 sessions, 6 total entries
UserProfile{DisplayName='Dean', User=dean, Sessions=2}

Session headers round-tripped through AdoSessionRepository (entries not persisted yet):
  Session ... [2026-08-09] — 0 entries (not stored)
  Session ... [2026-08-11] — 0 entries (not stored)
```

```
dotnet test
```

Still no external services required — SQLite in-memory needs no setup.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`AdoExerciseRepository` and `AdoSessionRepository` each hold their own `DbConnection` field,
set once in their constructor. What would go wrong if two repository instances were
constructed with two *different* `SqliteConnection` objects, both pointed at
`"Data Source=:memory:"`, in the same run of this program?

**Challenge 2 — Analytical**
`DomainWiringDemo` depends on `IExerciseRepository`, not `AdoExerciseRepository`. Suppose you
wanted to write a test for `DomainWiringDemo` that never touches a real database. Describe,
in words, what a fake `IExerciseRepository` for that test would need to do — you don't need
to write the C#.

**Challenge 3 — Additive**
Add a `DeleteById(Guid id)` method to `IExerciseRepository`, implement it in
`AdoExerciseRepository` with a parameterized `DELETE`, and call it once in
`DomainWiringDemo` to remove one exercise from the catalogue before it's printed.

**Challenge 4 — Analytical**
`AdoExerciseRepository` and `AdoSessionRepository` each have their own private
`AddParameter()` helper — the exact same five lines, copy-pasted between the two classes.
Is this duplication a problem worth fixing right now, in this phase? What would you need in
order to remove it cleanly, and why doesn't this phase have that yet?

**Challenge 5 — Additive (stretch)**
Add a `Count()` method to `ISessionRepository`/`AdoSessionRepository` that returns how many
session rows exist in the table via `SELECT COUNT(*)`, without fetching or mapping any rows
at all. Call it from `DomainWiringDemo` and print the result.

---

## 💭 Thought pieces for the next branch

1. With ten entities, `Program.cs`'s composition root grows to ten `new Ado...Repository(...)`
   calls and ten interface variables, all wired by hand. What would you want a framework to
   do here instead?
2. `AdoExerciseRepository` and `AdoSessionRepository` are each constructed with a
   `DbConnection` passed in by hand, in `Program.cs`. If a class needed both repositories
   *and* a third dependency, and that third dependency itself needed a fourth — how far does
   "wire it by hand" scale before it becomes its own maintenance problem?

---

*Previous branch: `phase-02_persistence_ado-raw-sql`*
*Next branch: `phase-04_persistence_di-container-registration`*
