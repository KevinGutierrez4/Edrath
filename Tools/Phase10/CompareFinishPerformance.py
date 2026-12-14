import json,sys,statistics
from pathlib import Path
base=Path('ArtDirection/candidates/NivoriaFinish_v001/Evidence')
off,on=map(lambda name:base/name,sys.argv[1:3]);out=base/sys.argv[3]
if out.exists():raise SystemExit('Preserve earlier comparisons')
def read(folder,label):
 rows=[json.loads((folder/(label+'-'+str(i)+'.json')).read_text()) for i in range(3)]
 for row in rows:
  assert row['frames']==90 and row['warmup']==30
  assert next(c['median'] for c in row['counters'] if c['name']=='Render/Triangles Count')>1000,'World rendering must be measured'
 result={'frameMs':{'median':statistics.median(r['frameMs']['median'] for r in rows),'p95':statistics.median(r['frameMs']['p95'] for r in rows),'worst':max(r['frameMs']['max'] for r in rows)},'counters':{},'missing':rows[0]['missing'],'zeroAll':rows[0]['zeroAll'],'environment':{k:rows[0].get(k) for k in ['mode','device','screen','unity','seed']}}
 for metric in rows[0]['counters']:
  key=metric['name'];result['counters'][key]={'unit':metric['unit'],'median':statistics.median(next(c['median'] for c in r['counters'] if c['name']==key) for r in rows)}
 return result
comparison={'disabled':sys.argv[1],'enabled':sys.argv[2],'note':'Same cumulative development executable. Three independent 90-frame windows after 30 warmup frames for each situation/configuration. Diagnostic batch measurements; not human windowed FPS acceptance.','situations':{}}
for label in ['exterior','gallery']:
 a,b=read(off,label),read(on,label);assert a['environment']==b['environment'],'Matching measurement mode/hardware/quality/seed required'
 comparison['situations'][label]={'disabled':a,'enabled':b,'frameMedianChangePercent':100*(b['frameMs']['median']/a['frameMs']['median']-1)}
ga=json.loads((off/'GeometryBudget.json').read_text());gb=json.loads((on/'GeometryBudget.json').read_text());assert ga['instantiatedTriangles']==gb['instantiatedTriangles'],'Consolidation must conserve triangles';assert ga['pointLights']==gb['pointLights'],'Lighting must stay equivalent'
comparison['geometry']={'disabled':ga,'enabled':gb}
out.write_text(json.dumps(comparison,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps({'output':str(out),'geometry':comparison['geometry'],'frameMedianChangePercent':{k:v['frameMedianChangePercent'] for k,v in comparison['situations'].items()}}))
