# Design overview: Vaultline
**What:** the architecture of Vaultline in one page: parts, modules, data flow, solution layout. **Where:** docs/design-overview.md.
**2 steps behind:** source = architecture doc sections 4, 5, 14, 19 · decisions = [adr/](adr/README.md).

## Big picture (modular monolith)
```mermaid
flowchart LR
    Browser[Browser] --> Web[React + TypeScript<br/>vaultline-web]
    Web --> Api[ASP.NET Core API<br/>auth, TenantContext, modules]
    Api --> Sql[(SQL Server<br/>TenantId + RLS)]
    Api --> Blob[(Object storage<br/>tenant-scoped keys)]
    Api --> Queue[[Outbox / queue]]
    Queue --> Worker[Vaultline.Worker<br/>documents, webhooks, embeddings]
    Worker --> Sql
    Api --> Stripe[Stripe test mode]
    Api --> Llm[LLM provider<br/>behind an interface]
    Worker --> Vec[(Vector search<br/>filtered by tenant)]
```

## Modules (one backend, clear boundaries)
| Module | Owns | First phase |
|---|---|---|
| Identity | users, sign-in, invitations | 2 |
| Tenancy | tenants, memberships, roles, permissions, TenantContext | 2 |
| Workflows | workspaces, workflow definitions/instances, tasks, comments, activity | 3 |
| Documents | files, versions, processing status, secure download | 4 |
| Integrations | external connections, retries, idempotency | 4 |
| Billing | plans, subscriptions, entitlements, usage, webhooks | 5 |
| AI | knowledge sources, chunks, embeddings, conversations | 6 |
| Reporting | dashboards, analytics | 3 / 7 |

## The tenant rule (every request)
sign in → pick/resolve the active organisation → backend checks the membership → immutable `TenantContext` → permission check → data access filtered by `TenantId` (EF Core query filter + SQL Server RLS) → audit event.
Never trust a `TenantId` from the client. Background jobs, caches, file keys and AI retrieval carry the tenant too.

## Solution layout (start small, split later)
```
src/Vaultline.Api  src/Vaultline.BuildingBlocks  src/Modules/<Module>/{Domain,Application,Infrastructure}  src/Vaultline.Worker
frontend/vaultline-web   tests/{Vaultline.UnitTests,Vaultline.IntegrationTests,Vaultline.ArchitectureTests,e2e}
infrastructure/{docker,deployment}   docs/{adr,api}   docker-compose.yml
```
