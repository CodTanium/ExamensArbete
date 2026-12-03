<#
build-site.ps1 - the Vaultline project website (owner 2026-12-03: "make a website for my exam work, with the .txt in it").
Date: 2026-12-03 - Background: the architecture document is the project's description; the site renders ALL of it
(every section, list, SQL and folder tree) plus a header, an architecture diagram, the roadmap and the employer fit.
Re-run after editing the .txt: the site follows the text. No packages, one self-contained HTML file.
  .\tools\build-site.ps1          -> website\index.html
  .\tools\build-site.ps1 -Open    -> and open it in the browser
#>
param([switch]$Open)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'work\source\NEXUS_Graduation_Project_Architecture.txt'
$fit = Join-Path $root 'work\EMPLOYER-FIT.md'
$out = Join-Path $root 'website\index.html'
# the project is called Vaultline (owner 2026-12-03); the original text still says NEXUS: renamed while reading, the source stays untouched
$lines = [IO.File]::ReadAllLines($src, [Text.Encoding]::UTF8) | ForEach-Object { $_.Replace('NEXUS', 'Vaultline').Replace('Nexus', 'Vaultline').Replace('nexus', 'vaultline') }
function ConvertTo-Html5([string]$s) { [Net.WebUtility]::HtmlEncode($s) }
function Format-Title([string]$s) { $x = (Get-Culture).TextInfo.ToTitleCase(($s -replace '^\d+\.\s*', '').ToLower()); foreach ($p in @(@('Api','API'),@('Ai ','AI '),@('(Adrs)','(ADRs)'),@('Mvp','MVP'),@('Rag','RAG'),@(' Cv ',' CV '),@('Devops','DevOps'),@(' And ',' and '),@(' To ',' to '),@(' For ',' for '),@(' Or ',' or '),@(' A ',' a '),@(' The ',' the '))) { $x = $x.Replace($p[0], $p[1]) }; $x }
function Slug([string]$s) { (($s.ToLower() -replace '[^a-z0-9]+', '-').Trim('-')) }

# ---- 1. split the text into sections: a title line followed by a ==== line
$sections = New-Object System.Collections.Generic.List[object]
$cur = $null
for ($i = 0; $i -lt $lines.Count; $i++) {
    $l = $lines[$i].TrimEnd()
    if ($i + 1 -lt $lines.Count -and $lines[$i + 1] -match '^={3,}\s*$' -and $l.Trim() -ne '') {
        $cur = [pscustomobject]@{ Title = $l.Trim(); Body = New-Object System.Collections.Generic.List[string] }
        $sections.Add($cur); $i++; continue
    }
    if ($cur) { $cur.Body.Add($l) }
}

# ---- 2. render one section body: lists, sub-headings, code blocks, ADR fields, paragraphs
function Render($body) {
    $sb = New-Object Text.StringBuilder
    $list = $null; $code = $null
    function Close() { if ($script:list) { [void]$sb.Append("</$($script:list)>"); $script:list = $null } }
    $script:list = $null
    for ($k = 0; $k -lt $body.Count; $k++) {
        $l = $body[$k]; $t = $l.Trim()
        $isCode = ($l -match '^\s{2,}\S' -and $t -notmatch '^- ') -or $t -match '^(CREATE TABLE|\);|Vaultline/|Browser$)' -or ($code -ne $null -and $t -ne '' -and $t -notmatch '^[A-Z][a-z].*[a-z]\.$')
        if ($t -match '^(CREATE TABLE|Vaultline/|Browser$)') { $isCode = $true }
        if ($isCode -and $t -ne '') {
            Close
            if ($code -eq $null) { $code = New-Object System.Collections.Generic.List[string] }
            $code.Add($l); continue
        }
        if ($code -ne $null) {
            if ($t -eq '' -and $k + 1 -lt $body.Count -and ($body[$k + 1] -match '^\s{2,}\S' -or $body[$k + 1].Trim() -match '^CREATE TABLE')) { $code.Add(''); continue }
            [void]$sb.Append('<pre><code>' + (ConvertTo-Html5 ($code -join "`n")) + '</code></pre>'); $code = $null
        }
        if ($t -eq '') { Close; continue }
        if ($t -match '^- (.*)$') { if ($script:list -ne 'ul') { Close; [void]$sb.Append('<ul>'); $script:list = 'ul' }; [void]$sb.Append('<li>' + (ConvertTo-Html5 $matches[1]) + '</li>'); continue }
        if ($t -match '^(\d+)\. (.*)$') { if ($script:list -ne 'ol') { Close; [void]$sb.Append('<ol>'); $script:list = 'ol' }; [void]$sb.Append('<li>' + (ConvertTo-Html5 $matches[2]) + '</li>'); continue }
        Close
        if ($t -match '^ADR-(\d{3}): (.*)$') { [void]$sb.Append("<div class='adr'><span class='adr-no'>ADR-$($matches[1])</span><h4>" + (ConvertTo-Html5 $matches[2]) + '</h4>'); continue }
        if ($t -match '^(Decision|Reason|Trade-off|Risk|Control):\s*(.*)$') {
            $cls = $matches[1].ToLower()
            [void]$sb.Append("<p class='kv $cls'><b>$($matches[1])</b> " + (ConvertTo-Html5 $matches[2]) + '</p>')
            if ($matches[1] -eq 'Trade-off') { [void]$sb.Append('</div>') }
            continue
        }
        if ($t -match '^(Phase \d+ .*)$') { [void]$sb.Append("<h3 class='phase'>" + (ConvertTo-Html5 $t) + '</h3>'); continue }
        $next = if ($k + 1 -lt $body.Count) { $body[$k + 1].Trim() } else { '' }
        if ($t.Length -lt 60 -and $t -notmatch '[.:]$' -and ($next -match '^- ' -or $next -match '^\d+\. ')) { [void]$sb.Append('<h3>' + (ConvertTo-Html5 $t) + '</h3>'); continue }
        if ($t -match ':$' -and $t.Length -lt 70) { [void]$sb.Append("<p class='lead'>" + (ConvertTo-Html5 $t) + '</p>'); continue }
        if ($t -match '^"(.*)"$') { [void]$sb.Append('<blockquote>' + (ConvertTo-Html5 $matches[1]) + '</blockquote>'); continue }
        [void]$sb.Append('<p>' + (ConvertTo-Html5 $t) + '</p>')
    }
    Close
    if ($code -ne $null) { [void]$sb.Append('<pre><code>' + (ConvertTo-Html5 ($code -join "`n")) + '</code></pre>') }
    $sb.ToString()
}

# ---- 3. employer fit table from work/EMPLOYER-FIT.md
$fitRows = ''
if (Test-Path $fit) {
    foreach ($r in [IO.File]::ReadAllLines($fit, [Text.Encoding]::UTF8)) {
        if ($r -match '^\| (?!Employer|---)([^|]+)\|([^|]+)\|([^|]+)\|([^|]+)\|') {
            $fitRows += "<tr><td class='emp'>$(ConvertTo-Html5 $matches[1].Trim())</td><td>$(ConvertTo-Html5 $matches[2].Trim())</td><td>$(ConvertTo-Html5 $matches[3].Trim())</td><td><span class='pill'>$(ConvertTo-Html5 $matches[4].Trim())</span></td></tr>"
        }
    }
}

# ---- 4. page
$intro = $sections | Where-Object { $_.Title -match '^(Document purpose|Important scope note)$' }
$main = $sections | Where-Object { $_.Title -notmatch '^(Document purpose|Important scope note)$' }
$nav = ($main | ForEach-Object { $n = $_.Title -replace '^\d+\.\s*', ''; "<a href='#$(Slug $_.Title)'>$(ConvertTo-Html5 (Format-Title $_.Title))</a>" }) -join ''
$body = ($main | ForEach-Object { "<section id='$(Slug $_.Title)'><h2><span class='no'>$(ConvertTo-Html5 ($_.Title -replace '^(\d+)\..*$', '$1'))</span>$(ConvertTo-Html5 (Format-Title $_.Title))</h2>$(Render $_.Body)</section>" }) -join "`n"
$introHtml = ($intro | ForEach-Object { "<div class='note'><b>$(ConvertTo-Html5 $_.Title)</b>$(Render $_.Body)</div>" }) -join ''
$phases = @(('1', 'Discovery + foundations', 'w1-2'), ('2', 'Identity + multi-tenancy', 'w3-5'), ('3', 'Core workflows', 'w6-9'), ('4', 'Documents + integrations', 'w10-12'), ('5', 'Subscriptions', 'w13-14'), ('6', 'AI assistant', 'w15-17'), ('7', 'Hardening + demo', 'w18-20'))
$road = ($phases | ForEach-Object { "<div class='ph'><div class='ph-no'>$($_[0])</div><div class='ph-t'>$(ConvertTo-Html5 $_[1])</div><div class='ph-w'>$($_[2])</div></div>" }) -join ''
$built = (Get-Date -Format 'yyyy-MM-dd HH:mm')

$html = @"
<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Vaultline - Multi-Tenant SaaS Platform (YH graduation project)</title>
<style>
:root{--bg:#0b1020;--panel:#121a33;--panel2:#18223f;--line:#263259;--text:#e6eaf5;--dim:#9aa6c7;--acc:#22d3ee;--acc2:#a78bfa;--warn:#f59e0b;--ok:#34d399;--bad:#f43f5e}
*{box-sizing:border-box}html{scroll-behavior:smooth}body{margin:0;background:var(--bg);color:var(--text);font:16px/1.65 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
a{color:var(--acc);text-decoration:none}a:hover{text-decoration:underline}
header.hero{padding:72px 24px 56px;text-align:center;background:radial-gradient(1200px 500px at 50% -10%,rgba(34,211,238,.18),transparent),radial-gradient(800px 400px at 85% 10%,rgba(167,139,250,.16),transparent);border-bottom:1px solid var(--line)}
.kicker{letter-spacing:.2em;text-transform:uppercase;color:var(--acc);font-size:13px;font-weight:600}
h1{font-size:clamp(40px,7vw,76px);margin:.15em 0 .1em;letter-spacing:.04em;background:linear-gradient(90deg,#fff,#a5f3fc 45%,#c4b5fd);-webkit-background-clip:text;background-clip:text;color:transparent}
.sub{font-size:20px;color:var(--dim);max-width:780px;margin:0 auto}
.chips{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;margin-top:28px}.chip{border:1px solid var(--line);background:var(--panel);padding:6px 12px;border-radius:999px;font-size:13px;color:var(--dim)}
.wrap{display:grid;grid-template-columns:260px 1fr;gap:40px;max-width:1240px;margin:0 auto;padding:40px 24px}
nav{position:sticky;top:20px;align-self:start;max-height:calc(100vh - 40px);overflow:auto;font-size:14px;border-left:1px solid var(--line);padding-left:16px}
nav a{display:block;color:var(--dim);padding:3px 0}nav a:hover{color:var(--text);text-decoration:none}
nav .navh{font-size:12px;letter-spacing:.15em;text-transform:uppercase;color:var(--acc);margin:0 0 8px}
main{min-width:0}section{background:var(--panel);border:1px solid var(--line);border-radius:16px;padding:28px 32px;margin-bottom:22px}
h2{margin:0 0 14px;font-size:24px;display:flex;align-items:center;gap:12px}h2 .no{display:inline-grid;place-items:center;min-width:34px;height:34px;border-radius:10px;background:linear-gradient(135deg,var(--acc),var(--acc2));color:#0b1020;font-size:15px;font-weight:800}
h3{margin:22px 0 6px;font-size:17px;color:#c7d2fe}h3.phase{color:var(--acc)}h4{margin:2px 0 8px}
ul,ol{padding-left:22px;margin:6px 0 12px}li{margin:3px 0}li::marker{color:var(--acc)}
pre{background:#070b17;border:1px solid var(--line);border-radius:12px;padding:16px 18px;overflow:auto;font:13px/1.5 ui-monospace,Consolas,monospace;color:#c7f9ff}
blockquote{margin:12px 0;padding:14px 18px;border-left:3px solid var(--acc2);background:var(--panel2);border-radius:8px;font-style:italic;color:#ddd6fe}
p.lead{font-weight:600;color:#c7d2fe;margin:14px 0 4px}
.adr{background:var(--panel2);border:1px solid var(--line);border-radius:12px;padding:14px 18px;margin:12px 0}.adr-no{font:700 12px ui-monospace,monospace;color:var(--acc);letter-spacing:.1em}
.kv{margin:4px 0}.kv b{display:inline-block;min-width:92px;color:var(--dim);font-weight:600}.kv.risk b{color:var(--bad)}.kv.control b{color:var(--ok)}
.note{background:rgba(245,158,11,.08);border:1px solid rgba(245,158,11,.35);border-radius:12px;padding:14px 18px;margin:0 0 14px;color:#fde68a}.note p{margin:6px 0 0}
.grid2{display:grid;grid-template-columns:1fr 1fr;gap:22px}
.card h2{font-size:20px}
.road{display:grid;grid-template-columns:repeat(7,1fr);gap:8px;margin-top:8px}.ph{background:var(--panel2);border:1px solid var(--line);border-radius:12px;padding:12px;text-align:center}
.ph-no{width:30px;height:30px;margin:0 auto 6px;border-radius:50%;display:grid;place-items:center;background:linear-gradient(135deg,var(--acc),var(--acc2));color:#0b1020;font-weight:800}.ph-t{font-size:13px;font-weight:600}.ph-w{font-size:12px;color:var(--dim)}
table{width:100%;border-collapse:collapse;font-size:14px}th,td{text-align:left;padding:10px 10px;border-bottom:1px solid var(--line);vertical-align:top}th{color:var(--dim);font-weight:600}td.emp{font-weight:600;white-space:nowrap}
.pill{font-size:12px;padding:2px 9px;border-radius:999px;background:rgba(245,158,11,.15);color:#fcd34d;border:1px solid rgba(245,158,11,.35)}
svg text{font-family:system-ui,"Segoe UI",sans-serif}
footer{text-align:center;color:var(--dim);font-size:13px;padding:30px 20px 50px}
@media(max-width:900px){.wrap{grid-template-columns:1fr}nav{display:none}.grid2{grid-template-columns:1fr}.road{grid-template-columns:repeat(2,1fr)}}
</style></head><body>
<header class="hero">
  <div class="kicker">Advanced YH graduation project</div>
  <h1>Vaultline</h1>
  <p class="sub">A secure, multi-tenant SaaS platform: many companies in one hosted application, their users, records, files, subscriptions and AI knowledge strictly separated.</p>
  <div class="chips"><span class="chip">C# · ASP.NET Core · .NET 10</span><span class="chip">React · TypeScript</span><span class="chip">SQL Server · EF Core · RLS</span><span class="chip">Docker · GitHub Actions · Azure</span><span class="chip">Tenant-scoped RAG</span><span class="chip">OpenTelemetry</span><span class="chip">Status: planning</span></div>
</header>
<div class="wrap">
<nav><div class="navh">Overview</div><a href="#architecture">Architecture diagram</a><a href="#roadmap">Roadmap</a><a href="#employers">Employer fit</a><div class="navh" style="margin-top:14px">The full description</div>$nav</nav>
<main>
$introHtml
<section id="architecture" class="card"><h2><span class="no">A</span>Architecture at a glance</h2>
<p>One deployable backend (modular monolith) behind a React frontend. Every request runs in a validated tenant context; data, files, caches, jobs and AI retrieval are all scoped to the tenant.</p>
<svg viewBox="0 0 960 360" width="100%" role="img" aria-label="Vaultline architecture">
 <defs><marker id="ar" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto"><path d="M0,0L10,5L0,10z" fill="#22d3ee"/></marker>
 <linearGradient id="g" x1="0" x2="1"><stop offset="0" stop-color="#22d3ee"/><stop offset="1" stop-color="#a78bfa"/></linearGradient></defs>
 <g fill="#18223f" stroke="#263259" stroke-width="1.5">
  <rect x="10" y="150" width="120" height="60" rx="12"/><rect x="170" y="150" width="140" height="60" rx="12"/>
  <rect x="350" y="40" width="250" height="280" rx="16" stroke="url(#g)" stroke-width="2"/>
  <rect x="650" y="20" width="140" height="52" rx="10"/><rect x="650" y="92" width="140" height="52" rx="10"/><rect x="650" y="164" width="140" height="52" rx="10"/><rect x="650" y="236" width="140" height="52" rx="10"/>
  <rect x="820" y="92" width="130" height="52" rx="10"/><rect x="820" y="236" width="130" height="52" rx="10"/>
 </g>
 <g fill="#e6eaf5" font-size="14" text-anchor="middle">
  <text x="70" y="185">Browser</text><text x="240" y="177">React + TS</text><text x="240" y="195" fill="#9aa6c7" font-size="12">vaultline-web</text>
  <text x="475" y="68" font-size="15" font-weight="700">ASP.NET Core API</text><text x="475" y="88" fill="#9aa6c7" font-size="12">auth · TenantContext · RBAC</text>
  <text x="720" y="51">SQL Server</text><text x="720" y="123">Object storage</text><text x="720" y="195">Outbox / queue</text><text x="720" y="267">Vector search</text>
  <text x="885" y="117">Stripe (test)</text><text x="885" y="261">LLM provider</text><text x="885" y="134" fill="#9aa6c7" font-size="11">webhooks</text><text x="885" y="278" fill="#9aa6c7" font-size="11">behind an interface</text>
 </g>
 <g font-size="12" fill="#c7d2fe" text-anchor="middle">
  <rect x="370" y="104" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="422" y="124">Identity</text>
  <rect x="485" y="104" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="537" y="124">Tenancy</text>
  <rect x="370" y="142" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="422" y="162">Workflows</text>
  <rect x="485" y="142" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="537" y="162">Documents</text>
  <rect x="370" y="180" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="422" y="200">Billing</text>
  <rect x="485" y="180" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="537" y="200">Integrations</text>
  <rect x="370" y="218" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="422" y="238">Reporting</text>
  <rect x="485" y="218" width="105" height="30" rx="8" fill="#121a33" stroke="#263259"/><text x="537" y="238">AI assistant</text>
  <rect x="370" y="268" width="220" height="34" rx="8" fill="#0b1020" stroke="#22d3ee"/><text x="480" y="290" fill="#a5f3fc">Vaultline.Worker (background jobs)</text>
 </g>
 <g stroke="#22d3ee" stroke-width="1.6" fill="none" marker-end="url(#ar)">
  <path d="M130 180H168"/><path d="M310 180H348"/><path d="M600 60H648"/><path d="M600 118H648"/><path d="M600 190H648"/><path d="M600 262H648"/><path d="M790 118H818"/><path d="M790 262H818"/>
 </g>
</svg></section>
<section id="roadmap"><h2><span class="no">R</span>Roadmap: 20 weeks</h2><div class="road">$road</div>
<p style="margin-top:14px;color:var(--dim)">Build order: identity and tenant isolation (with negative security tests) before business features; billing and AI come last.</p></section>
<section id="employers"><h2><span class="no">E</span>Employer fit</h2><p>The target employers in Malmö/Lund, what they ask for, and where Vaultline demonstrates it. Status turns to done only when the feature is built and tested.</p>
<table><thead><tr><th>Employer</th><th>They ask for</th><th>Where Vaultline shows it</th><th>Status</th></tr></thead><tbody>$fitRows</tbody></table></section>
$body
</main></div>
<footer>Vaultline · YH graduation project · generated $built from the architecture description (tools/build-site.ps1)</footer>
</body></html>
"@
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
[IO.File]::WriteAllText($out, $html, (New-Object Text.UTF8Encoding $false))
"RESULT ok: $out  ($($sections.Count) sections from the .txt, $([math]::Round((Get-Item $out).Length / 1KB)) KB)"
if ($Open) { Start-Process $out }
