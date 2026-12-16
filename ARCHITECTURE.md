# TaskMind architecture

## Runtime shape

`TaskMind.Aspires.AppHost` starts the API and WPF application. The API owns HTTP endpoints,
authentication, dependency injection, and the PostgreSQL connection. The WPF application consumes
the API through its service clients; it does not share the API's database context.

## Project responsibilities

| Project | Responsibility |
| --- | --- |
| `TaskMind.DomainLayer` | Accounts, organizations, courses, workflow entities, invariants, and domain events. |
| `TaskMind.ApplicationLayer` | MediatR requests/handlers, authorization rules, and the `IApplicationDbContext` contract. |
| `TaskMind.InfrastructorLayer` | EF Core `ApplicationDbContext`, PostgreSQL mappings/migrations, security and email adapters, and database seed initializers. |
| `TaskMind.APIs` | ASP.NET Core endpoints, authentication pipeline, composition root, and API startup. |
| `TaskMind.Apps` | WPF user interface and HTTP API clients. |
| `TaskMind.Aspires` | Aspire app host and shared service defaults. |
| `TaskMind.Testing` | Application, API-contract, infrastructure, and desktop view-model tests. |

## Current dependency characteristics

The intended direction is API/UI -> Application -> Domain, with Infrastructure implementing
application-facing persistence and service contracts. This is a pragmatic layered architecture,
not strict Clean Architecture: `IApplicationDbContext` exposes EF Core `DbSet`/tracking types,
Application references EF Core and the Npgsql provider, and Domain uses EF Core attributes and
MediatR domain-event types. These are existing coupling points; changing them requires a separate,
incremental extraction rather than moving files or projects in a feature patch.

## Database lifecycle and seed data

- Migrations are owned by `TaskMind.InfrastructorLayer`. API startup does not apply migrations;
  provision the database and apply migrations before starting the API.
- `AdminSeed` is optional configuration and runs whenever it is supplied. Provide its password
  through a secret store or environment-specific secret configuration.
- Demo data runs only in the Development environment. It creates the initial demo organizations
  and linked accounts. Each organization member (AdminCompany, AdminSchool, Staff, Student, Teacher)
  shares the email and password of its linked User, matching registration, invitation acceptance,
  and multi-role login. Teacher demo data includes a course containing the demo student so the
  teacher nomination flow has an eligible candidate.
- Demo passwords are generated once and written to ignored credential files under the API content
  root. The teacher account has its own credential file because it is a separate User/Teacher identity.
- Existing Development databases from the old seed format are detected and rejected with a message
  to back up and recreate the database; the initializer does not silently preserve mismatched demo
  credentials or destructively rewrite existing accounts.
- Do not enable demo seeding in shared or production environments.
