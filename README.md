# LoanFlow - Loan Approval Workflow Management System

LoanFlow is a production-grade loan approval workflow system designed to model real-world financial service lifecycle processes: application intake, multi-tier document verification, automated workload-based reviewer assignment, risk-weighted approval gates with conflict-of-interest enforcement, background automation, and audit-logged state progression.

## Tech Stack

- **Backend**: .NET 8 (C# 12), Clean Architecture, ASP.NET Core Web API, Entity Framework Core 8, MediatR, FluentValidation, Serilog
- **Database**: PostgreSQL / SQL Server, Redis for distributed caching, Hangfire for resilient background tasks
- **Frontend**: React 18, TypeScript, Vite, Tailwind CSS, TanStack Query, React Router v6, Lucide Icons
- **Testing**: xUnit, FluentAssertions, Moq, Respawn
- **DevOps**: Docker, Docker Compose, GitHub Actions CI

---

*For detailed specifications, see [SPEC-Loan-Approval-Workflow.md](./SPEC-Loan-Approval-Workflow.md).*
