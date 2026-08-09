# Tractus.NET

> **Phase 04 — Built-in DI and Service Registration** | Tractus.NET · Web Dev Bootcamp

Replaces the hand-wired composition root with one line per service — the container builds
the object graph now, not `Program.cs`.

`phase-03`'s `Program.cs` constructed `AdoExerciseRepository` and `AdoSessionRepository` by
hand and passed them into `DomainWiringDemo`'s constructor itself. That's fine at two
repositories. It's not fine at ten — the wiring block grows by one `new` call per repository,
and it manages no lifecycle at all: nothing stops the same `DbConnection` from being handed
to five different places with five different assumptions about who owns it. This branch
hands that wiring to ASP.NET Core's built-in service container. The SQL underneath doesn't
change at all — only who calls `new` does.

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
| `📌 phase-04_persistence_di-container-registration` | **current phase** — Built-in DI container, `AddScoped`, constructor injection | DI container |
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

---

## ✅ Solutions to previous challenges and thought pieces

### How challenges work

Additive challenges from `phase-03` are solved in the first commit of this branch — look
for the `SOLUTION:` commit at the top of this branch's git history.

```bash
git log --oneline          # find the SOLUTION commit hash
git show <hash>            # inspect the solution in isolation
```

### Challenge 1 — two repositories, two different connections to `:memory:`

They would not share any data, even with an identical connection string. Each
`":memory:"` SQLite database exists only for the lifetime of the specific connection
object that created it — the string `"Data Source=:memory:"` isn't an address pointing at
one shared database, it's an instruction to create a *new, private* one per connection.
`AdoExerciseRepository` would insert into a database `AdoSessionRepository` can't see at
all, and neither repository would even find its own table unless `RunSchema()` had been
run separately against *each* connection. This is exactly why `phase-03`'s `Program.cs`
opens exactly one connection and passes the same object into both repositories'
constructors.

### Challenge 2 — what a fake `IExerciseRepository` would need to do

It would need to implement `GetAll()`, `Insert()`, `UpdateCategory()`, and `DeleteById()`
without touching a real database at all — `GetAll()` could return a hand-built
`List<Exercise>` held in memory, and `Insert`/`UpdateCategory`/`DeleteById` could simply
record that they were called (or mutate that in-memory list) so a test can assert on what
`DomainWiringDemo` did, without SQLite, a connection, or a schema anywhere in the test.
That's the entire payoff of depending on the interface: `DomainWiringDemo` has no way to
tell the difference between the real `AdoExerciseRepository` and a fake standing in for it.

### Challenge 4 — is the duplicated `AddParameter` worth fixing now

Not urgently, and not yet. Five duplicated lines between two classes is a long way from a
maintenance problem — nobody hunting for a bug is going to get lost in it. Removing it
cleanly needs somewhere shared for both `AdoExerciseRepository` and `AdoSessionRepository`
to inherit from or delegate to, and introducing that shared home for the sake of one
five-line helper would be exactly the "reaching for structure this phase hasn't earned"
mistake this repo keeps warning against. `phase-06`'s generic repository base is where a
shared home for this kind of thing actually gets earned, once there's a real base class to
put it on.

### Thought piece — ten repositories, ten `new` calls

This entire branch is the answer: the container replaces the `new Ado...Repository(...)`
calls with one `AddScoped<TInterface, TImpl>()` line per entity, and constructor
injection resolves the object graph automatically from there. See
[Why we made this decision](#-why-we-made-this-decision) below.

### Thought piece — how far manual wiring scales

Badly, and predictably — this is the general form of the previous thought piece.
Every dependency a class needs, and every dependency *that* dependency needs, has to be
constructed in the right order, by hand, in one growing block. A container doesn't just
save keystrokes here; it resolves the entire dependency graph — however deep — from a
handful of registration lines, in the correct order, automatically. That's the concrete
capability this branch adds, demonstrated by `DomainWiringDemo` itself: it depends on two
repositories, each of which depends on a shared connection, and none of that chain is
constructed by hand anywhere in `Program.cs` anymore.

---

## 💡 Why we made this decision

**This is plumbing. The container is automating tedious repetition.** Without it, every new
repository means one more `new Ado...Repository(connection)` line in `Program.cs`, and
every new class that needs a repository means updating that class's constructor call at the
one place it's constructed. `builder.Services.AddScoped<IExerciseRepository,
AdoExerciseRepository>()` replaces all of that with a single declaration: "whenever
something asks for `IExerciseRepository`, give it an `AdoExerciseRepository`, and give it a
fresh one per scope." The container reads constructor signatures and resolves the whole
graph — repository, connection, and anything that depends on the repository — without
`Program.cs` naming a single concrete type by hand.

**Choosing a lifetime is not automatic — you have to know what each one means.**
`AddScoped` creates one instance per scope (in a web request, that's one instance per
request) and reuses it for every dependency resolved within that scope. `AddSingleton`
creates exactly one instance for the whole application's lifetime. `AddTransient` creates a
new instance every single time one is requested. `IExerciseRepository` and
`ISessionRepository` are registered `AddScoped` — the idiomatic lifetime for a repository,
matching "one unit of work per request" once real HTTP requests exist from `phase-08`
onward. The shared `DbConnection` is registered `AddSingleton` instead — worth its own
callout, since it's a deliberate exception to the pattern above, not the norm:

> **A note on the `DbConnection` lifetime.** This app has exactly one SQLite `:memory:`
> connection for its entire process lifetime, because (per `phase-02`'s README) that
> database only exists for as long as the connection that created it stays open. Registering
> it `AddSingleton` is what keeps it alive. This is **not** the pattern to copy into a real
> multi-request application — sharing one mutable connection object across concurrent
> requests is a genuine concurrency bug, not a shortcut. A real app registers something that
> hands out a fresh connection per scope (or, from `phase-05` onward, lets EF Core's
> `DbContext` — itself registered scoped — manage connections for you). Treat the singleton
> connection here as a console-demo simplification specific to this phase's SQLite setup,
> not general advice.

**Explicit registration, implicit resolution — .NET's version of "no magic," not less
magic than Spring's.** If you've worked through the Java branch of this repo, Spring's
`@Repository` + `@Autowired` relies on classpath scanning: Spring finds annotated classes at
startup with no registration line anywhere. ASP.NET Core's container does the opposite —
it scans nothing by default. Every service, including `AdoExerciseRepository`, must be
named explicitly in `Program.cs`. Once registered, *resolution* is just as automatic as
Spring's: the container reads a constructor's parameter list and supplies matching
registered services without you writing a single `new`. Neither framework is "less
magic" — Spring hides the registration step, ASP.NET Core hides the resolution step. A
student coming from the Java branch will look for something like `[Repository]` on
`AdoExerciseRepository` and not find one — that's not a missing feature, it's the other
half of the same trade-off, spent differently.

**No `CommandLineRunner`-equivalent needed, and that's a genuine simplification.** Java's
`main()` predates Spring's container being ready, which is why the Java repo needs a
`CommandLineRunner`/`TractusConsole` split — a place to run startup code *after* Spring has
finished wiring everything. ASP.NET Core's minimal hosting model doesn't have that timing
gap: `Program.cs` runs top-to-bottom, and by the time `builder.Build()` returns, the
container is fully ready. There's nothing to split.

```mermaid
flowchart TB
    subgraph Registration["Program.cs — registration"]
        R1["AddSingleton&lt;DbConnection&gt;"]
        R2["AddScoped&lt;IExerciseRepository, AdoExerciseRepository&gt;"]
        R3["AddScoped&lt;ISessionRepository, AdoSessionRepository&gt;"]
        R4["AddScoped&lt;DomainWiringDemo&gt;"]
    end
    subgraph Resolution["Container — resolution, at GetRequiredService time"]
        C["Container reads DomainWiringDemo's constructor"] --> RE["Resolves IExerciseRepository and ISessionRepository"]
        RE --> RC["Resolves DbConnection for each"]
        RC --> Built["Fully-constructed DomainWiringDemo, ready to run"]
    end
    Registration -.declares what's available.-> Resolution
```

---

## 🎯 What we're doing in this branch

- Register the shared `DbConnection` as `AddSingleton` in `Program.cs`, with the schema
  applied inside its factory — the one intentional exception to "repositories are scoped,"
  explained above.
- Register `IExerciseRepository` → `AdoExerciseRepository` and `ISessionRepository` →
  `AdoSessionRepository`, both `AddScoped`.
- Register `DomainWiringDemo` itself as `AddScoped`, so the container — not `Program.cs` —
  constructs it and resolves both of its repository dependencies automatically.
- Replace `Program.cs`'s manual `new AdoExerciseRepository(connection)` /
  `new AdoSessionRepository(connection)` / `new DomainWiringDemo(...)` calls with a single
  `app.Services.GetRequiredService<DomainWiringDemo>()` call inside a scope.
- Change nothing about the SQL, the repositories' internals, or `DomainWiringDemo`'s own
  logic — this phase is entirely about who constructs the objects, not what they do.

---

## 🏆 The abstraction we earned

> The composition root in `Program.cs` no longer grows linearly with the number of
> repositories — adding a third entity means one more `AddScoped<TInterface, TImpl>()` line,
> not a new `new` call threaded through every constructor that needs it. Object lifetime is
> managed consistently and by declaration, not by convention someone has to remember. The
> cost is the one this phase's README keeps returning to: the object graph no longer exists
> as code you can read top-to-bottom in `Program.cs` — you have to know the container's
> registrations to know what gets built, and in what order. That's a real trade, not a
> free upgrade.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Recall** what dependency injection is and name the problem it solves — a class
  receiving what it needs from the outside, instead of constructing or looking up its own
  dependencies, so it can be tested and reconfigured without being rewritten.
- **Explain** what the ASP.NET Core service container is and how it manages object
  lifetime — `AddScoped`, `AddSingleton`, and `AddTransient` are three different answers to
  "how long does this instance live, and who shares it?"
- **Contrast** explicit service registration (ASP.NET Core) with classpath
  component-scanning (Spring) — see "Why we made this decision" above for the full
  argument.

### Apply
- **Register** services with the built-in DI container using the correct lifetime —
  `AddScoped` for the two repositories, contrasted with the deliberate `AddSingleton`
  exception for the shared `DbConnection`.
- **Demonstrate** constructor injection resolved automatically by the container —
  `DomainWiringDemo`'s two-repository constructor is never called with `new` anywhere in
  this codebase anymore.

### Analyze
- **Contrast** the manual dependency injection from `phase-03` (repositories constructed
  and passed by hand) with this branch's container-resolved version — what changed, and
  what stayed exactly the same underneath.
- **Identify** which parts of the codebase the container now manages (object construction,
  lifetime) and which remain entirely the developer's concern (what each class actually
  does once constructed).

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **Service container** | The built-in object that knows how to construct registered services and inject their dependencies automatically. |
| **`AddScoped`** | Registers a service with one instance per scope (one HTTP request, once controllers exist) — shared within that scope, not across scopes. |
| **`AddSingleton`** | Registers a service with exactly one instance for the whole application's lifetime. |
| **`AddTransient`** | Registers a service that gets a brand-new instance every time one is resolved, even within the same scope. |
| **Constructor injection** | A class declares what it needs as constructor parameters; the container supplies matching registered instances automatically when it constructs that class. |

---

## 🔍 What to notice in the code

**[`Tractus/Program.cs`](Tractus/Program.cs)**
Compare this to `phase-03`'s version. The `RunSchema()` call and the two `new Ado...` calls
are gone, replaced by four `builder.Services.Add...` lines and a single
`GetRequiredService<DomainWiringDemo>()` call. Nothing here says `AdoExerciseRepository`
except the registration line itself — every other line only ever names an interface or
`DomainWiringDemo`.

**[`Tractus/DomainWiringDemo.cs`](Tractus/DomainWiringDemo.cs), [`AdoExerciseRepository.cs`](Tractus/Persistence/AdoExerciseRepository.cs), [`AdoSessionRepository.cs`](Tractus/Persistence/AdoSessionRepository.cs)**
Not one line changed inside any of these three classes. That's the entire point of this
phase — dependency injection, manual or automated, doesn't change what a class does; it only
changes who's responsible for constructing it and handing it its dependencies.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

The console output is identical to `phase-03`'s — same catalogue, same sessions, same
session-header round-trip, right down to the `TrainingWeek summary` and `COUNT(*)` lines.
Nothing about *what* runs has changed; only *how it got constructed* changed, and that
difference isn't visible in the output at all — it's only visible in `Program.cs`. If you
diff this phase's console output against `phase-03`'s and see any difference at all beyond
the randomly-generated `Guid`s, something's wrong.

```
dotnet test
```

Still no external services required.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
`DomainWiringDemo` is registered `AddScoped`. If it were registered `AddTransient` instead,
what would actually change about this specific program's behavior, given that
`Program.cs` only ever resolves it once, from one scope? Is there a lifetime here where the
difference would matter, even though this program can't show it?

**Challenge 2 — Analytical**
The `DbConnection` singleton's factory calls `RunSchema()` inside it, so the schema only
runs once, the first time the container needs to construct that singleton. If
`DbConnection` were registered `AddScoped` instead, what would happen the *second* time
something resolved it, and why?

**Challenge 3 — Additive**
Add a small `ICatalogueSummary` interface with one method, `Describe()`, returning a string
summary of the exercise catalogue's size and categories. Implement it as a class that takes
`IExerciseRepository` via constructor injection, register it `AddScoped`, resolve it
alongside `DomainWiringDemo` in `Program.cs`, and print its `Describe()` output.

**Challenge 4 — Analytical**
Every registration in `Program.cs` names an interface and an implementation —
`AddScoped<IExerciseRepository, AdoExerciseRepository>()`. What would happen if you
registered `AddScoped<AdoExerciseRepository>()` instead (the concrete type, no interface),
and `DomainWiringDemo`'s constructor still asked for `IExerciseRepository`? Would the app
even build? Would it run?

**Challenge 5 — Additive (stretch)**
`Program.cs` currently creates one `IServiceScope` and resolves `DomainWiringDemo` from it
once. Create a second scope, resolve `IExerciseRepository` from *that* scope, and call
`GetAll()` on it. Confirm in the output that it sees the same rows the first scope's
repository saw — then explain in a code comment why that's true even though the two
repository instances are different objects (scoped, not singleton).

---

## 💭 Thought pieces for the next branch

1. We still write every SQL query and every `DbDataReader` mapping by hand inside
   `AdoExerciseRepository` and `AdoSessionRepository`. What would an ORM take off our hands
   that the container we just added can't?
2. The container now manages *who constructs what, and how long they live*. It has no idea
   what a `SELECT` statement is, or that `movement_category` is a column name. What kind of
   tool would need to know about the database schema itself, the way the container knows
   about constructors?

---

*Previous branch: `phase-03_persistence_repo-pattern-ado`*
*Next branch: `phase-05_orm_efcore-entities-dbcontext`*
