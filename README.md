# Tractus.NET

A personal training tracking and programming API built with C# and ASP.NET Core.

The name comes from the anatomical term for a defined pathway or tract — fitting for a tool
that maps training routes toward better movement. This is the ASP.NET Core / EF Core mirror
of the Java/Spring Boot Tractus repo: same product, same domain, same phase-by-phase build
order — only the stack changes. See [`docs/PRD.md`](docs/PRD.md) for the full product brief.

---

## The build philosophy

Abstractions are earned, not handed out.

You'll see ADO.NET before EF Core. You'll see hand-rolled repositories before a generic
repository base. You'll see a console app before a REST controller. By the time a framework
does something for you, you'll understand what it's replacing and why it exists.

> "This is plumbing. The framework is automating tedious repetition.
> Make sure you know what it is doing before you let it."

---

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download) (`dotnet --version` should report `9.x`)
- No Visual Studio-only features are used anywhere in this repo — the `dotnet` CLI is enough,
  and everything here runs cleanly from a plain terminal (VS Code's integrated terminal, a
  standalone shell, whatever you prefer).
- From phase-09 onward: a local Postgres 16 instance.
- From phase-12 onward: a running Keycloak instance with a `tractus` realm.

Each phase's own README calls out anything additional it needs (a Postgres connection
string, a Keycloak client, an installed `dotnet-ef` global tool, and so on) — you won't need
any of that until you reach the branch that introduces it.

---

## Build and run

Clone the repo, then from the repo root:

```
dotnet build
dotnet run --project Tractus
```

To run the test suite (from `phase-01` onward, as tests are introduced):

```
dotnet test
```

`main` — this branch — is a scaffold only. It compiles and runs, but there's no domain,
no persistence, and no controllers yet. Check out `phase-01_domain_plain-csharp-classes` to
start the course from the beginning.

---

## Branch sequence

Each branch is a working checkpoint. Branch names are lesson titles. The git history is the
course outline.

| Branch | What it introduces |
|---|---|
| `📌 main` | Base ASP.NET Core shell, no domain yet |
| `phase-01_domain_plain-csharp-classes` | POCOs, object relationships, in-memory only |
| `phase-02_persistence_ado-raw-sql` | ADO.NET, `DbCommand`, `DbDataReader`, SQL by hand |
| `phase-03_persistence_repo-pattern-ado` | Repository pattern, interface + impl, manual DI |
| `phase-04_persistence_di-container-registration` | Built-in DI container, `AddScoped`, constructor injection |
| `phase-05_orm_efcore-entities-dbcontext` | EF Core entities, `DbContext`, Data Annotations + Fluent API |
| `phase-06_orm_generic-repository-base` | Generic `IRepository<T>` / `EfRepository<T>` base |
| `phase-07_architecture_service-layer-console` | Service layer, three-tier architecture |
| `phase-08_api_controllers-dtos` | MVC controllers, DTOs, Mapster, validation |
| `phase-09_api_swagger-postgres` | Swashbuckle/Swagger UI, Postgres via Npgsql, EF Core Migrations |
| `phase-10_domain_remaining-entities` | `TrainingWeek`, `User`, `UserProfile` promoted to EF Core entities |
| `phase-11_api_remaining-model-endpoints` | Full vertical slice for `User`, `UserProfile`, `TrainingWeek` |
| `phase-12_security_jwt-bearer` | JWT Bearer authentication against Keycloak |
| `phase-12_security_jwt-bearer-cors-fix` | CORS configuration for the frontend dev origin |
| `phase-13_security_user-chain` | `sub` → `User` → `UserProfile` identity chain, JIT provisioning |
| `phase-14_security_rbac` | Role-based access control, Keycloak realm roles → `[Authorize(Roles=...)]` |

---

## This branch — `main`

This is the base ASP.NET Core project with nothing domain-specific added yet. It exists as a
clean starting point before any teaching content is introduced.

**What is here:**
- ASP.NET Core Web API shell (`Tractus/`), controllers-based (not Minimal APIs)
- A companion test project (`Tractus.Tests/`) using xUnit + Moq, referencing `Tractus`
- .NET 9, `dotnet` CLI / MSBuild build tooling

**What is not here yet — and intentionally so:**
- Domain classes arrive in `phase-01`
- Database connectivity arrives in `phase-02`
- The DI container's explicit service registration arrives in `phase-04`
- REST controllers arrive in `phase-08`
