#!/usr/bin/env python3
"""Mechanical pre-pass for the Cluck Wars architecture audit.

Runs every rule check that can be decided by a pattern in seconds, so the audit
agents spend their effort on judgement instead of counting. It reads the tracked
source with `git grep` (the working tree, or a commit with --rev) and prints one
table: check | rule area | result | count | baseline | delta.

Results:
  OK    the rule holds (no hit outside the allow-list).
  FAIL  a hit outside the allow-list: a violation or an undocumented exception.
  INFO  a watched count with no hard limit; the delta against the saved
        baseline is what matters (a count that grows is a drift signal).
  REVIEW the check cannot decide alone (it prints what to read).

Usage (from anywhere inside the repo):
  python -I .claude/skills/audit-architecture/scripts/mechanical_checks.py
  python -I ... --rev HEAD              # check a commit instead of the working tree
  python -I ... --json                  # machine-readable
  python -I ... --save-baseline         # store today's counts as the baseline
  python -I ... --only inject_helper,debug_log
Exit code: 0 all OK/INFO/REVIEW, 1 at least one FAIL, 2 the repo could not be read.

Every check names the rule it serves (an ID from docs/ARCHITECTURE_RULES.md or
docs/CODE_RULES.md; `area` in the JSON output). When a rule is added or an allow-list changes, edit CHECKS
below in the same commit as the rule.
"""
import argparse
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
BASELINE_DEFAULT = os.path.join(HERE, "..", "references", "baseline.json")

SCRIPTS = "Assets/_Game/Scripts"
RUNTIME_EXCLUDES = [
    ":(exclude)Assets/_Game/Scripts/Editor",
    ":(exclude)Assets/_Game/Editor",
]

# kind: "allowlist" (hits outside `allow` fail), "info" (count watched), "custom"
CHECKS = [
    dict(name="inject_helper", area="ARCH-DI-03", kind="allowlist",
         what="No hand-written container injection: SelfInject.Ensure is the only caller of .Container.Inject(",
         pattern=r"\.Container\.Inject\(", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES,
         allow=["Assets/_Game/Scripts/Injection/SelfInject.cs"]),
    dict(name="debug_log", area="ARCH-ERR-01", kind="allowlist",
         what="No Debug.Log* in runtime code outside the logging service (ILogService only)",
         pattern=r"\bDebug\.(Log|LogWarning|LogError|LogException|LogFormat)\(",
         include=[SCRIPTS], exclude=RUNTIME_EXCLUDES + [":(exclude)Assets/_Game/Scripts/Logging"], allow=[]),
    dict(name="player_rtt", area="ARCH-NET-06", kind="allowlist",
         what="GetPlayerRtt is read only inside ChickenCombat (SenderLatency/PeerLatency): it reads 0 for a remote peer in Shared Mode",
         pattern=r"\bGetPlayerRtt\b", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES,
         allow=["Assets/_Game/Scripts/Gameplay/ChickenCombat.cs",
                "Assets/_Game/Scripts/App/FusionNetworkService.cs"]),  # the service reads the LOCAL player's own RTT for diagnostics
    dict(name="mutable_public_registry", area="ARCH-DI-10", kind="allowlist",
         what="No public mutable static collection fields: registries are IReadOnlyList over a private list",
         pattern=r"public\s+static\s+(readonly\s+)?(List|HashSet|Dictionary)<[^()]*>\s+\w+\s*(=|;|\{)", include=[SCRIPTS],
         exclude=RUNTIME_EXCLUDES, allow=[]),
    dict(name="ability_type_checks", area="ARCH-DATA-02", kind="allowlist",
         what="Nothing outside Scripts/Abilities asks which concrete ability class it holds: declare a trait instead",
         pattern=r"\b(is|as)\s+[A-Z][A-Za-z0-9]*AbilitySO\b", include=[SCRIPTS],
         exclude=RUNTIME_EXCLUDES + [":(exclude)Assets/_Game/Scripts/Abilities"],
         allow=["Assets/_Game/Scripts/Gameplay/AssassinExecute.cs", "Assets/_Game/Scripts/Diagnostics/AutoTestConfig.cs"],
         skip_text=["PassiveAbilitySO", "AbilityBaseSO"]),
    dict(name="raw_device_input", area="ARCH-NET-17", kind="allowlist",
         what="Gameplay, UI and visuals read input only through IInputProvider (devices only inside Scripts/Input and dev tools)",
         pattern=r"\b(Keyboard|Gamepad|Touchscreen|Mouse|Pointer)\.current\b|\bUnityEngine\.Input\b|\bInput\.(GetKey|GetAxis|GetMouse|GetTouch|touches|mousePosition)",
         include=[SCRIPTS],
         exclude=RUNTIME_EXCLUDES + [":(exclude)Assets/_Game/Scripts/Input", ":(exclude)Assets/_Game/Scripts/Diagnostics",
                                    ":(exclude)Assets/_Game/Scripts/AbilityLab"],
         allow=["Assets/_Game/Scripts/UI/DebugHud.cs"]),  # dev tool: documented exception, reads devices directly
    dict(name="ugs_outside_service", area="ARCH-DI-01", kind="allowlist",
         what="Unity Gaming Services are touched only by the UGS service implementation",
         pattern=r"\bUnity\.Services\.", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES,
         allow=["Assets/_Game/Scripts/App/UGSService.cs", "Assets/_Game/Scripts/App/RemoteConfigBalanceSource.cs"]),  # the only Remote Config user (ARCH-DATA-14)
    dict(name="audio_outside_service", area="ARCH-DI-01", kind="allowlist",
         what="Sounds are played only through IAudioService (no AudioSource use outside Scripts/Audio)",
         pattern=r"\bAudioSource\b|\.PlayOneShot\(|PlayClipAtPoint", include=[SCRIPTS],
         exclude=RUNTIME_EXCLUDES + [":(exclude)Assets/_Game/Scripts/Audio"], allow=[]),
    dict(name="inline_display_style", area="ARCH-ERR-08", kind="info",
         what="Inline style.display assignments: UiElements.SetShown is the intended path. Adoption is PARTIAL (the 2026-11-13 batch converted the menu, match HUD, overlays and mark HUD; TouchControlsController and AbilityIconView still assign inline). Watch the count; promote to an allowlist check once the remaining sites are converted.",
         pattern=r"\.style\.display\s*=[^=]", include=[SCRIPTS + "/UI", SCRIPTS + "/Visuals", SCRIPTS + "/Input"],
         exclude=RUNTIME_EXCLUDES),
    dict(name="find_by_type", area="ARCH-DI-14", kind="info",
         what="Find*ByType calls in runtime code (bootstrap and dev tools only; the allow-list is SceneObjectAccessTests.AllowedFinds)",
         pattern=r"\b(FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|FindAnyObjectByType|FindObjectsByType)\b",
         include=[SCRIPTS], exclude=RUNTIME_EXCLUDES),
    dict(name="static_instance", area="ARCH-DI-12", kind="info",
         what="Static singletons (each must clear itself in OnDestroy)",
         pattern=r"\bstatic\s+[A-Za-z0-9_<>]+\s+(Instance|Active|Current)\s*(\{|;|=)", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES),
    dict(name="wallclock_in_gameplay", area="ARCH-NET", kind="info",
         what="Wall-clock reads in gameplay (Server Mode and replication want networked/tick time)",
         pattern=r"\bTime\.(time|deltaTime|unscaledTime|unscaledDeltaTime|realtimeSinceStartup)\b",
         include=[SCRIPTS + "/Gameplay", SCRIPTS + "/Abilities"], exclude=RUNTIME_EXCLUDES),
    dict(name="literal_colours", area="ARCH-LAY-15", kind="info",
         what="new Color/Color32 in presentation code (gameplay-meaning colours belong in FeedbackTuning/palette)",
         pattern=r"\bnew\s+Color(32)?\s*\(", include=[SCRIPTS + "/Visuals", SCRIPTS + "/UI", SCRIPTS + "/Input"],
         exclude=RUNTIME_EXCLUDES),
    dict(name="networked_members", area="ARCH-NET-14", kind="info",
         what="[Networked] members (a change to their layout needs every peer on one build)",
         pattern=r"\[Networked\b", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES),
    dict(name="rpc_methods", area="ARCH-NET-03", kind="info",
         what="[Rpc] methods (each must take RpcInfo and validate its sender)",
         pattern=r"\[Rpc\(", include=[SCRIPTS], exclude=RUNTIME_EXCLUDES),
    dict(name="rpc_without_rpcinfo", area="ARCH-NET-03", kind="custom"),
    dict(name="fixedupdate_authority_gate", area="ARCH-NET-01", kind="custom"),
    dict(name="largest_runtime_files", area="ARCH-LAY-13", kind="custom"),
    dict(name="test_methods", area="CODE-TEST", kind="custom"),
]


def run_git(args, cwd):
    p = subprocess.run(["git"] + args, cwd=cwd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return p.returncode, p.stdout, p.stderr


def repo_root():
    here = os.getcwd()
    rc, out, _ = run_git(["rev-parse", "--show-toplevel"], here)
    if rc != 0:
        rc, out, _ = run_git(["rev-parse", "--show-toplevel"], HERE)
    return out.strip() if rc == 0 else None


def grep(root, rev, pattern, include, exclude):
    args = ["grep", "-n", "-I", "-E", pattern]
    if rev:
        args.append(rev)
    args += ["--"] + list(include) + list(exclude or [])
    rc, out, err = run_git(args, root)
    if rc not in (0, 1):
        raise RuntimeError("git grep failed: " + err.strip())
    hits = []
    for line in out.splitlines():
        if rev and line.startswith(rev + ":"):
            line = line[len(rev) + 1:]
        parts = line.split(":", 2)
        if len(parts) == 3:
            text = parts[2].strip()
            # a doc comment that merely names a banned API is not a use of it
            if text.startswith(("//", "///", "*", "/*")):
                continue
            hits.append((parts[0].replace("\\", "/"), int(parts[1]) if parts[1].isdigit() else 0, text))
    return hits


_CACHE = {}


def prefetch(root, rev, paths):
    """Load many files in one go. In commit mode this is a single `git cat-file --batch`
    process instead of one `git show` per file (which takes minutes on Windows)."""
    paths = [p for p in paths if p not in _CACHE]
    if not paths:
        return
    if not rev:
        for p in paths:
            try:
                with open(os.path.join(root, p), encoding="utf-8", errors="replace") as f:
                    _CACHE[p] = f.read()
            except OSError:
                _CACHE[p] = ""
        return
    proc = subprocess.Popen(["git", "cat-file", "--batch"], cwd=root, stdin=subprocess.PIPE,
                            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    request = "".join("%s:%s\n" % (rev, p) for p in paths).encode("utf-8")
    out, _ = proc.communicate(request)
    pos = 0
    for p in paths:
        nl = out.find(b"\n", pos)
        header = out[pos:nl].decode("utf-8", "replace").split()
        pos = nl + 1
        if len(header) == 3 and header[1] == "blob":
            size = int(header[2])
            _CACHE[p] = out[pos:pos + size].decode("utf-8", "replace")
            pos += size + 1
        else:
            _CACHE[p] = ""


def read_file(root, rev, path):
    if path not in _CACHE:
        prefetch(root, rev, [path])
    return _CACHE.get(path, "")


def list_runtime_files(root, rev):
    args = ["ls-tree", "-r", "--name-only", rev] if rev else ["ls-files"]
    rc, out, _ = run_git(args, root)
    files = []
    for p in out.splitlines():
        p = p.replace("\\", "/")
        if p.startswith(SCRIPTS + "/") and p.endswith(".cs") and "/Editor/" not in p and not p.startswith("Assets/_Game/Editor/"):
            files.append(p)
    return files


def run_check(c, root, rev, runtime_files):
    r = dict(name=c["name"], area=c["area"], what=c.get("what", ""), result="OK", count=0, files=0, details=[])
    kind = c["kind"]
    if kind in ("allowlist", "info"):
        hits = grep(root, rev, c["pattern"], c["include"], c.get("exclude"))
        skip = c.get("skip_text")
        if skip:
            hits = [h for h in hits if not any(s in h[2] for s in skip)]
        r["count"] = len(hits)
        r["files"] = len({h[0] for h in hits})
        if kind == "allowlist":
            allow = set(c.get("allow", []))
            bad = [h for h in hits if h[0] not in allow]
            if bad:
                r["result"] = "FAIL"
                r["details"] = ["%s:%d  %s" % (h[0], h[1], h[2][:110]) for h in bad[:25]]
        else:
            r["result"] = "INFO"
            r["details"] = sorted({h[0] for h in hits})[:40]
        return r

    if c["name"] == "rpc_without_rpcinfo":
        pat = re.compile(r"\[Rpc\([^\]]*\]\s*(?:public|private|internal|protected)?[^\n;{(]*\(([^)]*)\)", re.S)
        bad = []
        total = 0
        for p in runtime_files:
            src = read_file(root, rev, p)
            if "[Rpc(" not in src:
                continue
            for m in pat.finditer(src):
                total += 1
                if "RpcInfo" not in m.group(1):
                    line = src.count("\n", 0, m.start()) + 1
                    bad.append("%s:%d" % (p, line))
        r["count"], r["files"] = total, len(bad)
        if bad:
            r["result"] = "FAIL"
            r["details"] = bad
        return r

    if c["name"] == "fixedupdate_authority_gate":
        # Approximate: the first 14 lines of every FixedUpdateNetwork should mention an authority test.
        # A pure approximation (the rule has no test): a hit here is REVIEW, not proof of a violation.
        gate = re.compile(r"HasStateAuthority|hasAuthority|HasInputAuthority|IsFromMatchAuthority|Object\.HasStateAuthority")
        offenders = []
        total = 0
        for p in runtime_files:
            src = read_file(root, rev, p)
            for m in re.finditer(r"override\s+void\s+FixedUpdateNetwork\s*\(\s*\)", src):
                total += 1
                head = "\n".join(src[m.end():].splitlines()[:14])
                if not gate.search(head):
                    offenders.append("%s:%d" % (p, src.count("\n", 0, m.start()) + 1))
        r["count"], r["files"] = total, len(offenders)
        r["result"] = "REVIEW" if offenders else "OK"
        r["details"] = offenders
        return r

    if c["name"] == "largest_runtime_files":
        sizes = []
        for p in runtime_files:
            src = read_file(root, rev, p)
            sizes.append((src.count("\n") + 1, p))
        sizes.sort(reverse=True)
        r["result"] = "INFO"
        r["count"] = sizes[0][0] if sizes else 0
        r["files"] = len(runtime_files)
        r["details"] = ["%5d  %s" % (n, p) for n, p in sizes[:10]]
        return r

    if c["name"] == "test_methods":
        tests = 0
        files = 0
        for p in (list_all_tests(root, rev)):
            src = read_file(root, rev, p)
            n = len(re.findall(r"\[(Test|TestCase|TestCaseSource)\b", src))
            if n:
                tests += n
                files += 1
        r["result"] = "INFO"
        r["count"], r["files"] = tests, files
        return r
    return r


def list_all_tests(root, rev):
    args = ["ls-tree", "-r", "--name-only", rev] if rev else ["ls-files"]
    rc, out, _ = run_git(args, root)
    return [p.replace("\\", "/") for p in out.splitlines()
            if p.replace("\\", "/").startswith(SCRIPTS + "/Editor/Tests/") and p.endswith(".cs")]


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--rev", default=None, help="check this commit instead of the working tree")
    ap.add_argument("--json", action="store_true")
    ap.add_argument("--only", default=None, help="comma-separated check names")
    ap.add_argument("--baseline", default=BASELINE_DEFAULT)
    ap.add_argument("--save-baseline", action="store_true")
    ap.add_argument("--verbose", action="store_true", help="print details for every check, not just FAIL/REVIEW")
    a = ap.parse_args()

    root = repo_root()
    if not root:
        print("not inside a git repository", file=sys.stderr)
        return 2
    try:
        runtime_files = list_runtime_files(root, a.rev)
        prefetch(root, a.rev, runtime_files + list_all_tests(root, a.rev))
        only = set(a.only.split(",")) if a.only else None
        results = [run_check(c, root, a.rev, runtime_files) for c in CHECKS if not only or c["name"] in only]
    except RuntimeError as e:
        print(str(e), file=sys.stderr)
        return 2

    baseline = {}
    if os.path.exists(a.baseline):
        try:
            with open(a.baseline, encoding="utf-8") as f:
                baseline = json.load(f).get("counts", {})
        except (OSError, ValueError):
            baseline = {}

    rc, head, _ = run_git(["rev-parse", "--short", a.rev or "HEAD"], root)
    head = head.strip()
    for r in results:
        b = baseline.get(r["name"])
        r["baseline"] = b
        r["delta"] = (r["count"] - b) if isinstance(b, int) else None

    if a.save_baseline:
        os.makedirs(os.path.dirname(os.path.abspath(a.baseline)), exist_ok=True)
        with open(a.baseline, "w", encoding="utf-8") as f:
            json.dump({"commit": head, "note": "counts recorded by mechanical_checks.py --save-baseline",
                       "counts": {r["name"]: r["count"] for r in results}}, f, indent=2)
        print("baseline saved to", os.path.abspath(a.baseline), "(commit %s)" % head)

    if a.json:
        print(json.dumps(dict(commit=head, results=results), indent=2))
    else:
        print("Mechanical checks at %s (%s)\n" % (head, a.rev or "working tree"))
        print("%-28s %-14s %-7s %6s %9s %6s" % ("check", "rule", "result", "count", "baseline", "delta"))
        for r in results:
            d = "" if r["delta"] is None else ("%+d" % r["delta"])
            b = "" if r["baseline"] is None else str(r["baseline"])
            print("%-28s %-14s %-7s %6d %9s %6s" % (r["name"], r["area"], r["result"], r["count"], b, d))
        print()
        for r in results:
            show = r["result"] in ("FAIL", "REVIEW") or a.verbose
            if show and r["details"]:
                print("[%s] %s: %s" % (r["result"], r["name"], r["what"]))
                for d in r["details"]:
                    print("    " + d)
        drift = [r for r in results if r["delta"] and r["delta"] > 0 and r["result"] == "INFO"]
        if drift:
            print("\nGrowing counts since the baseline (look at these first):")
            for r in drift:
                print("  %-28s %+d" % (r["name"], r["delta"]))
    return 1 if any(r["result"] == "FAIL" for r in results) else 0


if __name__ == "__main__":
    sys.exit(main())
