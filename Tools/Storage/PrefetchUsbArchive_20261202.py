"""Read-only bounded prefetch of small immutable files from the reviewed plan."""
import os,json,time,concurrent.futures
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/ExternalLibrary/Transfer_20261202_01'
plan=json.loads((doc/'Plan.json').read_text(encoding='utf-8-sig'));progress=json.loads((doc/'Progress.json').read_text(encoding='utf-8-sig'));rows=plan['files'][progress['done']:];done=0;errors=[]
def warm(row):
 if row['bytes']>1048576:return
 try:
  with (root/row['path']).open('rb') as f:
   while f.read(262144):pass
 except OSError as e:return {'path':row['path'],'error':str(e)}
with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
 for start in range(0,len(rows),500):
  errors.extend(e for e in pool.map(warm,rows[start:start+500]) if e);done+=min(500,len(rows)-start)
  if done%2000==0:(doc/'PrefetchProgress.json').write_text(json.dumps({'readOnly':True,'done':done,'total':len(rows),'errors':len(errors),'utc':time.time()}),encoding='utf-8')
(doc/'PrefetchResult.json').write_text(json.dumps({'readOnly':True,'files':done,'errors':errors}),encoding='utf-8')
print('Read-only prefetch finished',done)
