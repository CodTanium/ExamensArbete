# Plan: ExamensArbete (Vaultline)
**What:** the living plan and TODO for Vaultline, the multi-tenant SaaS graduation project. **Where:** work/PLAN.md. Update on every status change.
**2 steps behind:** source = [work/source/NEXUS_Graduation_Project_Architecture.txt](source/NEXUS_Graduation_Project_Architecture.txt) (sections 20 roadmap, 22 acceptance, 25 MVP priority) · owner 2026-12-03: "go with the recommended options everywhere".

## Setup
| Step | Status |
|---|---|
| Project created from the template (`project ExamensArbete`), owner's files kept in work/source/ | ✅ 2026-12-03 |
| Plan, ADR-001..010, design overview, employer fit written from the architecture doc | ✅ 2026-12-03 |
| Build + smoke test command in CLAUDE.md (real, once the solution exists) | [ ] |
| Baseline recorded (work/baseline/) | [ ] |
| GitHub repo + labels/milestones (work/github/) | [ ] |

## Roadmap: 20 weeks (doc section 20)
**Phase 1: discovery and foundations (weeks 1-2)**
- [ ] Target customer + one concrete business workflow chosen
- [ ] Functional + non-functional requirements (docs/requirements.md)
- [ ] Architecture diagram + ADRs reviewed
- [ ] Solution skeleton: Vaultline.Api, Vaultline.BuildingBlocks, Vaultline.Worker, frontend/vaultline-web (Vite + React + TS), tests/
- [ ] docker-compose.yml (API, web, SQL Server), .env.example
- [ ] CI: GitHub Actions build + test on every push (release gate, Dependabot lanes, alerts, rollback written 2026-12-05: [docs/release-verification-recovery.md](../docs/release-verification-recovery.md); selftest 38/38; not run on GitHub yet; stages skip until the solution exists)

**Phase 2: identity and multi-tenancy (weeks 3-5)**
- [ ] Registration + sign-in (ASP.NET Core Identity)
- [ ] Tenant creation, membership, invitations
- [ ] Tenant switching + validated TenantContext (middleware)
- [ ] Roles + permissions (RBAC), deny by default
- [ ] EF Core global query filters on tenant-owned entities
- [ ] Cross-tenant negative integration tests (A cannot see B)

**Phase 3: core business workflows (weeks 6-9)**
- [ ] Workspaces, workflow definitions/instances, tasks, status transitions
- [ ] React screens for the main journeys
- [ ] Comments + activity history (audit)
- [ ] Validation, pagination, OpenAPI docs
- [ ] Playwright e2e for the core flow

**Phase 4: documents and integrations (weeks 10-12)**
- [ ] Secure upload/download (tenant-scoped storage keys, no public URLs)
- [ ] Document metadata + processing status
- [ ] Background worker (+ outbox)
- [ ] One external integration with retry + idempotency

**Phase 5: subscriptions and entitlements (weeks 13-14)**
- [ ] Plans + limits, EntitlementService
- [ ] Stripe test mode checkout, signed + idempotent webhooks
- [ ] Limits enforced in backend services

**Phase 6: AI knowledge assistant (weeks 15-17)**
- [ ] Text extraction, chunking, embeddings
- [ ] Tenant-scoped retrieval (filter in the retrieval layer, not the prompt)
- [ ] Answers with source references; usage limits
- [ ] Security test: Tenant A's question never retrieves Tenant B's chunks

**Phase 7: hardening and presentation (weeks 18-20)**
- [ ] Tenant-isolation test suite + report (reports/)
- [ ] OpenTelemetry, health/readiness checks, structured logs
- [ ] Docker + cloud deployment (Azure), performance fixes from measurements
- [ ] README, architecture + ER diagrams, API docs, demo tenants, demo video, employer presentation

## Done when
The 16 acceptance criteria of doc section 22 are each proven by a test or a demo step (table in docs/test-matrix.md as the code grows).
