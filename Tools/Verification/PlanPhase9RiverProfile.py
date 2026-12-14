"""Read-only physical river profile for the existing, undirected G2 water network."""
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
    raise SystemExit("Fresh output required")
grid = Path("Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002/RegionalTerrainGrid.asset")
text = grid.read_text(encoding="utf-8-sig")
values = [float(x) for x in re.search(r"  Heights:\n(.*?)  Land:", text, re.S).group(1).split("  - ") if x.strip()]
land = bytes.fromhex(re.search(r"  Land: ([0-9a-fA-F]+)", text).group(1))


def height(p):
    gx, gz = (p[0]+232)/4, (p[1]+360)/4
    x, z = math.floor(gx), math.floor(gz)
    if x < 0 or z < 0 or x >= 242 or z >= 280 or not land[z*242+x]:
        return None
    u, v = gx-x, gz-z
    a, b, c, d = values[z*243+x], values[(z+1)*243+x], values[(z+1)*243+x+1], values[z*243+x+1]
    return (1-v)*a+(v-u)*b+u*c if v >= u else (1-u)*a+v*c+(u-v)*d


def curve(points):
    result = []
    for i in range(len(points)-1):
        a, b, c, d = points[max(0,i-1)], points[i], points[i+1], points[min(len(points)-1,i+2)]
        for n in range(21 if i == len(points)-2 else 20):
            t = n/20
            uv = [.5*(2*b[k]+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t) for k in (0,1)]
            result.append(((uv[0]-.24)*960,44+(uv[1]-.36)*1120))
    return result


main = [(.70,.95),(.66,.8),(.63,.63),(.52,.49),(.40,.34),(.34,.25),(.43,.12),(.40,.03)]
points = curve(main)
# The atlas draws no arrows. Its central highland is a watershed, not a lowland
# confluence fed uphill from three coastlines. Split without changing any X/Z.
branches = [points[:41][::-1],points[40:],curve([(.20,.69),(.31,.59),main[2]])[::-1],curve([(.88,.69),(.80,.59),main[2]])[::-1]]
summaries = []
profiles = []
for name, branch in zip(("north","south","west","east"),branches):
    samples = []
    for a,b in zip(branch,branch[1:]):
        count = max(1,math.ceil(math.dist(a,b)))
        samples.extend((a[0]+(b[0]-a[0])*n/count,a[1]+(b[1]-a[1])*n/count) for n in range(count))
    samples.append(branch[-1])
    water = float("inf")
    maximum_cut = maximum_width = maximum_slope = 0.
    missing = 0
    rows = []
    for i,p in enumerate(samples):
        h = height(p)
        if h is None:
            missing += 1
            continue
        water = min(water,h-.35)
        bed = water-.25
        cut = h-bed
        bank_radius = 4+cut/math.tan(math.radians(25))
        maximum_cut = max(maximum_cut,cut)
        maximum_width = max(maximum_width,bank_radius*2)
        if rows:
            maximum_slope = max(maximum_slope,math.degrees(math.atan(abs(water-rows[-1]["water"])/max(.00001,math.dist(p,rows[-1]["xz"])))))
        rows.append(dict(xz=p,originalGround=h,water=water,bed=bed,bankRadius=bank_radius))
    summaries.append(dict(branch=name,samples=len(rows),missingCoastalSamples=missing,sourceWater=rows[0]["water"],outletWater=rows[-1]["water"],maximumRequiredCut=maximum_cut,maximumBankEnvelope=maximum_width,maximumWaterSlopeDegrees=maximum_slope,
                          legacyCentrelineSamples=sum(-48<=r["xz"][0]<=48 and -12<=r["xz"][1]<=100 for r in rows)))
    profiles.append(dict(branch=name,samples=rows))
report = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),scope="Read-only planning, NOT river/bridge implementation. Existing undirected G2 geometry is split into four drainage arms at its central highland without changing X/Z, coasts, cities or dungeon anchors. Centre-line preliminary profile only: cross-section rail tests, shoreline clipping, continuous junction, actual triangle slopes, bridge supports and existing forest re-grounding remain to author/verify. No narrative or final art approval.",
              input=dict(path=grid.as_posix(),sha256=hashlib.sha256(grid.read_bytes()).hexdigest()),waterWidth=8,minimumCover=.35,bedBelowWater=.25,maximumBankSlopeDegrees=25,branches=summaries,profiles=profiles)
args.output.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding="utf-8")
print(json.dumps(summaries,ensure_ascii=False))
