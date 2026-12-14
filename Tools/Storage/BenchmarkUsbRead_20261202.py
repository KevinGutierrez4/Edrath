import json,time,os,hashlib,concurrent.futures
from pathlib import Path
root=Path.cwd();plan=json.loads((root/'Docs/ExternalLibrary/Transfer_20261202_01/Plan.json').read_text())
rows=[r for r in plan['files'][60000:64000] if r['bytes']<500000][:160]
def read(row):
 p=root/row['path'];s=os.lstat(p)
 with p.open('rb') as f:hashlib.sha256(f.read()).hexdigest()
 return s.st_size
start=time.monotonic();a=[read(r) for r in rows[:80]];one=time.monotonic()-start
start=time.monotonic()
with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:b=list(pool.map(read,rows[80:]))
eight=time.monotonic()-start
print(json.dumps({'sequential80Seconds':one,'parallel80Seconds':eight,'bytesOne':sum(a),'bytesEight':sum(b)}))
