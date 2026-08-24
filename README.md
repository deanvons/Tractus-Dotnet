# Tractus.NET

> **Phase 10 — Remaining Domain Entities** | Tractus.NET · Web Dev Bootcamp

Finishes the domain. `TrainingWeek`, `User`, and `UserProfile` have existed as plain C#
classes since `phase-01` — this branch is where each one finally gets a table, a
migration, and a place in the schema.

Persistence-only, on purpose: no controllers, no services, no DTOs change in this branch.
Every commit here touches exactly two things — the entity's own configuration, and the
migration that creates its table (plus, for `TrainingWeek` and `UserProfile`, the foreign
key column `Session` needs to reference it). That narrowness is deliberate — it isolates
"finish the domain" from "expose it," which is `phase-11`'s job.

> **A note on scope.** No repository, service, or controller is added for `TrainingWeek`,
> `User`, or `UserProfile` in this branch. They exist in the schema after this branch —
> nothing can read or write them through the API yet. That gap is `phase-11`'s entire
> reason for existing.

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
| `phase-06_orm_generic-repository-base` | Generic `IRepository<T>` / `EfRepository<T>` base | Generic repository |
| `phase-07_architecture_service-layer-console` | Service layer, three-tier architecture | Service layer |
| `phase-08_api_controllers-dtos` | MVC controllers, DTOs, Mapster, validation | REST API |
| `phase-09_api_swagger-postgres` | Swashbuckle/Swagger UI, Postgres via Npgsql, EF Core Migrations | API docs + migrations |
| `📌 phase-10_domain_remaining-entities` | **current phase** — `TrainingWeek`, `User`, `UserProfile` promoted to EF Core entities | Persistence completeness |
| `phase-11_api_remaining-model-endpoints` | Full vertical slice for `User`, `UserProfile`, `TrainingWeek` | API completeness |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-09` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — `ON DELETE` behavior, migration vs. `OnModelCreating`

They match, and here's how to check without guessing: open
`Migrations/*_InitialCreate.cs` and find `onDelete: ReferentialAction.Restrict` on the
`FK_SessionEntries_Exercises_ExerciseId` constraint. Then open
`TractusDbContext.OnModelCreating()` and find the matching
`.OnDelete(DeleteBehavior.Restrict)` on the `SessionEntry` → `Exercise` relationship. The
migration is *generated from* the model, so this isn't a coincidence to verify by
inspection alone — it's the entire mechanism `phase-09`'s README describes:
"scaffolded from a diff against your current model."

### Challenge 2 — adding a `///` comment to `Reclassify()`

Already there — `ExerciseController.Reclassify()` was written with a `///` summary from
the moment it was added in this branch's `SOLUTION:` commit for `phase-08`'s Challenge 3,
one phase before this thought piece asked about it. Worth confirming directly: open
`/swagger`, find `PATCH /Exercise/{id}/category`, and see the same text rendered there.

### Challenge 4 — where a real team keeps a password-bearing connection string

Not `appsettings.json`, and not `appsettings.Development.json` either, despite this repo
doing exactly that — both files are ordinarily committed to source control. Real teams
use environment variables, a secrets manager (Azure Key Vault, AWS Secrets Manager,
HashiCorp Vault), or, for local development specifically, the .NET Secret Manager tool
(`dotnet user-secrets`, which stores values outside the repo entirely, in a per-user
profile directory). This repo's `appsettings.Development.json` connection string is a
deliberate simplification for a teaching repo with no real secrets at stake — not a
pattern to copy into a production codebase.

### Challenge 3 — the second migration

### Challenge 5 — `SwaggerOperation` vs. `///` comments

Both solved in code / discussed in this branch's `SOLUTION:` commit — see
`Migrations/*_IncreasePrimaryMuscleLength.cs` for the generated `ALTER COLUMN` SQL.

### Thought piece — finishing the domain

This entire branch is the answer.

---

## 💡 Why we made this decision

**Persistence only, nothing above it — the same discipline `phase-05` established, applied
to three more entities at once.** `TrainingWeek`, `User`, and `UserProfile` gain
`DbSet<T>` properties, Data Annotations, Fluent API relationship configuration, and
migrations — and nothing else. No repository, no service, no controller exists for any of
them yet. That's not an oversight; it's the same "domain and persistence before anything
above it" sequencing this repo has followed since `phase-01`, applied a second time to the
entities that were left out of the first pass.

**FK-dependency order isn't arbitrary — it's what makes each migration valid on its own.**
`TrainingWeek` has no foreign key to anything, so it can be migrated independently.
`User` is the same — identity, nothing it depends on. `UserProfile` has a required foreign
key to `User`, so its migration can only run *after* `User`'s table exists. Committing
(and migrating) in this order — `TrainingWeek` → `User` → `UserProfile` — means every
single commit in this branch leaves the database in a valid, migratable state on its own;
reordering them would mean a commit whose migration fails on a fresh database.

**Nullable, `SetNull` foreign keys on `Session` — not required, not cascade.**
`Session.TrainingWeekId` and `Session.UserProfileId` (both shadow properties, same pattern
as `SessionEntry`'s `ExerciseId`/`SessionId`) are optional. Every `Session` row created in
`phase-02` through `phase-09` predates these relationships entirely — a `NOT NULL`
constraint would break every existing row the moment this migration ran. `OnDelete(DeleteBehavior.SetNull)`
follows the same reasoning at the other end: deleting a `TrainingWeek` or a `UserProfile`
orphans its sessions (`TrainingWeekId`/`UserProfileId` becomes `null`) rather than
destroying real logged training data, or blocking the delete outright.

**Postgres reserves `user` — and this repo dodges it by convention, not by naming the
table explicitly.** If you've worked through the Java branch, `User`'s JPA entity needed
an explicit `@Table(name = "users")` to avoid colliding with Postgres's reserved `user`
keyword. EF Core's default table-naming convention already pluralizes `DbSet<User> Users`
to a table named `"Users"` — the collision is avoided by accident, not by a deliberate
`[Table("Users")]` annotation anywhere in this codebase. Worth knowing precisely *why* it
works: a team that overrode the convention (an explicit `[Table("User")]`, or a
`modelBuilder.Entity<User>().ToTable("User")` call) would hit the exact same Postgres
error Java did. The framework default saved this repo from the problem; it isn't immune
to it.

```mermaid
erDiagram
    TrainingWeek ||--o{ Session : "Sessions (optional FK)"
    UserProfile ||--o{ Session : "Sessions (optional FK)"
    User ||--|| UserProfile : "required FK"
    SessionEntry }o--|| Exercise : "required FK"
    Session ||--o{ SessionEntry : "required FK"
```

---

## 🎯 What we're doing in this branch

- Promote `TrainingWeek` to an EF Core entity — auto-properties with `private set`, a
  materialization constructor, a `DbSet<TrainingWeek>` on `TractusDbContext`, Fluent API
  configuring its one-to-many relationship to `Session` (nullable, `SetNull` on delete).
  Migration: creates the `TrainingWeeks` table, adds `TrainingWeekId` to `Sessions`.
- Promote `User` to an EF Core entity the same way — `Username`/`Email` gain `[Required]`/
  `[MaxLength]`. Migration: creates the `Users` table only (nothing references it yet).
- Promote `UserProfile` to an EF Core entity — Fluent API configuring its required
  one-to-one relationship to `User` and its one-to-many relationship to `Session`
  (nullable, `SetNull`, same reasoning as `TrainingWeek`'s). Migration: creates the
  `UserProfiles` table, adds `UserProfileId` to `Sessions`.
- Three separate `dotnet ef migrations add` commands, three separate `dotnet ef database
  update` runs against the live Postgres database — same discipline `phase-09` established,
  exercised three more times in FK-dependency order.

---

## 🏆 The abstraction we earned

> The migration history — `InitialCreate` → `IncreasePrimaryMuscleLength` →
> `AddTrainingWeek` → `AddUser` → `AddUserProfile` — is a readable changelog. Anyone could
> reconstruct this domain's evolution from the migration file names alone, in order, without
> reading a single line of application code: exercises and sessions first, a length
> adjustment, then three more entities added one dependency-safe step at a time. That's the
> same payoff Flyway gives the Java branch's `V1`–`V5` migration files — arrived at through
> EF Core's scaffold-then-review model instead of hand-written SQL, but the narrative
> readability of the history itself survives the swap intact.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** why these commits touch only the domain and migration layers, nothing
  above — the same "persistence before anything that depends on it" sequencing from
  `phase-01`, not a new rule.
- **Discuss** nullable vs. required foreign keys for `Session.TrainingWeekId`/
  `Session.UserProfileId` — existing seed rows predate the relationship, so a required FK
  would break every one of them the moment the migration ran.

### Apply
- **Configure** a plain C# class as an EF Core entity — Fluent API relationship setup, a
  materialization constructor, same pattern as `phase-05`'s `Exercise`/`Session`/
  `SessionEntry` conversion, applied to three more classes.
- **Generate** a migration that adds a table and alters an existing table (`Session`, for
  its new FK column) in the same file.
- **Wire** a bidirectional one-to-many/many-to-one relationship and identify which side
  owns the foreign key — the entity with the FK property (or, here, shadow property) does;
  `Session` owns `TrainingWeekId` and `UserProfileId`, not `TrainingWeek` or `UserProfile`.

### Analyze
- **Examine** each of this branch's three commits and confirm what changed in each
  layer — domain, migration, nothing else — the same verification `phase-07`'s dependency
  direction check asked for, applied here to a persistence-only change instead of a
  full-stack one.

### Evaluate
- **Assess** the consequence of `Session.UserProfileId` being nullable rather than
  required — what does that mean for the 20+ session rows already in this database from
  every previous phase's testing, and what's the actual trade-off against making it
  required from the start?

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **FK-dependency order** | Migrating entities in the order their foreign keys require — an entity with no dependencies first, a dependent entity only after what it depends on already exists. |
| **`DeleteBehavior.SetNull`** | On delete, set the dependent's foreign key to `null` instead of deleting the dependent row (cascade) or blocking the delete (restrict) — appropriate when the relationship is optional. |
| **Nullable foreign key** | A foreign key column that allows `NULL` — the relationship is optional, and existing rows created before the relationship existed don't need retroactive values. |
| **Migration history as changelog** | A repo's `Migrations/` folder, read in order, narrates the domain's evolution — the same property Flyway's versioned SQL files give the Java branch. |

---

## 🔍 What to notice in the code

**[`Tractus/Domain/TrainingWeek.cs`](Tractus/Domain/TrainingWeek.cs), [`User.cs`](Tractus/Domain/User.cs), [`UserProfile.cs`](Tractus/Domain/UserProfile.cs)**
Same conversion `Exercise`/`Session`/`SessionEntry` went through in `phase-05` — `readonly`
fields and expression-bodied getters become `{ get; private set; }` auto-properties, each
class gains a private materialization constructor. Every public constructor's signature is
unchanged — every existing call site (`Tractus.Tests`) kept working without modification.

**[`Tractus/Persistence/TractusDbContext.cs`](Tractus/Persistence/TractusDbContext.cs)**
Three new `DbSet<T>` properties, and `OnModelCreating()` grows three more relationship
configurations — `TrainingWeek` ↔ `Session`, `User` ↔ `UserProfile`, `UserProfile` ↔
`Session`. `TrainingWeek.Sessions` and `UserProfile.Sessions` both need the same
`.HasField("sessions").UsePropertyAccessMode(PropertyAccessMode.Field)` configuration
`Session.Entries` needed back in `phase-05`, for the same reason — neither collection
property has a public setter.

**[`Tractus/Migrations/`](Tractus/Migrations/)**
Three new migration files, applied against the live Postgres database in order. Open
`*_AddUserProfile.cs` specifically and find the two separate operations in its `Up()` —
`CreateTable("UserProfiles", ...)` and `AddColumn<Guid>("UserProfileId", table: "Sessions",
nullable: true)` — one migration file, two schema changes, exactly what the phase plan's
"FK columns Session needs added in the same migration" describes.

---

## ▶️ Running this branch

Requires the same running Postgres instance as `phase-09`.

```
dotnet ef database update --project Tractus
dotnet build
dotnet run --project Tractus
```

There's nothing new to call — no controller exposes `TrainingWeek`, `User`, or
`UserProfile` yet. Confirm the schema directly instead:

```
dotnet ef migrations list --project Tractus
```

should show five migrations, in order:
`InitialCreate`, `IncreasePrimaryMuscleLength`, `AddTrainingWeek`, `AddUser`,
`AddUserProfile`. Every one of these commands, and every migration in this list, was run
against this exact branch and a real local Postgres instance while it was being built.

```
dotnet test
```

Still Postgres-independent — the domain unit tests exercise construction and mutation
rules only.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`UserProfile`'s relationship to `User` is required (`IsRequired()`); its relationship to
`Session` is optional (nullable FK, `SetNull`). Both are one-to-something relationships
owned by the "many" or dependent side. What's the actual product reasoning for why one is
required and the other isn't — could you defend making both required, or both optional?

**Challenge 2 — Analytical**
Open `Migrations/*_AddTrainingWeek.cs` and find the `AddColumn` operation for
`Sessions.TrainingWeekId`. What would the migration have needed to look like differently
if this repo already had real production data with sessions that *needed* a non-null
`TrainingWeekId` from day one? (You don't need to write it — describe the shape.)

**Challenge 3 — Additive**
`TrainingWeek` has no Data Annotations at all right now — `WeekNumber` and `StartDate` are
unconstrained. Add `[Range(1, 52)]` to `WeekNumber` (a training week number should be
between 1 and 52), migrate the change, and confirm `dotnet ef migrations add` actually
produces a schema change (a `CHECK` constraint) — or explain why it might not.

**Challenge 4 — Analytical**
`TrainingWeek.Sessions` and `UserProfile.Sessions` both need the exact same
`.HasField("sessions").UsePropertyAccessMode(PropertyAccessMode.Field)` Fluent API call.
Is this the kind of duplication `phase-06`'s generic repository base was built to remove?
Why or why not — what's actually different about this duplication?

**Challenge 5 — Additive (stretch)**
Add a `TotalSessions` computed property to `TrainingWeek` (not persisted — a `get`-only
property summing something derivable from `Sessions`, the same "derived, never stored"
principle `SessionService.ComputeSiRisk()` established in `phase-07`). Confirm via
`dotnet ef migrations add` that it produces *no* migration at all — why wouldn't it?

---

## 💭 Thought pieces for the next branch

1. Three entities exist in the schema now with no repositories, services, or controllers.
   What's the actual shape of the work to finish them — is it three repeats of
   `phase-03`+`phase-05`+`phase-07`+`phase-08` combined, or something narrower?

---

*Previous branch: `phase-09_api_swagger-postgres`*
*Next branch: `phase-11_api_remaining-model-endpoints`*
