# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Platform for managing school transportation: account holders (titulares/families), passengers (students), annual re-enrollments, monthly payments, and internal alerts. Backend .NET 8 exposes REST APIs; frontend React 19 consumes everything via TanStack Query.

## Commands

### Backend (from `TransporteEscolar/TransporteEscolar.Api/`)
```bash
dotnet run --launch-profile Testing       # Run with test DB seeder
dotnet run --launch-profile Development   # Run in development mode
dotnet build                              # Build only
```

### Migrations (from `TransporteEscolar/TransporteEscolar.Infrastructure/`)
```bash
dotnet ef migrations add <Name> --startup-project ../TransporteEscolar.Api
dotnet ef database update --startup-project ../TransporteEscolar.Api
```

### Frontend (from `TransporteFront/`)
```bash
npm run dev      # Vite dev server on port 5174
npm run build    # tsc -b && vite build
npm run lint     # ESLint

# Required after every UI change:
npx -y react-doctor@latest . --verbose --diff
```

### Database
```bash
docker-compose -f docker-compose.testing.yml up -d   # Testing DB
docker-compose up -d                                   # Local development DB (port 5432)
```

## Deployment

> **IMPORTANTE:** Siempre tener en cuenta esta infraestructura al hablar de deploy, variables de entorno, CORS, URLs o cualquier configuracion relacionada con produccion.

| Componente | Plataforma | Notas |
|---|---|---|
| Frontend | **Cloudflare Pages** | Deploy automatico desde `main` (y `development` para el entorno de pruebas). Build: `npm run build`, directorio: `TransporteFront/dist` |
| Backend | **Dokploy** | Apps `api-dev` (rama `development`) y `api-prod` (rama `main`). Un push no siempre dispara el deploy: verificar en Dokploy y, si hace falta, forzarlo |
| Base de datos | **Dokploy** (PostgreSQL) | Cadena de conexion via variable `ConnectionStrings__Default` |

- Variables de entorno del backend (VAPID, WhatsApp, CORS, DB) se configuran en **Dokploy**, no en archivos commiteados. Dokploy no aplica una variable nueva hasta redeployar.
- `VITE_API_BASE_URL` en el frontend se configura como variable de entorno en **Cloudflare Pages** (no en `.env` commiteado).
- CORS debe incluir el dominio de Cloudflare Pages en `AllowedOrigins` via variable de entorno en Dokploy.
- Nunca commitear `.env` con valores de produccion — Dokploy y Cloudflare Pages inyectan las variables directamente.
- **NUNCA hardcodear variables** (URLs, claves, tokens, connection strings, puertos) en el codigo fuente. Toda configuracion va via variables de entorno. El usuario las agrega manualmente en Dokploy (backend) o Cloudflare Pages (frontend).
- Si se necesita una nueva variable, indicar el nombre exacto y donde agregarla — nunca agregarla directamente al codigo.

## Pruebas contra datos reales vs. desarrollo

> **REGLA DE SEGURIDAD:** en **development** (api-dev) se pueden hacer pruebas que escriban datos (crear, editar, quitar, desactivar) sin pedir permiso: esos datos no son los reales. **Producción (api-prod) NUNCA se toca** para probar: solo lecturas si el usuario lo pide expresamente.

Antes de CUALQUIER request que escriba datos (POST/PUT/PATCH/DELETE), verificar **explícitamente** que el destino es development:

1. El host debe ser exactamente el de api-dev: `https://transporte-escolar-eye-api-dev-1ihse2-c8fe0d-169-58-25-147.sslip.io` (o `localhost`). Comparar el host carácter por carácter; el de api-prod (`...api-prod-ju2rwl...`) está prohibido para escrituras.
2. Confirmar con un GET previo al mismo host (ej. `/api/health` o el listado) y dejar dicho en la respuesta "host verificado: dev" antes de escribir.
3. Si hay la mínima duda de a qué entorno apunta una URL, variable, `.env` o app de Dokploy (hay 3 apps llamadas "api-prod" en Dokploy; la de Transporte es `Zn7jtXwMc7zu8s9hNEoQO`, api-dev es `IaKvxLM9Gvkkg6tyXa2H7`): **no escribir** y preguntar.
4. Nunca copiar a producción datos ni comandos usados en una prueba de dev sin que el usuario lo pida.
5. Tras probar en dev, informar qué datos se modificaron (ids) para poder restaurarlos.

## Delegación de tareas a subagentes

Reparto de modelos acordado con el dueño:

| Rol | Modelo |
|---|---|
| **Subagentes (implementan)** | **`haiku`**, por defecto, ya está configurado. Pasar siempre `model: "haiku"` de forma explícita al lanzarlos |
| **Agente principal (dirige, planifica, revisa)** | **`sonnet`**, el modelo oficial |
| **Advisor** (herramienta `advisor`) | **`opus`**: consultarlo antes de comprometerse con un enfoque en tareas de riesgo (seguridad, migraciones, datos reales) y antes de dar algo por terminado |

- Delegar a `haiku` las piezas grandes e independientes (por ejemplo, backend y frontend de una misma feature con el contrato ya definido), incluso de implementación, con planes muy precisos (código y casos de prueba explícitos). Lo que se resuelve en pocas llamadas (unas lecturas, unos edits, una búsqueda) lo hace el agente principal: cada subagente vuelve a leer el contexto y después hay que revisar su informe. Escalar un subagente a `sonnet` solo si `haiku` queda BLOQUEADO, falla la revisión dos veces o la tarea exige diseño real; decirlo al dueño.
- El agente principal revisa personalmente cada resultado delegado (diff + corrida de tests) antes de darlo por bueno. Lo que toca seguridad o migraciones se revisa línea por línea.
- Nunca omitir el parámetro `model` al delegar: un subagente sin modelo explícito hereda el más caro de la sesión.

## Architecture

### Backend — Clean Architecture + CQRS

```
TransporteEscolar.Api/           ← Controllers, Middleware, DI registration
TransporteEscolar.Application/   ← CQRS Handlers, Services, DTOs, Validators, Interfaces
TransporteEscolar.Domain/        ← Entities (with business logic methods), Enums, Exceptions
TransporteEscolar.Infrastructure/ ← EF Core, Repositories, External services (WhatsApp, WebPush)
```

- Controllers call MediatR `ISender` for command/query dispatch.
- Command/Query handlers in `Application/PagosMensuales/`, `Application/Pasajeros/`, `Application/Diciembre/`, `Application/Recorridos/` and `Application/Bot/` follow CQRS; services (`Application/Services/`) handle the rest.
- Domain entities contain business logic methods: `EstaPagado()`, `EstaVencido()`, `SaldoPendiente()`, `AplicarPago()`.
- All services registered via `ServiceCollectionExtensions.cs`; new services must be registered there.
- `GlobalExceptionHandlerMiddleware` maps domain exceptions to HTTP codes: `NotFoundException→404`, `ValidationException→400`, `BusinessRuleException→400`.
- Auto-migrations run on startup via `context.Database.Migrate()` — never run migrations manually in prod.
- Config loaded from `.env` via `DotEnvLoader`; see `.env.example` for required variables.

### Frontend — Feature-Based (Screaming Architecture)

```
src/
  api/          ← Axios client with interceptors and error normalization
  app/          ← Dashboard, MainLayout, routing entry
  config/       ← env.ts (VITE_API_BASE_URL)
  shared/       ← Reusable UI components, hooks, types, utils
  titulares/    ← Account holders module
  pasajeros/    ← Students module
  pagos/        ← Monthly payments module
  reinscripciones/ ← Re-enrollment module (includes the December tab)
  recorridos/   ← Routes and km module
  horarios/     ← Schedules module
  gastos/       ← Expenses module
  auth/         ← Login and route guards
  notificaciones/  ← Push notification service
```

Feature modules contain what they need of: `pages/`, `components/`, `hooks/`, `services/` (API layer in `*.api.ts`, TanStack Query hooks and keys in `*.queries.ts`), `helpers/`, `schemas/` (Zod), and `types/`.

### API Integration Pattern

```typescript
// 1. Service layer (e.g., reinscripciones/services/diciembre.api.ts)
export const diciembreApi = { getList: (anio) => apiClient.get<Response>('/diciembre', { anio }) };

// 2. Query layer (e.g., reinscripciones/services/diciembre.queries.ts)
export const useDiciembreList = (anio) => useQuery({ queryKey: diciembreKeys.list(anio), queryFn: () => diciembreApi.getList(anio) });

// 3. Component consumes hook directly
const { data, isPending } = useDiciembreList(anio);
```

Call `invalidateQueries` with the domain key after mutations.

## Critical Conventions

### Frontend
- **No `useMemo`/`useCallback`** unless there is a demonstrated performance need.
- **Never use `var()` CSS variables inside `className`** — use Tailwind utilities only.
- **Run `react-doctor`** (`npx -y react-doctor@latest . --verbose --diff`) after every UI change.
- **Outside `src/titulares/`**, always display account holders using `getTitularApellidoDisplay` (surname only).
- **Numeric values** (non-percentage) must use shared helpers from `shared/utils/number.helpers.ts` and `currency.helpers.ts` — truncate toward zero. Percentages keep their own format.
- **Form inputs** use React Hook Form + Zod (`zodResolver`). Numeric inputs use `z.coerce.number()`, except fields rendered with `PriceInput` through a `Controller`, which already deliver a number: those use `z.number()`.
- Fetch server data via TanStack Query; do not store API caches in `useState`.
- Handle loading/error/empty states for every list and detail page.
- Register new routes inside `App.tsx` under `<MainLayout>` and update navigation items.
- Call the backend via `apiClient`; do not hardcode absolute URLs.
- Reuse code via `shared/` only when 2+ domains need it; otherwise keep logic local.

### Backend
- New services must be wired in `ServiceCollectionExtensions.cs`.
- Push notifications use `WebPushService` with VAPID config; message formatting uses `FormatearMensajeConPeriodoActual` helper.
- Migrations target `TransporteEscolar.Infrastructure` with `TransporteEscolar.Api` as startup project.
- Do not reintroduce `IPagoMensualService` or `IPasajeroService`: both modules use CQRS/MediatR. New business rules go in Domain entities or new handlers.
- Do not return EF entities from controllers; map to DTOs using the `MapearAResponse` / `*MappingExtensions` pattern.
- Do not access `DbContext` from controllers, only from repositories.
- Domain entities use **private setters and managed constructors**; EF navigation must not be modified outside the aggregate/services.
- Throw `ValidationException` from validators and `NotFoundException` for missing resources.
- Seeder (`TestDataSeeder`) runs **only in Testing profile**, never in Production.
- CORS: do not combine `AllowCredentials` with `AllowAnyOrigin` in production.

## Backend Naming Conventions

| Element | Pattern | Example |
|---|---|---|
| DTO | `<Entity>Model.Request` / `<Entity>Model.Response` | `PagoMensualModel.Response` |
| Service interface/class | `I<Entity>Service` / `<Entity>Service` | `IReinscripcionService` |
| Repository | `I<Entity>Repository` / `<Entity>Repository` | `IPagoMensualRepository` |
| Controller | `<Entities>Controller` | `PagosMensualesController` |
| Validator | `<Entity>Validator` | `PagoMensualValidator` |
| Mapping extensions | `<Entity>MappingExtensions` | `PagoMensualMappingExtensions` |
| CQRS Command | `<Action><Entity>Command` | `RegistrarPagoCommand` |
| CQRS Query | `Get<Entity>Query` | `GetPagosMensualesQuery` |

## Frontend Naming Conventions

| Element | Pattern | Example |
|---|---|---|
| Page | `<Domain><Name>Page` | `PagosListPage` |
| Hook | `use<Domain><Action>` | `usePagosPaginados` |
| Query keys | `<domain>Keys.<scope>` | `titularesKeys.paginados` |
| API service | `<domain>Api.method` in `services/<domain>.api.ts` | `pagosApi.getPaginados` |
| Component | PascalCase in `components/` | `PaymentCard` |
| Types | `<Domain>Response` or `<Domain>Model` | `PagoMensualModel` |
| Helpers | `<domain>.helpers.ts` | `number.helpers.ts` |

## Frontend Decision Trees

**Where to place a component:**
- Used in only one domain → `src/<domain>/components/`
- Used by 2+ domains → `src/shared/ui/`
- Layout-wide → `src/app/`

**Where to place new stateful logic:**
- Needs data fetch/caching → `services/*.queries.ts` (TanStack Query)
- Pure UI helper reused by 2+ components → `shared/hooks/`
- One-off for a single page → next to that page/component

**Adding a new page:**
1. Create file in `src/<domain>/pages/`
2. Wire data via `services/*.queries.ts`
3. Compose UI from `shared/ui/` + domain components
4. Register route in `App.tsx` + update `MainLayout` navigation if needed

## QA Checklist

### Before committing backend changes
- [ ] Migrations created and applied (`dotnet ef database update`)
- [ ] Seeder limited to Testing profile
- [ ] `dotnet run --launch-profile Testing` boots without errors
- [ ] Swagger accessible at `http://localhost:5074/swagger`
- [ ] DTOs updated and controllers return correct types
- [ ] No sensitive data in config or commits

### Before committing frontend changes
- [ ] `npm run lint` passes cleanly
- [ ] `react-doctor` passes (`npx -y react-doctor@latest . --verbose --diff`)
- [ ] Loading/error/empty states implemented for every list/detail
- [ ] TanStack Query caches invalidated after mutations
- [ ] DTO types updated to match backend changes
- [ ] Layout tested on desktop and mobile
- [ ] `VITE_API_BASE_URL` via `.env`; no secrets committed

## Session Commands

**"guarda todo"** → update `recarga.md` in project root with: current date, what changed, files modified, key decisions, pending next steps. This file is gitignored and used to restore context in future sessions.
