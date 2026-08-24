# Tractus.NET

> **Phase 07 — Service Layer and Three-Layer Architecture** | Tractus.NET · Web Dev Bootcamp

Gives business logic a home. Until now, it had nowhere to live except the console harness
directly — this branch inserts a service layer between `DomainWiringDemo` and the
repositories, and the console harness stops touching a repository at all.

Every operation so far has been pure data access — get, add, update, delete, filter. Nothing
in this repo has needed to combine two entities, derive a value from existing data, or
validate an input before it reaches the database. That's about to change: adding an entry to
a session means loading the session, loading the exercise, wiring them together, and saving
— three steps across two entities, and nowhere sensible to put that logic except somewhere
new. This branch is that somewhere.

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
| `phase-05_orm_efcore-entities-dbcontext` | EF Core entities, `DbContext`, Data Annotations + Fluent API | ORM |
| `phase-06_orm_generic-repository-base` | Generic `IRepository<T>` / `EfRepository<T>` base | Generic repository |
| `📌 phase-07_architecture_service-layer-console` | **current phase** — Service layer, three-tier architecture | Service layer |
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

Additive challenges from `phase-06` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — should `Update`/`Delete` be async too?

There's a real argument for it: both genuinely call `Context.SaveChanges()`, a database
write, synchronously. Making them async (`UpdateAsync`, `DeleteAsync`, calling
`SaveChangesAsync()`) would make the interface consistent — every method that touches the
database would be async, no exceptions. What holds this branch back from doing it: `Update`
and `Delete`'s *first* step (marking an already-tracked entity as `Modified`/`Deleted`) is
genuinely synchronous, in-memory work — only the `SaveChanges()` call at the end is I/O. The
asymmetry is honest about that distinction; making everything uniformly async would hide it.
Reasonable teams land on either side of this one.

### Challenge 2 — why `ExerciseRepository` needs no override

`Exercise` has no relationships to eagerly load — every one of its properties is a scalar
(`Guid`, `string`, an enum from `phase-07` onward). `Session` has `Entries`, a collection
that requires `.Include()` to avoid coming back empty. The generic base's default
`GetAllAsync()` is sufficient for any entity with no navigation properties to load;
`Exercise` is exactly that, and `Session` isn't.

### Challenge 3 — `FindByMovementPatternAsync`

Solved in this branch's `SOLUTION:` commit, at the repository level — see
`IExerciseRepository.cs`/`ExerciseRepository.cs`. It isn't called directly from
`DomainWiringDemo`, though: this phase retires all direct repository access from the
console harness (see below), so it's demonstrated through `ExerciseService` instead, once
that exists.

### Challenge 5 — `GetByIdAsync()` returning `null`

Already resolved, as it turns out — `ExerciseRepository.UpdateCategoryAsync()` was written
against the inherited `GetByIdAsync()` from the start in `phase-06`, with an explicit
`InvalidOperationException` when the id doesn't resolve to a row. Worth calling out
directly: that's the same decision this challenge asks you to make explicitly — a missing
id is treated as a caller error, loud and immediate, not a silent no-op.

---

## 💡 Why we made this decision

**This is plumbing. The service layer is where business rules live, not where they get
smuggled into whatever layer is closest at hand.** Before this branch,
`DomainWiringDemo` called repositories directly — data access and "what this app actually
does" were the same code. That works while every operation is a single CRUD call. It stops
working the moment an operation needs two repositories, or needs to derive a value, or
needs to reject bad input before it reaches the database — exactly what
`SessionService.AddEntryToSessionAsync()` and `ComputeSiRisk()` need to do in this branch.

**`AddEntryToSessionAsync()` is the cross-entity operation this whole phase is built
around.** Adding an entry to a session means: load the session, load the exercise, build a
`SessionEntry` that references both, attach it to the session, save. No single repository
can do that — `ISessionRepository` doesn't know about `Exercise`, and `IExerciseRepository`
doesn't know about `Session`. `SessionService` depends on *both* repositories precisely
because this operation genuinely spans both entities. That's what a service layer is for:
coordination a single repository structurally cannot do.

**`SiRisk` belongs here, not on the entity and not in the repository.** `ComputeSiRisk()`
derives a risk level from a `SessionEntry`'s `Laterality` and its `Exercise`'s
`MovementPredictability` — a piece of domain knowledge about injury risk, not a stored
fact. It's never written to the database and never stored on `SessionEntry` itself; it's
computed fresh, every time, from data that's already there. If you've worked through the
Java branch, note that it computes `siRisk` per-`Exercise`, from fields that live directly
on `Exercise` there — this port computes it per-`SessionEntry` instead, using the entry's
own `Laterality`, because that's where `Laterality` has lived in this domain since
`phase-01` (a session-specific choice, not a fixed catalogue attribute). Same domain
knowledge, applied at the point in this port's model where the underlying data actually
lives.

**Dependency direction only ever points one way.** Presentation (`DomainWiringDemo`) depends
on services. Services depend on repositories. Repositories depend on `TractusDbContext`.
Nothing flows back up — a repository has never heard of `DomainWiringDemo`, and after this
branch, `DomainWiringDemo` has never heard of a repository either.

```mermaid
flowchart LR
    Demo["DomainWiringDemo\n(presentation)"] --> ExSvc["IExerciseService"]
    Demo --> SeSvc["ISessionService"]
    ExSvc -.implemented by.-> ExSvcImpl["ExerciseService"]
    SeSvc -.implemented by.-> SeSvcImpl["SessionService"]
    ExSvcImpl --> ExRepo["IExerciseRepository"]
    SeSvcImpl --> ExRepo
    SeSvcImpl --> SeRepo["ISessionRepository"]
    ExRepo -.implemented by.-> ExRepoImpl["ExerciseRepository"]
    SeRepo -.implemented by.-> SeRepoImpl["SessionRepository"]
    ExRepoImpl --> Ctx["TractusDbContext"]
    SeRepoImpl --> Ctx
```

**No `[Transactional]`-equivalent needed for the common case.** If you've worked through
the Java branch, Spring's `@Transactional` is something you reach for explicitly, often per
method, to define a transaction boundary. EF Core's `SaveChangesAsync()` is implicitly
transactional for a single call — every change tracked since the last save commits or rolls
back together, automatically. `SessionService.AddEntryToSessionAsync()` doesn't need any
transaction attribute or explicit `BeginTransaction()` call for this reason. An explicit
`IDbContextTransaction` only becomes necessary when an operation needs multiple separate
`SaveChanges()` calls to succeed or fail as one unit — a scenario this repo doesn't hit yet.

---

## 🎯 What we're doing in this branch

- Add [`Tractus/Domain/MovementPredictability.cs`](Tractus/Domain/MovementPredictability.cs)
  (`Controlled`, `Dynamic`, `Unpredictable`) and
  [`SiRiskLevel.cs`](Tractus/Domain/SiRiskLevel.cs) (`Low`, `LowMedium`, `Medium`,
  `MediumHigh`, `High`) — two new enums, plus a `MovementPredictability` property on
  `Exercise`.
- Add [`Tractus/Services/IExerciseService.cs`](Tractus/Services/IExerciseService.cs) /
  [`ExerciseService.cs`](Tractus/Services/ExerciseService.cs) — wraps
  `IExerciseRepository`, adding input validation (a blank category or movement pattern is
  rejected before it reaches the repository) that has no home in the repository layer.
- Add [`Tractus/Services/ISessionService.cs`](Tractus/Services/ISessionService.cs) /
  [`SessionService.cs`](Tractus/Services/SessionService.cs) — wraps *both*
  `ISessionRepository` and `IExerciseRepository`, adding `AddEntryToSessionAsync()` (the
  cross-entity operation) and two derived-field computations, `ComputeSiRisk()` and
  `ComputeSessionTrunkLoad()`.
- Register both services as `AddScoped` in `Program.cs` — no attribute equivalent to
  `[Service]` needed, same explicit-registration pattern from `phase-04`.
- Refactor `DomainWiringDemo` to depend on `IExerciseService`/`ISessionService` exclusively
  — every direct repository call it used to make is now a service call instead.

---

## 🏆 The abstraction we earned

> `DomainWiringDemo` → service → repository → database. When REST controllers replace the
> console harness in `phase-08`, they'll slot in exactly where `DomainWiringDemo` is now —
> the service and repository layers underneath don't change at all, because the console
> harness was never anything more than one particular caller of the service layer. The
> cost is real: a simple save now crosses two layers instead of one, and this branch adds
> four new files for logic that could, today, still fit in `DomainWiringDemo` directly. The
> payoff isn't visible yet — it shows up the moment a second caller (a controller) needs the
> exact same business logic the console harness already has, with zero duplication.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Describe** the role of a service layer in a three-tier architecture — the layer where
  business rules, validation, and cross-entity coordination live, distinct from both
  storage and presentation.
- **Explain** why business logic shouldn't live in the persistence layer (a repository has
  no business context, only data-access concerns) or the presentation layer (a console
  harness or controller should orchestrate calls, not contain the rules).

### Apply
- **Construct** a service class encapsulating business logic, including derived-field
  computation — `SessionService.ComputeSiRisk()` and `ComputeSessionTrunkLoad()`, mirroring
  the Java domain's `siRisk` and `sessionTrunkLoad` derivations.
- **Demonstrate** repositories being used exclusively from within services, never from the
  presentation layer — `DomainWiringDemo` has no repository dependency anywhere after this
  branch.
- **Refactor** the console harness to delegate all logic to services.

### Analyze
- **Map** the dependency direction: presentation → service → repository, nothing flows
  upward — see the diagram above, and confirm it by tracing `DomainWiringDemo`'s
  constructor parameters against `SessionService`'s.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Service layer** | The middle tier of a three-layer architecture — business logic and coordination, sitting between presentation and persistence. |
| **Cross-entity operation** | Business logic that genuinely needs more than one repository — `AddEntryToSessionAsync()` needs both `Session` and `Exercise`. |
| **Derived value** | Data computed from what's already stored, never itself stored — `SiRisk`, computed fresh from `Laterality` and `MovementPredictability` every time it's asked for. |
| **Implicit transaction** | EF Core's default: a single `SaveChangesAsync()` call is automatically all-or-nothing, with no attribute or explicit transaction object required. |

---

## 🔍 What to notice in the code

**[`Tractus/Services/ExerciseService.cs`](Tractus/Services/ExerciseService.cs)**
Most methods are one-line pass-throughs to `IExerciseRepository` — that's expected, not a
sign this layer is pointless. `FindByCategoryAsync`/`FindByMovementPatternAsync` add a
blank-input check before delegating; that check has no natural home in the repository
(which shouldn't know what a "valid" category looks like) or the presentation layer (which
shouldn't duplicate the rule every place it calls this method).

**[`Tractus/Services/SessionService.cs`](Tractus/Services/SessionService.cs)**
`AddEntryToSessionAsync()` is the method this phase is about: it loads a `Session` and an
`Exercise` from two different repositories, constructs a `SessionEntry`, wires it into the
session via `Session.AddEntry()`, then persists it via `ISessionRepository.AddEntryAsync()`
— logic no single repository could contain. `ComputeSiRisk()` and
`ComputeSessionTrunkLoad()` are pure functions by contrast — no repository call in
either — deriving a value from data already in hand: the first from a single entry's
`Laterality` and `Exercise.MovementPredictability`, the second by summing `Resistance`
across a session's `"Anti-Rotation / SI"` entries.

**[`Tractus/Persistence/SessionRepository.cs`](Tractus/Persistence/SessionRepository.cs)**
`AddEntryAsync()` is new in this phase, and it exists because of a real bug — see
[What this phase revealed](#-what-this-phase-revealed) below. It's not `Update(session)`;
read the comment on the method itself for why.

**[`Tractus/Domain/Exercise.cs`](Tractus/Domain/Exercise.cs)**
Gained a `MovementPredictability` property — the public constructor's parameter list grew
for the first time since `phase-01`. Every existing call site (`DomainWiringDemo`'s seed
catalogue) needed an explicit value; there was no sensible default to fall back to
silently.

**[`Tractus/DomainWiringDemo.cs`](Tractus/DomainWiringDemo.cs)**
No `IExerciseRepository` or `ISessionRepository` anywhere in this file anymore — only
`IExerciseService` and `ISessionService`. Compare its constructor to `phase-06`'s version:
same shape, different dependencies, and that similarity is the point — swapping what a
class depends on doesn't require rewriting how it's constructed.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** `AddEntryToSessionAsync()`'s first working implementation used the
> generic `Update(session)` inherited from `EfRepository<T>` to persist a new
> `SessionEntry` just wired into an already-tracked `Session`'s `Entries` collection. It
> threw `DbUpdateConcurrencyException: expected to affect 1 row(s), but actually affected
> 0` — a real failure, not a hypothetical one, caught while building this branch.
> `Update()` walks the entire reachable graph, and for any entity it finds *not yet
> tracked* but *with an already-populated key* — exactly what a brand-new `SessionEntry`
> looks like, since its `Guid` is generated client-side in the constructor, before EF Core
> ever sees it — it has no way to distinguish "freshly created, needs an `INSERT`" from
> "already exists, needs an `UPDATE`." It guessed `UPDATE`, and there was no row to update.
> `SessionRepository.AddEntryAsync()` fixes this by adding the entry directly to its own
> `DbSet<SessionEntry>`, which EF Core can only interpret as `Added` — no ambiguity, no
> guessing. The general lesson: `Update()` is safe for an entity you loaded and mutated
> directly; it's the wrong tool the moment a *new* entity is reachable from what you're
> updating, and client-generated keys (as opposed to database-generated ones) are exactly
> the case where EF Core can't tell the difference on its own.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

The output includes everything from `phase-06`, plus a new entry added to a session via
`SessionService.AddEntryToSessionAsync()` after the fact, a `SiRisk` level printed for every
entry in that session, and a trunk-load total for the session — all three computed fresh,
never stored:

```
SiRisk per entry in session ...:
  Half Kneel Press       Laterality=Left      Predictability=Controlled    SiRisk=Medium
  Trap Bar Deadlift      Laterality=Bilateral Predictability=Controlled    SiRisk=Low
  Suitcase Carry         Laterality=Right     Predictability=Dynamic       SiRisk=MediumHigh
  Chest Supported Row    Laterality=Bilateral Predictability=Controlled    SiRisk=Low
  Pallof Press           Laterality=Right     Predictability=Controlled    SiRisk=Medium
Session trunk load (sum of Resistance across 'Anti-Rotation / SI' entries): 24
```

```
dotnet test
```

Still no external services required.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`ExerciseService.FindByCategoryAsync()` rejects a blank category before calling
`IExerciseRepository.FindByCategoryAsync()`. Why does this check belong in the service and
not in `ExerciseRepository` itself? What would go wrong, concretely, if the repository were
the one enforcing it?

**Challenge 2 — Analytical**
`SessionService`'s constructor takes both `ISessionRepository` and `IExerciseRepository`.
`ExerciseService`'s constructor takes only `IExerciseRepository`. What specifically about
`AddEntryToSessionAsync()` forces `SessionService` to depend on both, when
`ExerciseService` never needs to know `Session` exists at all?

**Challenge 3 — Additive**
Add a `RemoveEntryFromSessionAsync(Guid sessionId, Guid entryId)` method to
`ISessionService`/`SessionService` — the inverse of `AddEntryToSessionAsync()`. You'll need
to decide how to remove a single `SessionEntry` from a loaded `Session`'s `Entries`
collection and persist that change; `Session` currently has no `RemoveEntry()` method, only
`AddEntry()`.

**Challenge 4 — Analytical**
`ComputeSiRisk()` takes a `SessionEntry` and returns a `SiRiskLevel` — it never touches a
repository. Could it have been a `static` method instead of an instance method on
`SessionService`? What would you gain or lose by making that change?

**Challenge 5 — Additive (stretch)**
`SessionService` has no method to compute the *total* `SiRisk` picture for an entire
session — only per-entry. Add `Task<IReadOnlyDictionary<SiRiskLevel, int>>
SummarizeSiRiskAsync(Guid sessionId)`, returning a count of entries at each risk level for
that session. Call it once in `DomainWiringDemo` and print the result.

---

## 💭 Thought pieces for the next branch

1. The service layer is complete but only reachable from a console harness running in the
   same process. How does an external client — a browser, a mobile app, another
   service — reach it?

---

*Previous branch: `phase-06_orm_generic-repository-base`*
*Next branch: `phase-08_api_controllers-dtos`*
