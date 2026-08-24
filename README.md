# Tractus.NET

> **Phase 14 — Role-Based Access Control** | Tractus.NET · Web Dev Bootcamp

The frontend hides exercise create/update/delete controls from non-admins. Any
authenticated user with a valid token can still call `POST /Exercise` directly — the UI
gate is a convenience, not a security control. This branch closes that: exercise writes
now require the `Admin` realm role specifically, enforced in the backend, regardless of
how the request arrives.

`phase-13` gave this API identity — it knows *whose* token it is. This branch gives it
authorization at a coarser grain than ownership: not "is this your data" (that's still
open — see [What this phase revealed](#-what-this-phase-revealed)), but "does your
account have the role this action requires, period." Three distinct concerns, three
different branches: `phase-12` authentication, `phase-13` identity, this one
authorization.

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
| `phase-11_api_remaining-model-endpoints` | Full vertical slice for `User`, `UserProfile`, `TrainingWeek` | API completeness |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `📌 phase-14_security_rbac` | **current phase** — Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-13` are solved in the first `SOLUTION:` commit on this
branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — is `400` the right status for "you haven't called `GET /User/me` yet"

`400` is defensible, and it's what this repo already does — consistent with
`UserService.AddAsync()`'s own `ArgumentException`-to-`400` mapping for a duplicate
username/email, a similarly "you need to do something different" situation, not a
permissions problem. `403` is arguably more precise (you're authenticated, you're just
not allowed to do this *yet*), but `403` in this codebase has always meant "wrong role
for this specific action" as of this very branch — reusing it here for "missing
prerequisite state" would blur a distinction this phase depends on staying sharp.

### Challenge 2 — the smallest change to close `GetById()`'s ownership gap

Conceptually smallest: compare the session's `UserProfileId` shadow FK against the
caller's own `UserProfile.Id` (resolved the same way `FindAllForUserAsync()` already
does) inside the service method, return "not found" on a mismatch instead of the
session. Mechanically, though, that comparison doesn't fit cleanly inside
`[Authorize(Roles = "...")]` — role checks are grain-level ("can any Admin do this"), not
resource-level ("can *this specific caller* touch *this specific row*). ASP.NET Core's
tool for that second kind of check is a custom `IAuthorizationHandler` evaluated against
the specific resource — genuinely more machinery than a role attribute, and, per
`phase-plan.md`, deliberately left for a `phase-15` this repo doesn't have yet. See
[Thought pieces for the next branch](#-thought-pieces-for-the-next-branch).

### Thought piece — does hiding a button remove the permission to call the endpoint

No. A hidden button is a `display: none` away from a working request — anyone with
`curl`, Postman, or their browser's own dev tools can call `POST /Exercise` directly,
with or without the button ever existing. `[Authorize(Roles = "ADMIN")]`, enforced on the
server regardless of how the request arrives, is the actual boundary this branch adds;
the frontend's button-hiding is UX guidance layered on top of it, not a second copy of
the same protection.

### Thought piece — `GetById()`'s IDOR, and its smallest fix

Same answer as Challenge 2 above — still open in this branch, deliberately. `phase-plan.md`
frames closing it as the natural next phase this repo doesn't currently have; this branch
adds role-based authorization, not resource-based authorization, and the two are
genuinely different mechanisms in ASP.NET Core, not two strengths of the same one.

### Thought piece — making this API care about realm roles

Exactly what this branch builds. `Program.cs`'s `OnTokenValidated` handler reads the raw
`realm_access` claim, pulls its `roles` array, and adds one `ClaimTypes.Role` claim per
role onto the validated `ClaimsIdentity` — the one piece of plumbing that turns "a role
name inside a nested JSON claim" into something `[Authorize(Roles = "ADMIN")]` can
actually evaluate.

---

## 💡 Why we made this decision

**`OnTokenValidated` is plumbing, replacing something you'd otherwise have to write by
hand on every protected action.** Without it, `HttpContext.User` still has every claim
the token carries, `realm_access` included — but as one opaque JSON-string claim, not
individual roles. `[Authorize(Roles = "ADMIN")]` has no idea how to parse that structure;
without this transformation, every role check in this codebase would need its own
hand-rolled JSON parsing inline, repeated at every action that cares about a role. One
event handler, run once per validated token, replaces all of that.

**ASP.NET Core's `[Authorize]` family has no equivalent of Spring's
`@EnableMethodSecurity` opt-in switch — a real, narrow win worth naming honestly.**
Spring Security's `@PreAuthorize` is inert unless `@EnableMethodSecurity` is present on a
config class — annotations that compile and run with silently zero effect if that one
line is missing, a failure mode the Java branch documents as genuinely hard to notice.
ASP.NET Core has no second flag to forget: once `app.UseAuthorization()` is in the
pipeline (added back in `phase-12`, not this one), every `[Authorize]` attribute —
including `Roles = "ADMIN"` — is live immediately. This is the third real ecosystem gap
this port has hit, and it happens to run in .NET's favor here — not because one
framework is generally better, but because this specific footgun doesn't have a .NET
equivalent. `phase-04`'s implicit-registration risk and `phase-09`'s lost Flyway
discipline are real gaps that run the other way.

**Case sensitivity is not a footnote — it's the actual bug this branch shipped with
until real testing caught it.** `ClaimsPrincipal.IsInRole()` does an ordinal,
case-sensitive comparison. This realm's role is `"ADMIN"`; the first version of every
`[Authorize(Roles = "Admin")]` attribute in this branch used the title-case spelling
`phase-plan.md`'s own prose uses throughout. It compiled. It looked correct on review. It
403'd a token that genuinely held the role. See
[What this phase revealed](#-what-this-phase-revealed) for the full story — this is
exactly the "easy to get wrong silently" cost named below, caught only because a real
token was actually tested against it.

```mermaid
sequenceDiagram
    participant KC as Keycloak token
    participant OTV as OnTokenValidated
    participant Identity as ClaimsIdentity
    participant Authz as [Authorize(Roles = "ADMIN")]

    KC->>OTV: realm_access: {"roles": ["ADMIN", ...]}
    OTV->>Identity: AddClaim(ClaimTypes.Role, "ADMIN") per role
    Identity->>Authz: IsInRole("ADMIN") — ordinal, case-sensitive
    Authz-->>Authz: exact match required, or 403
```

---

## 🎯 What we're doing in this branch

- **`Tractus/Program.cs`** — `AddJwtBearer`'s options now include an `Events.
  OnTokenValidated` handler: reads `realm_access.roles` off the validated token and adds
  a `ClaimTypes.Role` claim per role.
- **`Tractus/Controllers/ExerciseController.cs`** — `Create()`, `Update()` (new — see
  below), and `DeleteById()` are now `[Authorize(Roles = "ADMIN")]`. `GetAll()`/
  `GetById()` stay `[AllowAnonymous]`, unchanged. `Reclassify()` stays plain
  `[Authorize]` — `phase-plan.md` names only the three above for the role restriction.
- **`PUT /Exercise/{id}`** — new. A full-replace update, matching the Java branch's own
  addition in this phase — `phase-plan.md` names it explicitly alongside `Create`/
  `DeleteById` as one of the three role-restricted actions, so it's added here rather
  than deferred.
- **`IExerciseRepository.ExistsAsync()`/`IExerciseService.ExistsAsync()`** — new,
  backing `PUT`'s existence check. Not `GetByIdAsync()` — see
  [What this phase revealed](#-what-this-phase-revealed) for the real bug that caused.
- **`AccessController.TokenClaims()`** — fixed, not just extended. See
  [What this phase revealed](#-what-this-phase-revealed).

---

## 🏆 The abstraction we earned

> **Benefit:** `[Authorize(Roles = "ADMIN")]` — one attribute — enforces the rule exactly
> at the point of use, colocated with the endpoint it protects. Nothing about
> `ExerciseService`, `IExerciseRepository`, or any other controller in this repo needed
> to change shape to make room for it.
>
> **Cost, and this branch shipped a live example of it, not a hypothetical:** the
> claims-transformation step is easy to get wrong silently. If Keycloak's role claim path
> ever changes, or — as actually happened while building this branch — the role name in
> an `[Authorize(Roles=...)]` attribute doesn't exactly match the realm's real role name,
> the attribute simply never matches. Every admin call 403s, with nothing obviously
> broken to point at — no exception, no log entry calling out a mismatch, just a
> permissions check that silently never succeeds.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** the difference between authentication (valid token?), identity (whose
  token?), and authorization (allowed to do this?) as three distinct concerns —
  `phase-12`, `phase-13`, and this branch, respectively.
- **Discuss** why frontend role checks are not security controls — see this branch's own
  thought-piece answer above.
- **Discuss** why ASP.NET Core's default JWT handling doesn't understand Keycloak's
  `realm_access.roles` claim out of the box, and what `OnTokenValidated` does about it.
- **Justify** enforcing roles in the backend rather than trusting the frontend to hide a
  button — the frontend's UI gate and this branch's `[Authorize(Roles=...)]` protect
  against two different things, and only one of them is a security boundary.

### Apply
- **Implement** a claims-transformation step that turns a nested `realm_access.roles`
  claim into individual `ClaimTypes.Role` claims `[Authorize(Roles=...)]` can evaluate.
- **Annotate** controller actions with `[Authorize(Roles = "ADMIN")]` and verify `403`
  for a valid, correctly-authenticated caller who simply lacks the role.

### Analyze
- **Trace** the path of a role from the Keycloak token, through `realm_access.roles`,
  through `OnTokenValidated`, to the `ClaimTypes.Role` claim `[Authorize(Roles=...)]`
  actually checks.
- **Examine** what happens if `OnTokenValidated` is removed entirely — does the build
  fail? Does a test fail? Does anything fail *visibly*? See Challenge 1 below.

### Evaluate
- **Assess** the difference between ASP.NET Core's direct role-name matching and Spring's
  implicit `"ROLE_"`-prefixed `hasRole()` convention — are they equivalent, and which is
  more readable? See Challenge 2 below.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Claims transformation** | Adding or reshaping claims on an already-validated `ClaimsIdentity`, after signature verification but before the request reaches authorization. |
| **`ClaimTypes.Role`** | The specific claim type `[Authorize(Roles=...)]` checks by default — a claim of any other type, however similarly named, is invisible to it. |
| **Role-based authorization (RBAC)** | "Does this caller's account have the role this action requires" — a property of the account, independent of which specific resource is being acted on. |
| **Resource-based / ownership authorization** | "Is this caller allowed to touch *this specific row*" — a different, finer-grained question RBAC alone doesn't answer. `GetById()`'s still-open IDOR is a live example of the gap between the two. |

---

## 🔍 What to notice in the code

**[`Tractus/Program.cs`](Tractus/Program.cs)**
The `OnTokenValidated` handler is the whole claims-transformation story in one place —
read it alongside the sequence diagram above. Notice what it does *not* do: it never
reads a specific role by name, never decides who's allowed to do what. It only reshapes
claims; every actual authorization decision stays in the controllers, where
`[Authorize(Roles=...)]` lives.

**[`Tractus/Controllers/ExerciseController.cs`](Tractus/Controllers/ExerciseController.cs)**
`Create()`, `Update()`, `DeleteById()` — three matching `[Authorize(Roles = "ADMIN")]`
attributes, and a class-level comment explaining exactly why the value is `"ADMIN"`, all
caps, not the `"Admin"` this branch's own first draft used.

**[`Tractus/Persistence/ExerciseRepository.cs`](Tractus/Persistence/ExerciseRepository.cs)**
`ExistsAsync()`'s comment is worth reading in full — a real EF Core tracking conflict,
not a hypothetical, caused by an existence check and an `Update()` call disagreeing about
which tracked instance owns a given key.

**[`Tractus/Controllers/AccessController.cs`](Tractus/Controllers/AccessController.cs)**
`TokenClaims()` changed shape from `phase-12` — compare the two versions in git history.
The fix (`GroupBy` instead of a flat `ToDictionary`) is small; the reason it was needed
is the more interesting part.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** Three real, independent bugs, all caught only once this branch was
> tested against a genuinely admin-role-holding token and a genuinely non-admin one —
> none of them visible from reading the code alone.
>
> **A case-sensitivity mismatch silently 403'd a token that actually had the role.**
> `phase-plan.md`'s own prose refers to the role as "Admin" everywhere. The live Keycloak
> realm's actual role, confirmed via its admin API, is `"ADMIN"`. `IsInRole()` compares
> ordinally — `"Admin"` never matches `"ADMIN"`. Every write action 403'd, and a 403 from
> a correctly-configured caller looks identical to a 403 from a genuinely unauthorized
> one — exactly the silent-failure cost this branch's own "Abstraction we earned" section
> warns about, demonstrated rather than just described.
>
> **`GET /token-claims` (built in `phase-12`) broke the first time a real multi-role
> token hit it.** This branch's `OnTokenValidated` handler adds one `ClaimTypes.Role`
> claim per Keycloak role — correct — but the existing diagnostic endpoint's
> `ToDictionary(claim => claim.Type, ...)` assumed every claim type was unique, true when
> it was written, no longer true once a caller has more than one role. Fixed by grouping
> claims by type and returning every value for a type as an array.
>
> **`PUT /Exercise/{id}` failed with a raw EF Core tracking-conflict message.** The
> existence check called `GetByIdAsync()` (tracks its result via `FindAsync()`), then a
> brand-new `Exercise` instance with the same id was built for `Update()` — EF Core
> refused to track a second instance for a key it already had one for. Fixed with a
> dedicated `ExistsAsync()`, backed by `AnyAsync()`, which never tracks anything at all.

---

## ▶️ Running this branch

Requires the same running Postgres and Keycloak instances as `phase-13`. No new
migrations.

```
dotnet build
dotnet run --project Tractus
```

Get two tokens from Keycloak — one for an account with the `ADMIN` realm role, one
without (ask whoever manages your realm to assign it, or use Keycloak's own admin
console under the account's Role mapping tab):

```bash
# Public, no token needed
curl http://localhost:5000/Exercise

# Non-admin token — 403
curl -X POST http://localhost:5000/Exercise -H "Content-Type: application/json" \
  -H "Authorization: Bearer <non-admin-token>" \
  -d '{"name":"Test","category":"Test","movementPattern":"Test","primaryMuscle":"Test","movementPredictability":"Controlled"}'

# Admin token — 201
curl -X POST http://localhost:5000/Exercise -H "Content-Type: application/json" \
  -H "Authorization: Bearer <admin-token>" \
  -d '{"name":"Test","category":"Test","movementPattern":"Test","primaryMuscle":"Test","movementPredictability":"Controlled"}'

# Full replace — admin token, 200
curl -X PUT http://localhost:5000/Exercise/<id> -H "Content-Type: application/json" \
  -H "Authorization: Bearer <admin-token>" \
  -d '{"name":"Updated","category":"Updated","movementPattern":"Updated","primaryMuscle":"Updated","movementPredictability":"Dynamic"}'
```

```
dotnet test
```

Still Postgres-independent and Keycloak-independent — the domain unit tests exercise
construction and mutation rules only, nothing over HTTP.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
Comment out `Program.cs`'s `OnTokenValidated` handler entirely and rebuild. Does the
build fail? Does `dotnet test` fail? Call `POST /Exercise` with a token that genuinely
holds the `ADMIN` role — what actually happens, and how would you know something was
wrong without already knowing what you just removed?

**Challenge 2 — Evaluate**
Spring Security's `hasRole('ADMIN')` implicitly checks for an authority stored as
`"ROLE_ADMIN"` — the `"ROLE_"` prefix is invisible at the call site.
`[Authorize(Roles = "ADMIN")]` has no equivalent prefix convention; the string you write
is the string that's checked. Are these two approaches equivalent in what they express?
Which is more readable to someone who's never seen either framework before?

**Challenge 3 — Additive**
This realm also has a plain `USER` role — a separately-assignable role, not something
every registered account gets automatically the way `default-roles-tractus` is. Pick an
action on any controller in this repo that currently allows any authenticated caller, and
restrict it to `[Authorize(Roles = "USER,ADMIN")]` instead — then verify with curl that a
token with neither role is rejected.

**Challenge 4 — Analytical**
This branch's own `[Authorize(Roles = "Admin")]` — title case — compiled cleanly and
403'd a real admin token, caught only by testing. Would `[Authorize(Roles = "admin")]`
(all lowercase) have failed the exact same way, for the exact same reason? Explain why
"it looks like it should match" isn't good enough here.

---

## 💭 Thought pieces for the next branch

This is the last phase in this repo's current plan — there's no `phase-15` branch to
carry these into yet. They're left here the way `phase-plan.md` itself frames them: real
open questions this repo doesn't currently answer, not rhetorical ones.

1. `GetById()`'s IDOR has been visible and named since `phase-13`. Resource-based
   authorization — comparing a session's owner against the caller, via a custom
   `IAuthorizationHandler` — is the concrete mechanism ASP.NET Core offers for closing it.
   If you built it, what exactly would the "requirement" being evaluated compare, and
   where would it need to run relative to `[Authorize(Roles=...)]`?
2. Every role in this repo is a static property of a Keycloak account — you either have
   `ADMIN` or you don't, everywhere, all the time. What would need to change if a role
   could apply differently per resource (an admin of one training group, not another)?
3. `[Authorize(Roles = "ADMIN")]` is evaluated fresh on every request, against whatever
   the current token says. If an admin's role were revoked in Keycloak right now, would a
   token already issued to them stop working immediately, only once it expires, or never
   until something else forces a refresh?

---

*Previous branch: `phase-13_security_user-chain`*
*Next branch: none — this is the last phase in the current plan.*
