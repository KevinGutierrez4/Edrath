import pathlib,json,hashlib,concurrent.futures,time,os
root=pathlib.Path(__file__).resolve().parents[2];usb=pathlib.Path('D:/EdrathLibrary');op=usb/'Operations/docs-builds-transfer-20261202-02';local=root/'Tools/Storage/.transfer-state-20261202-02';plan=json.loads((op/'Plan.json').read_text(encoding='utf-8'));local.mkdir(exist_ok=True)
def sha(p):
 h=hashlib.sha256()
 with p.open('rb') as s:
  for b in iter(lambda:s.read(1048576),b''):h.update(b)
 return h.hexdigest()
known={}
for p in (usb/'Packs').glob('*/Manifest.json'):
 m=json.loads(p.read_text(encoding='utf-8-sig'))
 if m.get('diagnostic'):continue
 for r in m['files']:known.setdefault(r['sha256'],r)
def work(r):
 p=root/r['path'];s=p.stat();assert s.st_size==r['bytes'] and s.st_mtime_ns==r['mtimeNs'];return dict(r,sha256=sha(p))
rows=plan['docs']+plan['builds'];done=0;unique=set();reusable=0;duplicates=0;last=time.time()
with (local/'SourceHashes.jsonl').open('w',encoding='utf-8',buffering=1048576) as out,concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
 for r in pool.map(work,rows):
  out.write(json.dumps(r)+'\n');done+=1
  if r['sha256'] in known:reusable+=r['bytes']
  elif r['sha256'] in unique:duplicates+=r['bytes']
  unique.add(r['sha256'])
  if time.time()-last>5:
   out.flush();(local/'HashProgress.json').write_text(json.dumps(dict(done=done,total=len(rows),reusableBytes=reusable,duplicateBytes=duplicates)),encoding='utf-8');last=time.time()
result=dict(success=True,files=done,reusableBytes=reusable,duplicateBytes=duplicates,uniqueHashes=len(unique))
(local/'HashResult.json').write_text(json.dumps(result),encoding='utf-8');print(json.dumps(result),flush=True)
