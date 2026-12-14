"""Record this authorized art integration in the existing append-only project ledger."""
from pathlib import Path
import json
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "Docs/Phase9/Evidence/UrbanRevision_20261122_01"
REGISTRY = Path("C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py")


def record(data, name):
    request = EVIDENCE / (name + ".record.json")
    request.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    run = subprocess.run([sys.executable, str(REGISTRY), "record", "--root", str(ROOT), "--json", str(request)], cwd=ROOT, capture_output=True, text=True, encoding="utf-8")
    (EVIDENCE / (name + ".registry.txt")).write_text(run.stdout + run.stderr, encoding="utf-8")
    print(name, run.returncode, run.stdout.strip()[:160])
    if run.returncode:
        raise RuntimeError("Registry rejected " + name + "; see retained receipt")


def files_in(folder, role="shipped"):
    return [{"path": str(p.relative_to(ROOT)).replace("\\", "/"), "role": role} for p in sorted((ROOT / folder).rglob("*")) if p.is_file()]


def main():
    payload = json.loads((EVIDENCE / "VerifiedPayload.json").read_text())
    common = {"status": "candidate", "links": [{"rel": "made-under", "to": "art:direction", "rev": 2}, {"rel": "made-by", "to": "job:phase9-urban-store-20261122"}]}
    for pack, store_id, publisher in [("architecture", "167010", "EmaceArt"), ("grass", "138810", "Objective Environment"), ("water", "191449", "IgniteCoders")]:
        files = [{"path": r["path"], "role": "source", "vendor": True} for r in payload["files"] if r["package"] == pack]
        files.append({"path": f".phase-backups/Phase9UrbanStoreArchives_20261122_01/{pack}.unitypackage", "role": "source", "vendor": True})
        record(dict(common, id="phase9/vendor/free-" + pack + "-" + store_id, kind="other", source="third-party", license="Unity Asset Store Standard EULA, package " + store_id,
                    files=files, note=f"Locally acquired free package by {publisher}; original archive retained. Selective import excludes publisher scripts/demo scenes/settings. Unity automatic material serialization upgrades are listed in PostImportVendorDiff.json. No human art approval."), "Vendor-" + pack)
    ledger = {}
    for line in (ROOT / "ArtDirection/assets.jsonl").read_text(encoding="utf-8-sig").splitlines():
        row = json.loads(line)
        ledger[row["id"]] = row
    refresh = {"phase9/place/exterior-surface-v002": "Cumulative scene now integrates the free Store cities/grass/water, preserving original campaign/camera. Technical candidate, no human acceptance.",
               "phase9/place/exterior-forest-v001": "67 trees and307 plants relocated from city footprints;3500 trees and11821 plants retained with their existing families, meshes, materials and proxies.",
               "phase9/place/settlements-v001": "Existing six service IDs preserved; settlement layout updated to20 Store buildings per city. Old procedural building assets and inactive scene geometry preserved."}
    for key, note in refresh.items():
        row = dict(ledger[key])
        for field in ["schema", "rev", "ts", "approver", "gates", "verdict"]:
            row.pop(field, None)
        row.update(status="candidate", note=note)
        for file in row["files"]:
            for field in ["sha256", "bytes", "missing"]:
                file.pop(field, None)
            if key.endswith("settlements-v001") and file["path"] != "Assets/Game/Resources/F9Settlements.asset":
                file["role"] = "source"
        record(row, "Refresh-" + key.split("/")[-1])
    npc_files = files_in("Assets/Game/Data/Phase9Veldrath/UrbanNpcs_v001") + [{"path": "Assets/Game/Resources/F9UrbanNpcCatalogue.asset", "role": "shipped"}, {"path": "Assets/Game/Resources/F9UrbanNpcCatalogue.asset.meta", "role": "shipped"}]
    record(dict(common, id="phase9/actors/urban-service-npcs-v001", kind="frames", source="authored", files=npc_files,
                inputs=[{"path": "Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset"}], tool={"skill": "art-asset-registry", "script": "RegionalUrbanNpcAuthor.cs"},
                note="Four independent existing-modular-character composites, eight views and two idle poses each; protagonist sources and original apothecary unchanged. Candidate for human approval."), "Urban-NPCs")
    derived = files_in("Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002")
    for file in derived:
        if "StoreWaterNoDepth.shadergraph" in file["path"]:
            file["vendor"] = True
        if "Navigation" in file["path"] and "CityNavigation_v005" not in file["path"]:
            file["role"] = "source"
    record(dict(common, id="phase9/place/store-city-integration-v002", kind="other", source="authored", license="Authored integration; derived water graph subject to Unity Asset Store Standard EULA191449",
                files=derived, parent=["phase9/vendor/free-architecture-167010", "phase9/vendor/free-grass-138810", "phase9/vendor/free-water-191449"],
                note="40 houses,122 wall segments, Store props, town lanes,67473 instanced tufts and four continuous water ribbons; preserved story, bridges, ground height and original materials. No calibrated3D class budget or human art approval asserted."), "Urban-Integration")
    record(dict(common, id="phase9/diagnostic/urban-preview-save-attempt-v001", kind="other", source="authored", status="unused",
                files=files_in("Assets/Game/Data/Phase9Veldrath/UrbanRevision_v001", "source"), note="Retained first author attempt: preview scenes cannot be saved. Shared resources restored from verified backup before successfulv002. These assets are not referenced by the delivered integration."), "Urban-UnusedAttempt")


if __name__ == "__main__":
    main()
