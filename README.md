# Tractus.NET

> **Phase 15 — Repository and Controller Tests** | Tractus.NET · Web Dev Bootcamp

The repo has grown through repositories, EF Core, a generic repository base, a full REST
API, Postgres and migrations, and JWT/RBAC security — and the only automated tests
anywhere are the 11 domain-class tests from `phase-01`. Every layer added since has been
verified by hand (`dotnet run` + `curl`) during authoring, not by anything that runs
later and catches a regression. This branch backfills sample coverage for three
categories in one place: repository tests, unit-style controller tests, and one
integration test — demonstrating the pattern per layer, not chasing exhaustive coverage.

> **A note on scope.** Two or three sample tests per category, not full CRUD/endpoint
> coverage across every controller and repository in this repo. You're meant to see the
> pattern once per layer and be able to extend it yourself — not inherit a saturated test
> suite.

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
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin | None — a narrow fix |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning | Identity |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` | AuthZ |
| `📌 phase-15_testing_repository-and-controller-tests` | **current phase** — Repository, controller, and authorization tests | Testing discipline |

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-14` are solved in the first `SOLUTION:` commit on this
branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — what actually happens if `OnTokenValidated` is removed

Tried it directly: commented out the handler's body, rebuilt, ran the entire test suite —
`dotnet build` succeeds, and every single test still passes, all 17 of them, this
branch's own new ones included. Nothing fails visibly at all in this repo's automated
tests, even though every real `[Authorize(Roles = "ADMIN")]` check would now silently
403 every genuinely admin caller against a live Keycloak token — exactly the "hard to
notice" cost `phase-14`'s own "Abstraction we earned" section warned about, and a real
gap this phase's own test suite still doesn't close. See
[Thought pieces for the next branch](#-thought-pieces-for-the-next-branch).

### Challenge 2 — `hasRole('ADMIN')`'s implicit prefix vs. `Roles = "ADMIN"`'s direct match

Not equivalent in how much they leave implicit. Spring's `hasRole('ADMIN')` silently
checks for an authority actually stored as `"ROLE_ADMIN"` — the string you write is not
the string being compared, a translation step you have to already know about to predict
the behavior correctly. `[Authorize(Roles = "ADMIN")]` has no hidden step: the string
written is the string checked. For someone new to either framework, ASP.NET Core's
version is more readable precisely because it has one fewer thing to already know.

### Thought piece — does hiding a button remove the permission to call the endpoint

Answered fully in `phase-14`'s own README — no, and this branch's tests make it concrete
rather than just argued: `ExerciseAuthorizationTests` proves the real backend check exists
independent of anything a frontend does or doesn't render.

### Thought piece — `GetById()`'s IDOR and its smallest fix

Still open, still `phase-14`'s own answer — this branch adds test *discipline*, not new
authorization logic. See [Thought pieces for the next branch](#-thought-pieces-for-the-next-branch).

### Thought piece — making this API care about realm roles

Answered fully in `phase-14`. This branch's `TestAuthHandler` is worth noting alongside
it: it deliberately issues a fake identity with *no* role claim at all, precisely to
exercise the real `[Authorize(Roles=...)]` check `phase-14` built, without needing a real
Keycloak round trip to do it.

---

## 💡 Why we made this decision

**Different layers need structurally different kinds of tests — this branch shows all
three, not just one.** A repository test needs a real (if throwaway) database, because
the thing being tested is genuinely about SQL and EF Core's change tracker — a fake
in-memory collection standing in for a `DbSet<T>` couldn't have caught the phase-07 bug
this branch's `AddEntryAsync` test pins down, because that bug was entirely about how a
*real* database's constraints and EF Core's *real* Added/Modified tracking interact. A
controller test needs the opposite: no database, no HTTP pipeline, just the controller's
own binding-and-mapping logic in isolation, fast and deterministic. An integration test
needs the *whole* pipeline, because the one thing it's proving — that `[Authorize(Roles=...)]`
actually runs — doesn't exist anywhere except inside that pipeline.

**A controller test built on a mocked service structurally cannot verify authorization —
not "doesn't," *cannot*.** `ExerciseControllerTests` instantiates `ExerciseController`
directly; there is no `[Authorize]` evaluation anywhere in that call path, because
nothing in it ever asks ASP.NET Core's authorization middleware anything. Deleting every
`[Authorize]` attribute from `ExerciseController` entirely would not fail a single one of
those tests. `ExerciseAuthorizationTests` exists specifically to close that gap — proven,
not just argued, in [What this phase revealed](#-what-this-phase-revealed).

**Fast, isolated tests and slower, realistic ones are not competing choices — a healthy
suite has both, doing different jobs.** The 11 domain tests and this branch's 3 controller
tests run in milliseconds with zero I/O; the 2 repository tests spin up a real SQLite
database per test; the 1 integration test boots the *entire* ASP.NET Core pipeline. All
17 ran in under a second combined in this repo — "slower" here is relative, not
prohibitive, but the distinction in what each layer can and can't prove is real regardless
of how fast any of them happen to run.

```mermaid
flowchart TD
    A["Domain tests (phase-01)\nno I/O, pure objects"] --> B["Repository tests (phase-15)\nreal SQLite in-memory, real EF Core"]
    B --> C["Controller tests (phase-15)\nMoq, no pipeline, no DB"]
    C --> D["Integration test (phase-15)\nWebApplicationFactory, real pipeline,\nfake auth identity"]
    D -.->|"only this layer can prove\n[Authorize(Roles=...)] actually runs"| E["Real app + real Keycloak\n(verified by hand, phases 12-14)"]
```

---

## 🎯 What we're doing in this branch

- **`Tractus.Tests/Persistence/SessionRepositoryTests.cs`** — two tests against a fresh
  SQLite in-memory `TractusDbContext` per test class instance. One pins down
  `SessionRepository.AddEntryAsync()`'s `phase-07` bug fix directly — verified to
  actually fail against the pre-fix implementation, not just assumed to pass. The other
  pins down `GetAllAsync()`'s eager-loading override from `phase-05`/`phase-07`.
- **`Tractus.Tests/Controllers/ExerciseControllerTests.cs`** — three unit-style tests,
  `ExerciseController` instantiated directly with a `Mock<IExerciseService>`. No HTTP
  pipeline, no DI container — the direct .NET analog of the Java branch's
  `MockMvcBuilders.standaloneSetup()` + Mockito pattern.
- **`Tractus.Tests/Integration/ExerciseAuthorizationTests.cs`** — exactly one test,
  `WebApplicationFactory<Program>`, verifying `POST /Exercise` returns a real `403` for
  an authenticated caller with no `ADMIN` role. `TestAuthHandler.cs` supplies the fake
  identity — no real Keycloak token needed for this suite to run.
- **`Tractus/Program.cs`** — two small additions purely in service of testability: a
  `public partial class Program { }` marker (so `WebApplicationFactory<Program>` can
  reference it from a separate test assembly), and an `if (!app.Environment.
  IsEnvironment("Testing"))` guard around the migration step (so the integration test's
  throwaway SQLite database never needs Npgsql-generated migrations run against it).

---

## 🧑🏻‍🏫 Learning goals

### Apply
- **Construct** repository tests against an isolated EF Core context — one fresh SQLite
  in-memory database per test, never shared state between tests.
- **Construct** unit-style controller tests using Moq to mock service dependencies,
  instantiating the controller directly with no HTTP pipeline.
- **Construct** one integration test using `WebApplicationFactory<Program>` to verify
  authorization middleware behavior against a real HTTP request through the real pipeline.

### Analyze
- **Demonstrate**, concretely — not just argue — a test that a mocked-service controller
  test cannot express but the integration test can. See
  `ExerciseControllerTests.CreateAsync_NeverChecksAuthorization()` and
  `ExerciseAuthorizationTests.PostExercise_AsAuthenticatedNonAdmin_Returns403()` side by
  side.

### Understand
- **Explain** why a controller test built on a mocked service cannot verify that
  `[Authorize]` actually rejects an unauthorized caller — the mock is never in the
  request pipeline the attribute runs in.
- **Discuss** the trade-off between fast, isolated unit tests and slower, more realistic
  integration tests — and why a healthy suite has both, not one or the other.
- **Contrast** testing against EF Core's InMemory provider vs. a real SQLite in-memory
  database for repository tests — the same reasoning `phase-plan.md`'s open question #3
  already settled for the app itself, applied here to the test suite specifically.

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **SQLite in-memory per test** | A fresh, throwaway, genuinely relational database created for each test, opened and closed with it — real foreign keys and constraints, unlike a fake in-memory collection standing in for a `DbSet<T>`. |
| **`Mock<T>` (Moq)** | A fake implementation of an interface, built at test time, that returns whatever the test configures it to — lets a controller test run without a real service, repository, or database underneath it. |
| **`WebApplicationFactory<T>`** | Boots the real ASP.NET Core app in-process for testing — real middleware pipeline, real routing, real `[Authorize]` evaluation — with hooks to swap specific pieces (here: the database and the authentication scheme) without touching `Program.cs` itself. |
| **Test authentication handler** | A fake `AuthenticationHandler` that authenticates every request as a controllable, fake identity — the direct .NET analog of Spring Security Test's `@WithMockUser`, letting an integration test exercise real authorization logic without a real token. |

---

## 🔍 What to notice in the code

**[`Tractus.Tests/Persistence/SessionRepositoryTests.cs`](Tractus.Tests/Persistence/SessionRepositoryTests.cs)**
Read `AddEntryAsync_PersistsNewEntryOnAlreadyTrackedSession()`'s comment alongside
`SessionRepository.AddEntryAsync()`'s own — this test only exists because that method's
history does.

**[`Tractus.Tests/Controllers/ExerciseControllerTests.cs`](Tractus.Tests/Controllers/ExerciseControllerTests.cs)**
`CreateAsync_NeverChecksAuthorization()` is the one test in this file written to make a
point, not just to cover a case — read its comment.

**[`Tractus.Tests/Integration/ExerciseAuthorizationTests.cs`](Tractus.Tests/Integration/ExerciseAuthorizationTests.cs)**
The `ConfigureServices` block's comment explains a genuinely non-obvious EF Core detail —
worth reading even if you never write this exact kind of test yourself, because the
underlying lesson (a DI container can end up with more registered services than you
think you asked for) generalizes well beyond this one case.

**[`Tractus.Tests/Integration/TestAuthHandler.cs`](Tractus.Tests/Integration/TestAuthHandler.cs)**
Compare this to `phase-12`'s real `AddJwtBearer` configuration in `Program.cs` — same
job (produce an authenticated `ClaimsPrincipal`), radically different amount of
machinery, because this one never has to actually verify anything.

---

## 🔗 What this phase revealed

> **LEARNING MOMENT:** Two real things, both caught by actually running these tests
> against real failure modes, not by writing them and assuming they'd catch what they
> claimed to.
>
> **Swapping `TractusDbContext`'s provider for the integration test needed three
> descriptor removals, not the one or two most examples of this pattern show.** The
> first attempt removed `DbContextOptions<TractusDbContext>`, then registered a fresh
> `AddDbContext(...UseSqlite...)` — and the host failed at startup every time with *"Services
> for database providers 'Npgsql...', 'Microsoft.EntityFrameworkCore.Sqlite' have been
> registered in the service provider."* Printing the actual surviving service
> descriptors (rather than guessing again) found the real cause:
> `IDbContextOptionsConfiguration<TractusDbContext>` — an EF Core 8+ mechanism that
> stores each `AddDbContext` call's configuration action as its own DI service, so
> multiple calls can compose. `Program.cs`'s original `UseNpgsql(...)` action survived as
> one of those, and EF Core applied *both* configuration actions to the same options
> builder. Fixed by also removing that descriptor type.
>
> **This phase's own new tests would not have caught `OnTokenValidated`'s removal —
> proven, not assumed.** Challenge 1 above wasn't answered from reading the code; it was
> answered by actually commenting the handler out and running every test in this repo.
> All 17 passed. `ExerciseControllerTests` never touches middleware at all, and
> `ExerciseAuthorizationTests` uses `TestAuthHandler` — which builds its fake identity's
> claims directly, never through `OnTokenValidated`'s `realm_access` parsing logic at
> all. Neither test path exercises the thing that would actually break. This is a real,
> honest gap this branch's own test suite still has, not a hypothetical one — see
> [Thought pieces for the next branch](#-thought-pieces-for-the-next-branch).

---

## ▶️ Running this branch

```
dotnet build
dotnet test
```

No running Postgres or Keycloak instance needed for any test in this repo — the domain
tests never touch either, the new repository tests use a throwaway SQLite in-memory
database, the controller tests use Moq, and the integration test swaps both the database
and the authentication scheme before the test host ever starts. All 17 tests should pass
in well under a second combined.

To run just this branch's new tests:
```
dotnet test --filter "FullyQualifiedName~SessionRepositoryTests"
dotnet test --filter "FullyQualifiedName~ExerciseControllerTests"
dotnet test --filter "FullyQualifiedName~ExerciseAuthorizationTests"
```

The app itself runs exactly as it has since `phase-14` — real Postgres, real Keycloak,
unaffected by anything in this branch:
```
dotnet run --project Tractus
```

---

## ✏️ Challenges for students

**Challenge 1 — Additive**
Add a repository test for `ExerciseRepository.FindByCategoryAsync()` — same SQLite
in-memory pattern as `SessionRepositoryTests`, seeding two or three exercises with
different categories and asserting only the matching ones come back.

**Challenge 2 — Additive**
Add a controller test for `SessionController.GetById()` covering both the found and
not-found cases — same `Mock<ISessionService>` pattern as `ExerciseControllerTests`.

**Challenge 3 — Analytical**
This branch's own "What this phase revealed" shows that none of these 17 tests would
catch `OnTokenValidated`'s claims-transformation logic breaking. Design (in words, not
code) a test that *would* catch it, without requiring a real Keycloak instance to run.
What would it need to construct, and where would it need to intercept the pipeline?

**Challenge 4 — Evaluate**
`ExerciseAuthorizationTests` only tests the `403` (non-admin) case. What would a second
test proving the `201` (admin) case actually need — beyond just adding a role claim to
`TestAuthHandler` — to stay honest about testing the *real* `[Authorize(Roles=...)]`
check, rather than a version of `TestAuthHandler` quietly rigged to always succeed?

---

## 💭 Thought pieces for the next branch

There's no `phase-16` in this repo's current plan — same position `phase-14` was in
before this branch got added to fill a real gap. These are left the same way:
genuine open questions, not rhetorical ones.

1. This branch's own "What this phase revealed" names a real gap: nothing in this test
   suite exercises `OnTokenValidated`'s actual claims-parsing logic. If you built
   Challenge 3's test, would it belong in `Tractus.Tests/Integration/` alongside
   `ExerciseAuthorizationTests`, or somewhere new — and does the answer change how much
   it would need to mock versus how much it could construct directly?
2. `GetById()`'s IDOR (open since `phase-13`, still open through `phase-14`) has no test
   proving it's still open, the way `phase-07`'s bug now has a test proving it's fixed.
   Is a test that documents a *known, accepted* gap worth writing, or does that only make
   sense once the gap is actually closed?
3. This branch tested one controller (`ExerciseController`) and one repository
   (`SessionRepository`) as samples. If this repo's whole test suite were extended to
   match — every controller, every repository — would the *pattern* stay this simple, or
   would some controller/repository in this codebase need something these three sample
   tests don't already show?

---

*Previous branch: `phase-14_security_rbac`*
*Next branch: none — this is the last phase in the current plan.*
