// Vaultline release verification and recovery (docs/release-verification-recovery.md).
// One .NET 10 file-based app: no project file, no packages. GitHub runners and a local PC run
// the same rules:
//
//   dotnet run ci/release/release.cs -- guard --base main --head alpha
//   dotnet run ci/release/release.cs -- gate                 (reads NEEDS = toJSON(needs))
//   dotnet run ci/release/release.cs -- health --url https://host --check /health=Healthy
//   dotnet run ci/release/release.cs -- alert --phase post --category production --check x --summary y [--dry-run]
//   dotnet run ci/release/release.cs -- rollback-plan --current v1.5.1 --stable v1.4.0 [--tags a,b]
//   dotnet run ci/release/release.cs -- stable-check --released-at 2026-12-01T08:00:00Z --hours 72
//   dotnet run ci/release/release.cs -- selftest              (the unit tests of every rule above)
//
// Alerts are GitHub issues (labels alert:build / alert:verification / alert:production);
// GitHub e-mails everyone who watches the repository, so each issue is one alert e-mail.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

return Cli.Run(args);

static class Rules
{
    public const string Production = "main", Candidate = "alpha", Integration = "pre-alpha";
    public static readonly string[] UpdateLanes = ["stable-update", "fast-update"];
    public static readonly string[] Backups = ["backup-stable", "backup-incremental"];
    public static readonly string[] LongLived = [Production, Candidate, Integration, .. UpdateLanes, .. Backups];

    /// Promotion rules: update lanes -> pre-alpha -> alpha -> main; backups never by pull request.
    public static (bool Ok, string Why) Guard(string bas, string head)
    {
        if (Backups.Contains(bas)) return (false, $"{bas} is written only by the release/promote workflows, never by a pull request");
        if (bas == Production)
            return head == Candidate ? (true, "alpha -> main is the release path (run release-main.yml)")
                                     : (false, $"only alpha may merge into main; {head} must go through {Integration} and alpha first");
        if (bas == Candidate)
            return head == Integration ? (true, "pre-alpha -> alpha is the candidate path")
                                       : (false, $"only {Integration} may merge into alpha");
        if (UpdateLanes.Contains(bas))
            return LongLived.Contains(head) ? (false, $"{bas} receives dependency updates, not merges from {head}")
                                            : (true, $"update branch -> {bas}");
        if (bas == Integration)
            return head is Production or Candidate || Backups.Contains(head)
                ? (false, $"{head} never flows back into {Integration} by pull request")
                : (true, $"{head} -> {Integration} enters verification");
        return (true, $"{bas} is not a protected branch");
    }

    /// The gate: failure or cancel blocks; skipped is reported as skipped, never as passed.
    public static (bool Ok, List<string> Rows) Gate(Dictionary<string, string> results)
    {
        var icon = new Dictionary<string, string> { ["success"] = "✅ passed", ["skipped"] = "⚪ skipped", ["failure"] = "❌ failed", ["cancelled"] = "❌ cancelled" };
        var rows = new List<string> { "| Stage | Result |", "|---|---|" };
        rows.AddRange(results.Select(r => $"| {r.Key} | {icon.GetValueOrDefault(r.Value, r.Value)} |"));
        return (!results.Values.Any(v => v is "failure" or "cancelled"), rows);
    }

    public static readonly string[] Categories = ["build", "verification", "production"];
    public static readonly string[] States = ["detected", "rollback-started", "rollback-failed", "recovered"];

    /// Before release: only the category that failed. After release: ALL three, always.
    public static string[] CategoriesFor(string phase, string category) =>
        phase == "post" ? Categories
        : Categories.Contains(category) ? [category] : throw new ArgumentException($"unknown category {category}");

    /// Post-release: one incident per environment + release (whatever check fired).
    /// Pre-release: one per branch + commit + check.
    public static string IncidentId(string phase, string where, string release, string check)
    {
        var key = $"{phase}|{where}|{release}" + (phase == "post" ? "" : $"|{check}");
        return "INC-" + Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(key)))[..8];
    }

    /// create = new incident · update = state changed · close = recovered · skip = nothing new (no storm).
    public static string Decide(string? existing, string next) =>
        existing is null ? (next == "recovered" ? "skip" : "create")
        : existing == next || next == "detected" ? "skip"
        : next == "recovered" ? "close" : "update";

    static readonly Regex Semver = new(@"^v(\d+)\.(\d+)\.(\d+)$");

    public static List<string> ReleaseTags(IEnumerable<string> tags) =>
        tags.Where(t => Semver.IsMatch(t))
            .OrderBy(t => int.Parse(Semver.Match(t).Groups[1].Value))
            .ThenBy(t => int.Parse(Semver.Match(t).Groups[2].Value))
            .ThenBy(t => int.Parse(Semver.Match(t).Groups[3].Value)).ToList();

    /// Attempt 1 = the release before the broken one. Attempt 2 = the last stable release.
    public static (string? Incremental, List<string> Attempts) RollbackPlan(IEnumerable<string> tags, string current, string? stable)
    {
        var rel = ReleaseTags(tags);
        int i = rel.IndexOf(current);
        string? prev = i > 0 ? rel[i - 1] : i < 0 && rel.Count > 0 ? rel[^1] : null;
        var attempts = new[] { prev, stable }.OfType<string>().Where(a => a.Length > 0 && a != current).Distinct().ToList();
        return (prev, attempts);
    }

    public static (bool Ok, List<string> Why) StableCheck(DateTimeOffset releasedAt, DateTimeOffset now, double hours, int openBlocking, bool monitorGreen)
    {
        var why = new List<string>();
        var age = (now - releasedAt).TotalHours;
        if (age < hours) why.Add($"observation period not over: {age:F1} h of {hours} h");
        if (openBlocking > 0) why.Add($"{openBlocking} open release-blocking incident(s)");
        if (!monitorGreen) why.Add("latest post-release monitor run is not green");
        return (why.Count == 0, why);
    }
}

record Incident(string Phase, string Category, string Check, string Summary)
{
    public string Repo = "", Branch = "", Sha = "", Pr = "", Release = "", Environment = "", RunUrl = "", LogUrl = "", Rollback = "";
    public string State = "detected";
    public string DetectedAt = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'");
    public string Id => Rules.IncidentId(Phase, Environment.Length > 0 ? Environment : Branch, Release.Length > 0 ? Release : Sha, Check);

    static readonly Dictionary<string, string> Titles = new() { ["build"] = "BUILD ALERT", ["verification"] = "VERIFICATION ALERT", ["production"] = "PRODUCTION ALERT" };
    static readonly Dictionary<string, string> Next = new()
    {
        ["pre/build"] = "Stop promotion. Open the log, fix the build or test, push again; the gate reruns.",
        ["pre/verification"] = "Stop promotion. Investigate the failed verifier (SonarQube / tenant isolation / security) first.",
        ["pre/production"] = "Stop promotion. The staging deploy or health check failed: check staging and its logs.",
        ["post/build"] = "Check that a recovery build or rollback artifact can still be built and validated.",
        ["post/verification"] = "Compare the failed production checks with the release's evidence; keep stable promotion stopped.",
        ["post/production"] = "Decide on rollback (rollback.yml): attempt 1 = previous release, attempt 2 = stable release.",
    };

    public (string Title, string Body) Render(string cat)
    {
        var phase = Phase == "post" ? "post-release" : "pre-release";
        var rows = new (string, string)[]
        {
            ("Incident ID", Id), ("Category", Titles[cat]), ("Phase", phase), ("State", State), ("Repository", Repo),
            ("Environment", Environment), ("Branch", Branch), ("Release", Release), ("Commit", Sha.Length > 12 ? Sha[..12] : Sha),
            ("Pull request", Pr.Length > 0 ? "#" + Pr : ""), ("Detected", DetectedAt), ("Failed check", Check),
            ("Rollback decision", Rollback), ("Actions run", RunUrl), ("Logs", LogUrl),
        };
        var table = string.Join("\n", rows.Where(r => r.Item2.Length > 0).Select(r => $"| {r.Item1} | {r.Item2} |"));
        var note = Phase == "post" ? "\n> Post-release rule: every post-release incident sends **all three** alerts from this one incident record.\n" : "";
        var body = $"## Vaultline {Titles[cat]}\n\n| Field | Value |\n|---|---|\n{table}\n\n**Error summary**\n\n```\n{Summary.Trim()}\n```\n\n" +
                   $"**Recommended next action:** {Next[$"{Phase}/{cat}"]}\n{note}\n<!-- vaultline-incident:{Id} category:{cat} state:{State} -->\n";
        return ($"[{Id}] Vaultline {Titles[cat]}: {Check} ({phase})", body);
    }
}

static class GitHub
{
    public static string Gh(params string[] a)
    {
        var psi = new ProcessStartInfo("gh") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var x in a) psi.ArgumentList.Add(x);
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"gh {a[0]} {a[1]} failed: {p.StandardError.ReadToEnd()}");
        return output;
    }

    /// category -> (issue number, latest state) for the open issues of one incident.
    public static Dictionary<string, (int, string)> Existing(string repo, string id)
    {
        var found = new Dictionary<string, (int, string)>();
        using var doc = JsonDocument.Parse(Gh("issue", "list", "-R", repo, "--state", "open", "--label", "incident",
            "--search", $"{id} in:title", "--json", "number,body,comments", "--limit", "20"));
        foreach (var it in doc.RootElement.EnumerateArray())
        {
            var texts = new List<string> { it.GetProperty("body").GetString() ?? "" };
            texts.AddRange(it.GetProperty("comments").EnumerateArray().Select(c => c.GetProperty("body").GetString() ?? ""));
            foreach (Match m in Regex.Matches(string.Join("\n", texts), @"vaultline-incident:(\S+) category:(\w+) state:([\w-]+)"))
                if (m.Groups[1].Value == id) found[m.Groups[2].Value] = (it.GetProperty("number").GetInt32(), m.Groups[3].Value);
        }
        return found;
    }

    public static List<string> Send(Incident inc, bool dryRun)
    {
        bool live = !dryRun && inc.Repo.Length > 0;
        var have = live ? Existing(inc.Repo, inc.Id) : [];
        if (live)
            foreach (var (name, color) in new[] { ("incident", "b60205"), ("alert:build", "d93f0b"), ("alert:verification", "d93f0b"), ("alert:production", "d93f0b"), ("release-blocking", "000000") })
                Gh("label", "create", name, "-R", inc.Repo, "--color", color, "--force");
        var log = new List<string>();
        foreach (var cat in Rules.CategoriesFor(inc.Phase, inc.Category))
        {
            (int number, string? state) = have.TryGetValue(cat, out var h) ? (h.Item1, h.Item2) : (0, null);
            var action = Rules.Decide(state, inc.State);
            var (title, body) = inc.Render(cat);
            log.Add($"{action,-6} {title}" + (number > 0 ? $" (#{number})" : ""));
            if (dryRun) { log.Add(body); continue; }
            if (!live || action == "skip") continue;
            if (action == "create")
            {
                var labels = new List<string> { "incident", $"alert:{cat}" };
                if (inc.Phase == "post") labels.Add("release-blocking");
                Gh(["issue", "create", "-R", inc.Repo, "--title", title, "--body", body, .. labels.SelectMany(l => new[] { "--label", l })]);
                continue;
            }
            Gh("issue", "comment", number.ToString(), "-R", inc.Repo, "--body", body);
            if (action == "close") Gh("issue", "close", number.ToString(), "-R", inc.Repo, "--reason", "completed");
        }
        return log;
    }
}

static class Cli
{
    static Dictionary<string, List<string>> Parse(string[] a)
    {
        var d = new Dictionary<string, List<string>>();
        for (int i = 1; i < a.Length; i++)
        {
            if (!a[i].StartsWith("--")) continue;
            var key = a[i][2..];
            var val = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "true";
            (d.TryGetValue(key, out var l) ? l : d[key] = []).Add(val);
        }
        return d;
    }

    static string Opt(Dictionary<string, List<string>> o, string k, string def = "") => o.TryGetValue(k, out var v) ? v[^1] : def;

    static void Output(string key, string value)
    {
        var f = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
        if (!string.IsNullOrEmpty(f)) File.AppendAllText(f, $"{key}={value}\n");
    }

    static void Summary(string md)
    {
        var f = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(f)) File.AppendAllText(f, md + "\n");
    }

    public static int Run(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length == 0) { Console.WriteLine("commands: guard gate health alert rollback-plan stable-check selftest"); return 2; }
        var o = Parse(args);
        return args[0] switch
        {
            "guard" => Guard(o),
            "gate" => Gate(),
            "health" => Health(o).GetAwaiter().GetResult(),
            "alert" => Alert(o),
            "rollback-plan" => RollbackPlan(o),
            "stable-check" => StableCheck(o),
            "selftest" => SelfTest.Run(),
            _ => 2,
        };
    }

    static int Guard(Dictionary<string, List<string>> o)
    {
        var (ok, why) = Rules.Guard(Opt(o, "base"), Opt(o, "head"));
        Console.WriteLine((ok ? "ALLOWED: " : "BLOCKED: ") + why);
        Summary($"**Promotion guard** `{Opt(o, "head")}` → `{Opt(o, "base")}`: {(ok ? "✅ allowed" : "❌ blocked")} ({why})");
        return ok ? 0 : 1;
    }

    static int Gate()
    {
        using var doc = JsonDocument.Parse(Environment.GetEnvironmentVariable("NEEDS") ?? "{}");
        var results = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetProperty("result").GetString() ?? "");
        var (ok, rows) = Rules.Gate(results);
        var text = string.Join("\n", rows) + (ok ? "\n\n**Release gate: ✅ open**" : "\n\n**Release gate: ❌ closed**");
        Console.WriteLine(text); Summary(text);
        return ok ? 0 : 1;
    }

    static async Task<int> Health(Dictionary<string, List<string>> o)
    {
        var url = Opt(o, "url");
        if (url.Length == 0)
        {
            Console.WriteLine("SKIPPED: no URL configured (set the repository variable). This is not a pass.");
            Output("status", "skipped"); Summary("**Health:** ⚪ skipped (URL not configured)");
            return 0;
        }
        int maxMs = int.Parse(Opt(o, "max-ms", "3000"));
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("vaultline-release-monitor");
        var fails = new List<string>();
        foreach (var c in o.GetValueOrDefault("check") ?? ["/"])
        {
            var parts = c.Split('=', 2);
            var target = url.TrimEnd('/') + "/" + parts[0].TrimStart('/');
            var sw = Stopwatch.StartNew();
            string detail = "";
            int? status = null;
            try
            {
                using var r = await http.GetAsync(target);
                status = (int)r.StatusCode;
                var body = await r.Content.ReadAsStringAsync();
                if (!r.IsSuccessStatusCode) detail = $"HTTP {status}";
                else if (parts.Length == 2 && !body.Contains(parts[1])) detail = $"expected text '{parts[1]}' not found";
                else if (sw.ElapsedMilliseconds > maxMs) detail = $"slow: {sw.ElapsedMilliseconds} ms > {maxMs} ms";
            }
            catch (Exception e) { detail = $"{e.GetType().Name}: {e.Message}"; }
            Console.WriteLine($"{(detail.Length == 0 ? "OK  " : "FAIL")} {status} {sw.ElapsedMilliseconds,5} ms {target} {detail}");
            if (detail.Length > 0) fails.Add($"{target}: {detail}");
        }
        Output("status", fails.Count > 0 ? "failed" : "passed");
        Output("failures", string.Join("; ", fails).ReplaceLineEndings(" "));   // one line for GITHUB_OUTPUT
        Summary("**Health:** " + (fails.Count > 0 ? "❌ " + string.Join("; ", fails) : "✅ all checks"));
        return fails.Count > 0 ? 1 : 0;
    }

    static int Alert(Dictionary<string, List<string>> o)
    {
        var inc = new Incident(Opt(o, "phase"), Opt(o, "category"), Opt(o, "check"), Opt(o, "summary"))
        {
            Repo = Opt(o, "repo"), Branch = Opt(o, "branch"), Sha = Opt(o, "sha"), Pr = Opt(o, "pr"), Release = Opt(o, "release"),
            Environment = Opt(o, "environment"), RunUrl = Opt(o, "run-url"), LogUrl = Opt(o, "log-url"), Rollback = Opt(o, "rollback"),
            State = Opt(o, "state", "detected"),
        };
        if (inc.Phase is not ("pre" or "post") || !Rules.States.Contains(inc.State)) { Console.WriteLine("bad --phase or --state"); return 2; }
        foreach (var line in GitHub.Send(inc, o.ContainsKey("dry-run"))) Console.WriteLine(line);
        Output("incident", inc.Id);
        return 0;
    }

    static int RollbackPlan(Dictionary<string, List<string>> o)
    {
        var tags = Opt(o, "tags").Length > 0 ? Opt(o, "tags").Split(',') : GitTags();
        var stable = Opt(o, "stable");
        var (inc, attempts) = Rules.RollbackPlan(tags, Opt(o, "current"), stable.Length > 0 ? stable : null);
        Console.WriteLine($"current {Opt(o, "current")} · incremental {inc ?? "-"} · stable {(stable.Length > 0 ? stable : "-")} · attempts {string.Join(" → ", attempts)}");
        Output("attempts", string.Join(" ", attempts));
        return attempts.Count > 0 ? 0 : 1;
    }

    static string[] GitTags()
    {
        var psi = new ProcessStartInfo("git", "tag --list v*") { RedirectStandardOutput = true };
        using var p = Process.Start(psi)!;
        var text = p.StandardOutput.ReadToEnd(); p.WaitForExit();
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    static int StableCheck(Dictionary<string, List<string>> o)
    {
        var (ok, why) = Rules.StableCheck(DateTimeOffset.Parse(Opt(o, "released-at")), DateTimeOffset.UtcNow,
            double.Parse(Opt(o, "hours", "72"), System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(Opt(o, "open-blocking", "0")), Opt(o, "monitor-green", "true") == "true");
        Console.WriteLine(ok ? "ELIGIBLE" : "NOT ELIGIBLE: " + string.Join("; ", why));
        return ok ? 0 : 1;
    }
}

static class SelfTest
{
    static int pass, fail;

    static void Check(bool cond, string name)
    {
        if (cond) pass++; else { fail++; Console.WriteLine("FAIL " + name); }
    }

    public static int Run()
    {
        // promotion
        Check(Rules.Guard("main", "alpha").Ok, "alpha -> main allowed");
        foreach (var h in new[] { "pre-alpha", "stable-update", "fast-update", "dependabot/nuget/x", "feature/y" })
            Check(!Rules.Guard("main", h).Ok, $"{h} -> main blocked");
        Check(Rules.Guard("alpha", "pre-alpha").Ok, "pre-alpha -> alpha allowed");
        Check(!Rules.Guard("alpha", "fast-update").Ok, "fast-update -> alpha blocked");
        Check(Rules.Guard("pre-alpha", "stable-update").Ok && Rules.Guard("pre-alpha", "fast-update").Ok, "lanes -> pre-alpha allowed");
        Check(Rules.Guard("fast-update", "dependabot/npm_and_yarn/x").Ok, "dependabot -> lane allowed");
        Check(!Rules.Guard("stable-update", "fast-update").Ok, "lane -> lane blocked");
        Check(Rules.Backups.All(b => !Rules.Guard(b, "main").Ok), "backups never by PR");
        Check(!Rules.Guard("pre-alpha", "main").Ok && !Rules.Guard("pre-alpha", "alpha").Ok, "nothing flows back down");
        // gate
        Check(!Rules.Gate(new() { ["build"] = "success", ["tenant"] = "failure" }).Ok, "failure closes gate");
        Check(!Rules.Gate(new() { ["build"] = "cancelled" }).Ok, "cancel closes gate");
        var g = Rules.Gate(new() { ["build"] = "success", ["sonar"] = "skipped" });
        Check(g.Ok && g.Rows.Contains("| sonar | ⚪ skipped |"), "skipped shown as skipped");
        // alerts
        Check(Rules.Categories.All(c => Rules.CategoriesFor("pre", c).SequenceEqual(new[] { c })), "pre: own category only");
        Check(Rules.Categories.All(c => Rules.CategoriesFor("post", c).Length == 3), "post: all three");
        var a = new Incident("post", "production", "api health", "x") { Environment = "production", Release = "v1.5.1" };
        var b = new Incident("post", "verification", "tenant smoke", "y") { Environment = "production", Release = "v1.5.1" };
        Check(a.Id == b.Id, "post incident shared across checks");
        Check(a.Id == (a with { }).Id, "incident id stable");
        Check(a.Id != (a with { Release = "v1.5.2" }).Id, "new release, new incident");
        Check(new Incident("pre", "build", "build", "x") { Branch = "pre-alpha", Sha = "a83f21c" }.Id !=
              new Incident("pre", "verification", "sonar", "x") { Branch = "pre-alpha", Sha = "a83f21c" }.Id, "pre incident per check");
        Check(Rules.Decide(null, "detected") == "create", "new -> create");
        Check(Rules.Decide("detected", "detected") == "skip", "same -> skip");
        Check(Rules.Decide("rollback-started", "detected") == "skip", "probe during rollback -> skip");
        Check(Rules.Decide("detected", "rollback-started") == "update", "state change -> update");
        Check(Rules.Decide("rollback-started", "recovered") == "close", "recovered -> close");
        Check(Rules.Decide(null, "recovered") == "skip", "recovered without incident -> skip");
        var inc = new Incident("post", "production", "API health", "HTTP 503")
        { Repo = "owner/vaultline", Branch = "main", Sha = "a83f21c0ffee", Release = "v1.5.1", Environment = "production", RunUrl = "https://x/actions/runs/1", Rollback = "pending" };
        foreach (var cat in Rules.Categories)
        {
            var (t, body) = inc.Render(cat);
            Check(t.Contains(inc.Id) && new[] { inc.Id, "owner/vaultline", "v1.5.1", "a83f21c0ffee", "API health", "HTTP 503", "pending", "runs/1", "Recommended next action", $"category:{cat}", "all three" }.All(body.Contains), $"email fields ({cat})");
        }
        Check(GitHub.Send(inc with { Repo = "" }, dryRun: true).Count(l => l.StartsWith("create")) == 3, "dry run: three alerts");
        // recovery
        var tags = new[] { "v1.0.0", "v1.1.0", "v1.2.0", "notes-1", "v1.10.0", "v1.2.1" };
        Check(Rules.ReleaseTags(tags).SequenceEqual(new[] { "v1.0.0", "v1.1.0", "v1.2.0", "v1.2.1", "v1.10.0" }), "semver order");
        Check(Rules.RollbackPlan(tags, "v1.10.0", "v1.0.0").Attempts.SequenceEqual(new[] { "v1.2.1", "v1.0.0" }), "incremental then stable");
        Check(Rules.RollbackPlan(tags, "v1.2.1", "v1.2.0").Attempts.SequenceEqual(new[] { "v1.2.0" }), "same target once");
        Check(Rules.RollbackPlan(["v1.0.0"], "v1.0.0", "v1.0.0").Attempts.Count == 0, "never back to the broken release");
        var now = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
        Check(Rules.StableCheck(now.AddHours(-80), now, 72, 0, true).Ok, "stable after observation");
        Check(Rules.StableCheck(now.AddHours(-10), now, 72, 1, false).Why.Count == 3, "three reasons to wait");

        Console.WriteLine($"selftest: {pass} passed, {fail} failed");
        return fail == 0 ? 0 : 1;
    }
}
