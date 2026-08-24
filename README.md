# Tractus.NET

> **Phase 12b — CORS for the Frontend Dev Origin** | Tractus.NET · Web Dev Bootcamp

`phase-12` closed the API off from unauthenticated callers. It also, incidentally, broke
something for a specific kind of authenticated caller: a browser-based frontend running
on its own dev server origin. This branch is a narrow, one-file fix — a named CORS policy
and a middleware reorder — not a new architectural layer.

For any state-changing request (`POST`/`PUT`/`PATCH`/`DELETE`), and for any request a
browser treats as needing one, a browser sends a preflight `OPTIONS` request first,
asking the server's permission before sending the real one. If the server's middleware
pipeline doesn't answer that preflight — or doesn't attach the right headers to *every*
response the browser might see, including error responses — the browser blocks the real
request client-side and reports it to JavaScript as a CORS failure, even when the actual
problem is something else entirely. You'll find out below that "something else entirely"
is exactly what happens here.

> **A note on scope.** This fix is genuinely one policy and one line of reordering — see
> [The abstraction we earned](#-the-abstraction-we-earned)... except this branch doesn't
> have one. Nothing here is a new layer or a new pattern; it's a correction to something
> `phase-12` got only half right.

---

## 🗺️ Contents

- [Branch sequence](#-branch-sequence)
- [Solutions to previous challenges and thought pieces](#-solutions-to-previous-challenges-and-thought-pieces)
- [Why we made this decision](#-why-we-made-this-decision)
- [What we're doing in this branch](#-what-were-doing-in-this-branch)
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
| `📌 phase-12_security_jwt-bearer-cors-fix` | **current phase** — CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-12` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — reversing `UseAuthentication()`/`UseAuthorization()`

`UseAuthentication()` is what reads the `Authorization` header, validates the token, and
populates `HttpContext.User` with a `ClaimsPrincipal`. `UseAuthorization()` is what reads
that `ClaimsPrincipal` and decides, per endpoint, whether it's allowed through. If the
order were reversed, `UseAuthorization()` would run against whatever `HttpContext.User`
already was — an empty, unauthenticated principal, since nothing had populated it yet —
so every `[Authorize]`-protected action would reject every request, valid token or not,
because the token would never have been read in the first place.

### Challenge 2 — attribute-per-controller vs. a centralized policy

One real cost: knowing what's public in this API means scanning five different controller
files for `[AllowAnonymous]`, instead of reading one `SecurityFilterChain`-style method.
One real benefit: the policy for `ExerciseController`'s two public actions lives directly
next to those two actions, not in a separate file a reader has to cross-reference — when
you're already looking at `GetAll()`, you don't have to go anywhere else to learn it's
public.

### Thought piece — is the Keycloak startup dependency the same failure mode as the runtime one

Not quite the same, though related. The JWKS fetch happens lazily, the first time a
protected request actually needs it — not necessarily at app startup. If Keycloak is
unreachable when that first request arrives, the caller gets a failure tied to *that*
request. If Keycloak goes down later, after keys are already cached, already-cached keys
keep working for signature verification until they'd need to rotate or re-fetch — so the
two scenarios can look identical to a caller in the worst case (a request fails because
Keycloak can't be reached) but differ in exactly when that first shows up, and how long
the app can keep running unaffected before it does.

---

## 💡 Why we made this decision

**Middleware order is the whole fix — genuinely nothing else changes.** `UseCors()` now
runs before `UseAuthentication()`/`UseAuthorization()` in `Program.cs`, replacing nothing,
adding nothing else. Compare this to Spring's version of the identical fix: Spring wires
CORS into the `SecurityFilterChain` builder itself via a `.cors()` call, because Spring's
security policy is one object built in one place. ASP.NET Core has no equivalent single
object — CORS, authentication, and authorization are three separate middleware
registrations, so the "fix" is just their relative order in `Program.cs`. Different
mechanism, identical root cause: something has to run early enough to add CORS headers
before anything else in the pipeline can short-circuit the response without them.

**The lesson here isn't "add CORS," it's "middleware order is part of your app's
behavior, not just plumbing you register and forget."** See
[What this phase revealed](#-what-this-phase-revealed) for what actually broke when the
order was wrong, tested directly rather than assumed from how the equivalent Spring bug
behaves — the two frameworks fail in genuinely different ways here, not just different
syntax for the same failure.

```mermaid
flowchart LR
    Req(["Browser request\n(Origin: localhost:5173)"]) --> Cors["UseCors(\"frontend\")"]
    Cors -->|"attaches Access-Control-Allow-Origin\nto every response from here on"| Auth["UseAuthentication()"]
    Auth --> AuthZ["UseAuthorization()"]
    AuthZ -->|"200 / 401, always carrying\nthe CORS header now"| Client(["Browser"])
```

---

## 🎯 What we're doing in this branch

- **`Tractus/Program.cs`** — `builder.Services.AddCors(...)` registers a named policy,
  `"frontend"`, scoped to `http://localhost:5173` — the same origin Keycloak's
  `tractus-app` client already lists as a valid redirect URI.
  `app.UseCors("frontend")` is placed immediately after `app.UseHttpsRedirection()` and
  before `app.UseAuthentication()`/`app.UseAuthorization()`.
- No other file changes. No new controller, no new DTO, no new service — this branch is
  exactly as narrow as its own preamble says.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** CORS as a browser-enforced policy, not a server-side security boundary —
  the server only declares what it permits; the browser is what actually blocks a
  disallowed response from reaching JavaScript. A non-browser caller (`curl`, a mobile
  app, another server) is never stopped by CORS at all — see Challenge 4 below.

### Apply
- **Configure** a named CORS policy scoped to exactly one origin, rather than reaching
  for `AllowAnyOrigin()` out of convenience.
- **Place** `UseCors()` correctly relative to `UseAuthentication()`/`UseAuthorization()`
  in the middleware pipeline, and explain concretely what breaks if the order is wrong —
  see [What this phase revealed](#-what-this-phase-revealed) for what "concretely" means
  here.

### Analyze
- **Identify** why an `[EnableCors]` attribute on `SessionController` alone would not have
  fixed the bug this branch fixes — the failure happens in
  `AuthorizationMiddleware`, a pipeline stage that runs *before* any MVC action (and
  therefore before any action-level attribute) ever executes.
- **Compare** the actual, curl-verified failure mode in this branch against the
  preflight-rejection story `phase-plan.md`'s own problem statement borrows from the Java
  branch — they are not the same bug, even though the fix is identical either way.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **CORS** | A browser-enforced policy — the server declares which origins may read its responses via headers; the browser is what actually withholds a disallowed response from JavaScript, not the server. |
| **Preflight request** | An `OPTIONS` request a browser sends ahead of certain real requests, asking permission before sending them. |
| **Named CORS policy** | A reusable, named set of CORS rules (allowed origins/headers/methods) registered once and applied to specific middleware or endpoints by name. |
| **Middleware pipeline order** | The sequence `app.Use...()` calls run in, in `Program.cs` — each request passes through them in that exact order, and a short-circuit partway through (like an auth rejection) never reaches whatever comes after it. |

---

## 🔍 What to notice in the code

**[`Tractus/Program.cs`](Tractus/Program.cs)**
Two additions, both small: the `AddCors(...)` call registering the `"frontend"` policy,
and `app.UseCors("frontend")` placed right before `app.UseAuthentication()`. The comment
directly above the `UseCors()` call documents the exact failure mode this order prevents
— written from a real curl comparison of both orderings, not from the phase-plan's own
problem statement, which describes a different failure than the one that actually
reproduces here. See [What this phase revealed](#-what-this-phase-revealed).

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** This branch's own problem statement is ported from the Java repo:
> *"if CORS isn't registered before authorization, a browser's preflight request gets
> rejected by auth before CORS headers are attached, and even a request carrying a valid
> JWT gets blocked."* Testing that literally — moving `UseCors()` after
> `UseAuthentication()`/`UseAuthorization()`, rebuilding, and sending a real preflight
> `OPTIONS` request at a protected route with no token — **it succeeded anyway.** `204`,
> correct `Access-Control-Allow-*` headers, origin restriction respected, broken order
> and all.
>
> The reason: no controller action in this API maps the `OPTIONS` verb explicitly, so
> ASP.NET Core's routing never resolves a real endpoint for a preflight request.
> `AuthorizationMiddleware` explicitly skips itself whenever no endpoint has been matched
> — so the preflight sails through it untouched regardless of pipeline position, and
> `CorsMiddleware`'s own built-in preflight handling takes over correctly from there.
>
> **The real bug is narrower, and shows up on ordinary requests, not preflights.** An
> actual (non-preflight) `GET /Session` with no token, sent with `Origin:
> http://localhost:5173`, gets a `401` from `AuthorizationMiddleware` — which
> short-circuits the pipeline right there. With `UseCors()` positioned after
> authorization, that `401` never reaches it, so the response carries no
> `Access-Control-Allow-Origin` header at all. A browser sees a response missing that
> header and reports it to JavaScript as an opaque CORS failure — hiding an entirely
> ordinary, entirely readable `401` from whoever's actually debugging the frontend.
> Re-running the identical request against the corrected order: same `401`, now correctly
> carrying the header, and readable as what it actually is.
>
> The fix `phase-plan.md` specifies is exactly right either way — `UseCors()` has to run
> early. What's worth knowing is that the *reason* it has to, in ASP.NET Core with this
> repo's routing, is different from the Spring-mirrored story the branch inherited.

---

## ▶️ Running this branch

Requires the same running Postgres and Keycloak instances as `phase-12`. No new
migrations.

```
dotnet build
dotnet run --project Tractus
```

```bash
# Preflight — succeeds either way, for the reason explained above
curl -i -X OPTIONS http://localhost:5000/Session \
  -H "Origin: http://localhost:5173" \
  -H "Access-Control-Request-Method: POST"

# The bug this branch actually fixes — an unauthenticated request from the frontend
# origin now gets a readable 401 WITH the CORS header, instead of one silently missing it
curl -i http://localhost:5000/Session -H "Origin: http://localhost:5173"
# Access-Control-Allow-Origin: http://localhost:5173 should be present in the response

# A disallowed origin never gets the header, by design
curl -i http://localhost:5000/Exercise -H "Origin: http://evil.example.com"
```

```
dotnet test
```

Still Postgres-independent and Keycloak-independent — the domain unit tests exercise
construction and mutation rules only, nothing over HTTP.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
Given what you now know about the *actual* bug — a `401` losing its CORS header, not a
preflight getting rejected — explain concretely why adding `[EnableCors("frontend")]`
directly on `SessionController` would not have fixed it, even applied to every action.

**Challenge 2 — Analytical**
This branch's policy permits exactly one origin. What would you need to change to
support a second frontend (say, a staging deployment on a different origin), and what's
the concrete security tradeoff of reaching for `AllowAnyOrigin()` instead of listing
origins explicitly?

**Challenge 3 — Additive**
The `"frontend"` policy currently calls `AllowAnyHeader()` and `AllowAnyMethod()`.
Restrict it to exactly what this API uses — `Content-Type` and `Authorization` as
headers, `GET`/`POST`/`PATCH`/`DELETE` as methods — and verify with curl that a preflight
requesting a disallowed method (`PUT`, which this API never uses) no longer gets
`Access-Control-Allow-Methods` back for it.

**Challenge 4 — Evaluate**
CORS is enforced by the browser, not the server. What does that mean for a non-browser
caller — a mobile app, or a plain `curl` script — hitting this same API directly? Does
misconfiguring or entirely removing this branch's CORS policy protect the API against
that kind of caller at all?

---

## 💭 Thought pieces for the next branch

1. `GET /Session` returns every session to every authenticated caller, regardless of who
   they are. What's missing?
2. This repo currently treats "has a valid token" as equivalent to "is allowed to see
   this data." Are those actually the same thing?
3. `phase-12`'s `GET /token-claims` endpoint already shows a token carries a
   `preferred_username` and a `sub` claim. What would it take to use one of those to
   actually filter a database query, instead of just displaying it back?

---

*Previous branch: `phase-12_security_jwt-bearer`*
*Next branch: `phase-13_security_user-chain`*
