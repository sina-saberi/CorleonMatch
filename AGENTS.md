# AGENTS.md — CorleonMatch

## 1. Scope and working agreement

CorleonMatch is a self-hosted Counter-Strike: Source LAN tournament manager.
It is a modular monolith, not a microservice system. Keep the application easy
to understand, develop, run and deploy on a modest machine.

- Read this file and inspect the relevant code before making changes.
- Implement the authorized scope, including independent roadmap tasks when requested. Do not redesign unrelated screens,
  invent requirements, or add speculative infrastructure.
- Prefer the smallest maintainable solution. Do not introduce abstractions,
  dependencies, background workers or services merely for hypothetical reuse.
- Preserve existing assets, user changes, configuration and persistent data.
- Use the computer-use skill or browser/desktop UI automation only after the
  owner explicitly confirms its use for the current task. Do not infer consent
  from implementation, testing or verification requests. Without confirmation,
  use non-UI checks and report any remaining visual verification as unverified.
- Never commit, push, reset, delete persistent data or perform destructive
  migrations without explicit authorization.
- If a requirement conflicts with these rules, explain the conflict and obtain
  approval rather than silently bypassing the rules.

## 2. Technology and solution boundaries

- Backend: .NET 10, ASP.NET Core MVC API controllers, C#, Wolverine CQRS,
  EF Core and ASP.NET Core Identity.
- Frontend: React, TypeScript, Vite, React Router, Zustand, TanStack Query (React Query), Orval, Tailwind and shadcn/ui.
- Local orchestration: Aspire AppHost, PostgreSQL and MinIO.
- Production: a single Web application serving the SPA and API from the same
  origin, with configurable database and object storage. Node is build-time only.
- The Windows game Agent is a separate application. Keep its source, binaries
  and runtime dependencies outside the Web deployment. Keep shared contracts
  in the approved shared-contracts project; do not couple Web to Agent internals.
- Keep package versions centralized in Directory.Packages.props. Commit frontend
  package-lock.json when authorized to commit; use npm consistently.
- Do not replace Wolverine with MediatR or add another mediator.
- Do not add Redis, RabbitMQ, distributed messaging or microservices without an
  approved concrete requirement. Aspire does not change the monolithic design.

Project responsibilities and allowed dependencies:

| Project | Responsibility | Dependencies |
| --- | --- | --- |
| Domain | Entities, value objects, domain rules | None of the other projects |
| Application | Feature commands, queries, handlers, interfaces, use cases | Domain |
| Contracts | Public API request/response contracts when needed | No Infrastructure or Web |
| Infrastructure | EF Core, repositories, Identity, storage and integrations | Application, Domain |
| Web | Controllers, HTTP concerns, composition, SPA | Application, Infrastructure, Contracts |
| AppHost | Local resource orchestration | Web project reference for orchestration |

Do not create circular dependencies. Domain and Application must not depend
on EF Core providers, MVC controllers or Infrastructure implementations.
Keep Program.cs as a short composition root; move registration and middleware
configuration into appropriately named extension methods.

## 3. Backend feature organization and CQRS

Organize use cases by business feature rather than global Commands, Queries,
Handlers or Services directories. For example:

```text
CorleonMatch.Application/
  Tournaments/
    Commands/
      CreateTournamentCommand.cs
      CreateTournamentHandler.cs
    Queries/
      GetTournamentQuery.cs
      GetTournamentHandler.cs
    Models/
    Interfaces/           # only feature-specific abstractions that are needed
  Players/
  Authentication/
  Common/                 # genuinely shared application abstractions
```

- C# namespaces must match the project root namespace and the complete relative
  directory structure (for example, Authentication/Handlers uses
  CorleonMatch.Application.Authentication.Handlers). Update using directives
  when moving files; do not suppress namespace mismatch diagnostics.
- Prefer one command/query and its corresponding handler per clearly named file.
- Commands mutate state; queries read and return only the required data.
- Wolverine handlers own use-case orchestration, validation and authorization
  rules that must hold independently of HTTP. Domain rules belong in Domain.
- Use explicit constructor or handler-parameter injection. Do not inject
  IServiceProvider or resolve arbitrary services in application code.
- Keep Wolverine's strict service-location policy. A targeted explicit opt-in
  is permitted for framework dependencies that genuinely need scoped factory
  resolution (the existing IAuthenticationService configuration is an example).
- Keep public API contracts distinct from EF entities. Never serialize Identity
  entities, password hashes, navigation graphs or internal persistence models.
- Use async I/O and propagate CancellationToken where supported. Use UTC for
  persisted timestamps, explicit validation and consistent naming.
- Store application-owned dates and times separately: use C# DateOnly and
  TimeOnly, with distinct properties such as CreatedDate/CreatedTime and
  UpdatedDate/UpdatedTime. Do not persist combined DateTime or DateTimeOffset
  properties in application-owned entities. Capture the UTC clock once when
  deriving both parts of an instant; keep nullable date/time pairs consistent.
  Use date-only or time-only fields alone when only one is meaningful. Preserve
  framework-owned timestamp fields (such as Identity LockoutEnd) unchanged.
  Use separate ISO 8601 date and time strings in API contracts; combine only
  temporarily for calculations, timezone conversion and presentation.
- Avoid catch-all exception swallowing. Use consistent HTTP status codes and
  ProblemDetails; do not expose stack traces or credentials in API responses.

## 4. Controllers and HTTP API

- Use MVC API controllers, not a growing collection of Minimal API handlers.
- Controllers are thin transport adapters: binding, HTTP authorization, invoking
  a Wolverine command/query and translating the result to an HTTP response.
- A controller should normally have no more than five main actions. If it grows
  beyond five, review its responsibilities and split into cohesive controllers
  (for example TournamentController and TournamentParticipantsController).
  Do not split mechanically or introduce one controller per trivial action.
- Group routes by resource and responsibility, use appropriate HTTP verbs and
  consistent naming. Preserve public route compatibility unless approved.
- Keep the existing /api/auth routes and authentication semantics.
- Protect endpoints by default and explicitly mark anonymous endpoints.
- Never put data access, game orchestration or substantial business logic
  directly in controllers.

## 5. Persistence, repositories and provider portability

PostgreSQL is the current production and development database, with migrations.
Keep provider selection configuration-based; do not claim provider readiness without verification.

- Use EF Core as the persistence implementation.
- Reuse the existing generic repository abstraction (IRepository<TEntity>)
  in Application/Common/Persistence, implemented in Infrastructure/Persistence.
  Reuse it for application-owned entities rather than building a separate
  repository interface and class for each aggregate or table.
- Keep the generic repository small: common query, add, update and remove
  operations as needed. Support efficient filtering, projection and pagination
  without leaking provider-specific types or eagerly loading entire tables.
- Keep a shared scoped DbContext and a clear unit-of-work/SaveChanges boundary
  per command. Repository operations must not independently commit each change.
  Do not introduce a redundant unit-of-work implementation when EF already
  supplies the required transaction behavior.
- Complex reads may use a focused query implementation if the generic repository
  cannot express them efficiently. Do not force Identity framework internals
  through a custom generic repository.
- Do not expose DbContext or database provider objects to Web or Domain.
- Configure the provider centrally through configuration (e.g.
  Database:Provider = PostgreSql or Sqlite) and connection strings.
- Avoid PostgreSQL-only SQL, types, sequences, extensions and database functions
  in shared application logic unless explicitly justified with a portable
  alternative. Account for SQLite differences in types, concurrency and queries.
- Maintain provider-specific migration sets where required. Never run PostgreSQL
  migrations against SQLite or use EnsureCreated as a substitute for migrations.
- Test migrations and relevant queries against both supported providers before
  claiming portability. Do not assume EF Core makes provider behavior identical.
- Do not add a second database, change a production provider or migrate existing
  data without approval. Use indexes, bounded queries and no-tracking reads
  where appropriate.

## 6. Frontend feature-first organization

Keep the SPA inside src/CorleonMatch.Web/ClientApp. Prefer this structure:

```text
src/
  App.tsx
  main.tsx
  index.css                  # official Tailwind/shadcn setup ONLY
  features/
    auth/
      login-page.tsx
      login-form.tsx         # private to this page
      auth-queries.ts
    dashboard/
      dashboard-page.tsx
      dashboard-welcome.tsx  # private to this page
  components/
    ui/                      # official shadcn primitives (atoms)
    atoms/                   # custom reusable atoms, only when needed
    molecules/
    organisms/
    templates/
  constants/
    assets.ts                # named asset references, when needed
  api/generated/
  lib/
    api.ts
    utils.ts
  assets/
```

- Treat this tree as a direction, not a reason to create empty folders.
  Feature files can stay flat until complexity justifies nesting.
- Keep feature-specific pages, components, hooks, state, types and API calls
  together. Do not create large global folders of unrelated feature code.
- Pages compose feature components; extract coherent reusable parts rather
  than building giant pages or fragmenting every small JSX block.
- Shared code must have a genuine cross-feature purpose. Avoid feature-to-feature
  implementation dependencies; use an explicit public interface if necessary.
- Use strict TypeScript, explicit domain/API types and the @/ import alias.
  Avoid any, duplicate API types and unsafe casts; validate untrusted data
  when appropriate.
- Use React Router. The authenticated dashboard is /, not /dashboard.
  /login is anonymous-only, authenticated users redirect to /, and unknown
  routes show not found. Keep refresh/session restoration working.
- Use semantic HTML, accessible labels, keyboard navigation, focus states,
  responsive layouts and clear loading, empty and error states.
- Do not invent a sidebar, charts, extra pages, palette, visual identity or
  dashboard widgets without a specific request.


### Atomic Design

Centralize reusable components directly under src/components by atomic level.
Do not introduce a shared directory between components and atomic folders.
Feature-first organization remains the rule for pages and feature logic.

- Atoms: smallest reusable UI primitives. Keep official shadcn atoms in
  components/ui for CLI compatibility. Custom reusable atoms, when necessary,
  belong in components/atoms; do not duplicate shadcn primitives.
- Molecules: reusable small combinations of atoms in components/molecules.
- Organisms: reusable meaningful sections in components/organisms.
- Templates: reusable page structures and content slots in components/templates.
- Pages: route-level components in their owning features. Pages bind real data,
  permissions, queries, mutations and navigation to presentation.

A component used only by one page stays beside its page within the feature.
Do not create per-page or per-feature atoms, molecules, organisms or templates
folders for private components. A flat local components directory may be used
only when the number of private components warrants it. Promote components to
the central atomic folders when they become genuinely reusable. Do not create
empty folders or artificial wrappers.

- Compose upward: atoms -> molecules -> organisms -> templates -> pages.
  Shared components must not import pages or feature-private components.
- Keep shared presentational components independent of feature API endpoints,
  routing decisions and global state whenever practical. Pass typed props and
  callbacks; feature-level containers may own data and mutations.
- Prefer composition and supported shadcn variants over copying components.
  All levels must obey the Tailwind-only styling rule.
- Every route-level page component file must end in -page.tsx (for example
  login-page.tsx or auth-page.tsx), and its exported component name must end
  in Page. Preserve existing compliant names. App.tsx is the composition
  root, not a page.
- Use kebab-case filenames for handwritten frontend components, hooks,
  constants and feature modules. Preserve PascalCase React component names.
  Generated Orval files and standard tooling filenames are exempt.
- Extract meaningful responsibilities rather than every JSX element. Do not
  add layouts or change visuals just to enforce the pattern.

### Asset references

- Never import asset files directly into pages, components or feature logic,
  and never embed raw local asset paths in JSX, class names or feature code.
- Introduce assets through named exported constants or a static asset registry
  in src/constants/assets.ts (split by domain if it grows). Only this asset
  declaration layer should import static asset files or define public asset
  URLs. Use Vite static imports where appropriate for hashing and bundling.
- Consumers use the named constant or registry property, not the underlying
  filename or path. Do not use a class when a simple typed constant suffices.
- Preserve unused assets; do not introduce dummy usages or unused constants.
  Framework entry-point references and official generated theme/font imports
  are not feature asset references.

## 7. Client state and API access

- Zustand is the required solution for shared client-only state.
  React Query owns server-derived authentication/session state, including the
  current user. Do not duplicate it in Zustand or introduce a global Context
  store or Redux.
- Prefer feature-scoped Zustand stores and narrow selectors; avoid a single
  giant store. Keep local form inputs, component visibility and ephemeral UI
  state in React useState when they do not need to be shared.
- Derive computed state rather than keeping duplicate synchronized copies.
- Keep asynchronous API operations in the relevant feature API/query layer.
  Components should not implement raw fetch calls scattered across pages.
- Keep a centralized typed HTTP transport for common behavior, errors and
  credential handling; feature API modules own feature endpoints.
- Use relative /api paths and same-origin cookies. Obtain fresh CSRF tokens
  for unsafe requests, including login and logout, as the backend requires.
- Restore sessions from /api/auth/me; handle 401 distinctly from server or
  network failure. Clear client session state on successful logout or confirmed
  expiration, and protect routes accordingly.
- Never persist passwords, auth cookies, bearer tokens or CSRF tokens in
  Zustand persistence, localStorage or sessionStorage. The server remains the
  source of truth for identity and permissions.
- TanStack Query (@tanstack/react-query) is required for server state: remote
  queries, mutations, caching, request deduplication and invalidation.
- Use one shared QueryClient and QueryClientProvider at the application root.
  Keep query keys, query options and mutation hooks within their owning feature.
- Use stable, parameterized query keys that include filters, pagination and
  relevant resource identifiers. Invalidate affected queries after successful
  mutations; avoid indiscriminate cache invalidation.
- Zustand owns shared client-only state. React Query owns server-derived data.
  Do not duplicate query results, loading states or cache data in Zustand.
  Authentication queries and mutations belong in the auth feature; the current
  user returned by /api/auth/me belongs to React Query alone.
- Use the existing typed HTTP transport for query and mutation functions.
  Propagate AbortSignal for cancellable reads; retain cookie and CSRF behavior.
- Do not automatically retry authentication failures, authorization failures
  or other permanent client errors. Keep retries bounded for transient errors.
  Never automatically retry unsafe mutations without explicit idempotency.
- Clear or remove user-scoped query data on logout and account changes.
  Do not persist sensitive query caches to browser storage.
- Do not add another state management or server caching library without
  approval and a demonstrated need.


### Localization and date/time

- Use i18next and react-i18next for multilingual frontend UI. Keep English
  and Persian resources in src/localization, with matching typed translation
  keys. Use useTranslation for visible copy, navigation, validation messages,
  accessible labels and tooltips. Do not hardcode translated UI strings.
- Persist only the selected language as a non-sensitive client preference.
  Default to English, fall back to English, and update document lang and dir
  on language changes. Support Persian RTL and English LTR using logical
  Tailwind spacing and borders. Do not duplicate layouts by language.
- Use Moment.js for date/time formatting and manipulation, and moment-jalaali
  when Jalali calendar support is required. Centralize formatting in
  src/lib/date-time.ts; use Jalali dates in both languages and Latin digits in English,
  Jalali dates and Persian digits in Persian, with explicit locale per value.
  Do not scatter date formatting, calendar conversions or global locale
  mutations through components. Display dates/times in the user's browser
  local timezone unless an explicit event timezone is specified.
- Preserve separate ISO 8601 date/time fields and UTC instant semantics in API contracts and persistence; localize
  only at the UI boundary. Do not send localized date strings to the server
  or change timestamp semantics when switching languages. Keep internal
  identifiers, user names and user-entered content unchanged.
- Prefer the existing shared formatter and translation resources before adding
  new helpers. Do not introduce competing date or localization libraries
  without approval.


### Typography and numeric presentation

- Use locally bundled Geist Variable for English and Vazirmatn Variable for
  Persian, through Fontsource WOFF2 packages and the existing Tailwind theme
  tokens. No remote font CDN or custom CSS files. Apply the Persian font
  automatically for RTL, retain the English font for LTR, and keep fallback
  fonts for mixed-script content.
- Prefer weight 400 for normal text, 500 for navigation, 600 for card titles,
  and 700 for prominent statistics. Use Tailwind utilities and tabular-nums
  where aligned numeric columns benefit from them. Preserve the approved
  logo and other branding artwork; do not typeset a replacement logo.
- Use src/lib/number-format.ts (Intl.NumberFormat) for user-facing counts,
  ratings, ratios, percentages and chart/table labels. English uses Latin
  digits (0-9); Persian uses Persian digits (U+06F0 through U+06F9) with
  locale-appropriate grouping and decimal separators. Format percentages
  from fractional values using the percent style (0.68 means 68 percent).
  Apply the locale explicitly; do not mutate global number formatting.
- Keep numeric values as numbers for calculations, sorting, API payloads and
  persistence. Do not convert identifiers, player names, weapon names,
  credentials or user-entered content merely because the UI language changes.
  Date/time presentation remains the responsibility of the Moment utility.


## API contract generation with Orval

- Use Orval as the required frontend API code generator, with the backend
  OpenAPI document as the single source of truth for HTTP contracts.
- ASP.NET Core must expose accurate OpenAPI metadata for request and response
  DTOs, status codes, nullability, authentication and stable operation IDs.
- Generate TypeScript models, typed API functions and TanStack Query hooks.
  Organize generated operations by OpenAPI tags; keep handwritten feature
  wrappers and business logic outside the generated directory.
- Keep a versioned Orval configuration and a reproducible npm generation
  command (for example npm run api:generate). Pin dependencies with the lockfile.
- Generate into a dedicated directory such as ClientApp/src/api/generated.
  Never manually edit generated files; regenerate after backend contract changes.
- Use an Orval custom mutator that delegates to the shared HTTP transport,
  preserving same-origin cookies, CSRF headers for unsafe operations, abort
  signals and consistent HTTP error handling. Avoid recursive CSRF requests.
- Use generated query keys and hooks where appropriate. Feature-specific
  wrappers may coordinate invalidation, authentication and UI behavior.
- Do not manually duplicate generated DTOs or HTTP endpoint functions.
  Handwritten client-only types are allowed when they are not API contracts.
- Keep ClientApp/openapi.json versioned. Run npm run api:generate from ClientApp
  to build the Web project, export the backend OpenAPI document offline, and
  regenerate the Orval client. Export must not initialize a database, start
  an HTTP listener or require running infrastructure or production credentials.
- Run npm run api:check explicitly to detect contract drift; preserve existing
  generated source when checking. Verify generation and frontend builds before
  reporting success. Do not regenerate automatically on normal build, Aspire
  startup or Vite startup. Do not introduce a custom startup contract guard.
- Scalar and the HTTP OpenAPI endpoint are development-only. Document actual
  cookie authentication and antiforgery requirements, stable operation IDs
  and response contracts. Do not expose secrets in the specification.
- Check generated code for contract drift and run frontend type checking after
  regeneration. Generated source and its configuration should be versioned;
  do not commit generated build artifacts.
## 8. Styling and UI — strict rules

- Do not display internal implementation notes, reporting-pipeline explanations,
  development status or engineering disclaimers as routine product UI copy.
  Keep such details in project documentation. User-facing help must be concise
  and relevant to interpreting a metric or taking an action; preserve useful
  loading, empty and error states.
- Tailwind utility classes and reusable shadcn/ui components ONLY.
- Do not create custom CSS files, CSS modules, Sass, styled-components,
  CSS-in-JS, inline style objects, custom global selectors or handwritten
  utility classes for feature styling.
- The sole application stylesheet exception is src/index.css: the official
  Tailwind import and shadcn-generated theme variables, imports and base
  directives. Do not append custom feature rules or override the generated
  theme without explicit authorization.
- Install official shadcn primitives with its CLI when needed; reuse existing
  primitives and supported variants before writing custom components.
- Compose reusable application components with Tailwind classes, cn and
  supported shadcn variants. Keep component styles beside their JSX.
- Use shadcn semantic theme tokens (background, foreground, muted, border,
  primary, destructive, etc.) instead of hardcoded colors or a new palette.
- Prefer standard spacing, typography, radius and responsive utilities.
  Avoid arbitrary values and absolute positioning unless justified by a
  specific layout requirement.
- Preserve accessibility and component behavior when composing or extending
  shadcn primitives. Do not change generated primitives casually.
- Use the existing icon library when needed; do not add another icon system.
- Keep assets intact and do not replace them with generated alternatives unless
  specifically requested.

### CorleonMatch visual theme

Use the approved Counter-Strike 2-inspired dark tactical visual direction
for CorleonMatch (the application still manages Counter-Strike: Source games).
The palette is orange and cool charcoal, not yellow, metallic gold or luxury
finance styling.

Approved color codes (sRGB):

| Semantic role | Hex |
| --- | --- |
| Primary / brand accent | #F58220 |
| Primary hover | #FF982E |
| Background | #0D1117 |
| Card / panel surface | #171D25 |
| Border / separator | #2B323C |

- Use these colors as the basis of the shadcn semantic theme tokens. Define
  theme colors centrally in the existing official src/index.css theme setup
  when implementing the approved UI; do not hardcode hex values in components.
  Map primary, background, card and border to their semantic roles. Use
  accessible foreground and muted foreground colors and retain semantic
  destructive, success and warning distinctions. Do not invent a separate
  palette or change the approved theme without authorization.
- Favor matte dark panels, restrained orange accents, subtle steel-blue
  undertones, clear typography and minimal glow. Use orange for emphasis,
  navigation selection, primary actions and relevant chart series; do not
  turn every surface orange. Avoid gold gradients and metallic effects.
- Support Persian RTL and English LTR layouts with responsive composition.
  Keep all UI text, labels, statistics, buttons and navigation as real HTML.
  No generic welcome card on the dashboard.
- The owner will supply artwork in src/assets. Inspect and reuse supplied
  assets, referenced exclusively through named asset constants. Keep desktop
  and mobile hero artwork separate where responsive composition requires it.
  Use text-free background artwork and transparent brand logos; do not bake
  UI content, rounded corners or overlays into application artwork.
- Use Tailwind utilities and official shadcn primitives for layout, cropping,
  borders, overlays and responsive behavior. The existing strict styling and
  Atomic Design rules continue to apply. Dashboard mockups are visual
  references, not full-page background images.
- This approved palette is authorization to implement the theme when the
  owner requests UI work, not permission to redesign screens now.


## 9. Authentication, secrets and security

- ASP.NET Core Identity with cookie authentication and antiforgery protection
  is the established approach. Do not switch to JWT or disable CSRF for
  convenience.
- Keep authorization and permission checks on the server. Hiding UI is not
  security. Preserve lockout and secure cookie configuration.
- Seed the configured administrator idempotently; do not reset existing
  passwords or silently create extra privileged users.
- Use .NET User Secrets, environment variables or approved deployment secret
  configuration. Never hardcode, log, print or commit passwords or secrets.
- Keep .env and private HTTP environment files ignored by Git.
- For HTTP login tests, resolve Parameters:admin-password from the AppHost's
  existing User Secrets; do not duplicate the secret into a tracked file.
- Treat uploaded game demos and files as untrusted input. Validate paths,
  content, sizes and permissions; do not execute uploaded content.
- MinIO is object storage, not a public file server. Use authorized access and
  appropriate bucket/object naming; do not expose credentials to the SPA.

## 10. Infrastructure and deployment

- Aspire owns local PostgreSQL and MinIO orchestration and service readiness.
  Web receives its connection settings via configuration. Run Web and Vite
  as native development processes; only infrastructure dependencies run in
  containers. Do not containerize Web or Vite for normal Aspire development.
- Use the root Dockerfile and compose.yaml for production deployment, separate
  from Aspire. Use .env.production.example as the template for the ignored
  .env.production file; never commit deployment credentials.
- Preserve named data volumes. Never run two PostgreSQL instances against the
  same data directory. Do not remove volumes to solve startup errors.
- Use the existing development database credentials when reusing an initialized
  PostgreSQL volume; changing container environment variables does not reset
  existing database passwords.
- Aspire is a local development concern, not a required production runtime.
- Keep Vite's development proxy aligned with the actual Web endpoint.
- Production Web serves the built SPA, with SPA fallback excluding /api.
  Build frontend assets in a build stage; no Node runtime in the final image.
- Keep container builds narrowly scoped; exclude AppHost orchestration,
  Windows Agent artifacts, node_modules, secrets and unrelated assets as
  appropriate.
- Use configuration rather than machine-specific absolute paths for runtime
  features. Keep deployment instructions current.

## 11. Verification and workflow

### Git branching policy

- Never implement a development phase directly on master.
- Before each new phase, start from up-to-date master and create and switch
  to a dedicated branch named `sina/<task-name>` using a descriptive kebab-case name.
- Keep related implementation commits on that branch.
- Merge into master only with explicit owner approval; push master and remove
  the completed local branch when authorized. Preserve unrelated work.


- Inspect git status before editing; preserve unrelated changes.
- Prefer small focused edits and review the diff before reporting completion.
- Run dotnet build CorleonMatch.sln for backend changes, and npm run build
  plus npm run lint in ClientApp for frontend changes.
- Use Visual Studio .http files for API integration checks at this stage.
  Keep named requests, expected status codes and environment configuration
  current. Add feature-specific HTTP requests when adding endpoints.
- Authentication changes must verify anonymous access, CSRF rejection,
  invalid credentials, valid login, current user, logout and access after
  logout. Avoid unnecessary failed attempts against the actual admin account.
- Frontend auth changes must verify routing, login errors, successful login,
  session restoration after refresh and logout in a browser when available.
- Verify database/provider changes with the actual supported database engines.
- Do not report a runtime test as passed merely because a build succeeded.
- Do not introduce a new test framework unless approved. Add targeted
  automated tests when business complexity warrants them and the owner agrees.
- Do not terminate an active debugging session, change credentials or reset
  data to make a test pass without considering the impact and permission.
- Report changed files, validation results, warnings, blockers and assumptions.
  State explicitly what remains unverified.


- Keep project status and business decisions in PROJECT.md, not in engineering rules.
- Separate implementation status from verification status. Record failed or unavailable checks and continue independent authorized work. Never invent evidence.

## Documentation boundaries

- Maintain only the three canonical project documents: root README.md (architecture and operation), AGENTS.md (durable engineering rules), and PROJECT.md (business decisions, dated progress, defects and roadmap).
- Do not create additional documentation files outside research/. Update the appropriate canonical document instead. Existing component READMEs may be maintained but do not add new ones.
- Research documentation may be created freely under research/ when relevant. Keep experimental findings separate from active requirements and engineering rules.
