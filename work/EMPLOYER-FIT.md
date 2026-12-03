# Employer fit: what Vaultline proves to each target employer
**What:** the owner's 6 target employers (Malmö/Lund), the skills each asks for, and where Vaultline shows them. **Where:** work/EMPLOYER-FIT.md.
**2 steps behind:** source = [work/source/1.png](source/1.png) (owner, 2026-12-03) · plan = [PLAN.md](PLAN.md). Mark a cell ✅ only when the feature is built and tested.

| Employer | They ask for | Where Vaultline shows it | Status |
|---|---|---|---|
| Sopra Steria (.NET, Malmö) | C#, ASP.NET Core, REST APIs, EF Core, SQL Server, React/Angular, Azure/AWS, Docker, CI/CD | the whole backend + React app (phases 1-3), Docker Compose, GitHub Actions, Azure deploy (phase 7) | planned |
| Qronos (.NET & AI, Malmö) | C#, Azure, SQL, integrations, testing, pull requests, troubleshooting, AI agents and RAG | tenant-scoped RAG assistant (phase 6), external integration with retries (phase 4), PR workflow, OpenTelemetry diagnostics | planned |
| Alfa Laval (C#/.NET, Lund) | APIs, Azure, Git, CI/CD, AI agents, GDPR, analytics and ETL/ELT | versioned REST API, CI/CD, audit logs + data minimisation (GDPR), reporting/analytics module, document processing pipeline | planned |
| CGI (Full Stack) | React/Angular, TypeScript, Next.js, Terraform, GitHub Actions, cloud and databases | React + TypeScript frontend, GitHub Actions, infrastructure as code (Terraform for the Azure deploy, phase 7) | planned |
| Debageri (Senior .NET Azure) | EF Core, SQL Server, Azure Functions, Cosmos DB, DDD, CQRS, event sourcing, Terraform | DDD modules (Domain/Application/Infrastructure), CQRS-style handlers, outbox + activity events, SQL Server RLS; optional: worker as Azure Function | planned |
| Öresund IT (Full Stack, Malmö) | unit testing, cloud, CI/CD, Git, C#/.NET, SQL, REST, agile development | xUnit + integration + Playwright tests, CI, sprint-style weekly slices in PLAN.md | planned |

## Gaps worth closing (cheap additions)
- **Terraform** (CGI, Debageri): describe the Azure resources in `infrastructure/` as Terraform instead of clicking them.
- **Azure Functions / Cosmos DB** (Debageri): optional; only if an ADR finds a real use (e.g. usage-meter ingestion). Do not add for show (doc risk: "too many technologies").
- **Angular / Next.js**: React covers the frontend requirement; mention transferable skills instead of building twice.
