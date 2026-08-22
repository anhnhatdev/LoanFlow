# LoanFlow - Enterprise Loan Approval & Workflow Automation Platform

A production-ready, highly compliant enterprise loan intake, underwriting, and approval system built with **.NET 10 Clean Architecture**, **Entity Framework Core 10**, **Scalar OpenAPI**, **Redis**, **Hangfire**, and **React 19 + Vite 8 + Tailwind CSS v4 + TypeScript 6**.

Designed specifically to address banking compliance requirements: strict **4-Eyes Principle (Dual-Control)**, **Anti-Conflict of Interest** enforcement, **Optimistic Concurrency (RowVersion)**, **Distributed Caching**, and **Automated Overdue Cancellation Jobs**.

---

## Key Highlights & Architecture Principles

- **Clean Architecture & CQRS**: Clear boundary separation across Domain, Application, Infrastructure, and API layers using MediatR.
- **Deterministic Loan State Machine**: Explicit transition table enforcing 9 distinct lifecycle states (`Draft`, `Submitted`, `UnderReview`, `PendingDocuments`, `WaitingApproval`, `Approved`, `Rejected`, `Disbursed`, `Cancelled`).
- **4-Eyes Dual-Control Compliance**:
  - Requires distinct users for the Reviewer and Approver stages.
  - Propose-Approve and Propose-Reject actions route to `WaitingApproval` for senior approver validation.
  - Custom policy-based authorization handler blocks self-approval attempts with HTTP 403 / Domain validation errors.
- **Least-Workload Assignment Algorithm**: Automatic distribution of loan applications to active reviewers with the lowest workload.
- **Optimistic Concurrency Protection**: Byte-array `RowVersion` concurrency tokens prevent race conditions during concurrent reviewer/approver edits.
- **Automated Lifecycle Maintenance**: Recurring Hangfire background workers auto-cancel abandoned applications lingering in `PendingDocuments` beyond policy thresholds (7 days).
- **Enterprise Caching & Performance**: Redis distributed cache with fallback to in-memory caching and automatic cache invalidation via MediatR pipeline behaviors.

---

## Solution Structure

```
LoanFlow/
├── backend/
│   ├── src/
│   │   ├── LoanFlow.Domain/             # Pure entities, state machine, value objects, domain rules
│   │   ├── LoanFlow.Application/        # CQRS commands, queries, MediatR handlers, validation
│   │   ├── LoanFlow.Infrastructure/     # EF Core DbContext, Redis cache, Hangfire, Local storage
│   │   └── LoanFlow.Api/                # Controllers, policies, middleware, Serilog, Swagger
│   └── tests/
│       ├── LoanFlow.Domain.UnitTests/   # State machine & borrowing limit unit tests
│       ├── LoanFlow.Application.Tests/  # Command handlers, validator, caching & job tests
│       └── LoanFlow.IntegrationTests/   # End-to-end API lifecycle, concurrency & policy tests
├── frontend/
│   ├── src/
│   │   ├── components/                  # Common primitives, timeline, uploader, layout
│   │   ├── context/                     # AuthContext with token refresh and session state
│   │   ├── pages/                       # Customer, Reviewer, Approver & Admin workstations
│   │   ├── services/                    # Axios API client with 401 interceptor
│   │   └── types/                       # TypeScript models and enums
│   └── package.json
├── .github/workflows/ci.yml             # GitHub Actions CI pipeline
├── docker-compose.yml                   # Container orchestration (SQL Server, Redis, API, UI)
└── README.md
```

---

## State Transition Matrix

| Current State | Action Trigger | Allowed Actor | Next State | Notes |
|---|---|---|---|---|
| `Draft` | `Submit` | Customer | `Submitted` | Validates document requirements |
| `Draft` | `Cancel` | Customer | `Cancelled` | Voluntary cancellation |
| `Submitted` | `AssignReviewer` | System / Admin | `UnderReview` | Least-workload or manual override |
| `Submitted` | `Cancel` | Customer / Admin | `Cancelled` | Prior to review |
| `UnderReview` | `RequestMoreDocs`| Reviewer | `PendingDocuments` | Requires remarks note |
| `UnderReview` | `ProposeApprove` | Reviewer | `WaitingApproval` | 4-Eyes principle handoff |
| `UnderReview` | `ProposeReject`  | Reviewer | `WaitingApproval` | Senior approver must confirm |
| `PendingDocuments` | `ResubmitDocs`| Customer | `UnderReview` | Resumes review |
| `PendingDocuments` | `AutoCancel`  | System Worker | `Cancelled` | Background job (e.g. 7 days overdue) |
| `WaitingApproval` | `Approve` | Approver | `Approved` | Conflict policy checked |
| `WaitingApproval` | `Reject` | Approver | `Rejected` | Mandatory rejection justification |
| `Approved` | `Disburse` | Approver / Admin | `Disbursed` | Final financial execution |

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22+](https://nodejs.org/)
- [Docker & Docker Compose](https://www.docker.com/) (optional, for containerized run)
- Local SQL Server or LocalDB / SQLite

### Running with Docker Compose

To spin up the complete environment (SQL Server 2022, Redis, .NET 10 Web API, and Vite React UI):

```bash
docker compose up --build -d
```

- **Frontend Portal**: http://localhost:80
- **Scalar API Interactive Documentation**: http://localhost:5000/scalar/v1
- **OpenAPI Specification**: http://localhost:5000/openapi/v1.json
- **Hangfire Dashboard**: http://localhost:5000/hangfire

---

### Local Development Setup

#### 1. Backend

```bash
cd backend
dotnet restore
dotnet build
dotnet test
dotnet run --project src/LoanFlow.Api
```

The Web API starts at `http://localhost:5000`.

#### 2. Frontend

```bash
cd frontend
npm install
npm run dev
```

The React frontend starts at `http://localhost:5173`.

---

## Test Execution

The backend contains a comprehensive automated test suite across 3 test projects (56 test cases covering unit logic, caching, jobs, and integration endpoints):

```bash
cd backend
dotnet test --verbosity normal
```

Test coverage includes:
1. **Domain Unit Tests (34 tests)**: Deterministic state machine paths, borrowing capacity rules (12x multiplier with 2B VND ceiling).
2. **Application Tests (14 tests)**: Command validators, cache decorators, auto-cancellation logic, email notifications.
3. **Integration Tests (8 tests)**: End-to-end loan intake, document uploading, reviewer proposals, 4-Eyes anti-conflict enforcement, and token rotation.

---

## Core Security & Architecture Features

- **JWT Bearer Token Rotation**: Short-lived access tokens with rotating refresh tokens and reuse detection.
- **Role-Based Policy Authorization**: Granular policies (`RequireCustomer`, `RequireReviewer`, `RequireApprover`, `RequireAdmin`, `RequireStaff`).
- **File Storage Safety**: Mime-type whitelisting (`.pdf`, `.jpg`, `.jpeg`, `.png`), 5MB size caps, path sanitization.
- **Serilog & Correlation ID**: End-to-end request tracing with `X-Correlation-Id` headers attached to every response and structured log.

---

## License

This project is released under the MIT License.
