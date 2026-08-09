# Tractus.NET — Product Requirement Document

## What this is

Tractus is a personal training tracking and programming API. The name comes from the
anatomical term for a defined pathway or tract — fitting for a tool that maps training
routes toward better movement.

Tractus.NET is the ASP.NET Core / EF Core implementation of the same product taught by the
Java/Spring Boot Tractus repo. Same domain, same use cases, same scope — only the language
and framework change. If you've seen the Java repo, nothing here will surprise you at the
product level; everything that differs is a framework or ecosystem choice, not a product one.

## Domain

| Entity | What it represents |
|---|---|
| **Exercise** | A single movement in the catalogue — name, category, movement pattern, primary muscle. |
| **SessionEntry** | A single planned or completed exercise within a session — sets, reps, resistance, distance, time, and a `done` flag. Serves as both plan and log. |
| **Session** | A container for `SessionEntry` objects on a given date. |
| **TrainingWeek** | A grouping of sessions into a programmed week. |
| **User** | Identity only — who you are (username, email). |
| **UserProfile** | Training context — how you train. One-to-one with `User`. Owns the sessions a person has logged. |

## Use cases

- Build and maintain a catalogue of exercises.
- Plan a training session by adding entries (exercises with a prescription — sets, reps,
  resistance, or a time/distance equivalent).
- Log completion of planned entries, correcting values where the plan and the result differ.
- Group sessions into training weeks.
- Register a user and provision a training profile for them.
- Authenticate a user against Keycloak and scope session data to the caller's own profile.
- Enforce role-based access control on catalogue-altering operations (create/update/delete
  an `Exercise`), so the frontend's UI gating isn't the only thing standing between a
  non-admin caller and a write.

## Out of scope

- No networking beyond HTTP — no gRPC, no SignalR, no message queues.
- No TUI — the only interfaces are a console harness (early phases, removed once the API
  arrives) and the REST API itself.
- No mobile client.
- No frontend — this repo is the API only. (The Java repo eventually grows a React
  frontend in a later phase not mirrored here; Tractus.NET's phase sequence stops at
  backend RBAC.)

## Tech stack

| Layer | Choice |
|---|---|
| Language | C# 13 / .NET 9 |
| Framework | ASP.NET Core 9, MVC controllers (not Minimal APIs) |
| Raw data access (early phases) | ADO.NET (`DbConnection`/`DbCommand`/`DbDataReader`) |
| Persistence (from phase-05) | EF Core |
| Database | SQLite in-memory (dev, phases 2–8) → Postgres 16 via Npgsql (phase-09 onward) |
| Migrations | EF Core Migrations, scaffolded from the model and reviewed before applying |
| Mapping | Mapster |
| Validation | `System.ComponentModel.DataAnnotations` + ASP.NET Core automatic model validation |
| Documentation | Swashbuckle.AspNetCore (OpenAPI 3 + Swagger UI) |
| Identity provider | Keycloak |
| Auth middleware | `Microsoft.AspNetCore.Authentication.JwtBearer` |
| Testing | xUnit + Moq, plus `WebApplicationFactory<Program>` for one full-pipeline test |

## Build philosophy

Abstractions are earned, not handed out. Every phase introduces exactly one new capability
and shows the pain it solves before the next phase automates it away. See the root
`README.md` for the full branch sequence.

> "This is plumbing. The framework is automating tedious repetition.
> Make sure you know what it is doing before you let it."
