# Tractus.NET

> **Phase 06 — Generic Repository Base** | Tractus.NET · Web Dev Bootcamp

Collapses the CRUD boilerplate that's identical across `EfExerciseRepository` and
`EfSessionRepository` into one generic base class — and draws a hard line around exactly
how much of that boilerplate actually generalizes.

`GetAll()` is three lines of LINQ against `context.Exercises`. `GetAll()` on the session side
is nearly the same three lines against `context.Sessions`. Every CRUD operation up to this
point has required writing that LINQ out by hand, per entity, even though the *shape* of the
operation — get everything, get one by id, add, update, remove — never actually changes.
This branch factors that shape into `IRepository<T>`/`EfRepository<T>`, written once. What it
doesn't do is anything closer to magic than that — and the gap between what generalizes and
what doesn't is the entire point of this phase.

> **A note on scope.** This phase also converts the repository layer to `async`/`await` —
> `GetAllAsync()`, `GetByIdAsync()`, `AddAsync()` — matching EF Core's own idiomatic async
> API (`ToListAsync()`, `FindAsync()`, `SaveChangesAsync()`). `Update()` and `Delete()` stay
> synchronous on purpose; see [What to notice in the code](#-what-to-notice-in-the-code) for
> why that split isn't an oversight.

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
| `phase-03_persistence_repo-pattern-ado` | Repository pattern, interface + impl, manual DI | Repository pattern |
| `phase-04_persistence_di-container-registration` | Built-in DI container, `AddScoped`, constructor injection | DI container |
| `phase-05_orm_efcore-entities-dbcontext` | EF Core entities, `DbContext`, Data Annotations + Fluent API | ORM |
| `📌 phase-06_orm_generic-repository-base` | **current phase** — Generic `IRepository<T>` / `EfRepository<T>` base | Generic repository |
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

Additive challenges from `phase-05` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — entity state after `Add()` and after `SaveChanges()`

Immediately after `context.Exercises.Add(exercise)`, the entity's state is `Added` — EF
Core knows about it, but no `INSERT` has run yet. Immediately after `SaveChanges()`
returns, its state becomes `Unchanged` — the database now matches what's tracked. That
distinction is exactly why calling `SaveChanges()` a second time, with nothing new added
or modified, is a no-op: EF Core looks at tracked entities' states to decide what SQL to
generate, and `Unchanged` entities generate none.

### Challenge 2 — removing `.ThenInclude(e => e.Exercise)`

`session.Entries[0].Exercise` would be `null` — not a thrown exception, just quietly
absent. EF Core doesn't know or care that `Exercise` is a required, `NOT NULL`-constrained
relationship at the C# level; without eager loading it there, the navigation property
simply never gets populated. Calling `.Name` on that `null` reference immediately
afterward is where the actual exception would appear — a `NullReferenceException`, several
lines away from the real cause.

### Challenge 4 — `Reclassify()` vs. `Done`'s public setter

Both are legitimate mutation points on an entity that's meant to change after creation, but
they encode different amounts of intent. `Done`'s public setter says "any code, anywhere,
can set this to any `bool`, for any reason" — there's no name attached to *why*.
`Reclassify(string newCategory)` says "changing an exercise's category is a named business
operation" — which matters the moment that operation needs to do more than one thing (log
who reclassified it, validate the new category against a known list, whatever comes up
later). `Done` would benefit from the same treatment if marking an entry complete ever
needed side effects — a `MarkDone()` method, for instance, if completing an entry should
also stamp a completion time. Today, `Done` is a single flag with no such needs, so the
extra ceremony of a named method would be pure overhead — the right call depends on whether
the mutation is ever more than "set this field," not on some universal rule.

### Challenge 5 — cascade delete, confirmed

Deleting a `Session` via `EfSessionRepository.DeleteById()` and then querying
`SessionEntries` directly (via the shadow `SessionId` property, through `EF.Property<T>()`)
confirms the entries are gone too — the cascade-delete rule configured in
`TractusDbContext` operates at the database level, without `DeleteById()` touching
`SessionEntries` at all. See `CountEntriesForSession()` in `EfSessionRepository.cs` for
exactly how a shadow property gets queried from LINQ.

### Thought piece — a pattern the framework could absorb

This entire branch is the answer, with a deliberate asterisk: the *shared* part of the
pattern — get everything, get one, add, update, remove — collapses into
`EfRepository<T>`, written once. The part that doesn't generalize — `FindByCategory`, and
anything else that filters on a specific property — still gets written by hand, per
repository, forever. See [Why we made this decision](#-why-we-made-this-decision) for why
that's not a limitation of this repo's design, but a real ecosystem boundary.

---

## 💡 Why we made this decision

**This is plumbing. The generic base is automating tedious repetition — some of it.**
`EfExerciseRepository.GetAll()` and `EfSessionRepository.GetAll()` (before this branch)
were nearly identical three-line methods, differing only in which `DbSet<T>` they queried.
`EfRepository<T>.GetAllAsync()` writes that logic exactly once, generically, and both
`ExerciseRepository` and `SessionRepository` inherit it for free. Make sure you can see
what a generic base costs before you reach for one automatically: a `where T : class`
constraint, and a layer of indirection between "the interface a caller depends on" and
"the code that actually runs" — worth it here, because the repetition it removes is real
and it only grows as more entities are added.

**The sharpest ecosystem gap in this whole repo, and it should be taught as a gap, not
smoothed over.** If you've worked through the Java branch of this repo, Spring Data JPA
lets you write `List<Exercise> findByCategory(String category);` as a bare interface
method — no body, no LINQ, no SQL — and Spring parses the *method name itself* to generate
the JPQL query at startup. That's genuine framework magic, and **EF Core has no equivalent
anywhere in this ecosystem.** There is no attribute, no naming convention, no
source generator shipped with EF Core that turns a method signature into a query. LINQ is
the query language, always, for every custom lookup — `FindByCategoryAsync` in
`ExerciseRepository.cs` is a real method with a real `Where()` clause in its body, because
there is no version of this repo where it could be anything else.

**This changes what "the pain point left in place" actually means, compared to Java.** In
the Java branch, the thought piece heading into this phase's equivalent is "there's no
service layer yet" — full stop; Spring Data JPA had already made *every* CRUD and simple
query operation disappear behind an interface. Here, the honest version is two pain points,
not one: there's still no service layer (same as Java, see `phase-07`), **and** every
domain-specific query — today's `FindByCategoryAsync`, tomorrow's whatever-comes-next —
requires a developer to write LINQ by hand, in every repository that needs it, permanently.
That's not a `phase-06`-only cost this repo hasn't gotten around to removing yet. It's the
honest shape of "the implementation disappears" in this ecosystem: narrower than Spring's
version, and worth knowing that going in, not discovering by accident on the job.

**Neither framework's approach is a straightforward "more magic, less magic" comparison.**
Spring Data JPA's convention-over-configuration style buys you a lot for free, at the cost
of a runtime step (method-name parsing) that can fail in ways a compiler can't catch —
misspell `findByCategroy` and Spring won't notice until you run it. EF Core's
explicit-LINQ-always style means every custom query is compiler-checked, refactor-safe, and
debuggable with an ordinary breakpoint — at the cost of writing it yourself, every time.
Say this to students directly: it's a legitimate philosophy difference, not a missing
feature to apologize for.

```mermaid
classDiagram
    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(Guid) Task~T?~
        +GetAllAsync() Task~IReadOnlyList~T~~
        +AddAsync(T) Task
        +Update(T) void
        +Delete(T) void
    }
    class EfRepository~T~ {
        #Context TractusDbContext
        +GetByIdAsync(Guid) Task~T?~
        +GetAllAsync() Task~IReadOnlyList~T~~
        +AddAsync(T) Task
        +Update(T) void
        +Delete(T) void
    }
    class IExerciseRepository {
        <<interface>>
        +FindByCategoryAsync(string) Task~IReadOnlyList~Exercise~~
        +UpdateCategoryAsync(Guid, string) Task
    }
    class ExerciseRepository {
        +FindByCategoryAsync(string) Task~IReadOnlyList~Exercise~~
        +UpdateCategoryAsync(Guid, string) Task
    }
    class ISessionRepository {
        <<interface>>
        +CountAsync() Task~int~
        +CountEntriesForSessionAsync(Guid) Task~int~
    }
    class SessionRepository {
        +GetAllAsync() Task~IReadOnlyList~Session~~
        +CountAsync() Task~int~
        +CountEntriesForSessionAsync(Guid) Task~int~
    }

    IRepository~T~ <|.. EfRepository~T~
    EfRepository~T~ <|-- ExerciseRepository
    EfRepository~T~ <|-- SessionRepository
    IExerciseRepository <|-- IRepository~T~
    ISessionRepository <|-- IRepository~T~
    IExerciseRepository <|.. ExerciseRepository
    ISessionRepository <|.. SessionRepository
```

---

## 🎯 What we're doing in this branch

- Add [`Tractus/Persistence/IRepository.cs`](Tractus/Persistence/IRepository.cs) — a
  generic interface: `GetByIdAsync`, `GetAllAsync`, `AddAsync`, `Update`, `Delete`.
- Add [`Tractus/Persistence/EfRepository.cs`](Tractus/Persistence/EfRepository.cs) — a
  generic base class implementing `IRepository<T>` once, against `Context.Set<T>()`.
  `GetAllAsync()` is `virtual`, so an entity with relationship-specific loading needs
  (`Session`) can override it.
- Rename `EfExerciseRepository`/`EfSessionRepository` to
  [`ExerciseRepository`](Tractus/Persistence/ExerciseRepository.cs)/[`SessionRepository`](Tractus/Persistence/SessionRepository.cs),
  now extending `EfRepository<Exercise>`/`EfRepository<Session>`. Each keeps only the
  methods that don't generalize: `FindByCategoryAsync` on the exercise side,
  `CountAsync`/`CountEntriesForSessionAsync` and an overridden `GetAllAsync()` (for the
  `.Include()` chain) on the session side.
- Convert `IExerciseRepository`/`ISessionRepository` to extend `IRepository<Exercise>`/
  `IRepository<Session>`, keeping only their entity-specific method signatures.
- Convert the repository layer, `DomainWiringDemo`, `CatalogueSummary`, and `Program.cs`
  to `async`/`await` throughout, matching EF Core's own async API.

---

## 🏆 The abstraction we earned

> CRUD boilerplate exists in exactly one place — `EfRepository<T>`. Adding a third
> entity's repository (when `phase-10` promotes `TrainingWeek`, `User`, and `UserProfile`)
> will mean one class declaration, `class TrainingWeekRepository : EfRepository<TrainingWeek>,
> ITrainingWeekRepository`, and zero CRUD method bodies. What doesn't shrink is real, and
> it's worth stating plainly rather than letting the benefit above overstate itself: every
> domain-specific query — `FindByCategoryAsync` today, whatever a new entity needs
> tomorrow — is still hand-written LINQ, in every repository, forever. The generic base
> earns exactly the boilerplate it removes, no more.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Describe** what the generic repository base provides and what per-entity code it
  replaces — shared CRUD, written once, instead of near-identical `GetAll`/`Insert`
  methods per repository.
- **Contrast** this with Spring Data JPA's method-name query derivation
  (`findByCategory` → generated JPQL) — the central divergence for this phase; see
  [Why we made this decision](#-why-we-made-this-decision) for the full argument.

### Apply
- **Construct** a generic repository interface and base implementation shared across
  entities — `IRepository<T>` and `EfRepository<T>`.
- **Extend** the generic base to add entity-specific query methods not covered by shared
  CRUD — `FindByCategoryAsync` on `ExerciseRepository`.

### Analyze
- **Compare** the boilerplate eliminated by the generic base (shared CRUD, one
  implementation) against what remains irreducibly entity-specific (every custom query,
  written by hand, in every repository that needs one).
- **Identify** scenarios where a shared generic base is insufficient and a custom method is
  required — `SessionRepository` overriding `GetAllAsync()` for eager loading is a real
  example already in this codebase, not a hypothetical.

### Evaluate
- **Reflect** on the full persistence journey from `phase-02`'s raw ADO.NET to this
  phase's generic repository base — name what each layer (raw SQL, the repository
  pattern, the DI container, EF Core, the generic base) actually abstracted away, and
  what it cost to add.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Generic repository** | A single class, parameterized by entity type (`EfRepository<T>`), implementing the CRUD operations every entity needs identically. |
| **`where T : class`** | A generic constraint restricting `T` to reference types — required here because EF Core entities are always classes, and some EF Core APIs (like `Set<T>()`) require it. |
| **Method-name query derivation** | Spring Data JPA's technique of generating a query from a method's name alone (`findByCategory`). EF Core has no equivalent — see the divergence discussion above. |
| **`virtual`/`override`** | `EfRepository<T>.GetAllAsync()` is `virtual`, so `SessionRepository` can `override` it to add an `.Include()` chain the generic version has no way to know about. |

---

## 🔍 What to notice in the code

**[`Tractus/Persistence/IRepository.cs`](Tractus/Persistence/IRepository.cs) and [`EfRepository.cs`](Tractus/Persistence/EfRepository.cs)**
Five methods, one implementation, reused by every entity. Notice `Update` and `Delete` are
*not* async — `DbSet<T>.Update()`/`.Remove()` only change in-memory tracking state, they
don't touch the database until `SaveChanges()` runs, which this base class still calls
synchronously inside them. `GetByIdAsync`, `GetAllAsync`, and `AddAsync` are async because
they (or the `SaveChangesAsync()` inside `AddAsync`) genuinely hit the database. This
asymmetry is intentional, not an inconsistency — Challenge 1 below asks you to defend it.

**[`Tractus/Persistence/SessionRepository.cs`](Tractus/Persistence/SessionRepository.cs)**
`GetAllAsync()` is `override`n here specifically to add back the `.Include().ThenInclude()`
chain from `phase-05` — the generic base's version has no way to know `Session` needs
eager loading and `Exercise` doesn't. This is the concrete answer to "where is a shared
base insufficient": right here, on the one entity in this codebase with a relationship to
eagerly load.

**[`Tractus/Persistence/ExerciseRepository.cs`](Tractus/Persistence/ExerciseRepository.cs)**
`FindByCategoryAsync` is the method this phase's whole divergence discussion is about —
three lines of LINQ, written by hand, because there's no framework feature that could write
it for us. Compare its length to how little code `GetAllAsync`, `AddAsync`, and the rest
needed after moving to the generic base — that contrast *is* the lesson.

**[`Tractus/DomainWiringDemo.cs`](Tractus/DomainWiringDemo.cs) and [`Program.cs`](Tractus/Program.cs)**
Both are `async` now — `DomainWiringDemo.RunAsync()`, and `Program.cs`'s top-level
statements `await` it. Every repository call in `DomainWiringDemo` gained an `await`;
nothing about *what* it does changed.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

The console output is the same as `phase-05`'s — same catalogue, same sessions, same
cascade-delete check, same category lookup. Every repository call now runs through
`async`/`await` and, for shared CRUD, through `EfRepository<T>` — none of that is visible
in what gets printed, only in the code that produces it. If you diff this phase's output
against `phase-05`'s, the only differences should be the randomly-generated `Guid`s.

```
dotnet test
```

Still no external services required.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`EfRepository<T>.Update()` and `.Delete()` are synchronous, while `GetByIdAsync()`,
`GetAllAsync()`, and `AddAsync()` are all `async`. Both `Update()` and `Delete()` call
`Context.SaveChanges()` internally, which genuinely does hit the database. Defend or
challenge this asymmetry — should `Update`/`Delete` be async too, for consistency? What
would change if they were?

**Challenge 2 — Analytical**
`SessionRepository` overrides `GetAllAsync()`, but `ExerciseRepository` doesn't override
anything from `EfRepository<T>` — it only adds `FindByCategoryAsync`. What specific
property of `Exercise` (versus `Session`) makes the generic base's default `GetAllAsync()`
sufficient for it?

**Challenge 3 — Additive**
Add `FindByMovementPatternAsync(string movementPattern)` to `IExerciseRepository` and
`ExerciseRepository`, following the exact same pattern as `FindByCategoryAsync`. Call it
once in `DomainWiringDemo` to print every `"Press"` movement-pattern exercise.

**Challenge 4 — Analytical**
Imagine Spring Data JPA's `findByCategory(String category)` really did exist for EF Core —
a hypothetical method-name-parsing feature. What would you gain if you had it? What would
you lose, as a developer trying to understand a bug in a query you didn't write the LINQ
for? Come down on a side.

**Challenge 5 — Additive (stretch)**
`EfRepository<T>.GetByIdAsync()` returns `T?` — nullable, because the row might not exist.
Every place this repo currently calls something like `context.Exercises.Single(...)`
instead (see `UpdateCategoryAsync` in `ExerciseRepository`) throws if the row is missing
rather than returning `null`. Refactor `UpdateCategoryAsync` to use the inherited
`GetByIdAsync()` instead, and decide — and implement — what should happen if it returns
`null`.

---

## 💭 Thought pieces for the next branch

1. There is no business logic layer anywhere in this codebase. `DomainWiringDemo` calls
   repositories directly, and it's still just a console harness. Where does validation, or
   an operation that touches more than one repository, belong once HTTP arrives?

---

*Previous branch: `phase-05_orm_efcore-entities-dbcontext`*
*Next branch: `phase-07_architecture_service-layer-console`*
