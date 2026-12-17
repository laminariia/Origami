"""Run from the project root after staging new assets. Only tracked paths count."""
import re
import subprocess
import sys
from pathlib import Path


def paths(*args):
    result = subprocess.check_output(["git", *args, "-z"]).decode("utf-8")
    return set(result.split("\0")) - {""}


errors = []
tracked = paths("ls-files")
assets = {p for p in tracked if p.startswith("Assets/")}
# Unity creates folder metadata even though Git itself tracks only files.
objects = {p for p in assets if not p.endswith(".meta")}
for path in list(objects):
    for folder in Path(path).parents:
        if folder.as_posix() == "Assets":
            break
        objects.add(folder.as_posix())
guids = {}
for path in sorted(objects):
    meta = path + ".meta"
    if meta not in assets:
        errors.append("Missing " + meta)
        continue
    match = re.search(r"^guid: ([a-f0-9]{32})$", Path(meta).read_text(encoding="utf-8-sig"), re.M)
    if not match:
        errors.append("Invalid GUID: " + meta)
        continue
    guid = match[1]
    if guid in guids:
        errors.append(f"Duplicate GUID: {path} and {guids[guid]}")
    guids[guid] = path

for p in sorted(assets):
    if p.endswith(".meta") and p[:-5] not in objects:
        errors.append("Orphan " + p)
    if p.startswith("Assets/Design/") and p.lower().endswith((".cs", ".asmdef", ".asmref", ".dll")):
        errors.append("Code in Design: " + p)

if len({p.casefold() for p in objects}) != len(objects):
    errors.append("Case-only collision in Assets")
for prefix in ("Library/", "Temp/", "UserSettings/", "Logs/", "Builds/", ".omx/", ".codex/"):
    if any(p.startswith(prefix) for p in tracked):
        errors.append("Local files tracked: " + prefix)

scene = "Assets/Scenes/Workshop.unity"
prefab = "Assets/Design/Paper.prefab"
links = [(scene, prefab), (prefab, "Assets/Code/Runtime/FoldController.cs")]
for src, target in links:
    if src not in assets or target not in assets:
        errors.append(f"Missing endpoint: {src} -> {target}")
    elif not any(v == target and k in Path(src).read_text(encoding="utf-8") for k, v in guids.items()):
        errors.append(f"Broken reference: {src} -> {target}")

if len(sys.argv) == 3:
    base, branch = sys.argv[1:]
    changed = paths("diff", "--name-only", "--no-renames", base, "HEAD")
    if not branch.startswith(("design/", "code/", "integration/")):
        errors.append("Choose a design/, code/ or integration/ branch")
    for path in sorted(changed):
        if branch.startswith("design/") and not path.startswith(("Assets/Design/", "ArtSource/", "Docs/")):
            errors.append("Outside design scope: " + path)
        if branch.startswith("code/") and not path.startswith(("Assets/Code/", "Assets/Tests/", "Tools/", "Docs/")):
            errors.append("Outside code scope: " + path)

if errors:
    sys.exit("\n".join(errors))
print(f"Verified {len(guids)} Unity GUIDs and Workshop references.")
