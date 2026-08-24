# Tractus.NET

> **Phase 11 — Remaining Model Endpoints** | Tractus.NET · Web Dev Bootcamp

Finishes what `phase-10` started. `TrainingWeek`, `User`, and `UserProfile` have existed
in the schema since the last branch — nothing could read or write them through the API.
This branch is three repeats of `phase-08`'s pattern, one per model, and nothing more.

Same vertical slice, three times: a repository, a service, request/response DTOs, and a
controller, per model. No new migrations — the schema is exactly what `phase-10` already
built. If you've internalized `phase-08`'s pattern, this branch should feel entirely
familiar; the only genuinely new things are a nested resource route expressing ownership
at the URL level, and a service-level check that exists ahead of a database constraint —
except, as this phase's `review-flags.md` entry makes clear, not quite ahead of one that
actually exists yet.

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
| `phase-08_api_controllers-dtos` | MVC controllers, DTOs, Mapster, validation | REST API |
| `phase-09_api_swagger-postgres` | Swashbuckle/Swagger UI, Postgres via Npgsql, EF Core Migrations | API docs + migrations |
| `phase-10_domain_remaining-entities` | `TrainingWeek`, `User`, `UserProfile` promoted to EF Core entities | Persistence completeness |
| `📌 phase-11_api_remaining-model-endpoints` | **current phase** — Full vertical slice for `User`, `UserProfile`, `TrainingWeek` | API completeness |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-10` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — required vs. optional `UserProfile` relationships

`UserProfile` → `User` is required because a profile with no owner isn't a coherent
concept in this domain at all — there is no scenario where creating one without a user
makes sense. `UserProfile` → `Session` is optional because sessions can exist (and, in
this database, do exist — every session from `phase-02` onward) before ever being
associated with a profile. Both could theoretically go the other way — a "required"
`Session` → `UserProfile` link would just mean every session must be created *through* a
profile, a legitimate design this repo doesn't happen to make. The actual test isn't
"which is more correct" — it's "does data already exist, or will ever need to exist,
without this relationship."

### Challenge 2 — the migration shape with real non-null data from day one

It would need a two-step migration instead of one: add the column as nullable first,
backfill every existing row with a real value (a data migration, not just a schema
migration — something EF Core Migrations can express via raw SQL inside `Up()`, but
doesn't generate for you), *then* a second migration altering the column to `NOT NULL`.
Doing it in one step, the way this repo's `AddTrainingWeek`/`AddUserProfile` migrations
do, only works because "optional, defaulting to `null`" is actually the correct semantics
here — not a shortcut around a harder problem.

### Challenge 4 — is the `HasField`/`UsePropertyAccessMode` duplication phase-06's problem

No — and the distinction is worth being precise about. `phase-06`'s generic base removes
duplication in *behavior*: `GetAllAsync()`, `AddAsync()`, and friends do the same thing
for every entity, so one implementation serves all of them. The `HasField(...)` calls in
`OnModelCreating()` aren't behavior — they're three separate, one-time *configuration*
statements, each naming a different entity and a different field
(`Session.entries`, `TrainingWeek.sessions`, `UserProfile.sessions`). A generic base can't
absorb that: there's no method here to share, only a repeated *shape* of an unrelated
configuration call. Repeated shape isn't automatically the same kind of duplication
`phase-06` was built to solve.

### Challenge 3 — `[Range(1, 52)]` and the migration it doesn't produce

### Challenge 5 — `TotalSessions` and the migration it doesn't produce

Both verified empirically, not just asserted — see `TrainingWeek.cs` in this branch's
`SOLUTION:` commit for the full explanation of why `dotnet ef migrations add` scaffolds
an empty migration for both, and why an *empty* migration and *no* migration aren't quite
the same claim.

### Thought piece — the shape of finishing three entities

Narrower than `phase-03`+`phase-05`+`phase-07`+`phase-08` combined — `phase-05`'s and
`phase-07`'s architecture (EF Core entities, the service layer pattern) already exist;
this phase only needed to *apply* them three more times, plus `phase-06`'s generic base,
which is exactly why each model's vertical slice in this branch is small. See
[Why we made this decision](#-why-we-made-this-decision) below.

---

## 💡 Why we made this decision

**This is plumbing. The vertical-slice pattern from `phase-08` is automating tedious
repetition — the "how do I expose a new EF Core entity through the API" decision, made
once and reapplied.** Every one of this branch's three models follows the identical
shape: `EfRepository<T>` gives CRUD for free, a thin service layer adds whatever
model-specific logic actually exists, DTOs decouple the wire contract, a controller binds
HTTP to service calls. None of that had to be redesigned for `TrainingWeek`, `User`, or
`UserProfile` — the pattern already existed, from `phase-05` through `phase-08`, waiting
to be applied a second, third, and fourth time.

**A nested route expresses ownership that a flat one would only imply.**
`POST /User/{userId}/profile` creates the profile *belonging to* that user — the URL
itself states the ownership, instead of leaving it to a `userId` field buried in the
request body. `GET /UserProfile/{id}` and `PATCH /UserProfile/{id}/display-name` stay
flat, because once a profile exists, looking it up or updating it doesn't need to route
through its owner — only *creating* one, tied to a specific user, benefits from the nested
shape.

**Route casing stays `[Route("[controller]")]`, matching every existing controller —
not a new decision, the same one already logged.** `phase-plan.md`'s own route examples
for this phase are plural and lowercase (`/users`, `/training-weeks`), mirroring Java's
convention. This port settled on `[controller]`-token routing back in `phase-08`
(producing `/Exercise`, `/Session`) and logged the resulting singular/capitalized URLs as
a deliberate, accepted divergence in `phase-09`'s `review-flags.md`. Introducing a second
casing convention for exactly three new controllers would be a worse outcome than staying
consistent with the first seven.

**The uniqueness check is honest about what it actually guards, not what the phase plan
assumes it guards.** `phase-plan.md` frames the service-level username/email check as
sitting "ahead of the database's own `UNIQUE` constraint" — but no such constraint exists
in this database; `User` was promoted to an entity in `phase-10` without one, and adding
one now would need a migration this phase's own thought-piece goal says shouldn't be
necessary. `UserService`'s check is real and it works — but it's the *only* enforcement
here, not a friendlier error message in front of a real guarantee. Two concurrent
requests for the same username could both pass the service-level check and both succeed,
a race this repo doesn't currently close. See `review-flags.md` for the full reasoning
and the open question about whether that gap should be closed in a later phase.

```mermaid
flowchart LR
    Client(["HTTP client"]) -->|"POST /User/{userId}/profile"| UC["UserController"]
    UC -->|"nested — expresses ownership"| UPS["IUserProfileService.CreateForUserAsync"]
    UPS --> UR["IUserRepository"]
    UPS --> UPR["IUserProfileRepository"]
    Client -->|"GET/PATCH /UserProfile/{id}"| UPC["UserProfileController"]
    UPC -->|"flat — no owner in the URL"| UPS
```

---

## 🎯 What we're doing in this branch

- **`User`** — `IUserRepository`/`UserRepository` (extends `EfRepository<User>`),
  `IUserService`/`UserService` (adds the username/email uniqueness check), `UserRequest`/
  `UserResponse`, `UserController` — `POST /User`, `GET /User/{id}`, and the nested
  `POST /User/{userId}/profile`.
- **`UserProfile`** — `IUserProfileRepository`/`UserProfileRepository`,
  `IUserProfileService`/`UserProfileService` (`CreateForUserAsync`,
  `UpdateDisplayNameAsync`), `UserProfileResponse`/`UpdateDisplayNameRequest`,
  `UserProfileController` — `GET /UserProfile/{id}`, `PATCH /UserProfile/{id}/display-name`.
- **`TrainingWeek`** — `ITrainingWeekRepository`/`TrainingWeekRepository` (adds
  `AssignSessionAsync`, setting a shadow foreign key directly — see
  [What to notice in the code](#-what-to-notice-in-the-code)), `ITrainingWeekService`/
  `TrainingWeekService`, `TrainingWeekRequest`/`TrainingWeekResponse`,
  `TrainingWeekController` — `POST /TrainingWeek`, `GET /TrainingWeek/{id}`, and
  `POST /TrainingWeek/{weekId}/sessions/{sessionId}`.
- One commit per model — repository, service, DTOs, mapping, controller together, matching
  the Java branch's own commit structure for this phase.
- No changes anywhere to `TractusDbContext`, `GlobalExceptionHandler`, Mapster
  configuration, or any existing test — the entire point this phase's "Abstraction we
  earned" section is about.

---

## 🏆 The abstraction we earned

> Three new models absorbed into the existing layered architecture with zero changes to
> the exception handler, the Mapster configuration, the migrations already applied, or a
> single existing test. Every new class in this branch is *additive* — nothing in
> `phase-01` through `phase-10` needed to change shape to make room for `User`,
> `UserProfile`, or `TrainingWeek`. That's the concrete, checkable version of "the
> architecture holds up" — not an assertion, a diff you can read.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** why no migration is needed even though three new controllers and a dozen
  new endpoints are added — the schema `phase-10` built is already complete for what this
  branch exposes; nothing about adding a controller or a service changes a table.

### Apply
- **Demonstrate** a full vertical slice for a new model, following the `phase-08` pattern
  exactly — repository, service, DTOs, controller, for three separate entities.
- **Wire** a nested resource route (`/User/{userId}/profile`) expressing ownership at the
  URL level.
- **Implement** a service-level uniqueness check (username/email) ahead of — or, in this
  branch's honest case, in place of — the database's own constraint, for a client-friendly
  error message.

### Analyze
- **Compare** the diff for each of this branch's three commits against `phase-08`'s
  `ExerciseController`/`ExerciseService` commit — same shape, different entity, and that
  similarity is the point: nothing about *how* a model gets exposed needed rediscovering.
- **Identify** where the username/email uniqueness check lives (`UserService`, not
  `UserController` or `UserRepository`) and explain why that's the only layer that's
  actually appropriate for it.

### Evaluate
- **Assess** whether `POST /TrainingWeek/{weekId}/sessions/{sessionId}` (updating a
  relationship between two existing resources, not creating a new one) is the right verb
  choice — see Challenge 2 below for the concrete alternative to argue against.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Vertical slice** | Every layer (repository → service → DTO → controller) implemented for one model, end to end, rather than one layer implemented for every model at once. |
| **Nested resource route** | A URL that encodes ownership or containment — `/User/{userId}/profile` says "the profile belonging to this user" more directly than a flat route with a body field would. |
| **Service-level uniqueness check** | Application-layer validation catching a duplicate before it reaches the database — friendlier than a raw constraint violation, but only as strong as whatever backs it. |
| **Shadow foreign key assignment** | Setting a shadow property's value directly via `ChangeTracker`/`EntityEntry.Property(...)` — necessary when there's no navigation property to set it through declaratively. |

---

## 🔍 What to notice in the code

**[`Tractus/Persistence/TrainingWeekRepository.cs`](Tractus/Persistence/TrainingWeekRepository.cs)**
`AssignSessionAsync()` is the one genuinely new technique in this branch.
`Session` has no `TrainingWeek` navigation property at all — only `TrainingWeek.Sessions`
exists, in the other direction — so there's no domain-level way to say "this session now
belongs to this week." The fix: `Context.Entry(session).Property("TrainingWeekId")
.CurrentValue = week.Id;` sets the shadow foreign key directly through EF Core's change
tracker. This is the same shadow property `CountEntriesForSessionAsync()` has been
*reading* via `EF.Property<T>()` since `phase-07`; this is the first place in this repo
that *writes* one directly instead of relying on relationship fixup.

**[`Tractus/Services/UserService.cs`](Tractus/Services/UserService.cs)**
The uniqueness check — read `review-flags.md`'s phase-11 entry alongside this file for
why it's the only thing standing between two identical usernames and a database that
would otherwise accept both.

**[`Tractus/Controllers/UserController.cs`](Tractus/Controllers/UserController.cs)**
`CreateProfile()`'s route, `[HttpPost("{userId}/profile")]`, is the nested-ownership code
goal made concrete. Compare it to `SessionController.AddEntry()`'s
`[HttpPost("{id}/entries")]` from `phase-08` — same shape, same reasoning, a different
entity pair.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** One real failure surfaced while first exercising these endpoints
> with `curl` — not a hypothetical, and not the kind of bug reading the code would have
> caught ahead of time.
>
> **Mapster's flattening convention is a name-matching coincidence, not a general
> mechanism.** `POST /User/{userId}/profile` came back with `"userId"` correct but
> `"username": null`. Mapster flattens a destination property by splitting it into a
> *prefix* it matches against a source navigation property, then a *remainder* it looks
> for as a real property on that navigation's target. `UserId` splits as `User` + `Id` —
> `User.Id` genuinely exists, so it flattens. `Username` splits as `User` + `name` — but
> `User` has no property literally called `name`; its actual property is `Username`, one
> whole word, not a `User`-prefix-plus-`name`-suffix pair. The decomposition fails
> silently — no exception, no warning, just a null sitting in an otherwise-correct
> response. `phase-08`'s `SessionEntryResponse.ExerciseName` used what looks like the
> identical pattern and worked, purely because `Exercise.Name` happens to be a real
> property — that success didn't generalize the way it appeared to.
>
> **Fix:** `UserProfileMappingExtensions.ToResponse()` calls `.Adapt<UserProfileResponse>()`
> for everything Mapster can actually derive, then sets `Username` explicitly afterward via
> a record `with` expression — the same "adapt, then patch what can't be derived" pattern
> already used for `SessionEntryResponse.SiRisk` since `phase-08`. Verified with a full
> `curl` pass (create profile, get by id, patch display name) before and after the fix; the
> `TrainingWeek` slice's own `ToResponse()` was deliberately tested the same way afterward
> and needed no such fix — `TotalSessions` matches `TrainingWeek.TotalSessions` by its own
> real name, not a flattened one, so there's no decomposition step to fail.

---

## ▶️ Running this branch

Requires the same running Postgres instance as `phase-09`/`phase-10` — no new migrations,
so no `dotnet ef database update` needed beyond what `phase-10` already applied.

```
dotnet build
dotnet run --project Tractus
```

```bash
curl -X POST http://localhost:5199/User -H "Content-Type: application/json" \
  -d '{"username":"dean","email":"dean@example.com"}'
# {"id":"<userId>","username":"dean","email":"dean@example.com"}

curl -X POST http://localhost:5199/User/{userId}/profile -H "Content-Type: application/json" \
  -d '{"displayName":"Dean"}'
# {"id":"<profileId>","displayName":"Dean","userId":"<userId>","username":"dean"}

curl -X POST http://localhost:5199/Session -H "Content-Type: application/json" \
  -d '{"date":"2026-08-24"}'
# {"id":"<sessionId>","date":"2026-08-24","entries":[]}

curl -X POST http://localhost:5199/TrainingWeek -H "Content-Type: application/json" \
  -d '{"weekNumber":5,"startDate":"2026-08-24"}'
# {"id":"<weekId>","weekNumber":5,"startDate":"2026-08-24","totalSessions":0}

curl -X POST http://localhost:5199/TrainingWeek/{weekId}/sessions/{sessionId}
# 200 OK — {"id":"<weekId>","weekNumber":5,"startDate":"2026-08-24","totalSessions":1}
```

All four of the above were run against a live app on Postgres while writing this branch,
not just read through — including the 404 paths (`GET /TrainingWeek/{bogus-id}`,
`POST .../sessions/{bogus-id}`) and the `400` from `POST /TrainingWeek` with
`"weekNumber":99` violating `[Range(1, 52)]`.

```
dotnet test
```

Still Postgres-independent — the domain unit tests exercise construction and mutation
rules only.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`UserService`'s uniqueness check queries the database for an existing username/email,
then inserts, as two separate operations. Describe the race condition this leaves open —
two concurrent requests, same username — and why a database-level `UNIQUE` constraint
(which this branch doesn't have) would close it in a way the service-level check alone
cannot.

**Challenge 2 — Analytical**
`POST /TrainingWeek/{weekId}/sessions/{sessionId}` has no request body — it updates a
relationship using only two ids already in the URL. Would `PATCH` or `PUT` be a more
defensible verb choice than `POST` here? Argue for the alternative, then argue against
your own answer.

**Challenge 3 — Additive**
Add `DELETE /User/{userId}/profile`, deleting the `UserProfile` row itself. Unlike
`TrainingWeek`/`Session` (an optional relationship, unlinked via `SetNull`), `UserProfile`'s
relationship to `User` is required — there's no "unlink but keep the row" option here, only
delete. Implement it, and add a comment explaining why that option isn't available for this
pair the way it is for `TrainingWeek` and `Session`.

**Challenge 4 — Analytical**
`TrainingWeekController` and `UserController` both have a nested `POST` route. Compare
`AssignSessionAsync()`'s shadow-property-write technique to `CreateProfile()`'s approach
(which just constructs a new `UserProfile` referencing an existing `User` normally). Why
does assigning a session to a week need the lower-level technique, while creating a
profile for a user doesn't?

**Challenge 5 — Additive (stretch)**
Add `GET /TrainingWeek/{id}/sessions` returning just the session summaries for one week
(reuse `SessionResponse`), instead of requiring a client to fetch the whole
`TrainingWeekResponse` to see them.

---

## 💭 Thought pieces for the next branch

1. What is the attack surface of an API with zero authentication?
2. Sessions vs. tokens — what does "stateless" actually buy a REST API?
3. Is the `User`/`UserProfile` split already shaped correctly for adding credentials later?
4. Should an unauthorized read return 403 or 404? Why does the choice matter?

---

*Previous branch: `phase-10_domain_remaining-entities`*
*Next branch: `phase-12_security_jwt-bearer`*
