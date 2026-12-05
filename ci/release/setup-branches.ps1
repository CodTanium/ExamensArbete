<#
.SYNOPSIS
  Phase 1 of docs/release-verification-recovery.md (Vaultline): create the long-lived branches and their
  protection on GitHub. DRY RUN by default: it only prints what it would do.

.EXAMPLE
  .\ci\release\setup-branches.ps1                       # print the plan, change nothing
  .\ci\release\setup-branches.ps1 -Repo OWNER/vaultline -Apply   # really do it (repo admin only)
#>
param(
    [string]$Repo = 'OWNER/vaultline',
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'

# branch -> (created from, required checks)
$plan = [ordered]@{
    'alpha'              = @('pre-alpha', @('Release gate', 'Promotion guard'))
    'stable-update'      = @('pre-alpha', @('Release gate', 'Promotion guard'))
    'fast-update'        = @('pre-alpha', @('Release gate', 'Promotion guard'))
    'backup-incremental' = @('main',             @())
    'backup-stable'      = @('main',             @())
}
$protectExisting = [ordered]@{
    'main'             = @('Release gate', 'Promotion guard')
    'pre-alpha' = @('Release gate', 'Promotion guard')
}

function Invoke-Step([string]$What, [scriptblock]$Do) {
    if ($Apply) { Write-Host "DO   $What"; & $Do } else { Write-Host "PLAN $What" }
}

function Set-Protection([string]$Branch, [string[]]$Checks, [bool]$BackupOnly) {
    $body = @{
        required_status_checks        = if ($Checks.Count) { @{ strict = $true; contexts = $Checks } } else { $null }
        enforce_admins                = $false
        required_pull_request_reviews = if ($BackupOnly) { $null } else { @{ required_approving_review_count = 1 } }
        restrictions                  = $null
        allow_force_pushes            = $BackupOnly      # backups are moved by the release workflows
        allow_deletions               = $false
        required_linear_history       = $false           # merge commits, never squash
    } | ConvertTo-Json -Depth 5 -Compress
    $what = "protect $Branch (checks: $(if ($Checks) { $Checks -join ', ' } else { 'none' }); " +
            "$(if ($BackupOnly) { 'no PRs, workflow writes only' } else { '1 review, PR only' }))"
    Invoke-Step $what { $body | gh api -X PUT "repos/$Repo/branches/$Branch/protection" --input - | Out-Null }
}

Write-Host "Repository: $Repo   Mode: $(if ($Apply) { 'APPLY' } else { 'DRY RUN (add -Apply to change GitHub)' })`n"
foreach ($b in $plan.Keys) {
    $from = $plan[$b][0]
    Invoke-Step "create $b from $from (skipped if it exists)" {
        $sha = gh api "repos/$Repo/git/ref/heads/$from" -q .object.sha
        gh api "repos/$Repo/git/ref/heads/$b" 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) { gh api -X POST "repos/$Repo/git/refs" -f ref="refs/heads/$b" -f sha=$sha | Out-Null }
    }
    Set-Protection $b $plan[$b][1] ($b -like 'backup-*')
}
foreach ($b in $protectExisting.Keys) { Set-Protection $b $protectExisting[$b] $false }

Invoke-Step 'create environment "production" (add required reviewers in Settings -> Environments)' {
    gh api -X PUT "repos/$Repo/environments/production" | Out-Null
}
Write-Host "`nStill by hand (Settings): reviewers on 'production'; variables STAGING_URL, PRODUCTION_URL,"
Write-Host "AUTO_ROLLBACK, OBSERVATION_HOURS, SONAR_ORGANIZATION; secrets SONAR_TOKEN, DEPLOY_WEBHOOK (optional)."
