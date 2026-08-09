# Tractus.NET

> **Phase 05 — EF Core Entities and DbContext** | Tractus.NET · Web Dev Bootcamp

Replaces every hand-written query, every `DbDataReader` mapping, with EF Core — an ORM
that generates SQL from your model and reconstructs objects from query results for you.

Every query up to this point was written by hand, and every `DbDataReader` column was read
by name. Adding a field to `Exercise` would mean touching `MapRow()` and every query that
selects it. `Session` and `SessionEntry` have never actually been persisted together —
`AdoSessionRepository` only ever stored a session's `Id` and `Date`, with entries staying
in-memory since `phase-02`. This branch fixes both problems at once: `Exercise`, `Session`,
and `SessionEntry` become EF Core entities, and the relationship between them is finally
real, in the database, not just in an in-memory `List<T>`.

> **A note on scope.** `TrainingWeek`, `User`, and `UserProfile` are not EF Core entities
> yet — they stay exactly as they were in `phase-01`, plain C# classes with no persistence
> at all. Promoting them is `phase-10`'s job, once the pattern established here has had
> time to feel routine on two entities first.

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
| `phase-02_persistence_ado-raw-sql` | ADO.NET, `DbCommand`, `DbDataReader`, SQL by hand | None — the pain is the point |
| `phase-03_persistence_repo-pattern-ado` | Repository pattern, interface + impl, manual DI | Repository pattern |
| `phase-04_persistence_di-container-registration` | Built-in DI container, `AddScoped`, constructor injection | DI container |
| `📌 phase-05_orm_efcore-entities-dbcontext` | **current phase** — EF Core entities, `DbContext`, Data Annotations + Fluent API | ORM |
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

Additive challenges from `phase-04` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — `AddScoped` vs `AddTransient` for `DomainWiringDemo`

In this specific program, nothing would change — `Program.cs` resolves `DomainWiringDemo`
exactly once, from one scope, so whether the container hands back a cached instance
(`AddScoped`) or builds a fresh one (`AddTransient`) is unobservable when there's only ever
one request for it. The difference would matter the moment something is resolved *more than
once within the same scope* — imagine two different classes, both depending on the same
scoped repository, both constructed within one HTTP request: `AddScoped` guarantees they
share the same repository instance (and, once EF Core arrives, the same change-tracked
entities); `AddTransient` would silently give each of them a different instance, with no
compiler warning that anything had changed.

### Challenge 2 — a second, scoped `DbConnection`

If `DbConnection` were `AddScoped` instead of `AddSingleton`, a *new* `SqliteConnection`
would be constructed the first time anything in a *new* scope resolved it — and because
`"Data Source=:memory:"` creates a fresh, private in-memory database per connection (see
`phase-03`'s Challenge 1), that new scope's connection would point at an entirely empty
database, with `RunSchema()` running again against it. Nothing inserted by an earlier scope
would be visible. This is exactly why `DbConnection` stays `AddSingleton`.

### Challenge 4 — registering the concrete type instead of the interface

The app would build without error — DI registration is a runtime concern, not a compile-time
one; the C# compiler has no idea what's registered in `Program.cs`. It would fail the moment
the container tried to construct something that asks for `IExerciseRepository` in its
constructor — `GetRequiredService<DomainWiringDemo>()` would throw an
`InvalidOperationException` at startup, naming `IExerciseRepository` as a service that
couldn't be resolved. The failure is loud and immediate, just delayed from compile time to
the first run.

### Thought piece — what an ORM takes off our hands that the container can't

The container solved *who constructs objects and how long they live*. It has never known
anything about SQL, tables, or columns — `AdoExerciseRepository` still wrote every `SELECT`
and mapped every `DbDataReader` row by hand, container or no container. This entire branch
is the answer: EF Core takes over exactly the part dependency injection couldn't touch —
generating queries from your C# model and reconstructing objects from the rows that come
back.

### Thought piece — a tool that knows about the schema itself

Also this entire branch. `TractusDbContext` and its `OnModelCreating` configuration are
that tool — they're the one place in this codebase that knows `Exercise` maps to a table
called `exercise`, that `SessionEntry` has a foreign key to `Session`, and so on. Nothing
else in the codebase needs to know any of that anymore.

---

## 💡 Why we made this decision

**This is plumbing. The ORM is automating tedious repetition.** Without it,
`EfExerciseRepository.GetAll()` would still be `phase-03`'s `SELECT` statement, its own
`DbDataReader` loop, and its own `MapRow()`. With it, the same method is
`context.Exercises.ToList()` — one line, no SQL text anywhere. Make sure you know what
that line is replacing — you wrote it yourself, twice, in `phase-02` and `phase-03` —
before you let EF Core write it for you every time from here on.

**Data Annotations for simple constraints, Fluent API for relationships — and that split is
deliberate, not arbitrary.** `Exercise`'s properties (`[Key]`, `[Required]`,
`[MaxLength(100)]`) are simple, single-property constraints — Data Annotations express them
directly, right where the property is declared. The `Session` → `SessionEntry` and
`SessionEntry` → `Exercise` relationships involve *two* entities, a foreign key, and a
cascade-delete rule — nothing a single attribute on a single property can express cleanly.
Fluent API's `OnModelCreating` is where that configuration lives instead. If you've worked
through the Java branch, JPA does all of this through annotations alone — `@Entity`,
`@ManyToOne`, `@JoinColumn` sit directly on the field. EF Core's split is a genuine
ecosystem difference, not a design flaw in this repo: professional EF Core codebases
routinely mix both, for the same reason this one does.

**Read-only properties became `private set` — EF Core's mutation model needed it.**
`phase-01` made `Exercise`'s fields `readonly` on the reasoning that a catalogue entry's
attributes don't change after creation. `phase-02`'s `UpdateCategory` already quietly broke
that promise — a raw SQL `UPDATE` bypassed the C# object model entirely, so the `readonly`
field never had to be reassigned in memory to make it work. EF Core can't take that
shortcut: updating a tracked entity means loading it, changing a property, and calling
`SaveChanges()` — ordinary C# code, not SQL text. A `readonly` field with no setter makes
that impossible to express. `Exercise.Category` (and the rest of `Exercise`, `Session`, and
`SessionEntry`'s properties, for consistency) became auto-properties with `private set`,
and `Exercise` gained an explicit `Reclassify(string newCategory)` method — mutation stays a
named, intentional operation, it just stopped being impossible.

**Shadow foreign keys keep the domain model clean.** `SessionEntry` has no `SessionId` or
`ExerciseId` property anywhere in `SessionEntry.cs`. Both foreign keys are configured as
*shadow properties* in `TractusDbContext`'s `OnModelCreating` — EF Core tracks them
internally without either column needing a corresponding C# property at all. This keeps
persistence plumbing out of the domain model, in the same spirit as `phase-01`'s original
"the domain shouldn't be shaped by how it's stored" decision — it just took EF Core's
Fluent API to keep that promise once real foreign keys entered the picture.

```mermaid
classDiagram
    class Session {
        +Guid Id
        +DateOnly Date
        +IReadOnlyList~SessionEntry~ Entries
    }
    class SessionEntry {
        +Guid Id
        +Mode Mode
        +Laterality Laterality
    }
    class Exercise {
        +Guid Id
        +string Name
        +string Category
        +Reclassify(string)
    }
    Session "1" --> "*" SessionEntry : entries field\n(shadow FK: SessionId)
    SessionEntry "*" --> "1" Exercise : Exercise property\n(shadow FK: ExerciseId)
```

---

## 🎯 What we're doing in this branch

- Annotate `Exercise` with `[Key]`, `[Required]`, and `[MaxLength(100)]` Data Annotations;
  convert its properties to auto-properties with `private set`; add a `Reclassify(string)`
  method as the sanctioned way to change `Category`.
- Convert `Session` and `SessionEntry`'s properties to auto-properties with `private set`
  the same way, and give all three entities a `private` parameterless constructor for EF
  Core's materialization.
- Add [`Tractus/Persistence/TractusDbContext.cs`](Tractus/Persistence/TractusDbContext.cs)
  — a `DbContext` with `DbSet<Exercise>`, `DbSet<Session>`, and `DbSet<SessionEntry>`, and
  an `OnModelCreating` override configuring the `Session` ↔ `SessionEntry` ↔ `Exercise`
  relationships via Fluent API, including shadow foreign keys and a cascade-delete rule.
- Replace `AdoExerciseRepository`/`AdoSessionRepository` with
  [`EfExerciseRepository.cs`](Tractus/Persistence/EfExerciseRepository.cs) and
  [`EfSessionRepository.cs`](Tractus/Persistence/EfSessionRepository.cs), querying via LINQ
  against `TractusDbContext` instead of raw SQL. `IExerciseRepository` and
  `ISessionRepository` themselves don't change — callers can't tell the difference.
- Remove `schema.sql` and `RunSchema()` — `context.Database.EnsureCreated()` generates the
  schema from the EF Core model instead. (`EnsureCreated()` is a `phase-05`-only stand-in;
  `phase-09` replaces it with real EF Core Migrations.)
- Register `TractusDbContext` with `AddDbContext` in `Program.cs`, configured against the
  same singleton `DbConnection` from `phase-04` — the lifetime reasoning from that phase
  carries over unchanged.

---

## 🏆 The abstraction we earned

> No hand-written SQL exists anywhere in this codebase anymore, and no `DbDataReader`
> mapping exists anywhere either. EF Core generates the schema from the model, applies it,
> tracks every entity's state, and reconstructs objects from query results automatically —
> `context.Exercises.Where(e => e.Category == "Squat").ToList()` is a complete, working
> query with no SQL text visible at the call site. The cost isn't free, and it isn't new,
> either: entities need a parameterless constructor for EF Core to materialize them
> with — a real constraint, and the exact same one the Java branch of this repo hits with
> JPA's no-arg constructor requirement. This isn't ADO.NET-specific pain going away for
> free; it's the same domain-model constraint every ORM imposes, just paid once instead of
> per-query.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** what an ORM does and what ADO.NET code it replaces — connection management,
  parameterized commands, and manual `DbDataReader` mapping, all collapsed into LINQ
  queries against a `DbContext`.
- **Describe** the EF Core entity state lifecycle: `Detached` (not tracked), `Unchanged`
  (tracked, matches the database), `Added` (tracked, not yet saved), `Modified` (tracked,
  changed since loaded), `Deleted` (tracked, marked for removal) — the direct analog of
  JPA's transient/managed/detached/removed states.
- **Discuss** eager vs. lazy loading in EF Core — `.Include()` loads a related collection
  as part of the original query; lazy-loading proxies (not used in this repo) would load it
  on first access instead. EF Core does neither by default — see
  [What this phase revealed](#-what-this-phase-revealed).

### Apply
- **Annotate** domain classes with EF Core Data Annotations for simple constraints —
  `[Key]`, `[Required]`, `[MaxLength]` on `Exercise`.
- **Configure** relationships via Fluent API in `OnModelCreating` — `HasOne`/`WithMany`,
  shadow foreign keys, and a cascade-delete rule between `Session` and `SessionEntry`.
- **Demonstrate** using `DbContext` to add, find, query, and remove entities —
  `EfExerciseRepository` and `EfSessionRepository` do all four.
- **Construct** a LINQ-to-Entities query to retrieve entities by a condition — see
  `EfSessionRepository.GetAll()`'s `.Include()` chain.
- **Apply** `SaveChanges()` as the transaction-commit point — nothing is written to the
  database until it's called.

### Analyze
- **Identify** the N+1 query problem in a lazily-loaded relationship, and explain why it
  doesn't occur here — this repo never enables lazy-loading proxies, so every relationship
  access is either eagerly loaded via `.Include()` or explicitly empty; there's no hidden
  per-row query to trigger it. See [What this phase revealed](#-what-this-phase-revealed)
  for the trade this makes instead.

### Evaluate
- **Assess** a given entity configuration and identify a Data Annotation or Fluent API
  choice that would produce incorrect or inefficient SQL — a missing `[Required]` silently
  allowing `NULL`, or an unnecessary `.Include()` fetching a relationship nothing downstream
  reads.
- **Justify** choosing `.Include()`/`.ThenInclude()` over enabling lazy-loading proxies for
  this repo's relationships — the direct analog of choosing `JOIN FETCH` over
  `@EntityGraph` in the Java branch for a specific N+1 scenario.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **`DbContext`** | The EF Core object representing a session with the database — tracks entities, translates LINQ to SQL, and commits changes via `SaveChanges()`. |
| **`DbSet<T>`** | A queryable, in-memory-feeling collection backed by a database table — `context.Exercises` behaves like a `List<Exercise>` you can LINQ against. |
| **Entity state** | Every entity a `DbContext` tracks is in exactly one state — `Detached`, `Unchanged`, `Added`, `Modified`, or `Deleted` — determining what `SaveChanges()` does with it. |
| **Fluent API** | Configuration expressed as C# code in `OnModelCreating`, instead of attributes on the class — used here for anything relational that Data Annotations can't express. |
| **Shadow property** | A column EF Core tracks internally with no corresponding property on the C# class — `SessionEntry`'s `SessionId` and `ExerciseId` foreign keys exist only in the database and in EF Core's model, never in `SessionEntry.cs`. |
| **Eager loading (`.Include()`)** | Explicitly telling EF Core to load a related collection or reference as part of the original query, instead of leaving it empty. |

---

## 🔍 What to notice in the code

**[`Tractus/Domain/Exercise.cs`](Tractus/Domain/Exercise.cs)**
`[Key]`, `[Required]`, `[MaxLength(100)]` sit directly on each property — Data Annotations
for constraints that only ever concern this one property. Compare this file's shape to
`phase-04`'s version: every property is now `{ get; private set; }`, there's a new private
parameterless constructor, and a new `Reclassify(string)` method. The public constructor's
signature hasn't changed at all — every existing caller keeps working unmodified.

**[`Tractus/Domain/Session.cs`](Tractus/Domain/Session.cs) and [`SessionEntry.cs`](Tractus/Domain/SessionEntry.cs)**
Same auto-property conversion, same private materialization constructor. `Session.Entries`
still returns `IReadOnlyList<SessionEntry>` backed by a private `List<SessionEntry>` field —
unchanged from `phase-01` — because `TractusDbContext` configures that exact field as the
navigation's backing field via Fluent API, not by adding a public setter.

**[`Tractus/Persistence/TractusDbContext.cs`](Tractus/Persistence/TractusDbContext.cs)**
The one place in this codebase that knows a foreign key named `SessionId` or `ExerciseId`
exists at all. `OnModelCreating` configures the `Session` → `SessionEntry` relationship with
cascade delete (deleting a session deletes its entries) and points EF Core at `Session`'s
private `entries` field via `.HasField()` + `PropertyAccessMode.Field`.

**[`Tractus/Persistence/EfExerciseRepository.cs`](Tractus/Persistence/EfExerciseRepository.cs) and [`EfSessionRepository.cs`](Tractus/Persistence/EfSessionRepository.cs)**
Compare these to `phase-03`'s `Ado*` versions — same interfaces, same method signatures,
radically shorter implementations. `EfSessionRepository.GetAll()` calls
`.Include(s => s.Entries).ThenInclude(e => e.Exercise)` — the `entries` gap `phase-03`
called out explicitly (`AdoSessionRepository` only ever stored `Id`/`Date`) is closed here:
sessions read back through this repository now have their real entries attached.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
`RunSchema()` and `schema.sql` are gone. `context.Database.EnsureCreated()` replaces them —
called once, against the same singleton `DbConnection` `phase-04` introduced.
`AddDbContext<TractusDbContext>()` registers the context itself as scoped — EF Core's own
idiomatic default — while still routing every scope's context through that one shared,
already-open connection underneath.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** EF Core has no lazy loading by default. Access a navigation property
> that wasn't eagerly loaded with `.Include()`, and you don't get a query — you get `null`
> or an empty collection, silently, with no exception telling you that you forgot something.
> This is a sharper foot-gun than Hibernate's annotation-declared default (JPA's
> `@OneToMany`/`@ManyToOne` explicitly declare `FetchType.LAZY` or `FetchType.EAGER` as part
> of the mapping itself — the behavior is visible right where the relationship is defined).
> EF Core's default is closer to Hibernate's `FetchType.EAGER`, but *only* for relationships
> you remembered to `.Include()` — everything else comes back empty, and nothing about the
> entity's shape warns you. `EfSessionRepository.GetAll()` eagerly loads `Entries` and
> `Exercise` for exactly this reason: forgetting the `.Include()` chain here wouldn't throw,
> it would just quietly return sessions with zero entries, and that bug could sit unnoticed
> for a long time.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

The console output looks similar to `phase-04`'s, with one real difference worth watching
for: the "session headers round-tripped" section from `phase-03`/`phase-04` — sessions
coming back with zero entries — is gone. Sessions read back through `EfSessionRepository`
now show their actual entries, because `SessionEntry` is finally persisted for real:

```
Session [2026-08-09]
  [done]     Half Kneel Press        SetRepPerSide   Left       3 sets  8 reps  20 kg
  ...
Session [2026-08-11]
  [pending]  Pallof Press            SetRep          Bilateral  3 sets  12 reps
  [pending]  Goblet Squat            SetRep          Bilateral  4 sets  10 reps  40 kg
```

You'll also see a lot of `info: Microsoft.EntityFrameworkCore.Database.Command` lines
above that — EF Core logs every generated SQL statement, including the full `CREATE TABLE`
statements `EnsureCreated()` produces, by default at startup. Read a few of them; they're
the direct answer to "what SQL does my C# model actually produce."

```
dotnet test
```

Still no external services required — EF Core's SQLite provider runs against the same
in-memory database this repo has used since `phase-02`.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`EfExerciseRepository.Insert()` calls `context.Exercises.Add(exercise)` followed by
`context.SaveChanges()`. What entity state is `exercise` in immediately after `Add()`, and
what state is it in immediately after `SaveChanges()`? Why does the distinction matter for
what would happen if you called `SaveChanges()` a second time without adding anything new?

**Challenge 2 — Analytical**
`EfSessionRepository.GetAll()` uses `.Include(s => s.Entries).ThenInclude(e => e.Exercise)`.
Remove the `.ThenInclude(e => e.Exercise)` in your head (don't actually change the code) and
predict what `session.Entries[0].Exercise` would be at runtime. Would that throw, or would
it just be surprising?

**Challenge 3 — Additive**
Add a `FindByCategory(string category)` method to `IExerciseRepository`, implement it in
`EfExerciseRepository` with a LINQ `Where` clause, and call it once in `DomainWiringDemo` to
print every exercise in the `"Anti-Rotation / SI"` category.

**Challenge 4 — Analytical**
`Exercise.Category`'s setter is `private`, reachable only through `Reclassify()`.
`SessionEntry.Done`'s setter is `public`. Both properties are legitimately mutable after
construction. What's the actual difference between these two design choices, and is there a
case where you'd want `Reclassify()`'s style — a named method instead of an open
setter — for `Done` too?

**Challenge 5 — Additive (stretch)**
Add a `DeleteById(Guid sessionId)` method to `ISessionRepository`/`EfSessionRepository`
using `context.Sessions.Remove(...)`, and confirm — by querying `SessionEntries` directly
before and after — that the cascade-delete rule configured in `TractusDbContext` actually
removes the session's entries too, not just the session row itself.

---

## 💭 Thought pieces for the next branch

1. `EfExerciseRepository.GetAll()` is three lines of LINQ boilerplate. So is
   `EfSessionRepository.GetAll()`. So would a third repository's `GetAll()` be, if this repo
   had one. Is there a pattern here the framework could absorb, the same way `AddScoped`
   absorbed the repetitive `new` calls?

---

*Previous branch: `phase-04_persistence_di-container-registration`*
*Next branch: `phase-06_orm_generic-repository-base`*
