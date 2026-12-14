"""Read-only source and F9 art inventory. Writes a new evidence file only."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path


def digest(path):
    value = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


parser = argparse.ArgumentParser()
parser.add_argument("output", type=Path)
args = parser.parse_args()
if args.output.exists():
    raise SystemExit("Fresh output required; historical evidence is preserved")
baseline_path = Path("Docs/Architecture/Evidence/Phase7SealInteraction_20261118_01/source-before-build.json")
baseline = json.loads(baseline_path.read_text(encoding="utf-8-sig"))
changed, missing, same = [], [], 0
for row in baseline["files"]:
    path = Path(row["path"])
    if not path.is_file():
        missing.append(row["path"])
        continue
    actual = digest(path)
    if actual == row["sha256"].lower():
        same += 1
    else:
        changed.append(dict(path=row["path"], before=row["sha256"], now=actual))
original = {row["path"] for row in baseline["files"]}
new, runner_temporary = [], []
for folder in ("Assets", "Packages", "ProjectSettings"):
    for path in Path(folder).rglob("*"):
        name = path.as_posix()
        if not path.is_file() or name in original:
            continue
        if path.name.startswith("InitTestScene"):
            runner_temporary.append(name)
        else:
            new.append(name)
latest = {}
for line in Path("ArtDirection/assets.jsonl").read_text(encoding="utf-8-sig").splitlines():
    if line.strip():
        row = json.loads(line)
        if row["id"].startswith("phase9/"):
            latest[row["id"]] = row
art = []
for row in latest.values():
    for item in row.get("files", []):
        path = Path(item["path"])
        actual = digest(path) if path.is_file() else None
        art.append(dict(id=row["id"], path=item["path"], expected=item.get("sha256"), actual=actual, matches=actual == item.get("sha256")))
report = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
              scope="Progress-only read-only inventory against the retained F7 build source. Not a new-build correspondence, closure, input-lineage or human-art approval. Runner temporary files are listed separately while tests may be running.",
              baseline=str(baseline_path), baselineFiles=len(baseline["files"]), same=same,
              changed=changed, missing=missing, new=sorted(new), runnerTemporary=runner_temporary,
              artFiles=art, artMatched=sum(row["matches"] for row in art), artTotal=len(art))
args.output.parent.mkdir(parents=True, exist_ok=True)
args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(dict(same=same, changed=len(changed), missing=len(missing), new=len(new), artMatched=report["artMatched"], artTotal=len(art), runnerTemporary=runner_temporary)))
raise SystemExit(2 if missing or report["artMatched"] != len(art) else 0)
