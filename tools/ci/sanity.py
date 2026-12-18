"""Basic sanity checks that need no Unity Editor: the repository still imports and the assemblies still line up.

Usage (from anywhere; Python 3.10+, standard library only, needs git on PATH):

    python -I tools/ci/sanity.py                 run every check, exit 0 = all pass, 1 = a check failed
    python -I tools/ci/sanity.py --write-baseline rewrite tools/ci/known_unresolved_guids.txt from the current tree

It reads what git TRACKS (`git ls-files`), so a local run and a CI run on a fresh clone see the same files.

Checks
1. meta files      every tracked asset and folder under Assets/ has a tracked .meta; every tracked .meta has its
                   asset (a folder .meta of an empty folder, which git cannot hold, and a .meta whose asset git
                   ignores, are allowed); no two .meta files share a GUID.
2. references      no scene, prefab, asset, material, controller or UI file references a GUID that no tracked
                   .meta defines, unless it is in tools/ci/known_unresolved_guids.txt. That list holds the GUIDs of
                   package and built-in assets (URP, TextMeshPro, Fusion, ...), which live outside the repository;
                   it was frozen from the tree, so it says "known today", not "proved to resolve".
3. assemblies      each CluckWars asmdef references only CluckWars layers below it (Core < Gameplay < Presentation
                   < Diagnostics < App, ARCH-LAY-01); every asmref names an asmdef that exists; every runtime .cs
                   under Assets/_Game/Scripts belongs to a CluckWars assembly (ARCH-LAY-02/08); every assembly that
                   references Fusion is in AssembliesToWeave (ARCH-LAY-06).
4. text files      no merge-conflict markers in tracked text files; every .unity and .prefab is Unity text YAML,
                   except a file .gitattributes marks binary (Map.unity is binary on purpose, see .gitattributes).
5. docs            the generated blocks of docs/FILE_STRUCTURE.md match the tree (tools/docs/file_structure.py check).
"""
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(REPO, "tools", "docs"))
import file_structure as fs  # noqa: E402  (shares the asmdef/weave reader with the docs tool)

BASELINE = os.path.join(HERE, "known_unresolved_guids.txt")
GUID_META_RE = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
GUID_REF_RE = re.compile(r"guid:\s*([0-9a-f]{32})")
# Unity's own built-in resources: fixed GUIDs that never have a .meta file.
BUILTIN_GUIDS = {"0000000000000000e000000000000000", "0000000000000000f000000000000000",
                 "0000000000000000d000000000000000"}
REF_EXTS = (".unity", ".prefab", ".asset", ".mat", ".controller", ".overrideController", ".anim", ".playable",
            ".mixer", ".physicMaterial", ".physicsMaterial2D", ".lighting", ".renderTexture", ".spriteatlas",
            ".spriteatlasv2", ".shadergraph", ".shadersubgraph", ".vfx", ".uss", ".uxml", ".tss", ".mask",
            ".brush", ".flare", ".guiskin", ".fontsettings", ".terrainlayer", ".signal", ".preset")
TEXT_EXTS = (".cs", ".asmdef", ".asmref", ".json", ".md", ".txt", ".py", ".ps1", ".bat", ".sh", ".yml", ".yaml",
             ".uss", ".uxml", ".tss", ".shader", ".hlsl", ".cginc", ".html", ".js", ".css", ".unity", ".prefab",
             ".asset", ".mat", ".controller", ".meta", ".fusion", ".inputactions", ".shadergraph")


def git(*args):
    out = subprocess.run(["git", "-C", REPO, *args], check=True, capture_output=True, text=True, encoding="utf-8")
    return out.stdout


def tracked():
    return [p for p in git("ls-files", "-z").split("\0") if p]


def unity_visible(rel):
    """False for paths inside folders Unity never imports (`Name~`, `.hidden`) and for hidden files."""
    return not any(part.endswith("~") or part.startswith(".") for part in rel.split("/"))


def read(rel):
    with open(os.path.join(REPO, *rel.split("/")), encoding="utf-8", errors="replace") as f:
        return f.read()


class Report:
    def __init__(self):
        self.failures = []

    def check(self, name, problems, ok_note=""):
        if problems:
            self.failures.append(name)
            print(f"FAIL  {name} ({len(problems)})")
            for p in problems[:50]:
                print(f"      {p}")
            if len(problems) > 50:
                print(f"      ... and {len(problems) - 50} more")
        else:
            print(f"ok    {name}" + (f": {ok_note}" if ok_note else ""))


# ---------------------------------------------------------------- 1. meta files

def check_metas(files, rep):
    assets = [f for f in files if f.startswith("Assets/") and unity_visible(f)]
    metas = {f for f in assets if f.endswith(".meta")}
    plain = {f for f in assets if not f.endswith(".meta")}
    folders = set()
    for f in plain:
        parts = f.split("/")
        for i in range(2, len(parts)):
            folders.add("/".join(parts[:i]))

    missing = sorted(f for f in plain | folders if f + ".meta" not in metas)
    orphans = []
    candidates = sorted(m for m in metas if m[:-5] not in plain and m[:-5] not in folders)
    ignored = set()
    if candidates:
        res = subprocess.run(["git", "-C", REPO, "check-ignore", "--no-index", "--stdin"], input="\n".join(c[:-5] for c in candidates),
                             capture_output=True, text=True)
        ignored = set(res.stdout.split("\n"))
    for m in candidates:
        if m[:-5] in ignored:
            continue  # the asset exists on a developer machine but git ignores it (e.g. a generated .csproj)
        if re.search(r"^folderAsset:\s*yes", read(m), re.M):
            continue  # an empty folder: git cannot hold it, Unity keeps its .meta
        orphans.append(m)
    rep.check("every asset and folder has a .meta", missing, f"{len(plain)} files, {len(folders)} folders")
    rep.check("every .meta has its asset", orphans)

    by_guid = {}
    dups = []
    for m in sorted(metas):
        g = GUID_META_RE.search(read(m))
        if not g:
            dups.append(f"{m}: no guid line")
            continue
        if g.group(1) in by_guid:
            dups.append(f"{g.group(1)}: {by_guid[g.group(1)]} and {m}")
        else:
            by_guid[g.group(1)] = m
    rep.check("no duplicate GUIDs", dups, f"{len(by_guid)} GUIDs")
    return set(by_guid)


# ---------------------------------------------------------------- 2. references

def unresolved_refs(files, known):
    found = {}
    for f in files:
        if f.startswith("Assets/") and unity_visible(f) and f.endswith(REF_EXTS):
            for g in GUID_REF_RE.findall(read(f)):
                if g not in known and g not in BUILTIN_GUIDS:
                    found.setdefault(g, set()).add(f)
    return found


def read_baseline():
    if not os.path.exists(BASELINE):
        return set()
    with open(BASELINE, encoding="utf-8") as f:
        return {line.split()[0] for line in f if line.strip() and not line.startswith("#")}


def write_baseline(found):
    with open(BASELINE, "w", encoding="utf-8", newline="\n") as f:
        f.write("# GUIDs referenced from Assets/ that no tracked .meta defines: package and built-in assets\n"
                "# (URP, TextMeshPro, Fusion, ...), which live outside the repository. tools/ci/sanity.py fails on\n"
                "# any GUID that is not here. Frozen from the tree, so an entry means 'known', not 'proved to resolve'.\n"
                "# Regenerate with: python -I tools/ci/sanity.py --write-baseline (only after checking the new GUID\n"
                "# opens fine in the Editor). Format: <guid> <one file that references it>\n")
        for g in sorted(found):
            f.write(f"{g} {sorted(found[g])[0]}\n")


def check_refs(files, known, rep):
    found = unresolved_refs(files, known)
    base = read_baseline()
    new = sorted(f"{g} referenced by {', '.join(sorted(found[g])[:3])}" for g in found if g not in base)
    rep.check("no new unresolved GUID references", new, f"{len(found)} known external GUIDs")
    stale = sorted(base - set(found))
    if stale:
        print(f"note  {len(stale)} baseline GUID(s) no longer referenced; refresh with --write-baseline")


# ---------------------------------------------------------------- 3. assemblies

def check_assemblies(rep):
    m = fs.Model()
    layers = fs.LAYER_ORDER
    names = {a.get("name") for a in m.asmdefs.values()}
    upward, fusion_unwoven = [], []
    for folder, asm in sorted(m.asmdefs.items()):
        name = asm.get("name", "?")
        refs = [m.ref_name(r) for r in asm.get("references", [])]
        if name in layers:
            for r in refs:
                if r in layers and layers.index(r) >= layers.index(name):
                    upward.append(f"{name} references {r} (same or higher layer)")
        if any(r.startswith("Fusion") for r in refs) and name not in m.weave:
            fusion_unwoven.append(f"{name} references Fusion but is not in AssembliesToWeave ({fs.WEAVE_CONFIG})")
    bad_refs = sorted(f"{folder}: asmref names {target}, which no asmdef defines"
                      for folder, target in m.asmrefs.items() if target not in names)
    loose = sorted(f for f in m.cs if f.startswith(fs.SCRIPTS + "/") and "/Editor/" not in f
                   and m.assembly_of(f) not in layers)
    rep.check("assembly layers reference only downward", upward)
    rep.check("every asmref names an existing asmdef", bad_refs)
    rep.check("every runtime script belongs to a CluckWars assembly", loose, f"{len(m.cs)} .cs files")
    rep.check("every Fusion assembly is woven", fusion_unwoven)


# ---------------------------------------------------------------- 4. text files

def binary_by_attr(files):
    """The files .gitattributes marks binary (e.g. Map.unity, which Unity keeps in its binary format)."""
    res = subprocess.run(["git", "-C", REPO, "check-attr", "binary", "--stdin"], input="\n".join(files),
                         capture_output=True, text=True, check=True)
    return {line.split(": binary: ")[0] for line in res.stdout.splitlines() if line.endswith(": binary: set")}


def check_text(files, rep):
    markers = []
    not_yaml = []
    candidates = [f for f in files if f.endswith(TEXT_EXTS) and os.path.isfile(os.path.join(REPO, *f.split("/")))]
    binary = binary_by_attr(candidates)
    for f in candidates:
        if f in binary:
            continue
        text = read(f)
        for i, line in enumerate(text.split("\n"), 1):
            if line.startswith(("<<<<<<< ", ">>>>>>> ")) or line in ("<<<<<<<", ">>>>>>>"):
                markers.append(f"{f}:{i}")
                break
        if f.startswith("Assets/") and f.endswith((".unity", ".prefab")) and not text.startswith("%YAML"):
            not_yaml.append(f)
    rep.check("no merge-conflict markers", markers)
    rep.check("scenes and prefabs are text YAML (unless .gitattributes marks them binary)", not_yaml)


# ---------------------------------------------------------------- 5. docs

def check_docs(rep):
    res = subprocess.run([sys.executable, "-I", os.path.join(REPO, "tools", "docs", "file_structure.py"), "check"],
                         capture_output=True, text=True)
    out = (res.stdout + res.stderr).strip().splitlines()
    rep.check("docs/FILE_STRUCTURE.md generated blocks match", out if res.returncode else [])


def main(argv):
    files = tracked()
    if "--write-baseline" in argv:
        known = {g for f in files if f.startswith("Assets/") and unity_visible(f) and f.endswith(".meta")
                 for g in GUID_META_RE.findall(read(f))}
        found = unresolved_refs(files, known)
        write_baseline(found)
        print(f"wrote {len(found)} GUIDs to {os.path.relpath(BASELINE, REPO)}")
        return 0
    rep = Report()
    known = check_metas(files, rep)
    check_refs(files, known, rep)
    try:
        check_assemblies(rep)
    except fs.RepoError as e:
        rep.check("assemblies readable", [str(e)])
    check_text(files, rep)
    check_docs(rep)
    print()
    if rep.failures:
        print(f"FAILED: {len(rep.failures)} check(s): {', '.join(rep.failures)}")
        return 1
    print("All sanity checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
