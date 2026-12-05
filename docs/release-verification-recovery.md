# 🛡️ Release verification and recovery


> **What:** how an update (from Dependabot or anyone) travels from "new version exists" to production, which checks can stop it, who gets alerted, and how production goes back to a working version.
> **Origin:** first built for XPact (internship), then ported to C# for Vaultline (2026-12-05).
> **Where:** workflows in [`.github/workflows/`](../.github/workflows/), logic in [`ci/release/release.cs`](../ci/release/release.cs) (rules tested by its built-in `selftest`, 38 checks), branch setup in [`ci/release/setup-branches.ps1`](../ci/release/setup-branches.ps1).

**The rule in one line:**

```text
RESEARCH → UPDATE → TEST → VERIFY → RELEASE → MONITOR
→ ALERT (all three on any post-release issue) → ROLLBACK if needed → VERIFY RECOVERY → STABILIZE → BACKUP
```

---

## ⏪ Two steps behind

| Step | Idea | Plain words |
|---|---|---|
| −2 | A dependency update | Someone else's code changes inside Vaultline. Most updates are fine; a few break things. |
| −1 | A gate | Instead of trusting the update, make it pass independent checks before it may move one step closer to production. |

---

## 1. 🗺️ The picture

```mermaid
flowchart LR
  DB[Dependabot] -->|weekly + cooldown| SU[stable-update]
  DB -->|daily| FU[fast-update]
  SU -->|PR + Release gate| PA[pre-alpha]
  FU -->|PR + Release gate| PA
  PA -->|PR + Release gate| AL[alpha]
  AL -->|release-main.yml| MA[main = production]
  MA -. "copied BEFORE each release" .-> BI[(backup-incremental)]
  MA -. "after observation + approval" .-> BS[(backup-stable)]
  classDef prod fill:#1f6feb,color:#fff; classDef bak fill:#6e7681,color:#fff
  class MA prod; class BI,BS bak
```

| Branch | Role | Who writes it |
|---|---|---|
| `main` | Production | only `release-main.yml`, from `alpha` |
| `alpha` | Release candidate | PR from `pre-alpha` |
| `pre-alpha` | Integration and verification | PRs from update lanes and feature branches |
| `stable-update` | Researched, cooled-down updates | Dependabot (stable lane) |
| `fast-update` | Early updates, to find problems sooner | Dependabot (fast lane) |
| `backup-incremental` | Production as it was right before the last release | `release-main.yml` only |
| `backup-stable` | Last release approved as stable | `promote-stable.yml` only |

> ⚠️ **Architectural rule:** the update lanes feed pre-alpha only. Nothing jumps a step: [`promotion-guard.yml`](../.github/workflows/promotion-guard.yml) blocks any other pull request.

---

## 2. 🐢🐇 Two update strategies

| | 🐢 Stable lane | 🐇 Fast lane |
|---|---|---|
| Branch | `stable-update` | `fast-update` |
| Schedule | weekly (Monday) | daily |
| Cooldown | patch 7 days · minor 14 · major 30 | none |
| Purpose | move from one proven version to the next | see breakage early |
| Checks | the same Release gate | the same Release gate (never bypassed) |

"Stable" does not mean "old". It means a version has been public long enough for others to find its bugs, and then **we pin it**: `npm ci` and the lock files keep exactly the tested versions until the next approved update.

<details><summary>Example: a package goes 7.18.5 → 7.18.7</summary>

1. 7.18.7 is published. The fast lane opens a PR into `fast-update` the next day; the stable lane waits 7 days (patch cooldown).
2. Read the changelog in the PR (Dependabot links it): bug fix? security fix?
3. The Release gate runs on the PR. Green → merge into the lane.
4. Lane → `pre-alpha` PR → gate again → `alpha` → release.
5. `package-lock.json` keeps 7.18.7 until the next approved update.
</details>

> ℹ️ Dependabot **security** updates ignore `target-branch` and always target the default branch. The guard blocks them there; re-target that PR to `pre-alpha`.

---

## 3. ✅ The Release gate: five independent verifiers

[`verify.yml`](../.github/workflows/verify.yml) runs on every PR into the protected branches. Its last job, **Release gate**, is the one required check.

| Stage | Verifier | What it proves | Today |
|---|---|---|---|
| 1 | GitHub Actions | `dotnet build` + `dotnet test`, frontend `npm ci` + build | ⚪ skipped until the solution exists (phase 1) |
| 2 | SonarQube | quality gate (bugs, smells, security hotspots) | ⚪ skipped until `SONAR_TOKEN` exists |
| 3 | Tenant isolation | `Category=TenantIsolation` tests: Tenant A cannot read, change, delete, download or search Tenant B. **Zero tests = failure.** | ⚪ skipped until the solution exists |
| 4 | Regression and security | NuGet + npm known vulnerabilities, Playwright e2e | ⚪ skipped until the solution exists |
| 5 | Online staging | `/health` answers `Healthy` in time | ⚪ skipped until `STAGING_URL` exists |

A **skipped** stage is shown as ⚪ skipped, never as passed. A failed or cancelled stage closes the gate.

<details><summary>Why most stages say skipped today</summary>

Vaultline has no code yet (plan phase 1). A `detect` job checks whether `Vaultline.sln`, `frontend/vaultline-web` and `tests/e2e` exist; a stage without its code is skipped and the gate shows ⚪ skipped. The release-rules self-test always runs.
</details>

---

## 4. 📧 Three alert categories (and only three)

Alerts are **GitHub issues** with a label. GitHub e-mails everyone who watches the repository, so each issue is one e-mail. No mail server or password is needed.

| Alert | Label | Before release | After release |
|---|---|---|---|
| 📧 1 BUILD ALERT | `alert:build` | Stage 1 failed | recovery build or rollback artifact problem |
| 📧 2 VERIFICATION ALERT | `alert:verification` | Stage 2, 3 or 4 failed | production synthetic or tenant check failed |
| 📧 3 PRODUCTION ALERT | `alert:production` | Stage 5 (staging) failed | site/API down, slow, rollback started/failed/completed |

```mermaid
flowchart TD
  F{Where was it found?} -->|before release| ONE[one alert: its own category]
  F -->|after release, ANY check| ALL[all three alerts]
  ALL --> ID[same incident ID in all three]
  ID --> NS[repeated failing probes: no new mails]
  NS --> SC[new mail only when the state changes:<br/>rollback started · failed · recovered]
```

Every alert carries, where known: incident ID, repository, environment, branch, release, commit, PR, detection time, failed check, error summary, log links, rollback decision and recovery status, plus a recommended next action.

<details><summary>Example (dry run, nothing sent)</summary>

```text
dotnet run ci/release/release.cs -- alert --phase post --category production \
  --check "post-release monitor" --summary "HTTP 503 on /health" \
  --environment production --release v1.5.1 --dry-run

create [INC-…] Vaultline BUILD ALERT: post-release monitor (post-release)
create [INC-…] Vaultline VERIFICATION ALERT: post-release monitor (post-release)
create [INC-…] Vaultline PRODUCTION ALERT: post-release monitor (post-release)
```
</details>

---

## 5. 🚀 Release procedure (alpha → main)

[`release-main.yml`](../.github/workflows/release-main.yml), started by hand, and a reviewer approves the `production` environment.

| # | Step | Guard |
|---|---|---|
| 1 | Freeze the candidate | must be the head of `alpha`; main must already be inside alpha (so the tested tree is the released tree) |
| 2 | Final production checks | the full Release gate again, on that exact commit |
| 3 | Back up main | `main` → `backup-incremental`, then read it back and compare the commit |
| 4 | Merge | `alpha` → `main` with a **merge commit**; abort if the tree differs from the verified commit |
| 5 | Release artifact | tag `vX.Y.Z`, GitHub release with source archive + `SHA256SUMS` (immutable) |
| 6 | Deploy | `DEPLOY_WEBHOOK` if set; otherwise a clear "deploy by hand" notice |
| 7 | Online verification | production checks; failure → all three alerts, rollback if `AUTO_ROLLBACK=true` |

`backup-stable` is **not** moved here.

---

## 6. 🔭 After release: monitor, recover, stabilize

```mermaid
sequenceDiagram
  participant M as Monitor (every 15 min)
  participant P as Production
  participant I as Incident (3 alerts)
  participant R as Rollback
  M->>P: /health, response time
  P-->>M: failure
  M->>I: open incident, send all three alerts
  M->>R: start (only if AUTO_ROLLBACK=true, once per incident)
  R->>R: attempt 1 = previous release (checksum, deploy, health)
  R->>R: attempt 2 = stable release, if attempt 1 fails
  R->>I: rollback started / failed / recovered
  M->>I: healthy again → close as recovered
```

| Workflow | Does |
|---|---|
| [`post-release-monitor.yml`](../.github/workflows/post-release-monitor.yml) | checks production every 15 minutes; groups repeats into one incident |
| [`rollback.yml`](../.github/workflows/rollback.yml) | redeploys an earlier **release artifact** after checking its SHA-256; never merges a backup branch |
| [`promote-stable.yml`](../.github/workflows/promote-stable.yml) | moves `backup-stable` only after the observation period (`OBSERVATION_HOURS`, default 72), with no open `release-blocking` incident, a green monitor and a reviewer |

**Incremental backup over time:**

| Event | main | backup-incremental | backup-stable |
|---|---|---|---|
| first release | 1.0 | 1.0 | 1.0 |
| release 1.1 | 1.1 | 1.0 | 1.0 |
| release 1.2 | 1.2 | 1.1 | 1.0 |
| 1.2 approved as stable | 1.2 | 1.1 | 1.2 |

---

## 7. ⚙️ Turning it on (checklist)

- [ ] Review this branch locally (nothing is committed yet).
- [ ] `.\ci\release\setup-branches.ps1` → read the plan; `-Apply` only by a repo admin.
- [ ] Settings → Environments → `production`: add required reviewers.
- [ ] Variables: `STAGING_URL`, `PRODUCTION_URL`, `AUTO_ROLLBACK` (`true`/`false`), `OBSERVATION_HOURS`, `SONAR_ORGANIZATION`.
- [ ] Secrets: `SONAR_TOKEN` (SonarCloud), `DEPLOY_WEBHOOK` (optional; without it deploy and rollback stop at "deploy by hand").
- [ ] Watch the repository (or the `incident` label) to receive the alert e-mails.
- [ ] Main protection requires PRs, so `release-main.yml` needs a bypass to push the release merge (a GitHub App token in the ruleset bypass list).
- [ ] Keep an **independent backup** of the repository outside GitHub (backup branches do not survive loss of the repository).

<details><summary>Known limits (not yet proven)</summary>

- The workflows are syntax-checked locally (YAML parse + job references) but have **not run on GitHub** yet.
- No deploy target yet (plan phase 7: Docker + Azure); deploy and rollback wait for `DEPLOY_WEBHOOK`.
- Canary releases (5 → 25 → 50 → 100 % traffic) need a traffic splitter; optional, not built.
- Code rollback does not roll back data. Vaultline WILL have SQL Server: EF Core migrations must be backward compatible (expand → migrate → contract) so a rollback keeps working; write an ADR before the first migration.
</details>

## Run the logic locally

```powershell
dotnet run ci/release/release.cs -- selftest                                   # 38 checks
dotnet run ci/release/release.cs -- guard --base main --head fast-update       # BLOCKED
dotnet run ci/release/release.cs -- health --url http://localhost:8080 --check "/health=Healthy"
dotnet run ci/release/release.cs -- rollback-plan --current v1.5.1 --stable v1.4.0 --tags v1.4.0,v1.5.0,v1.5.1
```
