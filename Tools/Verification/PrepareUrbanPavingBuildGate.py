"""Freeze real executed QA receipts and Unity sources before the cumulative build."""
from pathlib import Path
import datetime
import hashlib
import json
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[2]
evidence = root / "Docs/Phase9/Evidence/UrbanPaving_20261122_01"
runs = root / "Docs/Verification/Phase2Billboard/runs"
ids = ["phase9-urban-paving-edit-20261122-01", "phase9-urban-paving-play-20261122-01"]
receipts = []
for run_id in ids:
    path = runs / (run_id + ".json")
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    assert data["success"] and data["failed"] == 0 and data["passed"] > 0, run_id
    cases = list(ET.parse(path.with_suffix(".xml")).iter("test-case"))
    assert len(cases) == data["passed"] and all(c.get("result") == "Passed" for c in cases), run_id
    receipts.append({"path": str(path.relative_to(root)).replace("\\", "/"), "sha256": hashlib.sha256(path.read_bytes()).hexdigest(), "passed": data["passed"], "failed": data["failed"]})
assert json.loads((root / "Docs/Phase9/Evidence/urban-paving-author-20261122-01.json").read_text())["success"]
sources = []
for folder in ["Assets", "Packages", "ProjectSettings"]:
    for path in sorted((root / folder).rglob("*")):
        if path.is_file():
            sources.append({"path": str(path.relative_to(root)).replace("\\", "/"), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
gate = {"passed": True, "utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "tests": receipts, "sourceCount": len(sources), "sources": sources,
        "scope": "Current regional EditMode suite including actual paving geometry queries, plus three cumulative PlayMode journeys. Visual-only first-city extension; old broad regression receipts are historical and not counted. Human art review remains pending; F9 stays open."}
target = evidence / "BuildGate.json"
assert not target.exists(), "Preserve earlier build gate"
target.write_text(json.dumps(gate, indent=2), encoding="utf-8")
print(json.dumps({"passed": True, "sources": len(sources), "tests": receipts}))
