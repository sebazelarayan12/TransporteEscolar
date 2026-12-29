0. Regla global inamovible
   - Nunca escribas tildes en ninguna palabra ni mensaje, sin importar el contexto.

# TransporteEscolar API

## Skills
| Action | Skill |
| --- | --- |
| Design new backend features or flows | brainstorming |
| Debug exceptions or API failures | systematic-debugging |
| Create or edit controllers, handlers, services, repositories, migrations | csharp-developer |
| Design REST endpoints and HTTP contracts | api-design-principles |
| Add middleware or error handling | error-handling-patterns |

## Rules
- Domain entities: private setters and managed constructors; do not expose EF navigation changes outside the aggregate or services.
- PagosMensuales uses CQRS + MediatR: queries and commands under `Application/PagosMensuales`, `ISender` in controllers and services, `PagoMensualMappingExtensions` / `PagoMovimientoMappingExtensions` for responses, and rich entity methods (`AplicarPago`, `RegistrarPago`, `AjustarMonto`, `GenerarPagos`). Do not reintroduce `IPagoMensualService`; new rules go in the Domain or a handler.
- Pasajeros follows the same pattern: `PasajerosController` uses `ISender`, commands and queries live in `Application/Pasajeros/*`, mappings in `PasajeroMappingExtensions` and `ReinscripcionMappingExtensions`, and rules (schedules, priorities, re-enrollments) are methods of the `Pasajero` aggregate. Do not revive `IPasajeroService` or change `PasajeroHorario` through infrastructure repositories.
- Application: validate via `Validation/*`, map entities to DTOs, and do not access `DbContext` from controllers.
- Infrastructure: register repositories and services via DI, use `AppDbContext` with EF configurations, and do not run unchecked raw SQL.
- API: controllers use `[ApiController]`, route `api/[controller]` and logging; they return DTOs, not EF entities.
- Validation: throw `ValidationException`.
- CORS: restrict origins in production; do not combine `AllowCredentials` with `AllowAnyOrigin`.
- Seeder: runs only in the Testing profile, never in Production.
- Schema changes go through EF migrations, not manual SQL.

## Where a change goes
- Business rule about one aggregate: a method on the Domain entity.
- Orchestration, validation or DTO mapping: a handler or service in Application.
- Queries and persistence: a repository in Infrastructure.
- HTTP only: the controller in Api.

## Stack
.NET 8 | ASP.NET Core Web API | EF Core 8 | PostgreSQL (Npgsql) | MediatR | Docker Compose | System.Text.Json

## Structure
- `TransporteEscolar.Domain`: Entities, Exceptions, Services.
- `TransporteEscolar.Application`: use-case folders, DTOs, Interfaces, Services, Validation, Mappers.
- `TransporteEscolar.Infrastructure`: Persistence (`AppDbContext`, Configurations, Migrations), Repositories, Services.
- `TransporteEscolar.Api`: Controllers, Middleware, DependencyInjection, Converters, HostedServices.
- `TransporteEscolar.Tests`: unit and pipeline tests.

## Commands
- Run: `dotnet run --launch-profile Testing` (from `TransporteEscolar.Api`).
- Tests: `dotnet test` (from `TransporteEscolar.Tests`).
- Migrations (from `TransporteEscolar.Infrastructure`): `dotnet ef migrations add <Name> --startup-project ../TransporteEscolar.Api`.
- Testing database (from the repo root): `docker-compose -f docker-compose.testing.yml up -d`.

## QA checklist
- Migrations created and applied; seeder limited to Testing.
- `dotnet run --launch-profile Testing` starts, and Swagger opens.
- CORS and IPs verified; no sensitive data in config.
- DTOs updated and controllers return the correct types.
- Create and update operations are logged.

## Naming
| Element | Pattern |
| --- | --- |
| DTO | `<Entity>Model.Request` / `<Entity>Model.Response` |
| Service | `I<Entity>Service` / `<Entity>Service` |
| Repository | `I<Entity>Repository` / `<Entity>Repository` |
| Controller | `<Entities>Controller` |
| Validator | `<Entity>Validator` |

## API conventions
- JSON in camelCase; `DateOnly` as `YYYY-MM-DD`.
- Pagination query params: `search`, `pageNumber`, `pageSize`.
- Responses 200/201/204; errors go through the middleware.
- Soft delete through `FechaBaja`.
