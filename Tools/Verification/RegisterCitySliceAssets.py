"""Append this authored city-reference candidate to the existing art ledger."""
from pathlib import Path
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / "Docs/Phase9/Evidence/CitySlice_20261122_01"
REGISTRY = "C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py"


def record(row, name):
    path = E / (name + ".record.json")
    path.write_text(json.dumps(row, ensure_ascii=False, indent=2), encoding="utf-8")
    run = subprocess.run([sys.executable, REGISTRY, "record", "--root", str(ROOT), "--json", str(path)], cwd=ROOT, capture_output=True, text=True, encoding="utf-8")
    (E / (name + ".registry.txt")).write_text(run.stdout + run.stderr, encoding="utf-8")
    print(name, run.returncode, run.stdout[:180], flush=True)
    assert run.returncode == 0


def main():
    latest = {}
    for line in (ROOT / "ArtDirection/assets.jsonl").read_text(encoding="utf-8-sig").splitlines():
        row = json.loads(line)
        latest[row["id"]] = row
    for key in ["phase9/place/exterior-surface-v002", "phase9/place/settlements-v001"]:
        row = dict(latest[key])
        for field in ["schema", "rev", "ts", "approver", "verdict", "gates"]:
            row.pop(field, None)
        for file in row["files"]:
            for field in ["sha256", "bytes", "missing"]:
                file.pop(field, None)
        row.update(status="candidate", note="Authorized city-quality reference: one plaza/two streets and first-town service art; original art, six IDs and40 houses retained. Human acceptance pending; historical technical gates not reused.")
        record(row, "Refresh-" + key.split("/")[-1])
    files = [{"path": str(p.relative_to(ROOT)).replace("\\", "/"), "role": "shipped"} for p in sorted((ROOT / "Assets/Game/Data/Phase9Veldrath/CitySlice_v001").rglob("*")) if p.is_file()]
    for suffix in ["", ".meta"]:
        files.append({"path": "Assets/Game/Resources/F9CitySliceLife.asset" + suffix, "role": "shipped"})
    record({"id": "phase9/place/city-quality-reference-v001", "kind": "other", "source": "authored", "status": "candidate", "files": files,
            "parent": ["phase9/vendor/free-architecture-167010", "phase9/vendor/free-grass-138810"],
            "links": [{"rel": "made-under", "to": "art:direction", "rev": 2}, {"rel": "made-by", "to": "job:city-quality-reference-20261122"}],
            "inputs": [{"path": "Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset"}],
            "tool": {"skill": "art-asset-registry", "script": "Assets/Game/Scripts/Phase7/Editor/CitySliceAuthor.cs"},
            "note": "One irregular plaza, two curved lanes, three differentiated existing stations, three local lanterns, six garden patches and four modular pixel residents (two walkers, two social idles). Real existing walk-cycle frames, no protagonist/controller/camera/vendor mutation; no new narrative/dialogue/interior or human art approval."}, "City-Quality-Reference")


if __name__ == "__main__":
    main()
