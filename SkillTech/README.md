# SkillTech — Skill Learning & Training Management Platform

> **Status:** Draft Architecture Baseline & Backend Clean Architecture Skeleton (`feature/skeleton-exception-identity`).
> Confirmed repository details are distinguished from **Proposed / Baseline** technology choices and **Open Business Decisions** throughout this document.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Business Objectives](#2-business-objectives)
3. [Project Scope](#3-project-scope)
4. [Admin, Trainer and Student Roles](#4-admin-trainer-and-student-roles)
5. [Complete Feature Modules](#5-complete-feature-modules)
6. [Modular Monolith Architecture](#6-modular-monolith-architecture)
7. [Clean Architecture Explanation](#7-clean-architecture-explanation)
8. [Backend Folder Structure](#8-backend-folder-structure)
9. [Angular Frontend Structure](#9-angular-frontend-structure)
10. [Technology Stack](#10-technology-stack)
11. [Database Architecture](#11-database-architecture)
12. [API Standards](#12-api-standards)
13. [Authentication and Authorization Architecture](#13-authentication-and-authorization-architecture)
14. [Important Business Workflows](#14-important-business-workflows)
15. [SignalR and Real-time Communication](#15-signalr-and-real-time-communication)
16. [Security Architecture](#16-security-architecture)
17. [Testing Strategy](#17-testing-strategy)
18. [Local Development Setup](#18-local-development-setup)
19. [Backend Setup Commands](#19-backend-setup-commands)
20. [Angular Setup Commands](#20-angular-setup-commands)
21. [SQL Server Configuration](#21-sql-server-configuration)
22. [Swagger / OpenAPI Instructions](#22-swagger--openapi-instructions)
23. [Git Branching Strategy](#23-git-branching-strategy)
24. [Team Responsibilities](#24-team-responsibilities)
25. [Sprint 0 through Sprint 6](#25-sprint-0-through-sprint-6)
26. [Deployment Architecture](#26-deployment-architecture)
27. [Monitoring and Operations](#27-monitoring-and-operations)
28. [Open Business Decisions](#28-open-business-decisions)
29. [Definition of Ready and Definition of Done](#29-definition-of-ready-and-definition-of-done)
30. [Current Implementation Status](#30-current-implementation-status)
31. [Future Roadmap](#31-future-roadmap)
32. [Reference Documents](#32-reference-documents)

---

## 1. Project Overview

**SkillTech** is a Skill Learning & Training Management Platform designed to discover, sell, schedule, and deliver instructor-led training across music, dance, and other skills. It serves three primary portals—**Admin**, **Trainer**, and **Student**—backed by a governed course catalogue, conflict-safe booking engine, payment/billing services, messaging, notifications, and operational reporting.

```mermaid
flowchart LR
    subgraph Client["Angular 22 SPA (skilltech.client)"]
        AdminPortal["Admin Portal"]
        TrainerPortal["Trainer Portal"]
        StudentPortal["Student Portal"]
    end

    subgraph Host["ASP.NET Core Web API (.NET 10 — SkillTech.Server)"]
        API["REST /api/v1 & SignalR Hubs"]
        Modules["11 Modular Monolith Modules\n(Domain / Application / Infrastructure / API)"]
        Shared["Shared BuildingBlocks\n(Contracts, Results, Errors, Clock, Correlation, Outbox)"]
    end

    subgraph Platform["Azure & External Services (Proposed Baseline)"]
        SQL["SQL Server / Azure SQL"]
        Blob["Azure Blob Storage"]
        Bus["Azure Service Bus"]
        SignalR["Azure SignalR Service"]
        Gateway["Payment & Email/SMS Providers"]
    end

    Client -->|HTTPS + Bearer JWT| API
    Client <-->|WebSockets /hubs/chat & /hubs/notifications| API
    API --> Modules
    Modules --> Shared
    Modules --> SQL
    Modules --> Blob
    Modules --> Bus
    API --> SignalR
    Modules --> Gateway
```

---

## 2. Business Objectives

From the Business Requirements Document (`01_BRD`):

- Centralize management of skills, courses, trainers, students, branches, rooms, schedules, and finances.
- Enable students to discover courses/trainers, reserve a class or course package, and pay online.
- Equip trainers to manage their profile, availability, assigned learners, sessions, attendance, and progress.
- Prevent trainer, room, and student scheduling conflicts—including under simultaneous booking attempts.
- Provide visibility into revenue, enrollment, attendance, trainer utilization, and branch utilization.
- Establish auditable and secure operations capable of supporting mobile and online learning in later phases.

---

## 3. Project Scope

| Scope Category | Capabilities |
| :--- | :--- |
| **MVP Scope** | Authentication & role/record-level access; skill/category/course management; trainer onboarding & approval; student management; trainer availability; branches & rooms; booking & scheduling; payment gateway integration; immutable invoices/receipts; notifications; basic messaging; attendance; role dashboards; essential reports; audit & monitoring. |
| **Out of MVP Scope (Later Releases Unless Approved)** | Live video streaming, recorded lessons, native mobile apps, AI recommendations, automated trainer payouts, advanced BI, multi-country tax, and multi-tenant SaaS. |
| **Pending Critical Product Decision** | Course commercial model: fixed cohort, 1:1 appointment, group session, prepaid credit package, subscription, or a combination. |

---

## 4. Admin, Trainer and Student Roles

| Role | Responsibilities & Access Scope |
| :--- | :--- |
| **Admin** | Full master-data and operational control (categories, skills, courses, trainer approvals, students, branches, rooms, schedules, bookings, payments, refunds, invoices, reports, audit, settings), subject to finance and audit policies. |
| **Trainer** | Manages own profile and recurring/exception availability; views assigned sessions and learners; records attendance and progress notes; participates in assigned conversations; views permitted payout summaries. |
| **Student** | Discovers published courses and trainer profiles; books and pays; manages own profile/bookings/calendar; views invoices, payment history, attendance, and progress; messages assigned trainers. *(Guardian mapping applies if minors policy requires.)* |
| **Support** *(Optional / If Approved)* | Limited, explicitly scoped, and audited access for incident investigation and audit review. Admin accounts must never be shared as support accounts. |

---

## 5. Complete Feature Modules

| Module | Owned Concepts & Data | Key Integration Events (Proposed) |
| :--- | :--- | :--- |
| **Identity** | Users, roles, permissions, profiles, refresh tokens, role scopes | `UserRegistered`, `RoleChanged` |
| **Catalog** | Skill categories, skills, course definitions, levels, media | `CoursePublished`, `CourseArchived` |
| **Trainer** | Trainer profiles, qualifications, skill/location mappings, availability rules & exceptions | `TrainerApproved`, `AvailabilityChanged` |
| **Student** | Student profiles, guardian mappings (if required), preferences | `StudentProfileUpdated` |
| **Location** | Training centers/branches, rooms, equipment, operating hours, blackouts | `RoomClosed`, `RoomAvailabilityChanged` |
| **Scheduling** | Course cohorts, training sessions, session-trainer/room/participant links, attendance | `SessionScheduled`, `SessionChanged` |
| **Booking** | Reservation holds, bookings, booking items, enrollments, status history | `BookingHeld`, `BookingConfirmed`, `BookingCancelled` |
| **Payments** | Payment orders, transactions, webhook inbox, refunds | `PaymentCaptured`, `RefundCompleted` |
| **Billing** | Numbered immutable invoices, invoice lines, credit notes, coupons | `InvoiceIssued` |
| **Communication** | Conversations, participants, messages, attachments, notifications & preferences | `MessageSent`, `NotificationRequested` |
| **Reporting** | Read models, operational dashboards, filtered/paginated exports | Consumes approved module events/read data |

---

## 6. Modular Monolith Architecture

SkillTech is built as a **Modular Monolith** inside a single ASP.NET Core deployable host (`SkillTech.Server`).

- **Why not microservices on day one?** Booking, room/trainer capacity, payment verification, and enrollment require coordinated ACID transactions. Microservices at launch would add distributed-transaction, deployment, and observability overhead without proven scaling need.
- **Strict Boundaries:** Each business module owns its own `Domain`, `Application`, `Infrastructure`, and `API` layers, as well as its own tables/schemas and migrations. Modules must **not** directly access another module's `DbContext` or internal entities; cross-module communication uses `Shared/Contracts` and transactional outbox events.

---

## 7. Clean Architecture Explanation

Each module under `SkillTech.Server/Modules/<Module>/` is organized into four Clean Architecture layers:

| Layer | Responsibility | Dependency Rule |
| :--- | :--- | :--- |
| **Domain** | Entities, value objects, domain invariants, domain events, and business policies. | Zero dependencies on EF Core, ASP.NET Core, or external SDKs. |
| **Application** | Use cases, commands/queries, DTOs, validators, service interfaces, transaction boundaries. | Depends only on `Domain` and `Shared` abstractions. |
| **Infrastructure** | EF Core persistence, SQL configurations, payment/email/SMS adapters, Blob storage, SignalR, outbox/background workers. | Implements `Application` interfaces; depends on `Application`, `Domain`, and `Shared`. |
| **API** | Thin controllers, request/response models, route/authorization attributes, and module DI registration (`IModuleInstaller`). | Depends on `Application` and `Shared`; never contains business logic. |

```mermaid
flowchart TB
    Host["SkillTech.Server (Program.cs & Extensions)"]
    API["Module API Layer\n(Controllers & IModuleInstaller)"]
    Infra["Module Infrastructure Layer\n(EF Core, Gateways, External Adapters)"]
    App["Module Application Layer\n(Use Cases, DTOs, Validators, Interfaces)"]
    Domain["Module Domain Layer\n(Entities, Value Objects, Rules, Events)"]
    Shared["SkillTech.Server/Shared\n(Contracts, Results, Errors, Clock, Correlation, Outbox)"]

    Host --> API
    Host --> Infra
    API --> App
    Infra --> App
    Infra --> Domain
    App --> Domain
    API --> Shared
    Infra --> Shared
    App --> Shared
    Domain --> Shared
```

---

## 8. Backend Folder Structure

```text
SkillTech/
├── SkillTech.slnx                           # Visual Studio solution (.NET 10 + Angular esproj + tests)
├── README.md                                # Project documentation
├── SkillTech.Server/                        # ASP.NET Core 10 Web API & SPA host
│   ├── Program.cs                           # Clean host entrypoint & middleware pipeline
│   ├── SkillTech.Server.csproj              # Server project file (net10.0, OpenApi, SpaProxy)
│   ├── Controllers/
│   │   └── WeatherForecastController.cs     # Existing template endpoint (preserved)
│   ├── Extensions/
│   │   ├── ServiceCollectionExtensions.cs   # Registers Shared BuildingBlocks & all 11 modules
│   │   └── ApplicationBuilderExtensions.cs  # Pipeline hooks for Pradeep (exceptions) & Arun (auth)
│   ├── Middleware/                          # Integration folder for Pradeep's Global Exception Middleware
│   ├── Models/                              # Host-level shared API models (e.g., ApiResponse<T>)
│   ├── Shared/                              # BuildingBlocks abstractions
│   │   ├── Contracts/                       # IIntegrationEvent, IModuleInstaller, ICurrentUser
│   │   ├── Results/                         # Result, Result<TValue>
│   │   ├── Errors/                          # AppError, ErrorType, ErrorCodes
│   │   ├── Clock/                           # IClock, SystemClock
│   │   ├── Correlation/                     # ICorrelationContext
│   │   └── Outbox/                          # IOutboxMessage, IOutboxWriter
│   ├── Modules/                             # 11 Modular Monolith business modules
│   │   ├── Identity/                        # Domain, Application, Infrastructure, API (Arun's hook)
│   │   ├── Catalog/                         # Domain, Application, Infrastructure, API
│   │   ├── Trainer/                         # Domain, Application, Infrastructure, API
│   │   ├── Student/                         # Domain, Application, Infrastructure, API
│   │   ├── Location/                        # Domain, Application, Infrastructure, API
│   │   ├── Scheduling/                      # Domain, Application, Infrastructure, API
│   │   ├── Booking/                         # Domain, Application, Infrastructure, API
│   │   ├── Payments/                        # Domain, Application, Infrastructure, API
│   │   ├── Billing/                         # Domain, Application, Infrastructure, API
│   │   ├── Communication/                   # Domain, Application, Infrastructure, API
│   │   └── Reporting/                       # Domain, Application, Infrastructure, API
│   ├── Properties/launchSettings.json       # Local HTTP (5225) & HTTPS (7085) profiles + SpaProxy
│   ├── appsettings.json                     # Base configuration
│   └── appsettings.Development.json         # Development configuration
├── skilltech.client/                        # Angular 22 frontend SPA
└── tests/
    ├── SkillTech.UnitTests/                 # xUnit unit tests (Shared, architecture, domain rules)
    └── SkillTech.IntegrationTests/          # xUnit + WebApplicationFactory<Program> tests
```

---

## 9. Angular Frontend Structure

### Currently Implemented (`skilltech.client/`)
- **Angular `^22.3.0`** (NgModule-based, `standalone: false` schematics), TypeScript `~6.0.2`, RxJS `~7.8.0`, Vitest `^5.0.0`.
- Currently contains the starter [app.ts](file:///D:/PROJECTS/ST/SkillTech/SkillTech/skilltech.client/src/app/app.ts) calling `GET /weatherforecast` via [proxy.conf.js](file:///D:/PROJECTS/ST/SkillTech/SkillTech/skilltech.client/src/proxy.conf.js) and ASP.NET Core `SpaProxy` on `https://localhost:55197`.

### Target Frontend Structure (`06_Angular_Frontend_Implementation_Guide`)
- `src/app/core/`: Auth, route guards, HTTP interceptors (correlation ID, standardized errors, refresh behavior), config, API infrastructure.
- `src/app/shared/`: Reusable components (`DataTable`, `FormField`, `ConfirmDialog`, `StatusChip`, `DateTimeRangePicker`, `Calendar`, `FileUploader`, `NotificationBell`, `MoneyDisplay`), pipes, validators.
- `src/app/layouts/`: `admin-layout`, `trainer-layout`, `student-layout`, `auth-layout`.
- `src/app/features/admin/`, `features/trainer/`, `features/student/`: Lazy-loaded role-specific feature routes.

---

## 10. Technology Stack

| Layer | Status | Technology |
| :--- | :--- | :--- |
| **Backend Runtime** | **Confirmed (in repo)** | ASP.NET Core Web API on `.NET 10` (`net10.0`, `Microsoft.AspNetCore.OpenApi`, `SpaProxy`) |
| **Frontend** | **Confirmed (in repo)** | Angular `^22.3.0`, TypeScript `~6.0.2`, RxJS `~7.8.0`, Vitest `^5.0.0` |
| **Database** | **Proposed Baseline** | SQL Server / Azure SQL + Entity Framework Core |
| **Real-time** | **Proposed Baseline** | ASP.NET Core SignalR + Azure SignalR Service |
| **Async / Background** | **Proposed Baseline** | Transactional Outbox + Azure Service Bus + Background Worker / Azure Functions |
| **File Storage** | **Proposed Baseline** | Private Azure Blob Storage (metadata in SQL, time-limited access links) |
| **Secrets & Monitoring** | **Proposed Baseline** | Azure Key Vault, Managed Identity, OpenTelemetry, Application Insights |
| **Hosting & CI/CD** | **Proposed Baseline** | Azure App Service or Container Apps, Azure Static Web Apps, Azure DevOps (or equivalent) |

---

## 11. Database Architecture

- **Key & Precision Standards:** Consistent primary key strategy (`bigint` identity or `GUID`, opaque public IDs in APIs); `decimal` + ISO currency codes for money (never binary floating point); UTC `datetime2` instants + IANA/Windows timezone ID; `rowversion` for optimistic concurrency.
- **Integrity Rules:** Never cascade-delete financial, booking, attendance, or audit history. Issued invoices remain immutable snapshots (corrections via credit notes).
- **Logical Table Groups (`04_Database_Design`):**
  - *Identity:* `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `UserProfiles`, `RefreshTokens`, `UserRoleScopes`
  - *Catalog:* `SkillCategories`, `Skills`, `CourseDefinitions`, `CourseSkillMappings`, `CourseLevels`, `CourseMedia`
  - *Trainer:* `TrainerProfiles`, `TrainerQualifications`, `TrainerSkillMappings`, `TrainerLocationMappings`, `TrainerAvailabilityRules`, `TrainerAvailabilityExceptions`
  - *Student:* `StudentProfiles`, `Guardians`, `StudentGuardianMappings`, `StudentPreferences`
  - *Location:* `TrainingCenters`, `TrainingRooms`, `RoomEquipment`, `CenterOperatingHours`, `RoomBlackouts`
  - *Scheduling:* `CourseCohorts`, `TrainingSessions`, `SessionTrainers`, `SessionRooms`, `SessionParticipants`
  - *Booking:* `Bookings`, `BookingItems`, `EnrollmentRecords`, `ReservationHolds`, `BookingStatusHistory`
  - *Finance:* `PaymentOrders`, `PaymentTransactions`, `PaymentWebhookInbox`, `Refunds`, `Invoices`, `InvoiceLines`, `CreditNotes`, `Coupons`
  - *Communication:* `Conversations`, `ConversationParticipants`, `Messages`, `MessageAttachments`, `Notifications`, `NotificationDeliveries`, `NotificationPreferences`
  - *Learning & Governance:* `AttendanceRecords`, `CourseProgress`, `LearningMaterials`, `Certificates`, `Reviews`, `AuditLogs`, `OutboxMessages`, `InboxMessages`
- **Migration Strategy:** One migration owner per module/schema; expand-migrate-contract for rolling releases; no EF InMemory for SQL concurrency validation.

---

## 12. API Standards

- **Base Path & Format:** `/api/v1`, JSON UTF-8, ISO 8601 UTC timestamps, response envelope `{ "data": ..., "traceId": "..." }`.
- **Errors:** RFC 9457 `ProblemDetails` with `traceId` and stable application codes (`SLOT_UNAVAILABLE`, `TRAINER_NOT_APPROVED`, `ROOM_CAPACITY_EXCEEDED`, `BOOKING_HOLD_EXPIRED`, `PAYMENT_VERIFICATION_FAILED`, `REFUND_NOT_ALLOWED`).
- **Concurrency & Idempotency:** `ETag`/`If-Match` or `rowversion`; mandatory `Idempotency-Key` header for booking creation, payment orders, webhooks, and refunds.
- **Pagination & Filtering:** `pageNumber`/`pageSize` with max page size; cursor pagination for chat messages; allow-listed sort/filter fields only.
- **Contracts:** OpenAPI-first review; DTOs only (never serialize EF entities).

### Exception Handling (`UseGlobalExceptionHandling`)

> **Owner:** Pradeep (Implemented in `SkillTech.Server/Middleware/GlobalExceptionMiddleware.cs`, wired via `UseGlobalExceptionHandling()`).

- **Pipeline Position:** Invoked at the start of the HTTP pipeline in `Program.cs` (`app.UseGlobalExceptionHandling()`) before static files, HTTPS redirection, authentication, and controllers.
- **Contract:** Translates unhandled exceptions and `AppError` failures into RFC 9457 `application/problem+json` (`ProblemDetails`) with `traceId` (`Activity.Current?.Id ?? context.TraceIdentifier`), safe `detail` (never stack traces or secrets), and `ErrorType` status mapping (`Validation` → 400, `Unauthorized` → 401, `Forbidden` → 403, `NotFound` → 404, `Conflict` → 409, unhandled → 500).

---

## 13. Authentication and Authorization Architecture

> **Owner:** Arun (Implemented in `SkillTech.Server/Modules/Identity/` using ASP.NET Core Identity, EF Core `IdentityDbContext`, JWT Bearer tokens, and SHA-256 hashed rotating refresh tokens with reuse detection).

- **Authentication:** `ApplicationUser : IdentityUser`, `ApplicationRole : IdentityRole`, and `RefreshToken` entities under `Modules/Identity/Domain/`. Issues short-lived JWT Bearer access tokens (`Jwt:SigningKey`, minimum 32 chars, configured via User Secrets / Key Vault in non-dev environments) and rotating refresh tokens.
- **Authorization:** Role + resource/record ownership policies enforced server-side (`AdminOnly`, `TrainerOrAdmin`, and owner-or-admin checks in `UserManagementService` via `ICurrentUser`). Self-registration (`/api/v1/auth/register`) always assigns the `Student` role and prevents self-assignment of privileged roles.
- **Endpoints:** `/api/v1/auth/{register,login,refresh,logout,forgot-password,reset-password,verify-contact}` and `/api/v1/users/{,id,id/status}`.
- **Integration Hook:** Registered via `IdentityModule.Install(...)` in `SkillTech.Server/Modules/Identity/API/IdentityModule.cs` and `UseSkillTechSecurity()` (`UseAuthentication()` + `UseAuthorization()`) in `SkillTech.Server/Extensions/ApplicationBuilderExtensions.cs`.

```mermaid
sequenceDiagram
    participant U as Angular Client
    participant API as SkillTech.Server (AuthController)
    participant Id as Identity Module (Arun)
    participant DB as Identity Tables

    U->>API: POST /api/v1/auth/login (credentials)
    API->>Id: Validate credentials & account state
    Id->>DB: Verify user, lockout, roles
    DB-->>Id: Valid user + roles
    Id->>DB: Store rotated RefreshToken
    Id-->>API: Access Token (JWT) + Refresh Token
    API-->>U: 200 OK (Access Token + HttpOnly Refresh Cookie)

    U->>API: GET /api/v1/bookings (Bearer Access Token)
    API->>Id: Authenticate JWT & evaluate resource policy
    Id-->>API: ClaimsPrincipal
    API-->>U: 200 OK (Authorized resources only)
```

---

## 14. Important Business Workflows

### Booking Workflow

```mermaid
flowchart TD
    A["Student searches availability\n(advisory read)"] --> B["POST /api/v1/bookings\n(with Idempotency-Key)"]
    B --> C{"Revalidate trainer, room,\nstudent & capacity in TX"}
    C -->|Conflict / Inactive| D["409 Conflict\n(SLOT_UNAVAILABLE / ROOM_CAPACITY_EXCEEDED)"]
    C -->|Available| E["Create Booking (PendingPayment)\n& ReservationHold"]
    E --> F["Create PaymentOrder & redirect to Gateway"]
    F -->|Hold Expires| G["Background Worker -> Expired\n(Release Capacity)"]
    F -->|Payment Verified| H["Booking Confirmed\n+ Outbox Event"]
```

### Payment & Webhook Workflow

```mermaid
sequenceDiagram
    participant S as Student Browser
    participant API as Payments Module
    participant GW as Payment Gateway
    participant DB as SQL (Payments + Booking + Outbox)

    S->>API: POST /api/v1/payments/orders (Idempotency-Key)
    API->>DB: Create PaymentOrder
    API-->>S: Gateway Order / Checkout Details
    S->>GW: Complete Payment
    GW-->>S: Browser Redirect (NOT trusted as final)
    GW->>API: POST /api/v1/payments/webhooks/{provider} (raw body + signature)
    API->>API: Verify signature, merchant, order, amount, currency
    API->>DB: Insert PaymentWebhookInbox (unique Gateway + GatewayEventId)
    alt Duplicate Event
        DB-->>API: Unique constraint -> No-op 200 OK
    else New Event
        API->>DB: Update PaymentTransaction + Booking (Confirmed) + Outbox (InvoiceIssued / Notification)
        API-->>GW: 200 OK
    end
```

---

## 15. SignalR and Real-time Communication

- **Hubs (`05_API`):** `/hubs/chat` and `/hubs/notifications`.
- **Events:** `MessageReceived`, `MessageRead`, `TypingChanged`, `NotificationReceived`, `BookingChanged`, `SessionChanged`.
- **Reliability Rules:** Persist every message/notification to SQL **before** broadcasting via SignalR. Authorize conversation membership server-side before joining groups or sending. On reconnect, clients fetch missed messages/unread counts via REST.

---

## 16. Security Architecture

- Short-lived JWT access tokens + rotated/revocable refresh tokens; never store payment card data (PAN/CVV) or gateway secrets in the browser or logs.
- Policy and resource-ownership authorization on every endpoint and query (IDOR prevention).
- Rate limiting on login, OTP, password reset, messaging, search, and payment endpoints.
- Private Azure Blob Storage with file type/size/content validation, malware scanning where supported, and time-limited access links.
- Audit logging for role changes, trainer approvals, price changes, refunds, invoices, and admin edits.
- Azure Key Vault + Managed Identity for secrets; TLS in transit and encryption at rest.

---

## 17. Testing Strategy

| Layer | Status | Tools / Scope |
| :--- | :--- | :--- |
| **Unit & Architecture Tests** (`tests/SkillTech.UnitTests`) | **Implemented** | xUnit; Shared primitives (`Result`, `AppError`, `IClock`), DI composition, and reflection-based module/domain boundary tests. |
| **Integration Tests** (`tests/SkillTech.IntegrationTests`) | **Implemented** | xUnit + `WebApplicationFactory<Program>`; host startup, `/weatherforecast`, `/openapi/v1.json`, and future SQL Server concurrency tests (no EF InMemory for concurrency). |
| **Contract Tests** | **Planned** | Automated OpenAPI schema and consumer/provider DTO contract validation. |
| **Frontend & E2E** | **Starter / Planned** | Vitest (`ng test`) configured in `skilltech.client`; Playwright for critical end-to-end journeys. |
| **Performance & Security** | **Planned** | k6/JMeter load tests; dependency, SAST, secrets, and DAST scanning. |

---

## 18. Local Development Setup

### Prerequisites
- **.NET SDK**: `.NET 10` (`10.0.401` or newer; `.NET 11` SDK also builds `net10.0` targets)
- **Node.js & npm**: Compatible with Angular `22.3.0` (`packageManager: npm@10.8.3`)
- **IDE**: Visual Studio 2022/2026, VS Code, or Rider
- **Database** *(when persistence is added)*: SQL Server / LocalDB / SQL Server Docker container

---

## 19. Backend Setup Commands

Run from `D:\PROJECTS\ST\SkillTech\SkillTech`:

```powershell
# Restore NuGet dependencies
dotnet restore SkillTech.slnx

# Build the entire solution
dotnet build SkillTech.slnx

# Run backend unit and integration tests
dotnet test SkillTech.slnx

# Run the ASP.NET Core host (also launches Angular via SpaProxy in Development)
dotnet run --project SkillTech.Server/SkillTech.Server.csproj --launch-profile https
```

---

## 20. Angular Setup Commands

Run from `D:\PROJECTS\ST\SkillTech\SkillTech\skilltech.client`:

```powershell
# Install npm packages
npm install

# Start Angular dev server (HTTPS on 127.0.0.1:55197 with proxy to backend)
npm start

# Production build
npm run build

# Run Vitest unit tests
npm test
```

---

## 21. SQL Server Configuration

- **Current State:** `IdentityDbContext` (`identity` schema) is configured in `IdentityModule.cs` to use SQL Server when `ConnectionStrings:DefaultConnection` is provided, falling back to EF Core InMemory (`SkillTechIdentity`) for local/smoke-test environments without a SQL Server instance.
- **Required Configuration for Production / SQL Server:** Supply `ConnectionStrings:DefaultConnection` and `Jwt:SigningKey` (minimum 32 characters) via User Secrets locally or Azure Key Vault in cloud environments. Do **not** store production secrets or admin passwords in `appsettings.json`.
- **Target Configuration (`03_Architecture`, `04_Database`):** Each remaining module will own its EF Core `DbContext`/schema and migrations against SQL Server / Azure SQL.

---

## 22. Swagger / OpenAPI Instructions

- `SkillTech.Server` configures `builder.Services.AddOpenApi()` and `app.MapOpenApi()` in Development ([Program.cs](file:///D:/PROJECTS/ST/SkillTech/SkillTech/SkillTech.Server/Program.cs)).
- Once running in Development (`https://localhost:7085` or `http://localhost:5225`), the OpenAPI specification is served at:
  - `https://localhost:7085/openapi/v1.json`
- Every PR introducing/modifying endpoints should review the generated OpenAPI contract before parallel frontend work.

---

## 23. Git Branching Strategy

From `07_Developer_Workflow_Team_Sprint_Plan`:
- `main`: Protected, production-ready; no direct commits.
- `develop`: Integration branch.
- `feature/<story-id>-<name>`: Feature branches created from `develop`.
- `release/<version>`: Release stabilization branches.
- `hotfix/<issue>`: Emergency production fixes.
- **Current Working Branch:** `feature/skeleton-exception-identity`.

---

## 24. Team Responsibilities

### Confirmed Individual Assignments (Current Sprint)
| Developer | Assigned Responsibility | Integration Location |
| :--- | :--- | :--- |
| **Sivaram** | Backend Skeleton / Clean Architecture & Root Documentation | `SkillTech.Server/Shared/`, `Modules/`, `Extensions/`, `tests/`, `README.md` |
| **Pradeep** | Global Exception Middleware (RFC 9457 `ProblemDetails`) | `SkillTech.Server/Middleware/` + `ApplicationBuilderExtensions.UseGlobalExceptionHandling()` |
| **Arun** | ASP.NET Core Identity Library (Auth, JWT, Refresh Tokens, Roles) | `SkillTech.Server/Modules/Identity/` + `ApplicationBuilderExtensions.UseSkillTechSecurity()` |

### Target 12-Developer Squad Operating Model (`07_Developer_Workflow`)
- **Squad A — Identity & Admin:** Identity/access, user management, admin portal shell, audit, settings.
- **Squad B — Catalogue & People:** Skills, courses, trainer onboarding/approval, student profile, catalogue UI.
- **Squad C — Scheduling & Booking:** Availability, locations/rooms, calendar, booking, attendance.
- **Squad D — Finance & Communication:** Payments, invoices/refunds, messaging, notifications, reports.

---

## 25. Sprint 0 through Sprint 6

| Sprint | Focus (`07_Developer_Workflow`) |
| :--- | :--- |
| **Sprint 0** | Discovery & technical foundation: approved decisions, repo, build pipeline, coding standards, ERD draft, OpenAPI baseline. |
| **Sprint 1** | Identity & portal shell: login, role/policy foundation, layouts, shared UI, user profile. |
| **Sprint 2** | Catalogue & trainer: skills, course CRUD/publish, trainer application/approval, public catalogue. |
| **Sprint 3** | Availability & location: trainer calendar rules, branches/rooms, availability search, conflict model. |
| **Sprint 4** | Booking & payment: reservation hold, payment order, webhook verification, confirmation, invoice trigger. |
| **Sprint 5** | Learning & communication: sessions, attendance, progress, messaging, notifications, cancellation/reschedule. |
| **Sprint 6** | Reports & quality: operational reports, export, load/security tests, UAT fixes, deployment rehearsal. |

---

## 26. Deployment Architecture

```mermaid
flowchart LR
    Users["Admin / Trainer / Student Browsers"] --> SWA["Azure Static Web Apps / CDN\n(Angular SPA)"]
    SWA --> API["Azure App Service or Container Apps\n(SkillTech.Server)"]
    API --> SQL["Azure SQL Database"]
    API --> Blob["Azure Blob Storage (Private)"]
    API --> Sig["Azure SignalR Service"]
    API --> SB["Azure Service Bus"]
    API --> KV["Azure Key Vault\n(Managed Identity)"]
    API --> AI["Application Insights / Azure Monitor"]
```

- Environments: `Local` → `Dev` (auto-deploy) → `QA` → `UAT` → `Production` (manual approval, backup/restore point, smoke tests, immutable artifact promotion).

---

## 27. Monitoring and Operations

- **Telemetry:** Structured logs with `CorrelationId`, module, operation, and actor ID (never passwords, OTPs, card data, or message bodies); OpenTelemetry + Application Insights.
- **Health Checks & Alerts:** SQL, Blob Storage, Service Bus, and external dependencies; alerts for booking conflict spikes, payment mismatches, webhook backlog, outbox age, and DB saturation.
- **Runbooks & DR:** Documented runbooks for payment reconciliation, stuck holds, dead-letter replay, invoice correction, and tested Azure SQL point-in-time restore.

---

## 28. Open Business Decisions

The following policy decisions are **not yet finalized** in the architecture baseline and must be signed off before implementing the affected modules:

1. **Course Model:** Fixed cohort, 1:1 appointment, group session, prepaid credit package, subscription, or combination?
2. **Pricing & Tax:** Per session/course/package/subscription, trial fees, discounts/coupons, tax rules, currency.
3. **Booking Hold Window:** Unpaid hold expiry duration and gateway timeout recovery policy.
4. **Cancellation & Refunds:** Cut-off windows, cancellation fees, no-show rules, reschedule limits, refund eligibility.
5. **Trainer Compensation:** Fixed vs percentage commission, payout schedule, deductions, disputes.
6. **Minors & Guardians:** Minimum age, guardian account/consent, emergency contact, messaging restrictions.
7. **Location / Tenancy Model:** Single company with branches, franchise model, or multi-tenant SaaS.
8. **Online Classes:** External meeting links vs integrated video provider.
9. **Invoice Compliance:** Legal entity details, tax registration, fiscal numbering, credit note retention.
10. **Messaging Governance:** Who can initiate chats, attachment rules, moderation, retention, support access.
11. **Numeric NFR Targets:** p95/p99 latency, monthly availability SLA, peak concurrency, and RPO/RTO targets.

---

## 29. Definition of Ready and Definition of Done

- **Definition of Ready (DoR):** Clear user/role, outcome, acceptance criteria, UX reference, API contract/task, data impact, security/privacy review, dependencies, test notes, and estimate.
- **Definition of Done (DoD):** Peer-reviewed code; build & tests passing; API docs updated; EF migration reviewed; authorization & audit verified; telemetry added; responsive & accessible UI; QA acceptance recorded; no open critical/high defects; release notes/runbook updated.

---

## 30. Current Implementation Status

- **Completed:**
  - `SkillTech.Server` host (`net10.0`) with OpenAPI, `SpaProxy`, and `WeatherForecastController`.
  - `skilltech.client` Angular 22 starter app with HTTPS dev proxy.
  - Backend Clean Architecture skeleton (Sivaram): `Shared/` BuildingBlocks (`Contracts`, `Results`, `Errors`, `Clock`, `Correlation`, `Outbox`), `Models/`, `Extensions/`, all 11 `Modules/` (`Domain`, `Application`, `Infrastructure`, `API`), and `tests/` (`UnitTests`, `IntegrationTests`).
  - Global Exception Middleware (Pradeep): `GlobalExceptionMiddleware` returning RFC 9457 `ProblemDetails` with `traceId`, `AppError` mapping, and structured logging.
  - ASP.NET Core Identity & JWT Auth (Arun): `ApplicationUser`, `ApplicationRole`, `RefreshToken` (hashed & rotating with reuse detection), `IdentityDbContext`, `AuthController`, `UsersController`, `IdentityRoleSeeder`, and `ICurrentUser`.
- **Pending (External Configuration & Future Sprints):**
  - External SQL Server connection string (`ConnectionStrings:DefaultConnection`), production `Jwt:SigningKey`, EF Core migrations, and email/SMS provider for `IIdentityTokenNotifier`.
  - Business modules (`Catalog`, `Trainer`, `Student`, `Location`, `Scheduling`, `Booking`, `Payments`, `Billing`, `Communication`, `Reporting`), SignalR hubs, and Angular feature portals (Sprints 1–6).

---

## 31. Future Roadmap

Post-MVP capabilities (subject to business approval): live video integration, recorded lessons, native mobile apps, AI-driven course recommendations, automated trainer payouts, advanced BI/warehouse read models, multi-country tax compliance, and multi-tenant SaaS.

---

## 32. Reference Documents

This documentation and skeleton are grounded in the **Skill Learning Platform — Architecture Document Pack**:
1. `01_BRD_Business_Requirements.docx`
2. `02_FRS_Functional_Requirements.docx`
3. `03_Solution_Architecture_Technical_Design.docx`
4. `04_Database_Design_Data_Dictionary.docx`
5. `05_API_Development_Specification.docx`
6. `06_Angular_Frontend_Implementation_Guide.docx`
7. `07_Developer_Workflow_Team_Sprint_Plan.docx`
8. `08_QA_Security_Deployment_Operations.docx`
