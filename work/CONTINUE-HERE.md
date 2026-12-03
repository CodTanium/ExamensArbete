# Continue here
**What:** where Vaultline stands and the next step, for the next session. **Where:** work/CONTINUE-HERE.md.
**2 steps behind:** project created 2026-12-03 from the owner's architecture doc + employer list (work/source/) · owner: "go with the recommended options everywhere".

**Now (2026-12-03):** planning done: [PLAN.md](PLAN.md) (20 weeks, 7 phases), [ADRs](../docs/adr/README.md) (10, accepted), [design overview](../docs/design-overview.md), [employer fit](EMPLOYER-FIT.md). No code yet; no commit yet (git on `pre-alpha`, commit when the owner asks).

**Next:** phase 1 week 1
1. Pick the target customer + the one business workflow (suggestion: a small consultancy managing client projects: workspace → workflow → tasks → documents).
2. Solution skeleton: `dotnet new` for Vaultline.Api, Vaultline.BuildingBlocks, Vaultline.Worker, xUnit test projects; `npm create vite` for frontend/vaultline-web (React + TS). Ask before adding NuGet/npm packages (workspace rule).
3. `docker-compose.yml` with SQL Server, `.env.example`, GitHub Actions build + test.
