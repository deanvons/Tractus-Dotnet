# Tractus.NET

> **Phase 09 — Swagger UI and Postgres via EF Core Migrations** | Tractus.NET · Web Dev Bootcamp

Solves two unrelated problems that happen to land in the same branch: the API is
undiscoverable without reading source, and the dev database resets on every restart with
no migration history.

`phase-08` shipped a working API with no way to explore it except reading
`ExerciseController.cs`/`SessionController.cs` directly. This branch adds Swashbuckle,
generating an OpenAPI spec and a browsable Swagger UI from the controllers and DTOs that
already exist — no new endpoints, just documentation of the ones already there. Separately,
`SQLite` in-memory — this repo's database since `phase-02` — is swapped for a real Postgres
instance via Npgsql, and the schema is versioned for the first time: EF Core Migrations
replace `EnsureCreated()`, scaffolding a migration from the current model instead of
generating-and-forgetting the schema on every run.

> **A note on scope.** These two changes are independent of each other — Swagger UI would
> work identically against SQLite, and the Postgres cutover doesn't need Swagger UI to
> matter. They ship together because that's how the phase plan sequences them, matching
> the Java branch's equivalent phase.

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
| `📌 phase-09_api_swagger-postgres` | **current phase** — Swashbuckle/Swagger UI, Postgres via Npgsql, EF Core Migrations | API docs + migrations |
| `phase-10_domain_remaining-entities` | `TrainingWeek`, `User`, `UserProfile` promoted to EF Core entities | Persistence completeness |
| `phase-11_api_remaining-model-endpoints` | Full vertical slice for `User`, `UserProfile`, `TrainingWeek` | API completeness |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-08` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — `[Route("[controller]")]`'s singular, capitalized routes

Cosmetic, not structural — `/Exercise` and `/exercises` route to the exact same code;
ASP.NET Core routing is case-insensitive by default, and nothing about this repo's
behavior depends on plural URLs. Getting `/exercises` would mean replacing the token with
an explicit literal: `[Route("exercises")]`. A real team might keep `[controller]` anyway
precisely *because* it's automatic — rename the class, the route renames itself, with
zero risk of the route and the class silently drifting apart the way a hand-written
literal could.

### Challenge 2 — returning the session vs. the entry from `AddEntry()`

Returning the session (this repo's choice) means the client always has the full,
current state after a mutation — useful if the UI is about to re-render the whole session
anyway. Returning the entry alone is smaller and cheaper, and arguably more honestly
matches what was actually created (`POST /Session/{id}/entries` creates an *entry*, not a
session). Both are defensible; this repo favors "give the client the state it most likely
needs next" over "return exactly what REST purism says this endpoint created."

### Challenge 4 — how broad is `InvalidOperationException` → `404`

The risk is real: `InvalidOperationException` is a general-purpose .NET exception type,
thrown by plenty of BCL and third-party code for reasons that have nothing to do with "a
lookup missed." If a bug elsewhere in this codebase ever throws it for an unrelated
reason, `GlobalExceptionHandler` would mask it as a `404` instead of surfacing the `500`
that would make the bug obvious immediately. The mitigation this repo relies on: every
`InvalidOperationException` thrown by `ExerciseService`/`SessionService` is deliberate and
narrowly scoped (see their "not found" checks) — the risk would grow the moment a third
type of failure started reusing the same exception type for a different reason.

### Challenge 3 — `PATCH /Exercise/{id}/category`

### Challenge 5 — `GET /Session/{sessionId}/si-risk-summary`

Both solved in code — see `ReclassifyRequest`, `ExerciseController.Reclassify()`, and
`SessionController.GetSiRiskSummary()` in this branch's `SOLUTION:` commit.

### Thought piece — discovering the API without reading the source

This entire branch is the answer: Swagger UI, generated from the controllers and DTOs
that already exist.

---

## 💡 Why we made this decision

**This is plumbing. Swashbuckle is automating tedious repetition — writing and maintaining
API documentation by hand.** Without it, documenting `POST /Session/{id}/entries` would
mean a hand-written page describing the request shape, the response shape, every status
code it can return, kept in sync by hand every time the controller changes. Swashbuckle
reads the controllers and DTOs directly and generates that documentation from the same
source of truth the code already is — it can't drift out of sync with the code, because
it's generated from the code.

**Postgres cutover, and the singleton `DbConnection` workaround disappears with it.** Every
phase since `phase-04` registered `DbConnection` as `AddSingleton`, with an explicit
callout each time: *this is a deliberate exception, needed only because SQLite's
`:memory:` database dies when its one connection closes.* That constraint is gone the
moment a real Postgres server is the target — Postgres doesn't care how many connections
open and close, and EF Core's own connection pooling is the idiomatic way to manage that.
`AddDbContext<TractusDbContext>(options => options.UseNpgsql(...))` now takes a
*connection string*, not a shared `DbConnection` instance, and the singleton workaround —
along with every README paragraph explaining why it existed — is gone. This is the payoff
of a divergence flagged all the way back in `phase-04`'s README finally resolving itself.

**Flyway vs. EF Core Migrations — a real loss, not a wash, and worth saying so plainly.**
If you've worked through the Java branch, Flyway's entire pedagogical point is that
*the developer owns every migration by hand* — Flyway never inspects your `@Entity`
classes, so a forgotten migration fails loudly at startup. EF Core Migrations invert
that: `dotnet ef migrations add` scaffolds a migration *from a diff against the current
C# model* — the framework writes the SQL, you review it, not the reverse. Both give you
versioned, ordered, tracked schema history (EF Core's `__EFMigrationsHistory` table is the
direct analog of Flyway's `flyway_schema_history`) — that operational guarantee survives
the swap intact. What doesn't survive is the specific discipline "the framework will never
silently reconcile your model and your schema for you" — `dotnet ef database update` (or
`Database.Migrate()` at startup) will happily keep the database in lock-step as long as you
remember to run the tool, which is *less* friction than Flyway by design. This repo keeps
the idiomatic EF Core flow (`phase-plan.md`'s "Open questions" item #2, resolved here as
generate-then-inspect, not hand-write-from-scratch) — but the discipline that's lost is
real, not hypothetical, and worth naming directly rather than smoothing over. See
[What to notice in the code](#-what-to-notice-in-the-code) for what actually reading the
generated migration file looks like in practice, since that inspection step is the one
piece of Flyway's discipline this branch keeps on purpose.

```mermaid
flowchart LR
    Model["Exercise, Session, SessionEntry\n(C# model)"] -->|"dotnet ef migrations add"| Migration["Migrations/20xx..._InitialCreate.cs\n(generated, reviewed by you)"]
    Migration -->|"dotnet ef database update\nor Database.Migrate()"| Schema[("Postgres schema")]
    Schema -.->|"tracked in"| History[("__EFMigrationsHistory")]
```

---

## 🎯 What we're doing in this branch

- Add Swashbuckle.AspNetCore, configured in `Program.cs` — `AddEndpointsApiExplorer()`,
  `AddSwaggerGen()`, `UseSwagger()`, `UseSwaggerUI()` (Development environment only).
- Enable XML documentation generation (`<GenerateDocumentationFile>` in `Tractus.csproj`)
  and wire it into Swashbuckle via `IncludeXmlComments()`. Add `///` summary comments to
  every controller action and DTO — the annotation-driven documentation this phase's code
  goal is about. `CS1591` (missing XML comment) is suppressed for everything *outside*
  the controllers/DTOs — this repo's teaching-comment style elsewhere isn't being replaced.
- Add Npgsql.EntityFrameworkCore.PostgreSQL; remove Microsoft.Data.Sqlite and
  Microsoft.EntityFrameworkCore.Sqlite — nothing in this branch uses SQLite anymore.
- Replace the singleton `DbConnection`/`SqliteConnection` in `Program.cs` with a Postgres
  connection string read from configuration (`appsettings.Development.json`), and switch
  `AddDbContext` from `UseSqlite(...)` to `UseNpgsql(...)`.
- Replace `dbContext.Database.EnsureCreated()` with `dbContext.Database.Migrate()`, and
  scaffold the first migration: `dotnet ef migrations add InitialCreate`.

---

## 🏆 The abstraction we earned

> **Swagger UI:** identical benefit to the Java branch — the API becomes self-documenting
> and explorable at `/swagger`, without anyone reading a single line of
> `ExerciseController.cs`. **EF Core Migrations:** schema changes are still versioned,
> committed to git, applied in order, and tracked in a history table — the same
> operational guarantee Flyway gave the Java branch, arrived at through a different
> authoring model (scaffold-then-review instead of write-from-scratch). The cost, on both
> fronts, is the same shape as every abstraction this repo has earned: more moving parts
> before the first run (a migration file to review, a Postgres instance to have running),
> worth it the moment more than one developer or environment is involved — which, unlike
> every earlier phase's in-memory SQLite, is now genuinely true.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** the purpose of OpenAPI/Swagger UI in documenting and exercising a REST API
  without access to source code.
- **Discuss** the practical difference between Flyway (hand-written SQL, you own every
  line) and EF Core Migrations (scaffolded from your C# model, you review/edit the
  generated diff) — the load-bearing divergence for this phase; see
  [Why we made this decision](#-why-we-made-this-decision) for the full argument.

### Apply
- **Configure** Swashbuckle to generate OpenAPI documentation from controllers and DTOs.
- **Annotate** DTOs and controllers with XML doc comments to produce accurate, readable
  documentation.
- **Configure** a Postgres connection string via Npgsql, swapping the provider with
  minimal code change — the same `TractusDbContext`, same repositories, same services,
  only `Program.cs`'s `options.UseSqlite(...)` → `options.UseNpgsql(...)` and the
  connection source changed.
- **Generate** and apply an EF Core migration; inspect the generated migration file
  before applying it.

### Analyze
- **Examine** the generated migration file and relate its SQL back to the model change
  that produced it — see [What to notice in the code](#-what-to-notice-in-the-code).
- **Examine** the Postgres cutover itself and identify which layers required changes
  (`Program.cs`'s registration, the connection string, a new package) versus which
  didn't (`TractusDbContext`, every repository, every service, every controller) — use
  that split to validate whether this repo's layering has actually held up under a real
  infrastructure change, not just a hypothetical one.

### Evaluate
- **Assess** the Swagger UI documentation this branch produces against the standard of
  what a new developer would actually need to consume this API without reading the
  source — is every endpoint's purpose clear from its `///` comment alone? Where isn't it?

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **OpenAPI** | A machine-readable specification describing an API's endpoints, request/response shapes, and status codes — the format Swashbuckle generates and Swagger UI renders. |
| **Swagger UI** | An interactive, browsable page (`/swagger`) generated from the OpenAPI spec — every endpoint, documented and directly callable from the browser. |
| **EF Core Migration** | A C# class describing one incremental schema change, scaffolded from a diff against the current model, applied in order and tracked in `__EFMigrationsHistory`. |
| **Connection pooling** | Npgsql/EF Core's built-in reuse of open Postgres connections across requests — the reason the singleton `DbConnection` workaround is no longer needed. |

---

## 🔍 What to notice in the code

**[`Tractus/Migrations/`](Tractus/Migrations/)**
The generated `InitialCreate` migration — read it. `Up()` contains the exact `CREATE
TABLE` statements this model produces on Postgres; `Down()` is the reverse, for rolling
back. Compare it to the `CREATE TABLE` SQL `phase-05`'s console output showed for SQLite —
same model, a genuinely different dialect (Postgres's own types, constraint syntax).
Reading this file *before* running `dotnet ef database update` is the one piece of
Flyway's "know what SQL is about to run" discipline this branch keeps.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
The singleton `DbConnection`/`SqliteConnection` registration — present in every phase
since `phase-04` — is gone. `AddDbContext` now takes a Postgres connection string read
from configuration. `Database.Migrate()` replaces `Database.EnsureCreated()`. Swashbuckle's
four registration/middleware lines are new.

**[`Tractus/Controllers/`](Tractus/Controllers/) and [`Dtos/`](Tractus/Dtos/)**
`///` summary comments on every action and DTO property — read one, then open
`/swagger` and find the same text rendered in the UI. That direct correspondence is the
whole mechanism: Swashbuckle isn't inferring documentation, it's reading what's already
here.

**[`Tractus.csproj`](Tractus/Tractus.csproj)**
`<GenerateDocumentationFile>` and a `<NoWarn>1591</NoWarn>` sit next to each other —
acknowledged directly rather than left as an unexplained pair. Enabling XML doc generation
without suppressing `CS1591` would produce a compiler warning for every public member in
this codebase that isn't documented — most of it, since this repo's teaching-comment style
elsewhere isn't XML doc comments. Out of scope for this phase, noted so it isn't mistaken
for an oversight.

---

## ▶️ Running this branch

Requires a running Postgres instance. The connection string in
`appsettings.Development.json` points at `Host=localhost;Port=5432;Database=Tractus-Dotnet`
— adjust it if your local Postgres differs.

```
dotnet ef database update --project Tractus
dotnet build
dotnet run --project Tractus
```

Then open `http://localhost:5000/swagger` (port may differ — check the console output) in
a browser. Every endpoint from `phase-08` is there, documented, and callable directly from
the page — try `POST /Exercise` from the Swagger UI instead of `curl`.

```
dotnet test
```

Unlike every previous phase, this one needs Postgres running — `dotnet test` exercises
the domain unit tests only (no database dependency there), but running the app itself now
does require it.

Every command on this page, and every endpoint from `phase-08`, was run against this exact
branch and a real local Postgres instance while it was being built — including
`dotnet ef migrations add InitialCreate` and `dotnet ef database update`, both against a
genuinely empty `Tractus-Dotnet` database.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
Open `Tractus/Migrations/*_InitialCreate.cs` and find the line that creates the
`FK_SessionEntries_Exercises_ExerciseId` foreign key constraint. What `ON DELETE` behavior
does it specify, and does that match what `TractusDbContext.OnModelCreating()` configured
for that relationship back in `phase-05`? How would you check?

**Challenge 2 — Analytical**
`ExerciseController.Reclassify()` (this branch's `SOLUTION` commit) has no `///` summary
comment. Add one, then check `/swagger` before and after — what specifically changes in
the UI?

**Challenge 3 — Additive**
Add a second migration: change `Exercise.PrimaryMuscle`'s `[MaxLength]` from `100` to
`150`, then run `dotnet ef migrations add IncreasePrimaryMuscleLength`. Read the generated
migration file — what SQL did EF Core produce for a column-length change on Postgres?

**Challenge 4 — Analytical**
`CLAUDE.md`'s Postgres section is instructor-only and never gets committed (it's
`.gitignore`d). Where does a real team, without an instructor-only file, usually keep a
connection string with a password in it, if not directly in `appsettings.json`?

**Challenge 5 — Additive (stretch)**
Add `[SwaggerOperation(Summary = "...")]` (from `Swashbuckle.AspNetCore.Annotations`) to
one action as an alternative to its `///` comment, and compare the two approaches — which
would you standardize on for a real team, and why?

---

## 💭 Thought pieces for the next branch

1. `TrainingWeek`, `User`, and `UserProfile` exist as plain C# classes but aren't EF Core
   entities yet. What's left to finish the domain?

---

*Previous branch: `phase-08_api_controllers-dtos`*
*Next branch: `phase-10_domain_remaining-entities`*
