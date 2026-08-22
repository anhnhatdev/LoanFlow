# 🏦 LoanFlow — Enterprise Loan Underwriting & Approval Platform

[![.NET 10](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4.svg?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10.0-512BD4.svg?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/apps/aspnet)
[![EF Core 10](https://img.shields.io/badge/EF%20Core-10.0-blueviolet.svg?style=for-the-badge&logo=dotnet)](https://learn.microsoft.com/ef/core/)
[![Scalar OpenAPI](https://img.shields.io/badge/API%20Docs-Scalar%20%26%20OpenAPI-0EA5E9.svg?style=for-the-badge&logo=openapiinitiative)](https://scalar.com/)
[![React 19](https://img.shields.io/badge/React-19.0-61DAFB.svg?style=for-the-badge&logo=react)](https://react.dev/)
[![Vite 8](https://img.shields.io/badge/Vite-8.0-646CFF.svg?style=for-the-badge&logo=vite)](https://vitejs.dev/)
[![Tailwind CSS v4](https://img.shields.io/badge/Tailwind%20CSS-v4.0-38B2AC.svg?style=for-the-badge&logo=tailwindcss)](https://tailwindcss.com/)
[![Redis](https://img.shields.io/badge/Redis-Distributed%20Cache-DC382D.svg?style=for-the-badge&logo=redis)](https://redis.io/)
[![Hangfire](https://img.shields.io/badge/Hangfire-Background%20Workers-FF6B6B.svg?style=for-the-badge)](https://www.hangfire.io/)
[![Docker](https://img.shields.io/badge/Docker-Containerized-2496ED.svg?style=for-the-badge&logo=docker)](https://www.docker.com/)

**LoanFlow** is a production-grade, highly compliant enterprise loan intake, underwriting, and dual-control approval platform built with **.NET 10 Clean Architecture**, **Entity Framework Core 10**, **MediatR CQRS**, **Scalar OpenAPI**, **Redis**, **Hangfire**, and **React 19 + Vite 8 + Tailwind CSS v4 + TypeScript 6**.

Designed specifically to satisfy rigorous financial and banking compliance standards, LoanFlow enforces strict **4-Eyes Principle (Dual-Control)** verification, **Anti-Conflict of Interest** policies, **Optimistic Concurrency Control (`RowVersion`)**, **Least-Workload Dynamic Reviewer Allocation**, **Distributed Cache Invalidation**, and **Automated Overdue Cancellation Workers**.

---

## 🏛️ System Architecture

```mermaid
graph TD
    Client(["💻 Web Portal (React 19 + Vite 8 + TypeScript)"])

    subgraph API Layer ["🌐 LoanFlow.Api (.NET 10 Web API)"]
        Controllers["Controllers & Route Handlers"]
        AuthFilter["JWT Bearer & Role Authorization Policies"]
        ScalarDocs["Scalar OpenAPI Docs (/scalar/v1)"]
        SerilogTracing["Serilog Request Tracing (X-Correlation-Id)"]
        GlobalException["Global Exception Handling Middleware"]
    end

    subgraph Application Layer ["⚙️ LoanFlow.Application (CQRS & MediatR)"]
        Pipeline["MediatR Pipeline Behaviors<br/>• PerformanceLoggingBehavior<br/>• ValidationBehavior (FluentValidation)<br/>• DistributedCachingBehavior"]
        Commands["Commands & Handlers<br/>• SubmitLoanCommand<br/>• AssignReviewerCommand<br/>• ProposeApprovalCommand<br/>• FinalApprovalCommand<br/>• DisburseLoanCommand"]
        Queries["Queries & Handlers<br/>• GetLoanDetailQuery<br/>• GetReviewerQueueQuery<br/>• GetApproverQueueQuery<br/>• GetAuditLogsQuery"]
    end

    subgraph Domain Layer ["🛡️ LoanFlow.Domain (Core Business Logic)"]
        StateMachine["Deterministic Loan State Machine<br/>9 Explicit Lifecycle States"]
        DualControl["4-Eyes Compliance Rules<br/>Anti-Self-Approval Enforcement"]
        BorrowingLimits["Credit Underwriting Engine<br/>12x Monthly Income / 2B Ceiling"]
        DomainEntities["Entities & Value Objects<br/>• LoanApplication<br/>• User (Customer/Reviewer/Approver/Admin)<br/>• LoanDocument<br/>• AuditLog"]
    end

    subgraph Infrastructure Layer ["🗄️ LoanFlow.Infrastructure (Data & External Services)"]
        EFCore["Entity Framework Core 10 DbContext<br/>• Optimistic Concurrency (RowVersion)<br/>• Dynamic Providers (SQL Server / SQLite / InMemory)"]
        DistributedCache["Distributed Cache (Redis / In-Memory Fallback)"]
        BackgroundWorker["Hangfire Recurring Workers<br/>• Overdue Auto-Cancellation (7-Day Threshold)"]
        StorageService["Local Storage Service<br/>• Mime-type Whitelisting & Path Sanitization"]
    end

    subgraph External Stores ["💾 Databases & Storage Engine"]
        MainDB[("🗄️ SQL Server / SQLite DB")]
        RedisCache[("⚡ Redis Cache")]
        HangfireDB[("⏱️ Hangfire State Store")]
        FileDisk[("📁 Encrypted File Vault (Local/S3)")]
    end

    Client -->|HTTPS / REST API| Controllers
    Controllers --> AuthFilter
    AuthFilter --> SerilogTracing
    SerilogTracing --> Pipeline
    Pipeline --> Commands & Queries
    Commands & Queries --> StateMachine & DualControl & BorrowingLimits
    Commands & Queries --> EFCore & DistributedCache & StorageService
    EFCore --> MainDB
    DistributedCache --> RedisCache
    BackgroundWorker --> HangfireDB
    StorageService --> FileDisk
```

---

## 📦 Solution Projects Catalog

| Project | Layer | Target Framework | Primary Responsibilities | Status |
|---|---|---|---|---|
| **[`LoanFlow.Domain`](./backend/src/LoanFlow.Domain)** | Domain | `net10.0` | Pure domain entities, 9-state deterministic state machine, credit limit value objects, 4-Eyes business invariants. | ✅ Active |
| **[`LoanFlow.Application`](./backend/src/LoanFlow.Application)** | Application | `net10.0` | MediatR CQRS commands/queries, FluentValidation, distributed caching pipeline behaviors, DTO mappings. | ✅ Active |
| **[`LoanFlow.Infrastructure`](./backend/src/LoanFlow.Infrastructure)** | Infrastructure | `net10.0` | EF Core 10 DbContext, SQL Server / SQLite / InMemory providers, Redis cache service, Hangfire background jobs, file storage. | ✅ Active |
| **[`LoanFlow.Api`](./backend/src/LoanFlow.Api)** | Presentation | `net10.0` | ASP.NET Core 10 Web API, JWT Token Rotation, 4-Eyes policy handlers, Scalar OpenAPI docs, Serilog correlation tracing. | ✅ Active |
| **[`LoanFlow.Domain.UnitTests`](./backend/tests/LoanFlow.Domain.UnitTests)** | Test | `net10.0` | 34 unit test cases validating state transitions, allowed actors, borrowing calculations, and dual-control rules. | ✅ 100% Pass |
| **[`LoanFlow.Application.Tests`](./backend/tests/LoanFlow.Application.Tests)** | Test | `net10.0` | 14 test cases covering CQRS handlers, validation pipelines, cache decorators, and Hangfire overdue cancellations. | ✅ 100% Pass |
| **[`LoanFlow.IntegrationTests`](./backend/tests/LoanFlow.IntegrationTests)** | Test | `net10.0` | 8 comprehensive end-to-end integration tests (Auth, Lifecycle, 4-Eyes Anti-Conflict, Concurrency Conflicts). | ✅ 100% Pass |
| **[`frontend`](./frontend)** | UI | Node 22 / Vite 8 | React 19 SPA, Tailwind CSS v4, Lucide icons, role-based workstations (Customer, Reviewer, Approver, Admin). | ✅ Production Ready |

---

## 🔄 Loan Lifecycle State Machine

The platform enforces a deterministic, strictly validated 9-state lifecycle model:

```text
[Draft] ──────────► [Submitted] ──────────► [UnderReview] ──────────► [WaitingApproval] ──────────► [Approved] ──────────► [Disbursed]
   │                     │                       │   ▲                       │                         │
   │ (Cancel)            │ (Cancel)              │   │ (Resubmit)            │ (Reject)                │
   ▼                     ▼                       ▼   │                       ▼                         │
[Cancelled] ◄────────────┴───────────── [PendingDocuments]               [Rejected]                    │
   ▲                                             │                                                     │
   └─────────────────────────────────────────────┴─────────────────────────────────────────────────────┘
                                 (AutoCancel via Hangfire / Overdue 7 days)
```

### State Transition & Authorization Matrix

| Current State | Action Trigger | Allowed Role | Next State | Banking Compliance Rules |
|---|---|---|---|---|
| `Draft` | `Submit` | Customer | `Submitted` | Validates minimum income, credit limit ceiling (12x income, max 2B VND), and required documents. |
| `Draft` | `Cancel` | Customer | `Cancelled` | Voluntary applicant withdrawal prior to formal submission. |
| `Submitted` | `AssignReviewer` | System / Admin | `UnderReview` | Least-workload automated reviewer distribution algorithm or manual manager override. |
| `Submitted` | `Cancel` | Customer / Admin | `Cancelled` | Cancellation prior to underwriting review stage. |
| `UnderReview` | `RequestMoreDocs`| Reviewer | `PendingDocuments` | Requires explicit reviewer remarks outlining missing or unclear documentation. |
| `UnderReview` | `ProposeApprove` | Reviewer | `WaitingApproval` | Hand-off for 4-Eyes Dual Control. Proposing reviewer is permanently stamped on record. |
| `UnderReview` | `ProposeReject`  | Reviewer | `WaitingApproval` | Mandatory initial rejection justification; requires senior approver confirmation. |
| `PendingDocuments` | `ResubmitDocs`| Customer | `UnderReview` | Customer uploads amended evidence; resumes underwriting review queue. |
| `PendingDocuments` | `AutoCancel`  | Hangfire Worker| `Cancelled` | Background cron worker auto-cancels dormant applications after 7 consecutive days. |
| `WaitingApproval` | `Approve` | Approver | `Approved` | **4-Eyes Dual-Control Enforced**: Approver `UserId` MUST NOT equal `ReviewerId`. |
| `WaitingApproval` | `Reject` | Approver | `Rejected` | Mandatory final rejection reason recorded to immutable audit log. |
| `Approved` | `Disburse` | Approver / Admin | `Disbursed` | Final financial execution; locks application from further state mutations. |

---

## 🛡️ Key Architectural & Security Patterns

- **4-Eyes Principle (Dual-Control Dual-Signoff)**:
  Underwriting review and final credit approval must be conducted by two distinct banking staff members. The custom `AntiConflictAuthorizationHandler` and Domain-level guard clauses prevent self-approval or reviewer collusion, returning HTTP 403 Forbidden with detailed domain errors.
- **Optimistic Concurrency Control (`RowVersion`)**:
  Protects against concurrent updates when multiple staff inspect an application. The entity uses a byte array concurrency token (`RowVersion` in SQL Server / SQLite) which raises `DbUpdateConcurrencyException` on conflicts and returns HTTP 409 Conflict to the client.
- **Least-Workload Dynamic Allocation**:
  Automated assignment engine queries active reviewers and computes current active caseload (`UnderReview` count), assigning incoming applications to the reviewer with the lightest operational load.
- **Distributed Caching & Cache Invalidation Pipeline**:
  High-throughput read queries (`GetLoanDetailQuery`, `GetReviewerQueueQuery`) utilize Redis with MediatR caching pipeline behaviors, with automated targeted invalidation triggered on state transitions.
- **Enterprise Audit Logging & Traceability**:
  Every state change, document upload, and status proposal generates an append-only `AuditLog` record capturing timestamp, actor ID, action name, IP address, and payload snapshot.
- **Secure File Storage Vault**:
  Strict whitelist verification (`.pdf`, `.jpg`, `.jpeg`, `.png`), 5MB per-file upload caps, randomized disk storage naming, and path sanitization prevent path traversal vulnerabilities.

---

## 🔌 RESTful API Endpoints Catalog

### 🔐 Authentication & Session Management (`/api/v1/auth`)
```http
POST   /api/v1/auth/register          # Register customer account with initial profile
POST   /api/v1/auth/login             # Authenticate credentials & issue JWT + Refresh Token
POST   /api/v1/auth/refresh           # Rotate expired JWT using valid refresh token
GET    /api/v1/auth/me                # Retrieve current authenticated user profile & roles
```

### 📄 Loan Applications (`/api/v1/loans`)
```http
POST   /api/v1/loans                  # Customer: Draft new loan application
GET    /api/v1/loans/my               # Customer: List personal loan application history
GET    /api/v1/loans/{id}             # Customer/Staff: Retrieve loan detail with full timeline
POST   /api/v1/loans/{id}/submit      # Customer: Submit draft application for review
POST   /api/v1/loans/{id}/cancel      # Customer: Voluntarily cancel loan application
POST   /api/v1/loans/{id}/resubmit    # Customer: Resubmit amended documents
POST   /api/v1/loans/{id}/documents   # Customer: Upload supporting financial documents (5MB cap)
```

### 🔍 Underwriter & Reviewer Operations (`/api/v1/reviewer`)
```http
GET    /api/v1/reviewer/queue         # Reviewer: Get assigned pending applications
POST   /api/v1/reviewer/{id}/request-docs   # Reviewer: Request additional customer documents
POST   /api/v1/reviewer/{id}/propose-approve # Reviewer: Propose approval (routes to 4-Eyes handoff)
POST   /api/v1/reviewer/{id}/propose-reject  # Reviewer: Propose rejection (routes to 4-Eyes handoff)
```

### ⚖️ Dual-Control Approver Operations (`/api/v1/approver`)
```http
GET    /api/v1/approver/queue         # Approver: Get applications awaiting 4-Eyes signoff
POST   /api/v1/approver/{id}/approve  # Approver: Grant final credit approval (Anti-Conflict enforced)
POST   /api/v1/approver/{id}/reject   # Approver: Reject loan application with mandatory reason
POST   /api/v1/approver/{id}/disburse # Approver/Admin: Finalize fund disbursement
```

### 📊 Admin & Compliance Monitoring (`/api/v1/admin`)
```http
GET    /api/v1/admin/dashboard        # Admin: High-level KPI metrics & portfolio status breakdown
GET    /api/v1/admin/loans            # Admin: Global searchable loan registry with filters
POST   /api/v1/admin/loans/{id}/assign # Admin: Manually reassign underwriter/reviewer
GET    /api/v1/admin/users            # Admin: List all system staff and customer accounts
POST   /api/v1/admin/users            # Admin: Create staff account (Reviewer / Approver)
GET    /api/v1/admin/audit-logs       # Admin: Query immutable chronological audit trail
```

---

## 🎨 Frontend Portal & Role Workstations

The React 19 frontend features dedicated, role-tailored workstations built with **Tailwind CSS v4** and modern glassmorphic aesthetics:

- **👤 Customer Portal**:
  - **Dashboard**: Application summary cards, active status badges, credit limit calculator.
  - **New Loan Intake Form**: Step-by-step loan application builder with dynamic interest rate & monthly installment calculation.
  - **Loan Detail & Timeline**: Visual status tracker with interactive document re-upload portal.
- **🔍 Reviewer Workstation**:
  - **Work Queue**: Real-time list of assigned applications sorted by urgency and submission date.
  - **Underwriting Workspace**: Document inspection modal, income-to-loan debt ratio verification, document request triggers, and 4-Eyes proposal actions.
- **⚖️ Approver Workstation**:
  - **Approval Queue**: Filtered list of applications in `WaitingApproval` state.
  - **Decision Matrix**: Side-by-side comparison of applicant data, reviewer notes, and dual-control sign-off actions with anti-conflict safeguards.
- **🛡️ Admin & Compliance Console**:
  - **Analytics Dashboard**: Real-time loan volume charts, portfolio health, rejection rate metrics.
  - **Staff Management**: Role provisioning and active reviewer workload monitoring.
  - **Audit Log Inspector**: Complete chronological event log with correlation ID filtering.

---

## 🛠️ Technology Stack & Dependencies

- **Language & Runtime**: [.NET 10 SDK](https://dotnet.microsoft.com/) (`net10.0`), C# 14
- **Web Framework**: ASP.NET Core 10 Web API
- **Architecture**: Clean Architecture (Domain-Driven Design, CQRS with MediatR 12)
- **Data Persistence**: Entity Framework Core 10 (SQL Server 2022, SQLite, InMemory)
- **Distributed Caching**: Redis (StackExchange.Redis) with In-Memory fallback
- **Background Jobs**: Hangfire 1.8 with persistent SQL Server storage
- **API Documentation**: Scalar API Reference (`Scalar.AspNetCore` 2.17) + ASP.NET Core OpenAPI 10.0
- **Validation**: FluentValidation 11 with automatic MediatR pipeline integration
- **Logging & Tracing**: Serilog with structured console/file sinks & Correlation ID middleware
- **Frontend Stack**: React 19, TypeScript 6, Vite 8, Tailwind CSS v4, Lucide Icons, Axios

---

## 🚀 Getting Started

### 1. Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Version `10.0.400` or newer)
- [Node.js](https://nodejs.org/) (Version `22.x` or newer) & npm
- [Docker & Docker Compose](https://www.docker.com/) (optional, for containerized run)

### 2. Running with Docker Compose

To spin up the complete containerized environment (SQL Server 2022, Redis, .NET 10 Web API, and Vite React Portal):

```bash
docker compose up --build -d
```

### 3. Local Development Setup

#### Backend (.NET 10 Web API)
```bash
cd backend
dotnet restore
dotnet build
dotnet run --project src/LoanFlow.Api
```
The API server starts at `http://localhost:5000`.

#### Frontend (React 19 + Vite 8)
```bash
cd frontend
npm install
npm run dev
```
The frontend portal starts at `http://localhost:5173`.

---

## 🧪 Automated Test Suite

LoanFlow includes an automated test suite with **56 test cases** covering all architectural layers:

```bash
cd backend
dotnet test --verbosity normal
```

```text
Passed!  - Failed: 0, Passed: 34, Skipped: 0, Total: 34 - LoanFlow.Domain.UnitTests.dll (net10.0)
Passed!  - Failed: 0, Passed: 14, Skipped: 0, Total: 14 - LoanFlow.Application.Tests.dll (net10.0)
Passed!  - Failed: 0, Passed:  8, Skipped: 0, Total:  8 - LoanFlow.IntegrationTests.dll (net10.0)
```

### Test Coverage Highlights:
1. **Domain Unit Tests (34 tests)**: Validates state machine transition paths, borrowing capacity limits (12x monthly income, max 2B VND ceiling), and dual-control invariants.
2. **Application Tests (14 tests)**: Validates CQRS command handlers, FluentValidation rules, Redis cache decorators, and Hangfire auto-cancellation workers.
3. **Integration Tests (8 tests)**: End-to-end API testing covering JWT authentication, document uploads, reviewer-approver hand-offs, 4-Eyes anti-conflict rejection (HTTP 403), and optimistic concurrency token conflicts (HTTP 409).

---

## 🌐 Service Dashboards & Interactive Documentation

When running locally:
- **Frontend Portal**: [http://localhost:5173](http://localhost:5173) (or `http://localhost:80` via Docker)
- **Scalar API Interactive Documentation**: [http://localhost:5000/scalar/v1](http://localhost:5000/scalar/v1)
- **OpenAPI Specification (JSON)**: [http://localhost:5000/openapi/v1.json](http://localhost:5000/openapi/v1.json)
- **Hangfire Dashboard**: [http://localhost:5000/hangfire](http://localhost:5000/hangfire)

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
