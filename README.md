# Tractus.NET

> **Phase 12 — JWT Bearer Authentication** | Tractus.NET · Web Dev Bootcamp

The API is fully functional and completely open. This branch closes that — every
endpoint except the exercise catalogue and the API docs now requires a valid token.

Four thought pieces from `phase-11` all pointed the same direction: what is the attack
surface of an API with zero authentication, what does "stateless" buy a REST API, is
`User`/`UserProfile` already shaped for credentials, and does an unauthorized read
deserve a 403 or a 404. This branch answers the first two directly and sets up the other
two for `phase-13`. You'll configure `Microsoft.AspNetCore.Authentication.JwtBearer`
against the same Keycloak instance the Java repo uses — same realm, same identity
provider, only the resource-server side changes.

> **A note on scope.** This branch proves a token is *accepted*. It does not yet look at
> *whose* token it is — every authenticated caller sees the exact same data, with no
> per-user filtering anywhere. `phase-13` is where the token's identity starts mattering.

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
| `📌 phase-12_security_jwt-bearer` | **current phase** — JWT Bearer authentication against Keycloak | AuthN |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-11` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — the uniqueness race condition

`UserService.AddAsync()` checks for an existing username/email, then inserts — two
separate round trips, with a window between them. Two concurrent requests for the same
username can both pass the check before either insert commits, and since no `UNIQUE`
constraint exists on `User` in this database, both inserts would succeed, leaving two
rows with the same username. A database-level `UNIQUE` constraint closes this because
uniqueness gets enforced atomically at commit time by the database itself — the second
insert fails no matter what the service-level check saw a moment earlier, because the
check and the insert are no longer two separate steps a race can slip between.

### Challenge 2 — is `POST` the right verb for `AssignSession`

`PATCH` has a real case: assigning a session updates one field on an existing
`TrainingWeek`, and that's exactly what `PATCH` is for elsewhere in this repo (see
`ExerciseController.Reclassify`). Arguing back: `PATCH .../TrainingWeek/{weekId}` would
need the session id in a request body, hiding the actual thing being changed behind a
generic "patch document" instead of naming it in the URL. `POST
.../sessions/{sessionId}` was chosen instead because there's no resource yet at that URL
before the call — the same reasoning `SessionController.AddEntry`'s `POST
/Session/{id}/entries` already uses in this repo, even though that one carries a body and
this one doesn't. The body's absence doesn't change which verb fits; it just means
everything the operation needs is already in the URL.

### Challenge 4 — why `AssignSessionAsync` needs the shadow-property technique and `CreateProfile` doesn't

`Session` already exists as a tracked, persisted row when it's reassigned to a
`TrainingWeek` — and `Session` has no navigation property pointing back at
`TrainingWeek` at all, so there's no declarative, domain-level way to say "this session
now belongs to this week." The shadow foreign key has to be written directly through the
change tracker. `UserProfileService.CreateForUserAsync()` never hits this problem because
it's building a brand-new `UserProfile` from scratch, and `UserProfile` *does* have a
real `User` navigation property, set once in the constructor — assigning it there is
enough for EF Core's ordinary relationship fixup to work. The difference isn't "creating
vs. assigning" in the abstract; it's whether a real navigation property exists to express
the relationship through.

### Thought piece — attack surface of an API with zero authentication

Everything. Any caller with network access to the host can read, create, modify, or
delete any `Exercise`, `Session`, `User`, `UserProfile`, or `TrainingWeek` row — there is
no way to distinguish one caller from another, so there's also no way to scope anything
to "your own" data. This branch closes exactly this gap at the "can a request happen at
all" layer. `phase-13` closes the next layer: whose data is it.

### Thought piece — what "stateless" buys a REST API

A session-based approach needs the server to hold state — a session store mapping a
session id or cookie to who's logged in — which doesn't scale horizontally without a
shared store, and complicates load balancing. A JWT carries everything the server needs
(issuer, subject, expiry, signature) with the request itself; validating it needs no
server-side state beyond the issuer's public keys, fetched once via JWKS. Statelessness
buys horizontal scalability with no sticky sessions and no shared session-store
dependency — at the cost of harder revocation: a session can be killed instantly
server-side, but a JWT stays valid until it expires no matter what, unless a separate
revocation mechanism is added on top (this repo doesn't have one).

### Thought piece — is the `User`/`UserProfile` split already shaped for credentials

Yes, even though that wasn't the reason the split existed when it was made. `User` is
already the identity anchor and `UserProfile` is already separate, app-specific data —
`phase-13`'s `Sub` column belongs on `User`, not `UserProfile`, because `User` is already
the thing a Keycloak identity would map to one-to-one. If the split had gone the other
way — credential-shaped fields folded into `UserProfile` — adding real auth later would
have meant either duplicating identity data across profile types or refactoring first.

### Thought piece — should an unauthorized read return 403 or 404

It matters because the two leak different information. `404` hides whether the resource
exists at all — a caller learns nothing from the response. `403` confirms the resource
exists but access is denied, which for a sensitive resource can itself be a disclosure —
an attacker could enumerate valid ids by watching for `403` instead of `404`. This repo
doesn't implement per-owner scoping yet (that's `phase-13`), so there's no "someone else's
resource" case to test this against yet — the question stays open until then.

---

## 💡 Why we made this decision

**This is plumbing. `AddJwtBearer` is automating something you would not want to
hand-write.** Verifying a JWT correctly means fetching the issuer's public signing keys,
caching them, handling key rotation, checking the signature, and checking standard claims
like expiry — all security-critical code with real consequences for getting subtly
wrong. `Microsoft.AspNetCore.Authentication.JwtBearer` does all of it from an `Authority`
URL and a couple of options. Before trusting it, know what it's replacing: without it,
every protected action would need to manually parse an `Authorization` header, fetch and
cache Keycloak's JWKS, verify an RS256 signature, and check `exp`/`iss` by hand — once,
correctly, and kept in sync with Keycloak's own key rotation, forever.

**Policy lives as attributes, not a single list — a genuine trade-off, not just a
port.** Spring Security centralizes the entire public/private policy inside one
`SecurityFilterChain` bean, using `requestMatchers()` — read one method, know what's
open. ASP.NET Core's idiomatic approach is the opposite: `[Authorize]` and
`[AllowAnonymous]` scattered across individual controllers and actions, with
`app.UseAuthorization()` as the single line that activates enforcement. Both are
defensible. Spring's version is easier to audit at a glance; the ASP.NET Core version
keeps the policy next to the code it protects, at the cost of needing to scan the
codebase to know what's public. A centralized ASP.NET Core equivalent does exist
(`AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
.RequireAuthenticatedUser().Build())` combined with `[AllowAnonymous]` for the
exceptions) — but the attribute-per-action style is what most real ASP.NET Core codebases
actually do, so that's the form this branch teaches.

**Two settings exist only because this Keycloak instance is a plain-HTTP dev
container.** `RequireHttpsMetadata = false` and `ValidateAudience = false` are both
narrow, evidence-backed exceptions, not defaults left unexamined — see
[What this phase revealed](#-what-this-phase-revealed) for exactly what broke and what a
real token proved.

```mermaid
sequenceDiagram
    participant Client
    participant App as Tractus.NET
    participant KC as Keycloak (JWKS)

    Client->>App: GET /Session (Authorization: Bearer <token>)
    App->>KC: fetch JWKS (cached after first fetch)
    KC-->>App: signing keys
    App->>App: verify signature, exp, iss
    alt token valid
        App-->>Client: 200 + session data
    else token missing or invalid
        App-->>Client: 401 (WWW-Authenticate: Bearer)
    end
```

---

## 🎯 What we're doing in this branch

- **`Program.cs`** — `AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(...)` configured with `Authority` from `appsettings.Development.json`'s
  new `Keycloak:Authority` key (`http://localhost:8081/realms/tractus`).
  `app.UseAuthentication()` then `app.UseAuthorization()`, in that order, before
  `app.MapControllers()`.
- **`Controllers/AccessController.cs`** — new. A single `[Authorize] GET /token-check`
  action, a clean target for proving a token works before `phase-13` adds real identity
  extraction.
- **`SessionController`, `UserController`, `UserProfileController`,
  `TrainingWeekController`** — each gets a class-level `[Authorize]`, with no exceptions:
  every action on these four requires a token.
- **`ExerciseController`** — class-level `[Authorize]` too, but `GetAll()` and
  `GetById()` are individually marked `[AllowAnonymous]` — the exercise catalogue stays
  public read-only data, matching the Java branch's
  `requestMatchers(HttpMethod.GET, "/exercises/**").permitAll()`.
- **Swagger UI and `/v3/api-docs`** — no code change needed to keep these public. See
  [What to notice in the code](#-what-to-notice-in-the-code) for why.
- No changes anywhere to `Tractus/Domain/`, `Tractus/Persistence/`, `Tractus/Services/`,
  or any DTO/mapping file — the entire point of
  [The abstraction we earned](#-the-abstraction-we-earned) below.

---

## 🏆 The abstraction we earned

> A cross-cutting concern — every endpoint in the app now needs a valid token — added
> with zero changes to domain, repository, service, or controller *logic*. Only
> `Program.cs` config and a handful of attributes changed. No layer below the controllers
> knows it was unprotected a commit ago and now isn't; the layered architecture absorbed
> authentication without anything underneath it needing to change shape.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** why JWT validation is stateless, and why that matters for a REST API that
  might run behind a load balancer with no sticky sessions.
- **Describe** what Keycloak's JWKS endpoint is for and what `AddJwtBearer` does with it —
  fetches the realm's public signing keys once, uses them to verify every token's
  signature locally, no round trip to Keycloak per request.
- **Discuss** why this app is a resource server, not an authorization server — it never
  issues tokens or handles login; it only decides whether a token it's handed is valid.

### Apply
- **Configure** `AddJwtBearer` against a running Keycloak realm, with the `Authority`
  pulled from configuration rather than hard-coded.
- **Apply** `[Authorize]`/`[AllowAnonymous]` at the controller and action level to express
  exactly which endpoints in this API are public and which aren't.
- **Demonstrate** the full round trip — obtain a token from Keycloak, call a protected
  endpoint without one (`401`), call it again with one (`200`).

### Analyze
- **Examine** which layers changed in this branch (`Program.cs`, controller attributes)
  and which didn't (everything below the controllers) — and explain why that split is
  exactly what "a cross-cutting concern" means in practice.
- **Identify** every endpoint that stayed public after this branch (`GET /Exercise`,
  `GET /Exercise/{id}`, Swagger UI, `/v3/api-docs`) and justify each one individually —
  "public by default" isn't a single decision here, it's four separate ones.

### Evaluate
- **Assess** the startup dependency on Keycloak (JWKS fetch failing before any request
  ever arrives) against the runtime dependency (Keycloak going down while the app is
  already serving traffic) — are these the same failure mode, or does each one surface
  differently to a caller? See Challenge 4 below.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Resource server** | This app. It validates tokens; it never issues them or handles login — that's Keycloak's job entirely. |
| **JWKS** | JSON Web Key Set — the public signing keys Keycloak publishes at a well-known URL, fetched once at first use and cached, used to verify every token's signature without calling Keycloak again per request. |
| **Bearer token** | A token that grants access to whoever "bears" (holds) it — sent as `Authorization: Bearer <token>`, no further proof of identity needed once it validates. |
| **Deny-by-default via attributes** | `[Authorize]` at the class level protects every action by default; `[AllowAnonymous]` opts specific actions back out — the inverse of listing every open endpoint in one place. |
| **Audience (`aud`) claim** | Which client(s) a token is meant for. ASP.NET Core checks this by default; Spring Security's resource-server default does not — see What this phase revealed. |
| **`ClaimsPrincipal`** | The object `app.UseAuthentication()` populates `HttpContext.User` with once a token validates — everything the token says about who's calling, structured as a set of claims. This branch never reads it; `phase-13`'s claim-extraction code is the first thing in this repo that does. |

---

## 🔍 What to notice in the code

**[`Tractus/Program.cs`](Tractus/Program.cs)**
The `AddJwtBearer` block carries two options that exist only because of this specific
dev environment: `RequireHttpsMetadata = false` and `ValidateAudience = false`. Both are
explained inline with `// NOTE (phase-12):` comments, and both were found by actually
calling a protected endpoint, not by reading ahead — see
[What this phase revealed](#-what-this-phase-revealed). `app.UseAuthentication()` comes
directly before `app.UseAuthorization()`, with a comment explaining why the order isn't
optional — the first is what populates `HttpContext.User` with a `ClaimsPrincipal` built
from the token; the second is what decides whether that principal is allowed through.

**[`Tractus/Controllers/AccessController.cs`](Tractus/Controllers/AccessController.cs)**
No `[Route("[controller]")]` here, unlike every other controller in this repo — the
route is a bare `[HttpGet("token-check")]`, matching the Java branch's `/token-check`
exactly. This is a deliberate one-off for a teaching endpoint, not a second URL casing
convention.

**[`Tractus/Controllers/ExerciseController.cs`](Tractus/Controllers/ExerciseController.cs)**
The one controller in this branch where a class-level `[Authorize]` and two action-level
`[AllowAnonymous]` attributes coexist. Compare `Create()`/`DeleteById()`/`Reclassify()`
(no override, protected by the class-level default) against `GetAll()`/`GetById()`
(individually opted back out).

**[`Tractus/Controllers/SessionController.cs`](Tractus/Controllers/SessionController.cs),
[`UserController.cs`](Tractus/Controllers/UserController.cs),
[`UserProfileController.cs`](Tractus/Controllers/UserProfileController.cs),
[`TrainingWeekController.cs`](Tractus/Controllers/TrainingWeekController.cs)**
Each gets exactly one line added — a class-level `[Authorize]`, no per-action overrides.
Every action on these four is protected; there's nothing more nuanced to notice here than
that, which is itself worth noticing — most of this API didn't need a design decision,
just the default.

**Swagger UI and `/v3/api-docs`**
No file changes anything about these. They're served by Swashbuckle's own middleware
(`app.UseSwagger()`/`app.UseSwaggerUI()`), not by an MVC controller action — with no
global fallback authorization policy registered (this branch deliberately didn't add
one), `[Authorize]` never reaches them at all. This is the concrete payoff of the
attribute-per-controller approach discussed in
[Why we made this decision](#-why-we-made-this-decision): the Java branch had to
explicitly `permitAll()` its Swagger routes inside `SecurityFilterChain`, because its
centralized filter chain's catch-all (`anyRequest().authenticated()`) would otherwise
have caught them too. This branch never needed the equivalent line.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** Two real things surfaced only once this branch was actually
> exercised end-to-end against a live Keycloak instance and a real token — not from
> reading the Microsoft or Keycloak docs first.
>
> **`RequireHttpsMetadata` defaults to `true`, and this Keycloak container serves plain
> HTTP.** The very first request to any `[Authorize]`-protected action failed with a
> `404` whose body read: *"The MetadataAddress or Authority must use HTTPS unless
> disabled for development by setting RequireHttpsMetadata=false."* This dev-mode
> Keycloak container runs on `localhost:8081` with no TLS in front of it, so ASP.NET
> Core's secure-by-default assumption simply doesn't match this environment. Setting it
> to `false` is a development-only decision — a real deployment would put Keycloak behind
> HTTPS and leave the default alone.
>
> **The audience mismatch CLAUDE.md warned about is real, not hypothetical.** After
> obtaining a genuine access token for a real Keycloak user and decoding its payload, the
> `aud` claim reads `"account"` — not `"tractus-app"`. `azp` (authorized party) *is*
> `"tractus-app"`, but that's a different claim, and ASP.NET Core's default
> `TokenValidationParameters` doesn't check it. With `ValidateAudience` left at its
> default (`true`), every token this client issues would fail validation before ever
> reaching a controller — not because the token is invalid, but because
> `tractus-app` has no audience mapper configured for a second, .NET-specific audience.
> `ValidateAudience = false` matches Spring Security's resource-server default, which
> doesn't check audience unless explicitly configured to — the simpler of the two options
> CLAUDE.md named, confirmed correct against a real token rather than assumed.

---

## ▶️ Running this branch

Requires the same running Postgres instance as `phase-09` onward, plus a running Keycloak
instance (realm `tractus`, client `tractus-app`) reachable at `http://localhost:8081` —
see the repo's `CLAUDE.md`/instructor setup notes for how it's provisioned. No new
migrations in this branch.

```
dotnet build
dotnet run --project Tractus
```

**Endpoints that stay public — no token needed:**
```bash
curl http://localhost:5000/Exercise
curl http://localhost:5000/swagger/index.html
```

**Everything else needs a token.** Get one from Keycloak — a password-grant request
against the realm's token endpoint, using an account that exists in the `tractus` realm
(`tractus-app` is a public client with direct access grants enabled, so no client secret
is needed):
```bash
curl -X POST http://localhost:8081/realms/tractus/protocol/openid-connect/token \
  -d "grant_type=password" -d "client_id=tractus-app" \
  -d "username=<your-realm-username>" -d "password=<your-realm-password>"
```

Then use the `access_token` from the response:
```bash
# Without a token — 401
curl -i http://localhost:5000/token-check

# With a token — 200
curl -i http://localhost:5000/token-check -H "Authorization: Bearer <access_token>"

curl http://localhost:5000/Session -H "Authorization: Bearer <access_token>"
```

```
dotnet test
```

Still Postgres-independent and Keycloak-independent — the domain unit tests exercise
construction and mutation rules only, nothing over HTTP.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`Program.cs` calls `app.UseAuthentication()` immediately before `app.UseAuthorization()`.
Trace what would happen to a request carrying a genuinely valid token if that order were
reversed. Which middleware populates `HttpContext.User`, and which one reads it?

**Challenge 2 — Analytical**
This branch spreads its public/private policy across `[Authorize]`/`[AllowAnonymous]`
attributes on five different controllers instead of one centralized list. Name one
concrete situation where that costs you something (compared to Spring's single
`SecurityFilterChain`), and one where it genuinely helps.

**Challenge 3 — Additive (stretch)**
Add a second action to `AccessController`: `GET /token-claims`, still `[Authorize]`,
returning every claim on the current request's `ClaimsPrincipal` as a flat
dictionary (`HttpContext.User.Claims`). This doesn't extract anything specific yet — it's
a preview of the exact mechanism `phase-13`'s claim-extraction code builds directly on
top of.

**Challenge 4 — Evaluate**
The JWKS fetch happens the first time it's needed, not necessarily the very moment the
app starts. Compare two failure scenarios: Keycloak is unreachable when the very first
protected request arrives, versus Keycloak going down after the app has already been
serving traffic for an hour with keys already cached. Are these the same failure mode
from a caller's point of view? What would each one actually look like in a response?

---

## 💭 Thought pieces for the next branch

1. If a frontend dev server tries to call this API, what happens on the first
   `POST`/`PUT`/`PATCH`/`DELETE` request, and why?
2. CORS success and authentication success are two independent gates a browser request
   has to clear. If a request fails, how would you tell which gate it failed at, using
   only the browser's developer console?
3. This branch makes a valid token get *accepted*. It doesn't yet make the app know
   *whose* token it is — every authenticated caller sees identical data. What's still
   missing between "the request reached the server" and "the server acted on behalf of a
   specific person"? (`phase-13` answers this directly.)

---

*Previous branch: `phase-11_api_remaining-model-endpoints`*
*Next branch: `phase-12_security_jwt-bearer-cors-fix`*
