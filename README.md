# Tractus.NET

> **Phase 08 — MVC Controllers and DTOs** | Tractus.NET · Web Dev Bootcamp

Replaces `DomainWiringDemo` — a console harness only this process could ever call — with a
real HTTP API. The service and repository layers underneath don't change at all.

Every phase since `phase-07` has built toward this moment: `ExerciseService` and
`SessionService` are correct, tested by running them, and reachable only from in-process
code. This branch deletes the console harness and adds `ExerciseController`/
`SessionController` in its place — the same services, called from HTTP instead of from
`Program.cs`. Two problems arrive alongside the HTTP layer, and this branch solves both:
returning EF Core entities directly would leak persistence shape into the wire contract, and
`SiRisk` — a value that must never be stored — needs somewhere to live in a response that
isn't the entity or the database.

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
| `phase-07_architecture_service-layer-console` | Service layer, three-tier architecture | Service layer |
| `📌 phase-08_api_controllers-dtos` | **current phase** — MVC controllers, DTOs, Mapster, validation | REST API |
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

Additive challenges from `phase-07` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — should `Update`/`Delete` be async

Answered back in `phase-06`'s Solutions section — the same reasoning carries forward
unchanged: a real argument exists for consistency, but the synchronous half of the call
(marking tracked state) is genuinely synchronous work, and the asymmetry is honest about
that rather than hiding it.

### Challenge 2 — why `SessionService` needs two repositories

`AddEntryToSessionAsync()` (and, since this branch's `SOLUTION` commit,
`RemoveEntryFromSessionAsync()`) both need to resolve an `Exercise` by id as well as a
`Session` — an entry can't be built or matched without knowing which exercise it
references. `ExerciseService` never needs to construct or inspect a `Session`, so it never
needs `ISessionRepository`. The dependency exists exactly where the cross-entity logic
does, and nowhere else.

### Challenge 4 — could `ComputeSiRisk()` be `static`

Yes, mechanically — it never touches `this.sessionRepository` or
`this.exerciseRepository`, only its `SessionEntry` parameter. Making it `static` would
signal that clearly: "this doesn't depend on any instance state, ever." What you'd lose is
interface conformance — `ISessionService.ComputeSiRisk()` is part of the service contract
callers depend on, and a `static` method can't satisfy an interface member. Keeping it an
instance method costs nothing here and keeps `SessionService` the one place callers look
for every session-related operation, derived or not.

### Challenge 3 — `RemoveEntryFromSessionAsync()`

### Challenge 5 — `SummarizeSiRiskAsync()`

Both solved in code — see `Session.RemoveEntry()`, `ISessionRepository.RemoveEntryAsync()`,
and `SessionService.SummarizeSiRiskAsync()` in this branch's `SOLUTION:` commit.

### Thought piece — reaching the service layer from outside the process

This entire branch is the answer.

---

## 💡 Why we made this decision

**This is plumbing. Controllers are automating tedious repetition — parsing HTTP into
method calls, and method results back into HTTP.** Without `[ApiController]`,
`ExerciseController` would need to parse the request body itself, validate it by hand, and
serialize the response — exactly the boilerplate `[ApiController]`, model binding, and
automatic JSON serialization remove. `DomainWiringDemo` called `exerciseService.GetAllAsync()`
directly; `ExerciseController.GetAll()` calls the exact same method. The controller's entire
job is translating HTTP into that call and the result back into HTTP — nothing else.

**Never return an entity directly from a controller.** If `GetAll()` returned
`IReadOnlyList<Exercise>` straight from `IExerciseService`, every EF Core mapping
decision — a renamed column, a new shadow property, a changed relationship — would leak
directly into the API's wire contract, because the wire contract *would be* the persistence
shape. `ExerciseResponse` exists so the two can change independently: the database schema is
free to evolve without breaking every client of this API, and the API contract is free to
shape itself around what a caller actually needs, not what a table happens to look like.

**`SiRisk` belongs on the response DTO — not the entity, not the database — because that's
the only place it's actually the right shape for.** `SessionService.ComputeSiRisk()` derives
it from a `SessionEntry`'s `Laterality` and its `Exercise.MovementPredictability`, entirely
at read time. `SessionEntryResponse.SiRisk` carries that computed value out to the caller;
`SessionEntry` itself never gains a `SiRisk` property, and no migration will ever add a
`si_risk` column. If you've worked through the Java branch, note it computes `siRisk`
per-`Exercise` and exposes it on `ExerciseResponse` instead — this port's `Laterality` has
lived on `SessionEntry` since `phase-01`, so `SiRisk` is exposed on `SessionEntryResponse`
here. Same principle, applied at the layer where this port's data actually lives — see
`phase-07`'s README and `review-flags.md` for the full history of that choice.

**Hand-rolled mapping first, Mapster second — so the automation is never a black box.**
This branch's first `FEAT:` commit writes `ToResponse()`/`ToEntity()` as ordinary static
extension methods — field-by-field copying, visible in full. A second commit replaces them
with Mapster's `.Adapt<T>()` calls, configured once at startup. The manual version stays in
git history on purpose: it's what `.Adapt<T>()` is doing on your behalf, in exactly the
amount of code it would take to write by hand.

**`[ApiController]` validates automatically — Spring makes you ask for it.** If you've
worked through the Java branch, `@Valid` has to be written explicitly on every
`@RequestBody` parameter that needs validating, or Bean Validation never runs. ASP.NET
Core's `[ApiController]` attribute, applied once per controller class, makes model
validation automatic for every action in that controller — an invalid `ExerciseRequest`
never reaches `Create()`'s body at all; the framework returns `400 Bad Request` before your
code runs. This is one of the few places in this repo where the .NET side does *less* work
in the method itself, not more — worth noticing precisely because most of this repo's
divergences run the other way.

```mermaid
flowchart LR
    Client(["HTTP client"]) -->|"POST /Exercise"| Controller["ExerciseController"]
    Controller -->|"invalid → 400, automatic"| ModelBinding["[ApiController] model validation"]
    Controller -->|"valid"| Mapper["ExerciseRequest → Exercise\n(Mapster)"]
    Mapper --> Service["IExerciseService"]
    Service --> Repo["IExerciseRepository"]
    Repo --> DB[(SQLite)]
    Service -->|"Exercise"| ResponseMapper["Exercise → ExerciseResponse\n(Mapster)"]
    ResponseMapper -->|"201 Created"| Client
```

---

## 🎯 What we're doing in this branch

- Add request/response DTOs as C# `record` types:
  [`ExerciseRequest`](Tractus/Dtos/ExerciseRequest.cs) /
  [`ExerciseResponse`](Tractus/Dtos/ExerciseResponse.cs),
  [`SessionRequest`](Tractus/Dtos/SessionRequest.cs) /
  [`SessionResponse`](Tractus/Dtos/SessionResponse.cs),
  [`SessionEntryRequest`](Tractus/Dtos/SessionEntryRequest.cs) /
  [`SessionEntryResponse`](Tractus/Dtos/SessionEntryResponse.cs), and
  [`MarkDoneRequest`](Tractus/Dtos/MarkDoneRequest.cs) — annotated with Data Annotation
  validation constraints (`[Required]`, `[Range]`).
- Add hand-rolled mapping extension methods first (one `FEAT:` commit), then replace them
  with Mapster-generated mapping (a second `FEAT:` commit) — the manual version stays
  visible in git history.
- Add [`ExerciseController`](Tractus/Controllers/ExerciseController.cs) — `GET /Exercise`
  (with optional `category`/`movementPattern` query filters), `GET /Exercise/{id}`,
  `POST /Exercise`, `DELETE /Exercise/{id}`.
- Add [`SessionController`](Tractus/Controllers/SessionController.cs) — `GET /Session`,
  `GET /Session/{id}`, `POST /Session`, `POST /Session/{id}/entries`,
  `PATCH /Session/{sessionId}/entries/{entryId}/done`, `DELETE /Session/{id}`.
- Add a global exception handler translating service-layer `InvalidOperationException`
  ("not found") into `404` and `ArgumentException` (blank input) into `400`, instead of an
  unhandled `500`.
- Delete `DomainWiringDemo.cs` and `CatalogueSummary.cs`/`ICatalogueSummary.cs` — the
  console harness's entire reason for existing was standing in for an HTTP layer that now
  exists for real.

---

## 🏆 The abstraction we earned

> Deleting the console harness required zero changes to `ExerciseService`,
> `SessionService`, `ExerciseRepository`, `SessionRepository`, or `TractusDbContext`. Every
> one of those classes is exactly as it was at the end of `phase-07`. The HTTP layer slotted
> in at precisely the seam the service layer was built to support — that's the payoff
> `phase-07`'s README promised and this branch collects. The cost is real: this branch adds
> seven DTO files, two mapper commits, two controllers, and a global exception handler for
> logic that `DomainWiringDemo` expressed in a fraction of the code. That cost buys
> something `DomainWiringDemo` structurally couldn't: any HTTP client, not just this one
> process, can now reach this application.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** why returning EF Core entities directly from controllers is problematic —
  persistence shape and wire contract become the same thing, coupling them permanently.
- **Discuss** why `SiRisk` belongs on a response DTO, computed in the service, never on the
  entity or in the database.
- **Contrast** ASP.NET Core's automatic `[ApiController]` model validation (no explicit
  call needed) against Spring's explicit `@Valid` parameter annotation.

### Apply
- **Construct** a REST controller with `GET`, `POST`, and `PATCH` actions —
  `SessionController` has all three.
- **Demonstrate** `[FromRoute]`/`[FromBody]`/`[FromQuery]` binding — route ids, request
  bodies, and `ExerciseController`'s optional query-string filters, respectively.
- **Annotate** request DTOs with Data Annotation validation constraints; rely on
  `[ApiController]`'s automatic `400` response for invalid models.
- **Return** `ActionResult<T>`/`IActionResult` to control status codes and response shape
  explicitly where the automatic behavior isn't enough — `201 Created` on `POST`,
  `404 Not Found` when a lookup misses.

### Analyze
- **Map** the full request lifecycle: HTTP request → controller → service → repository →
  response DTO — and identify which layers changed when the console harness was replaced
  (controllers and DTOs, new) versus which didn't (service, repository, `DbContext`,
  unchanged since `phase-07`).

### Evaluate
- **Justify** using `PATCH`, not `PUT`, for `/Session/{sessionId}/entries/{entryId}/done`.
  `PUT` implies replacing the entire resource; marking an entry done changes one field on
  an entry that already fully exists. `PATCH` is the verb for a partial update — and the
  request body (`MarkDoneRequest { bool Done }`) only carries the one field actually
  changing, matching the verb's intent.
- **Assess** `ExerciseController`'s and `SessionController`'s routes against REST naming
  conventions — see Challenge 1 below for the concrete case worth arguing about.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **DTO (Data Transfer Object)** | A type whose only job is describing a request or response shape — decoupled from the entity, free to include or omit fields the entity doesn't have. |
| **Model binding** | ASP.NET Core's automatic translation of an HTTP request (route segments, query string, body) into method parameters — `[FromRoute]`, `[FromQuery]`, `[FromBody]`. |
| **Automatic model validation** | `[ApiController]`'s built-in behavior: an invalid request body produces `400 Bad Request` before the action method body ever runs. |
| **`ActionResult<T>`** | A return type letting an action either return a typed value (serialized `200 OK`) or an explicit status code (`NotFound()`, `CreatedAtAction()`) from the same method. |
| **Global exception handler** | One place translating exceptions thrown anywhere in the request pipeline into consistent HTTP responses, instead of leaking a raw `500` and a stack trace. |

---

## 🔍 What to notice in the code

**[`Tractus/Dtos/`](Tractus/Dtos/)**
Every DTO is a `record` — value equality and an immutable shape for free, the same
reasoning `phase-01` gave for not using classes for the domain model reversed: here,
there's no OOP mechanics to see, just a wire-format shape, so the shortcut is exactly
right. `ExerciseResponse` has no `SiRisk` field; `SessionEntryResponse` does — that split is
the concrete answer to where this port's `SiRisk` lives. Notice every validation attribute
(`[Required]`, `[MaxLength]`, `[Range]`) sits directly on the positional constructor
parameter, with no `[property: ...]` target — see
[What this phase revealed](#-what-this-phase-revealed) for why that placement isn't
optional for a `record`.

**[`Tractus/Mapping/`](Tractus/Mapping/)**
Compare the two commits in this branch's history: the hand-rolled `ToResponse()`/
`ToEntity()` extension methods, then the Mapster configuration that replaces their bodies.
`SiRisk` is set explicitly, after `.Adapt<T>()` runs, in both versions — no mapper,
hand-rolled or generated, can derive a value that requires calling back into
`SessionService`.

**[`Tractus/Controllers/ExerciseController.cs`](Tractus/Controllers/ExerciseController.cs) and [`SessionController.cs`](Tractus/Controllers/SessionController.cs)**
Every action is short: bind, call the service, map, return. No business logic anywhere in
either file — if you find yourself writing an `if` that isn't about HTTP status codes,
that logic belongs in a service instead.

**[`Tractus/GlobalExceptionHandler.cs`](Tractus/GlobalExceptionHandler.cs)**
One class, one job: catch what the service layer throws (`InvalidOperationException` for
"not found," `ArgumentException` for blank input) and translate it into the right status
code, in one place, instead of every action needing its own `try`/`catch`.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
`DomainWiringDemo` and `ICatalogueSummary`/`CatalogueSummary` are gone. `AddControllers()`
was already here since `main` — this is the branch where it finally does something.
`.AddJsonOptions(...)` and `AddExceptionHandler<GlobalExceptionHandler>()` are both new —
see [What this phase revealed](#-what-this-phase-revealed) for why the first one isn't
optional either.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** Two real failures surfaced while first exercising these endpoints
> with `curl`, not hypotheticals.
>
> **Enums serialize as integers by default.** Without `JsonStringEnumConverter` registered
> in `Program.cs`, `System.Text.Json` writes `"movementPredictability": 0` instead of
> `"Controlled"`, and — worse — rejects an incoming `"movementPredictability": "Controlled"`
> outright, because the default binder only accepts the numeric form. Every request and
> response DTO in this branch carries at least one enum (`Mode`, `Laterality`,
> `MovementPredictability`, `SiRiskLevel`), so this wasn't a cosmetic fix — without it, no
> client could send a valid `ExerciseRequest` at all.
>
> **Validation attributes on a `record` go on the constructor parameter, not the
> property.** The first version of every DTO here used `[property: Required]`, following
> the instinct that validation metadata belongs on the property ASP.NET Core actually
> reads. At runtime, that produced: *"Record type has validation metadata defined on
> property 'X' that will be ignored... validation metadata must be associated with the
> constructor parameter."* ASP.NET Core's record-aware model validation specifically reads
> attributes off the primary constructor's parameters — `[Required]` with no target,
> not `[property: Required]`. Every DTO in this branch was fixed to match once this
> surfaced by actually sending a request, not by reading documentation first.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

With the app running, exercise it with any HTTP client:

```bash
curl -X POST http://localhost:5000/Exercise \
  -H "Content-Type: application/json" \
  -d '{"name":"Goblet Squat","category":"Squat","movementPattern":"Squat","primaryMuscle":"Quadriceps","movementPredictability":"Controlled"}'

curl http://localhost:5000/Exercise

curl -X POST http://localhost:5000/Session \
  -H "Content-Type: application/json" -d '{"date":"2026-01-15"}'

# add an entry (use the ids returned above), then mark it done:
curl -X POST http://localhost:5000/Session/{sessionId}/entries \
  -H "Content-Type: application/json" \
  -d '{"exerciseId":"{exerciseId}","mode":"SetRep","laterality":"Bilateral","sets":3,"reps":10,"resistance":40,"resistanceUnit":"kg","distanceM":0,"timeMin":0}'

curl -X PATCH http://localhost:5000/Session/{sessionId}/entries/{entryId}/done \
  -H "Content-Type: application/json" -d '{"done":true}'
```

(Port may differ — check the console output for `Now listening on:`.) Every one of these
was run against this exact branch while it was being built — the JSON shapes above are
real, not illustrative.

```
dotnet test
```

Still no external services required — SQLite in-memory, unchanged since `phase-02`.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`ExerciseController` uses `[Route("[controller]")]`, producing `/Exercise` (singular,
capitalized) rather than the REST-conventional plural `/exercises`. Is this a real
problem, or a cosmetic one? What would you need to change to get `/exercises` instead, and
is there a reason a real team might prefer the `[controller]` token as-is?

**Challenge 2 — Analytical**
`SessionController.AddEntry()` returns `201 Created` with the *session* in the body, not
the newly created entry. What would you argue for or against returning the entry alone
instead? Which is more useful to a caller that just added it?

**Challenge 3 — Additive**
Add `PATCH /Exercise/{id}/category` to `ExerciseController`, using a new
`ReclassifyRequest` DTO and the existing `IExerciseService.UpdateCategoryAsync()`. Return
`200 OK` with the updated `ExerciseResponse`.

**Challenge 4 — Analytical**
`GlobalExceptionHandler` maps `InvalidOperationException` to `404`. What's the risk of a
mapping this broad — could a *different* kind of bug accidentally produce a `404` instead
of the `500` that would have made it obvious something was actually wrong?

**Challenge 5 — Additive (stretch)**
Add `GET /Session/{sessionId}/si-risk-summary`, calling `ISessionService.SummarizeSiRiskAsync()`
and returning the result as a JSON object mapping each `SiRiskLevel` to its count.

---

## 💭 Thought pieces for the next branch

1. The API works, but nothing describes it anywhere except the source code. How does a
   new developer discover `POST /Session/{id}/entries` exists, and what shape it expects,
   without reading `SessionController.cs` directly?

---

*Previous branch: `phase-07_architecture_service-layer-console`*
*Next branch: `phase-09_api_swagger-postgres`*
