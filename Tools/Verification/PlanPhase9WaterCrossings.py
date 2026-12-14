"""Read-only river/road measurements. No Unity assets or atlas coordinates are changed."""
import argparse
import datetime
import hashlib
import json
import math
import re
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("output", type=Path)
args = parser.parse_args()
if args.output.exists():
    raise SystemExit("Fresh output required; preserve previous measurements")
grid_path = Path("Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002/RegionalTerrainGrid.asset")
road_path = Path("Docs/Phase9/Evidence/RegionalRoadAuthor.json")
relief_path = Path("Assets/Game/Scripts/Phase8/Runtime/AtlasRelief.cs")
text = grid_path.read_text(encoding="utf-8-sig")
heights = [float(x) for x in re.search(r"  Heights:\n(.*?)  Land:", text, re.S).group(1).split("  - ") if x.strip()]
land = bytes.fromhex(re.search(r"  Land: ([0-9a-fA-F]+)", text).group(1))
fine = [float(x) for x in text.split("  SeamHeights:\n", 1)[1].split("  - ") if x.strip()]


def physical(p):
    return ((p[0] - .24) * 960, 44 + (p[1] - .36) * 1120)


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


def curve(points):
    output = [physical(points[0])]
    for i in range(len(points) - 1):
        a, b, c, d = points[max(0, i-1)], points[i], points[i+1], points[min(len(points)-1, i+2)]
        for n in range(1, 21):
            t = n / 20
            output.append(physical(tuple(.5 * (2*b[k]+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t) for k in (0, 1))))
    return output


def cross(a, b):
    return a[0]*b[1]-a[1]*b[0]


def intersection(a, b, c, d):
    u, v, w = (b[0]-a[0], b[1]-a[1]), (d[0]-c[0], d[1]-c[1]), (c[0]-a[0], c[1]-a[1])
    det = cross(u, v)
    if abs(det) < 1e-8:
        return None
    t, s = cross(w, v)/det, cross(w, u)/det
    if not (0 <= t <= 1 and 0 <= s <= 1):
        return None
    return (a[0]+u[0]*t, a[1]+u[1]*t)


main = [( .70,.95),(.66,.8),(.63,.63),(.52,.49),(.40,.34),(.34,.25),(.43,.12),(.40,.03)]
paths = [curve(p) for p in (main,[(.20,.69),(.31,.59),main[2]],[(.88,.69),(.80,.59),main[2]])]
roads = json.loads(road_path.read_text(encoding="utf-8-sig"))["details"]
crossings = []
for road in roads:
    points = [(p["x"], p["z"]) for p in road["Points"]]
    for branch, river in enumerate(paths):
        for ri in range(1, len(points)):
            for wi in range(1, len(river)):
                p = intersection(points[ri-1], points[ri], river[wi-1], river[wi])
                if p is None or any(c["road"] == road["Id"] and math.dist(p, c["xz"]) < 5 for c in crossings):
                    continue
                road_dir = (points[ri][0]-points[ri-1][0], points[ri][1]-points[ri-1][1])
                water_dir = (river[wi][0]-river[wi-1][0], river[wi][1]-river[wi-1][1])
                sine = abs(cross(road_dir, water_dir))/(math.hypot(*road_dir)*math.hypot(*water_dir))
                crossings.append(dict(road=road["Id"],branch=branch,xz=p,height=sample(p),crossingAngleDegrees=math.degrees(math.asin(min(1,sine))),
                                      provisionalDeckLengthFor8mWaterAndBanks=24/max(.01,sine),legacyFootprint=-48<=p[0]<=48 and -12<=p[1]<=100))
river_metrics = []
for branch, path in enumerate(paths):
    height = [sample(p) for p in path]
    reversed_steps = sum(a is not None and b is not None and b > a+.01 for a,b in zip(height,height[1:]))
    river_metrics.append(dict(branch=branch,length=sum(math.dist(a,b) for a,b in zip(path,path[1:])),samples=len(path),missingFloorSamples=height.count(None),
                              originalTerrainSamples=sum(-48<=p[0]<=48 and -12<=p[1]<=100 for p in path),nonDescendingSteps=reversed_steps,
                              minimumHeight=min(h for h in height if h is not None),maximumHeight=max(h for h in height if h is not None)))
result = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),scope="Plan only. Same Catmull-Rom controls/subdivision as Veldrath AtlasRelief, approved G2 road endpoint geometry preserved. Not river/bridge implementation, motor proof or hydraulics approval. Provisional8m water/24m bank-plus-water envelope measured only. Existing terrain may rise along cartographic flow: inspect before authoring; never hide water above uncarved floor.",
              inputs=[dict(path=p.as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in (grid_path,road_path,relief_path)],rivers=river_metrics,crossings=crossings)
args.output.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps(dict(rivers=river_metrics,crossings=crossings),ensure_ascii=False))
