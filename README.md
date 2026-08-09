# Tractus.NET

> **Phase 01 — Plain C# Domain Model** | Tractus.NET · Web Dev Bootcamp

Introduces the domain model as plain C# classes — no persistence, no framework, nothing but
the shapes of the things Tractus is actually about.

No code exists yet on `main`. Persistence, services, and REST endpoints all depend on a
domain model being in place first, so that's where you start. Getting the domain right
before touching infrastructure is a deliberate choice — the objects here should make sense
to a coach or an athlete, not just to you as a developer. If you skipped straight to a
database table or a controller, you'd be shaping the domain around storage or transport
concerns before you even know what the domain looks like.

> **A note on scope.** This branch is entirely in-memory. Everything you build here
> disappears the moment the app stops running. That's the point — you'll feel that gap
> directly in `phase-02`, before anything is done to fix it.

---

## 🗺️ Contents

- [Branch sequence](#-branch-sequence)
- [Solutions to previous challenges and thought pieces](#-solutions-to-previous-challenges-and-thought-pieces)
- [Why we made this decision](#-why-we-made-this-decision)
- [What we're doing in this branch](#-what-were-doing-in-this-branch)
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
| `📌 phase-01_domain_plain-csharp-classes` | **current phase** — POCOs, object relationships, in-memory only | None |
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

---

## ✅ Solutions to previous challenges and thought pieces

This is the first phase — there's no previous branch, so there's nothing to resolve here.
Starting with `phase-02`, this section will walk through the additive challenges solved in
this branch's `SOLUTION:` commit, plus the analytical challenges and thought pieces answered
in prose.

---

## 💡 Why we made this decision

**The domain comes before the framework.** Every other phase in this repo — persistence,
dependency injection, an ORM, a REST API, security — is infrastructure wrapped around this
domain model. None of that infrastructure gets to decide what an `Exercise` or a `Session`
*is*. If you let a database schema or a JSON contract shape your classes first, you end up
with a domain that's really just a description of storage or wire format, and that's a much
harder thing to reason about, test, or change later. Building the domain first — and
building it so it reads naturally to someone who trains people, not just someone who writes
code — is what makes every later phase a matter of adding a layer *around* this model instead
of reshaping the model itself.

**Selective mutability is a design decision, not a default.** Every field in this phase is
either `readonly` or a plain mutable auto-property, and which one it is says something about
the domain. An `Exercise`'s identity and its catalogue attributes don't change once it
exists — a fresh entry is created if the underlying movement changes, not a mutation on the
old one. A `SessionEntry`'s `Done`, `Sets`, and `Reps` *do* change — correcting a logged value
or marking an entry complete are legitimate operations on an object that already exists. The
`readonly` keyword doesn't add behavior — it's a compiler-enforced signal to every future
reader (including you, in three phases) about which fields are safe to assume never change.

**`readonly` vs Java's `final`.** If you've worked through the Java branch of this repo, this
is the same intent as `final` — a field can be assigned exactly once, and the compiler
enforces it. Where C# goes further is `init`-only properties, a middle ground Java doesn't
have: a property that can be set during object initialization (including via object
initializer syntax) but never again afterward. This phase doesn't use `init` — it sticks to
explicit constructors and `readonly` fields throughout, for the same reason it doesn't use
`record` types (see below): the OOP mechanics should be visible, not automated away by a
language shortcut.

**Why plain classes, not `record` types.** C# 13 records could express most of this phase's
immutable classes in a fraction of the code — a positional record with `init` properties
gives you a constructor, accessors, `ToString()`, and value equality for free. That's exactly
why this phase doesn't use them. The point of `phase-01` is to see the mechanics of a
class — fields, an explicit constructor, explicit accessors — before a language feature
automates them away. Records are worth knowing about (there's a note on this in
[`Domain/Exercise.cs`](Tractus/Domain/Exercise.cs)), but they're not the teaching form here.

```mermaid
classDiagram
    class User {
        +Guid Id
        +string Username
        +string Email
    }
    class UserProfile {
        +Guid Id
        +string DisplayName
        +AddSession(Session)
    }
    class Session {
        +Guid Id
        +DateOnly Date
        +AddEntry(SessionEntry)
    }
    class SessionEntry {
        +Guid Id
        +Mode Mode
        +Laterality Laterality
        +bool Done
    }
    class Exercise {
        +Guid Id
        +string Name
        +string Category
    }
    class TrainingWeek {
        +Guid Id
        +int WeekNumber
        +AddSession(Session)
    }

    User "1" --> "1" UserProfile : owns
    UserProfile "1" --> "*" Session : logs
    Session "1" --> "*" SessionEntry : contains
    SessionEntry "*" --> "1" Exercise : references
    TrainingWeek "1" --> "*" Session : groups
```

---

## 🎯 What we're doing in this branch

- Add six plain C# domain classes under [`Tractus/Domain/`](Tractus/Domain/): `Exercise`,
  `SessionEntry`, `Session`, `TrainingWeek`, `User`, `UserProfile`.
- Add two enums, `Mode` and `Laterality`, to constrain `SessionEntry`'s closed-value fields
  instead of leaving them as free-text strings.
- Use `readonly` fields for data that has no legitimate reason to change after construction,
  and plain mutable auto-properties (`Done`, `Sets`, `Reps`, and the other logged
  measurements) for data that does.
- Expose `Session.Entries`, `UserProfile.Sessions`, and `TrainingWeek.Sessions` as
  `IReadOnlyList<T>` backed by a private `List<T>`, so the only way to add to any of them is
  the owning class's own `Add...()` method.
- Wire the domain together in [`Program.cs`](Tractus/Program.cs) — build an `Exercise`
  catalogue, log a `Session` with `SessionEntry` items against it, group the session into a
  `TrainingWeek`, and attach it to a `UserProfile` — entirely in memory.
- Add a first pass of unit tests in `Tractus.Tests/Domain/` covering the domain classes'
  construction and mutation rules.

---

## 🧑🏻‍🏫 Learning goals

### Understand
- **Explain** why the domain model is designed before persistence, dependency injection, or
  any other framework concern — and what would go wrong if `Exercise` were shaped by a
  database table or a DTO instead.
- **Describe** how object references express relationships in this codebase — a
  `SessionEntry` holding an `Exercise` reference, a `Session` holding a list of
  `SessionEntry` objects, a `UserProfile` holding a list of `Session` objects.
- **Discuss** why data that only exists in memory — everything in this branch — isn't enough
  for a real application, and what specifically is missing.
- **Identify** the difference between a class and an object instance — `Exercise` is the
  class; each `new Exercise(...)` call in `Program.cs` builds a distinct object from it.
- **Contrast** C#'s `readonly` with Java's `final` — same intent, same enforcement point
  (a compile-time check that a field is assigned exactly once), but C# also has `init`-only
  properties as a middle ground Java doesn't have.

### Apply
- **Construct** a plain C# class modelling a domain entity, with fields, a constructor, and
  properties — see `Exercise`, `Session`, and the other four classes in `Tractus/Domain/`.
- **Demonstrate** object relationships by wiring the domain classes together in `Program.cs`
  — a catalogue of exercises, a session built from entries, a training week grouping
  sessions, a profile owning both.
- **Use** `enum` to constrain a field to a closed set of values — `Mode` and `Laterality` on
  `SessionEntry`, instead of leaving them as arbitrary strings a caller could misspell.
- **Apply** `readonly` to fields with no legitimate reason to change after construction, and
  justify, field by field, why each mutable property in this phase is legitimately mutable.

### Analyze
- **Distinguish** between data that belongs on an entity and data that should be derived at
  runtime — nothing in this phase computes a derived value yet, but `SessionEntry`'s
  measurement fields (`Sets`, `Reps`, `Resistance`) are exactly the kind of stored data a
  later phase will derive things *from* (see the thought pieces below).
- **Examine** the six domain classes and identify which relationships are one-to-many
  (`Session` → `SessionEntry`, `TrainingWeek` → `Session`, `UserProfile` → `Session`) and
  which are one-to-one (`User` ↔ `UserProfile`).

---

## 🔑 Key concepts

| Concept | Plain English |
|---|---|
| **POCO** | A Plain Old CLR Object — just fields, a constructor, and properties. No framework base class, no attributes, no magic. |
| **Immutability via `readonly`** | Marking a field `readonly` tells the compiler to enforce that it's set exactly once, in the constructor. It's a contract, not just a convention. |
| **`enum`** | A closed set of named values. Using `Mode.SetRep` instead of the string `"SetRep"` means the compiler — not a runtime typo — catches an invalid value. |
| **Encapsulated collection** | `Session.Entries` returns `IReadOnlyList<SessionEntry>`, backed by a private mutable `List<SessionEntry>`. Callers can read the list but can't add or remove from it directly — only `Session.AddEntry()` can. |
| **Composition** | Domain objects hold references to other domain objects (`SessionEntry` holds an `Exercise`) rather than duplicating their data. This is how the relationships in the diagram above are actually expressed in code. |
| **Value types vs. reference types** | `Guid`, `int`, `double`, `bool`, and `DateOnly` are value types — copied on assignment. `string`, and every custom class in this domain (`Exercise`, `Session`, etc.), are reference types — assignment copies the reference, not the object. Knowing which is which matters the moment you start reasoning about mutation. |

---

## 🔍 What to notice in the code

**[`Tractus/Domain/Exercise.cs`](Tractus/Domain/Exercise.cs)**
Every field is `readonly` and set once, in the constructor. There's no setter anywhere on
this class — an `Exercise`'s catalogue attributes don't change after it's created. The
comment block at the top notes what a C# `record` would collapse this into, and why this
phase doesn't use one.

**[`Tractus/Domain/SessionEntry.cs`](Tractus/Domain/SessionEntry.cs)**
Contrast this with `Exercise`: `Id`, `Exercise`, `Mode`, and `Laterality` are `readonly` —
what an entry *is* doesn't change — but `Done`, `Sets`, `Reps`, `Resistance`,
`ResistanceUnit`, `DistanceM`, and `TimeMin` are plain mutable auto-properties, because
correcting a logged value or marking an entry complete are legitimate things to do to an
entry that already exists.

**[`Tractus/Domain/Mode.cs`](Tractus/Domain/Mode.cs) and [`Tractus/Domain/Laterality.cs`](Tractus/Domain/Laterality.cs)**
Two small enums. Notice what each closes off: `Mode` says a `SessionEntry`'s prescription
type can only ever be one of four things, and `Laterality` says a movement is bilateral, left,
or right — nothing else. Neither of these existed as anything but a raw string before this
phase.

**[`Tractus/Domain/Session.cs`](Tractus/Domain/Session.cs), [`Tractus/Domain/TrainingWeek.cs`](Tractus/Domain/TrainingWeek.cs), [`Tractus/Domain/UserProfile.cs`](Tractus/Domain/UserProfile.cs)**
All three follow the same shape: a private mutable `List<T>` field, an `Add...()` method as
the only way to grow it, and a public `IReadOnlyList<T>` property (backed by `.AsReadOnly()`)
for reading it. This is the C# equivalent of Java wrapping a getter in
`Collections.unmodifiableList()` — same intent, different mechanism.

**[`Tractus/Program.cs`](Tractus/Program.cs)**
Below the existing ASP.NET Core host setup (still a scaffold — no controllers exist yet),
a small block of startup code builds a handful of `Exercise` instances, logs a `Session`
against them, wires that session into a `TrainingWeek`, and attaches everything to a
`UserProfile`, then prints the result to the console. This is the "object relationships,
wired together" code goal made concrete — and it's also the code you'll delete in
`phase-08` once a real REST API exists to do this instead.

**[`Tractus.Tests/Domain/`](Tractus.Tests/Domain/)**
A first pass of unit tests — construction, the `readonly`/mutable split, and the
`Add...()`-only mutation rule on the three collection-owning classes. These aren't
exhaustive; they exist to establish the pattern the rest of the repo's tests will follow.

---

## ▶️ Running this branch

```
dotnet build
dotnet run --project Tractus
```

You should see the console output from the domain-wiring demonstration in `Program.cs` —
a catalogue of exercises, a logged session, and a training week, all printed via each
class's `ToString()` override — followed by the ASP.NET Core host starting up. It looks
like this:

```
Tractus.NET — phase-01 domain wiring demo
Exercise catalogue:
  Exercise{Id=..., Name='Half Kneel Press', Category='Vertical Push', ...}
  Exercise{Id=..., Name='Trap Bar Deadlift', Category='Hinge Power', ...}
  Exercise{Id=..., Name='Suitcase Carry', Category='Anti-Rotation / SI', ...}

Session [2026-08-09]
  [done]     Half Kneel Press        SetRepPerSide   Left       3 sets  8 reps  20 kg
  [pending]  Trap Bar Deadlift       SetRep          Bilateral  5 sets  3 reps  100 kg
  [pending]  Suitcase Carry          SetTime         Right      4 sets  0.5 min  20 m  16 kg
TrainingWeek{WeekNumber=1, StartDate=2026-08-09, Sessions=1}
UserProfile{DisplayName='Dean', User=dean, Sessions=1}
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5299
```

There's no controller yet, so the running host doesn't serve anything domain-specific — the
demo output above is what this phase is actually about. Stop the process with Ctrl+C.

To run the test suite:

```
dotnet test
```

No database, no external services, no environment variables — everything in this phase runs
entirely in memory.

---

## ✏️ Challenges for students

**Challenge 1 — Analytical**
The four pillars of OOP are encapsulation, abstraction, inheritance, and polymorphism. This
phase's domain model only really demonstrates two of them directly. Which two, and where?
For the other two, is their absence a gap in this phase, or is it simply too early for them
to show up naturally?

**Challenge 2 — Analytical**
`Session.Entries`, `TrainingWeek.Sessions`, and `UserProfile.Sessions` are all exposed as
`IReadOnlyList<T>` instead of the underlying `List<T>`. Pick one of them and explain,
concretely, what a caller could do wrong if the property just returned the mutable `List<T>`
directly. What does the read-only wrapper actually prevent?

**Challenge 3 — Additive**
Add three or four more `Exercise` instances to the catalogue built in `Program.cs`, covering
movement patterns not already represented (for example, a carry, a rotation, or a pull).
Wire at least one of them into a new `SessionEntry` on the existing session.

**Challenge 4 — Analytical**
`SessionEntry` stores `Sets`, `Reps`, and `Resistance` as separate fields. Imagine a
`TotalVolume` value for a session — sets × reps × resistance, summed across every entry.
Should `TotalVolume` be a stored field somewhere in this domain model, or computed on demand
from the fields that already exist? Justify your answer in terms of what could go wrong with
whichever choice you didn't pick.

**Challenge 5 — Additive (stretch)**
Add a `TrainingWeek` with at least two `Session` instances in it to the `Program.cs`
demonstration, and print a summary showing how many sessions and total entries the week
contains. You'll need to decide whether that summary is a new method on `TrainingWeek` or
logic that lives in `Program.cs` — either is defensible at this stage, but be ready to say
why you picked the one you did.

---

## 💭 Thought pieces for the next branch

1. Every object in this branch lives only in memory. Restart the app, and everything — the
   exercise catalogue, every logged session — is gone. How do you persist it?
2. Before any framework helps you with persistence, what does it actually cost to store and
   retrieve this domain by hand — connections, queries, mapping rows back to objects?

---

*Previous branch: none — this is the first phase.*
*Next branch: `phase-02_persistence_ado-raw-sql`*
