<div align="center">

<img src="docs/images/banner.svg" width="100%" alt="Vaultline">

**Vaultline: a secure multi-tenant SaaS platform. Many companies, one app, their data strictly apart.**

![version](https://img.shields.io/badge/version-0.0.1-22d3ee?style=for-the-badge)
![status](https://img.shields.io/badge/status-planning-f43f5e?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet)
![React](https://img.shields.io/badge/React-TypeScript-0b1020?style=for-the-badge&logo=react)

</div>

---

> 🎓 **Examensarbete:** arbetsplan och mål på svenska → [ARBETSPLAN.md](ARBETSPLAN.md) · PDF: [work/teacher/arbetsplan.pdf](work/teacher/arbetsplan.pdf)

## What it is
Vaultline lets several independent companies use one hosted application while their users, records, files, subscriptions and AI knowledge stay separated. Built with ASP.NET Core and React as a YH graduation project.

## Features
| | Feature | Status |
|---|---|---|
| 🏢 | Organisations, memberships, roles + permissions (RBAC), tenant switching | planned (phase 2) |
| 🔒 | Tenant isolation: `TenantId` + EF Core filters + SQL Server Row-Level Security, proven by negative tests | planned (phase 2) |
| 🔄 | Configurable business workflows, tasks, comments, activity history | planned (phase 3) |
| 📄 | Secure document storage (tenant-scoped, no public URLs) + background processing | planned (phase 4) |
| 💳 | Subscriptions + entitlements (Stripe test mode, signed idempotent webhooks) | planned (phase 5) |
| 🤖 | AI assistant: answers only from the company's own documents (tenant-scoped RAG) | planned (phase 6) |
| 📈 | OpenTelemetry, health checks, Docker, CI/CD, Azure deploy | planned (phases 1 + 7) |

## Tech stack
![C#](https://img.shields.io/badge/C%23-0b1020?style=flat-square&logo=csharp)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-0b1020?style=flat-square&logo=dotnet)
![EF Core](https://img.shields.io/badge/EF%20Core-0b1020?style=flat-square&logo=dotnet)
![SQL Server](https://img.shields.io/badge/SQL%20Server-0b1020?style=flat-square&logo=microsoftsqlserver)
![React](https://img.shields.io/badge/React-0b1020?style=flat-square&logo=react)
![TypeScript](https://img.shields.io/badge/TypeScript-0b1020?style=flat-square&logo=typescript)
![Docker](https://img.shields.io/badge/Docker-0b1020?style=flat-square&logo=docker)
![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-0b1020?style=flat-square&logo=githubactions)
![Playwright](https://img.shields.io/badge/Playwright-0b1020?style=flat-square&logo=playwright)

## Architecture
```mermaid
flowchart LR
    Web[React + TS] --> Api[ASP.NET Core API<br/>TenantContext + modules]
    Api --> Sql[(SQL Server)]
    Api --> Blob[(Object storage)]
    Api --> Worker[Background worker]
    Api --> Ext[Stripe / LLM]
```
More: [docs/design-overview.md](docs/design-overview.md) · decisions: [docs/adr/](docs/adr/README.md) · plan: [work/PLAN.md](work/PLAN.md).

## Quick start
Not yet: the solution is created in phase 1 (`docker compose up` will start API, web and SQL Server).
