"""Read-only measurements of the approved G2 road lines on the current physical grid."""
import datetime
import hashlib
import json
import math
import re
import sys
from pathlib import Path

output = Path(sys.argv[1] if len(sys.argv)>1 else "Docs/Phase9/Evidence/RegionalRoadPlan_20261120_01.json")
if output.exists():
    raise SystemExit("Preserve the previous measurement; choose a new output id")
grid_path = Path("Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002/RegionalTerrainGrid.asset")
text = grid_path.read_text(encoding="utf-8-sig")
heights = [float(x) for x in re.search(r"  Heights:\n(.*?)  Land:", text, re.S).group(1).split("  - ") if x.strip()]
land = bytes.fromhex(re.search(r"  Land: ([0-9a-fA-F]+)", text).group(1))
fine = [float(x) for x in text.split("  SeamHeights:\n", 1)[1].split("  - ") if x.strip()]
atlas_path = Path("Assets/Game/Resources/WorldAtlasG2.json")
region = json.loads(atlas_path.read_text(encoding="utf-8-sig"))["regions"][0]


def physical(uv):
    return ((uv[0] - .24) * 960, 44 + (uv[1] - .36) * 1120)


def sample(p):
    gx, gz = (p[0] + 232) / 4, (p[1] + 360) / 4
    x, z = math.floor(gx), math.floor(gz)
    if x < 0 or z < 0 or x >= 242 or z >= 280 or not land[z * 242 + x]:
        return None
    if -56 <= p[0] < 56 and -20 <= p[1] < 108:
        gx, gz = (p[0] + 56) / .5, (p[1] + 20) / .5
        x, z, stride, values = math.floor(gx), math.floor(gz), 225, fine
    else:
        stride, values = 243, heights
    u, v = gx - x, gz - z
    a, b = values[z * stride + x], values[(z + 1) * stride + x]
    c, d = values[(z + 1) * stride + x + 1], values[z * stride + x + 1]
    return (1-v)*a+(v-u)*b+u*c if v >= u else (1-u)*a+v*c+(u-v)*d


centre = region["sites"][4]["uv"]
centre = centre["x"], centre["y"]
rows = []
for site in region["sites"]:
    if site["kind"] not in (0, 1) or site["id"] == region["sites"][4]["id"]:
        continue
    target = site["uv"]["x"], site["uv"]["y"]
    length, slope, missing, previous, legacy_count, steepest = 0., 0., 0, None, 0, None
    for n in range(1601):
        t = n / 1600
        uv = (centre[0]+(target[0]-centre[0])*t+math.sin(t*math.pi*2)*.012,
              centre[1]+(target[1]-centre[1])*t+math.sin(t*math.pi)*.018)
        p = physical(uv)
        height = sample(p)
        if -48 <= p[0] <= 48 and -12 <= p[1] <= 100:
            legacy_count += 1
        if height is None:
            missing += 1
        if previous is not None and height is not None and previous[2] is not None:
            distance = math.hypot(p[0]-previous[0], p[1]-previous[1])
            length += math.hypot(distance, height-previous[2])
            if distance > 0:
                angle=math.degrees(math.atan(abs(height-previous[2])/distance))
                if angle>slope:
                    slope,steepest=angle,p
        previous = p[0], p[1], height
    rows.append(dict(site=site["id"], physicalLength=length, centreLineMaxSlope=slope, steepestXZ=steepest, missingFloorSamples=missing, legacyFootprintSamples=legacy_count))
report = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
              scope="Plan/measurement only: G2 road centre lines at 1601 samples each. No road mesh, collision, bridge, river, navigation journey, full-width slope or final-art approval. Samples inside the legacy footprint use grid approximation, NOT the actual original Terrain heightfield; legacyFootprintSamples exposes that limit. The original report01 statement that branches remained outside was incorrect and is retained historically, rectified here.",
              inputs=[dict(path=str(p), sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in (grid_path, atlas_path)],
              clearRoadWidth=6, targetMaximumSlope=25, roads=rows)
output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(rows))
