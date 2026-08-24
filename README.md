# Tractus.NET

> **Phase 13 — Identity Chain: `sub`, Provisioning, and Owned Sessions** | Tractus.NET · Web Dev Bootcamp

`phase-12` proved a token is valid. It never asked whose token it was — every
authenticated caller saw identical data, and `GET /Session` returned the same list to
anyone holding any valid JWT. This branch closes both gaps `phase-12b`'s thought pieces
raised: a caller's Keycloak identity now resolves to a real domain `User` and
`UserProfile`, and sessions belong to someone.

Two gaps, addressed together because they're the same underlying problem. **Gap 1:**
`Session` has no owner — nothing to filter `GET /Session` on. **Gap 2:** a valid JWT
proves *a* Keycloak identity is authenticated; nothing in this codebase yet connects that
identity to a row in this database. First login has no corresponding `User` at all. You'll
build the chain that closes both: `sub` (the token's stable identity claim) → `User` →
`UserProfile` → `Session[]`.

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
| `📌 phase-13_security_user-chain` | **current phase** — `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-12b` are solved in the first `SOLUTION:` commit on this
branch's git history — though this branch is also honest that it landed second, not
first, this time. See `review-flags.md`'s phase-13 process note for exactly what
happened and why.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — why `[EnableCors]` on `SessionController` wouldn't have fixed the real bug

`[EnableCors]` only takes effect once an MVC action actually executes — it's part of the
action-execution pipeline, evaluated after routing has already selected a controller and
action. The real bug happened earlier: `AuthorizationMiddleware` rejects an
unauthenticated request with a `401` *before* the request ever reaches a controller, let
alone one of its attributes. An attribute can only shape a response the action it
decorates actually produces; it has no reach into a response written by an earlier
pipeline stage that short-circuited before the action ever ran.

### Challenge 2 — supporting a second frontend origin, and the `AllowAnyOrigin()` tradeoff

Add the second origin explicitly: `policy.WithOrigins("http://localhost:5173",
"https://staging.example.com")` — a named policy can list as many explicit origins as
needed. `AllowAnyOrigin()` would work too, but it means *any* website could make a
browser send this API a cross-origin request carrying whatever credentials that browser
already holds for it — the explicit allow-list exists specifically to prevent an
unrelated, potentially malicious site from riding a logged-in user's own browser session.

### Challenge 4 — does misconfiguring CORS protect the API from a non-browser caller

No. CORS is enforced entirely by the browser reading the response headers a server sends
back — `curl`, a mobile app, or another server calling this API directly never performs
that check at all, because nothing about the HTTP request or response *makes* them check
it. Removing this branch's CORS policy entirely wouldn't open any door that wasn't
already open to a non-browser caller; it would only affect which *browser-based*
JavaScript is allowed to read the response.

### Thought piece — what was missing from `GET /sessions`

Exactly what this branch builds: an ownership chain from the token to the data. Without
it, "every authenticated caller" and "the caller who created this session" were
indistinguishable — any valid JWT was as good as any other for reading the full session
list. `SessionService.FindAllForUserAsync()` is the fix: the query is now scoped to the
caller's own `UserProfile`, resolved from their token, not accepted as a parameter.

### Thought piece — is "has a valid token" the same as "is allowed to see this data"

No — and this branch's own `GetById()` action is the concrete, still-open proof. `GET
/Session/{id}` accepts any valid token from any user and returns any session by id, with
no ownership check at all. That's authentication (a valid token) without authorization
(permission for *this* data) — an IDOR, left deliberately unfixed here. `phase-14` is
where that gap actually closes.

### Thought piece — using `sub`/`preferred_username` to filter a query

Exactly what this branch does. `ClaimsPrincipalExtensions.GetSub()` reads `sub` off the
token; `IUserRepository.FindBySubAsync()` resolves it to a domain `User`;
`IUserProfileRepository.GetByUserIdAsync()` resolves that `User` to their `UserProfile`;
`ISessionRepository.FindByUserProfileIdAsync()` filters the actual database query by that
profile's id. Four small, composed steps — none of them magic, each one a repository
method that already existed or a two-line addition to one that did.

---

## 💡 Why we made this decision

**`sub`, not `Username` or `Email`, is the identity anchor — because it's the only one of
the three that can't change out from under you.** A user can update their email or
`preferred_username` in Keycloak's own admin console at any time; `sub` never changes for
as long as that Keycloak account exists. Resolving identity by anything else means a
routine profile edit in Keycloak could silently orphan a user from their own training
history in this database. `User.Sub` gets a real, unique database index for exactly this
reason — it's the one column in this identity chain that's allowed to be the single
source of truth.

**`Sub` belongs on `User`, not `UserProfile` — the split `phase-10` made for an
unrelated reason turns out to be exactly the right shape for this one too.** `User` was
always the identity anchor; `UserProfile` was always app-specific training context. A
second identity provider, or a second profile type, would only ever need to duplicate the
`Sub` mapping if it lived on `UserProfile` instead — keeping it on `User` means the
identity chain has exactly one anchor point, not one per profile type that might ever
exist.

**The owner is resolved from the token, server-side, on every write — never accepted as
a client-supplied field.** `SessionRequest` has no `userProfileId` field, and
`SessionService.CreateForUserAsync()` doesn't take one either — it takes a `sub`,
extracted from `HttpContext.User` in the controller, and resolves the owning profile
itself. There is no field anywhere in this chain a client could tamper with to create a
session under someone else's profile; the possibility doesn't exist in the API's shape,
not just in its validation.

```mermaid
flowchart LR
    JWT["JWT (sub claim)"] -->|"ClaimsPrincipalExtensions.GetSub()"| Sub["string sub"]
    Sub -->|"IUserRepository.FindBySubAsync()"| User["User"]
    User -->|"IUserProfileRepository.GetByUserIdAsync()"| Profile["UserProfile"]
    Profile -->|"ISessionRepository.FindByUserProfileIdAsync()"| Sessions["Session[]\n(owner-scoped)"]
```

---

## 🎯 What we're doing in this branch

- **`Tractus/Domain/User.cs`** — gains `Sub` (nullable `string`), set once at
  provisioning and never changed. `TractusDbContext` adds a real unique index on it —
  the first identity-related column in this repo to get one.
- **`Migrations/AddUserSub`** — the migration for the column and its index, applied
  against the real Postgres database, same as every migration since `phase-09`.
  `Tractus/Domain/SessionEntry.cs` is untouched — the Java branch's equivalent commit
  also relaxes some of its `NOT NULL` columns, an unrelated fix this port didn't inherit;
  see `review-flags.md`.
- **`Tractus/Security/ClaimsPrincipalExtensions.cs`** — new. `GetSub()` is the one place
  in this codebase that reads the literal `"sub"` claim name.
- **`IUserRepository.FindBySubAsync()`** — resolves a `sub` to a domain `User`.
- **`IUserService.FindOrProvisionAsync(ClaimsPrincipal)`** — idempotent JIT
  provisioning: first call for a given `sub` creates a `User` + linked `UserProfile`
  from the token's claims; every later call just resolves and returns them.
- **`GET /User/me`** — new endpoint, no route parameter at all. Identity comes entirely
  from the token, calls `FindOrProvisionAsync()`, returns `UserWithProfileResponse`.
- **`ISessionRepository.AddForUserProfileAsync()` / `FindByUserProfileIdAsync()`** —
  set and query the shadow `UserProfileId` FK on `Session` directly, the same
  ChangeTracker technique `TrainingWeekRepository.AssignSessionAsync()` established in
  `phase-11`.
- **`SessionController.GetAll()`/`Create()`** — now resolve the caller's `sub` and route
  through `SessionService.FindAllForUserAsync()`/`CreateForUserAsync()` instead of the
  unscoped methods. `GetById()` is untouched — deliberately; see
  [What to notice in the code](#-what-to-notice-in-the-code).

---

## 🏆 The abstraction we earned

> Every controller in this repo *except* `SessionController` and `UserController` is
> completely untouched by this branch — `ExerciseController`, `UserProfileController`,
> `TrainingWeekController`, every repository and service for those entities, every DTO,
> every mapping extension. The identity chain only had to reach the two places that
> actually needed it. `HttpContext.User` is read in exactly two controller methods; every
> other layer works with plain domain objects and a plain `string sub`, with no idea a
> `ClaimsPrincipal` exists anywhere in the request. That's the concrete payoff of keeping
> the service layer decoupled from ASP.NET Core's security types — traced all the way
> back to `SessionService`'s constructor, which still doesn't know what a JWT is.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** the difference between authentication (is the token valid?) and identity
  (whose token is it?) — `phase-12` answered the first question; this branch answers the
  second.
- **Discuss** why `Sub` belongs on `User` and not `UserProfile` — see
  [Why we made this decision](#-why-we-made-this-decision).
- **Justify** why the session owner is resolved server-side from the token and never
  accepted as a field in the request body.

### Apply
- **Extract** the `sub` claim from an authenticated `ClaimsPrincipal` via a small,
  centralized extension method, rather than reading `HttpContext.User` directly wherever
  identity is needed.
- **Implement** an idempotent provisioning endpoint — create on first access, resolve on
  every subsequent access, same response shape either way.
- **Trace and reproduce** the full ownership chain from JWT to session:
  `sub` → `User` → `UserProfile` → `Session[]`.

### Analyze
- **Examine** what changed in `SessionService` versus what didn't — the constructor
  gained two dependencies and two methods gained a `sub` parameter; every existing
  method, and the controller's overall shape, stayed exactly as it was.
- **Identify** where `GetById()` still has no ownership check, and why that's left as-is
  in this branch rather than fixed alongside everything else.

### Evaluate
- **Assess** why returning `User` with `UserProfile` nested inside from `GET /User/me`
  (rather than returning just the `UserProfile`) is the right shape, given that the
  provisioning logic itself lives at the `User` level.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **`sub` claim** | Keycloak's stable, opaque, unique identifier for a user — unlike a username or email, it never changes for the life of that Keycloak account. |
| **JIT (just-in-time) provisioning** | Creating a domain record for an identity the first time it's seen, instead of requiring a separate registration step before that identity can be used. |
| **Idempotent endpoint** | An endpoint safe to call repeatedly with the same result — `GET /User/me` provisions on the first call and simply resolves on every call after, with no duplicate rows and no visible difference in its response shape. |
| **IDOR (Insecure Direct Object Reference)** | A request that's authenticated but not authorized — a valid caller reaching data that isn't theirs, simply because they supplied a valid id. `GetById()` in this branch is a live, deliberate example. |
| **Owner-scoped query** | A query filtered to the caller's own data, using an identity resolved from their own token — never from a parameter a client could alter. |

---

## 🔍 What to notice in the code

**[`Tractus/Security/ClaimsPrincipalExtensions.cs`](Tractus/Security/ClaimsPrincipalExtensions.cs)**
The one file in this codebase that reads a claim name as a literal string. Everything
past `GetSub()`'s return value is a plain `string`, then a resolved domain object — no
other file imports `System.Security.Claims` except the two controllers that call this
method and `UserService.FindOrProvisionAsync()`, which reads `preferred_username`/`email`
directly since it's their only call site.

**[`Tractus/Services/UserService.cs`](Tractus/Services/UserService.cs)**
`FindOrProvisionAsync()` is the JIT-provisioning logic. Compare its two branches — the
"already exists" path does one read and no writes; the "first login" path does two
writes (`User`, then `UserProfile`) inside the same method, with nothing external
coordinating them.

**[`Tractus/Services/SessionService.cs`](Tractus/Services/SessionService.cs)**
`ResolveProfileAsync()` is a private helper both new public methods share — `sub` → `User`
→ `UserProfile`, throwing `ArgumentException` (not `InvalidOperationException`) when the
caller hasn't provisioned yet, because that's genuinely something the caller can fix
(call `GET /User/me`), not a "this id doesn't exist" lookup miss.

**[`Tractus/Persistence/SessionRepository.cs`](Tractus/Persistence/SessionRepository.cs)**
`AddForUserProfileAsync()` sets the shadow `"UserProfileId"` property directly through
the change tracker, before the session is ever saved — compare this to
`TrainingWeekRepository.AssignSessionAsync()` from `phase-11`, which does the same thing
to an *already-persisted* session. This is the same technique applied one step earlier in
an entity's lifecycle.

**[`Tractus/Controllers/SessionController.cs`](Tractus/Controllers/SessionController.cs)**
`GetAll()` and `Create()` both now start with `User.GetSub()`. `GetById()` is completely
unchanged from `phase-12` — read its comment for exactly why that's deliberate, not an
oversight.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** One real bug surfaced immediately on first use, not from reading
> documentation ahead of time.
>
> **ASP.NET Core silently renames several standard JWT claims by default.**
> `ClaimsPrincipalExtensions.GetSub()` threw `"Token has no sub claim"` against a real,
> valid Keycloak token — one whose raw payload, decoded directly in `phase-12`'s own
> verification work, plainly contained `"sub"`. The cause: the JWT Bearer handler's
> default inbound claim mapping
> (`JwtSecurityTokenHandler.DefaultInboundClaimTypeMap`) rewrites several claim types to
> legacy XML/SOAP-style URIs before they ever reach `ClaimsPrincipal` — `"sub"` becomes
> `"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"`, `"email"`
> becomes `".../emailaddress"`, and so on. `principal.FindFirst("sub")` was looking for a
> claim type that, by the time it reached this code, simply wasn't spelled that way
> anymore. This exact remapping was already visible — un-diagnosed — in `phase-12b`'s own
> `/token-claims` diagnostic output; at the time it looked like unremarkable noise. It
> turned out to be the seed of this phase's actual bug.
>
> **Fix:** `options.MapInboundClaims = false;`, added to `Program.cs`'s `AddJwtBearer`
> block. Every claim now keeps its literal Keycloak name — `"sub"`,
> `"preferred_username"`, `"email"` — matching both this repo's own code and the Java
> branch's identically-shaped `jwt.getClaimAsString("email")` calls. Verified with a real
> token before and after: `GET /User/me` returned `404` ("Token has no sub claim")
> before the fix, `200` with correct first-login provisioning after it.

---

## ▶️ Running this branch

Requires the same running Postgres and Keycloak instances as `phase-12`/`phase-12b`.
This branch adds one new migration:

```
dotnet build
dotnet ef database update --project Tractus
dotnet run --project Tractus
```

Get a token from Keycloak the same way as `phase-12` (see that branch's README), then:

```bash
# First call — provisions a new User + UserProfile from the token's claims
curl http://localhost:5000/User/me -H "Authorization: Bearer <access_token>"

# Second call — resolves the same User + UserProfile, no new row created
curl http://localhost:5000/User/me -H "Authorization: Bearer <access_token>"

# Owner-scoped — only sessions belonging to this caller
curl -X POST http://localhost:5000/Session -H "Content-Type: application/json" \
  -H "Authorization: Bearer <access_token>" -d '{"date":"2026-01-05"}'
curl http://localhost:5000/Session -H "Authorization: Bearer <access_token>"

# A different caller's token sees an empty list here, not the session above
```

```
dotnet test
```

Still Postgres-independent and Keycloak-independent — the domain unit tests exercise
construction and mutation rules only, nothing over HTTP.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`SessionService.ResolveProfileAsync()` throws `ArgumentException` when a caller hasn't
provisioned yet, mapped to `400` by `GlobalExceptionHandler`. Is `400` the right status
code for "you haven't called `GET /User/me` yet," or would `403`/`404` be more
defensible? Argue for your answer.

**Challenge 2 — Analytical**
`GetById()` still has no ownership check — any authenticated caller can read any session
by id. Given everything this branch already built (`GetSub()`, the profile-resolution
chain), what's the smallest change that would close this gap? You don't need to implement
it — `phase-14` does — but describe exactly what it would touch.

**Challenge 3 — Additive**
`UserController.Create()` (`POST /User`) still lets anyone register a `User` with no
`Sub` at all — a legitimate path for a user who hasn't logged in via Keycloak yet. Add a
guard in `UserService.FindOrProvisionAsync()`'s "first login" path: if `FindByUsernameAsync()`
or `FindByEmailAsync()` already finds a match for the token's `preferred_username`/`email`
(a `User` created manually, with `Sub` still `null`), decide and implement what should
happen — should the existing row have its `Sub` filled in, or should this be treated as a
conflict? Justify whichever you choose.

**Challenge 4 — Additive (stretch)**
`FindOrProvisionAsync()`'s "first login" path does two writes — `User`, then
`UserProfile` — as two separate `AddAsync()` calls, each with its own
`SaveChangesAsync()` underneath. Nothing here has taught you how to wrap both in a single
database transaction yet — that's genuinely new territory for this repo, not something
you've seen a pattern for in an earlier phase. Research EF Core's
`DbContext.Database.BeginTransactionAsync()` and use it to make both writes atomic, so a
failure between them can't leave a `User` row with no matching `UserProfile`.

---

## 💭 Thought pieces for the next branch

1. The frontend hides admin-only buttons and pages from regular users. Does hiding a
   button remove the permission to call the underlying endpoint directly?
2. `GetById()`'s IDOR has been visible and documented since this branch's own commit
   comments. What's the smallest, most direct fix — and does it look anything like what
   you sketched for Challenge 2 above?
3. Keycloak already knows about realm roles (you may have seen `realm_access` in
   `phase-12b`'s `/token-claims` output). What would it take for this API to actually
   care which role a caller has, not just whether they're authenticated at all?

---

*Previous branch: `phase-12_security_jwt-bearer-cors-fix`*
*Next branch: `phase-14_security_rbac`*
