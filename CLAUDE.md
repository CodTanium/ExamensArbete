# CLAUDE.md: ExamensArbete / Vaultline (project rules)

Project-only rules. When this folder sits inside the owner's workspace, `../CLAUDE.md` applies too.
Vaultline = multi-tenant SaaS platform (ASP.NET Core .NET 10 + React/TypeScript + SQL Server), the owner's YH graduation project.
Source of truth for scope: [work/source/NEXUS_Graduation_Project_Architecture.txt](work/source/NEXUS_Graduation_Project_Architecture.txt) (never edit it; it is the owner's baseline).

## Build / test / run (planned layout, see docs/design-overview.md; fill in when the solution exists)
- Build: `dotnet build Vaultline.sln` · frontend: `npm --prefix frontend/vaultline-web run build`
- Tests (smoke): `dotnet test tests/Vaultline.UnitTests` · Tests (full): `dotnet test Vaultline.sln` + `npx playwright test` (tests/e2e)
- Run: `docker compose up` (API, web, SQL Server, worker)

## Project rules
- **Tenant isolation is a security boundary.** Every tenant-owned entity has `TenantId`; the tenant comes from the validated membership, never from a client-sent id. Every new endpoint gets a negative test (Tenant A cannot read/change/delete/download/search Tenant B).
- Build order = MVP priority (architecture doc section 25): identity + tenancy + security tests before business features; AI and billing last.
- Modular monolith: module boundaries enforced by architecture tests; no microservices unless an ADR justifies it.
- Every important trade-off = an ADR in `docs/adr/`.
- Secrets never in git: `.env.example` with placeholders only; Stripe/LLM keys via user secrets or environment.
- A feature is "done" only with a passing test; CV/README claims only for implemented + tested features.
- Employer fit: each slice notes which employer requirement it proves in [work/EMPLOYER-FIT.md](work/EMPLOYER-FIT.md).
