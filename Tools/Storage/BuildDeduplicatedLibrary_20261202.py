"""Content-addressed archival copy, preserving every original path and exact bytes."""
import os,sys,json,hashlib,zipfile,shutil,time,concurrent.futures
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];USB=Path('D:/EdrathLibrary');OP=USB/'Operations/docs-builds-transfer-20261202-02';LOCAL=ROOT/'Tools/Storage/.transfer-state-20261202-02';LIVE=USB/'Project/Docs'
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def save(p,j):
 p=Path(p);p.parent.mkdir(parents=True,exist_ok=True);t=p.with_name(p.name+'.'+str(os.getpid())+'.writing');t.write_text(json.dumps(j,ensure_ascii=False,indent=2),encoding='utf-8');os.replace(t,p)
def sha(p):
 h=hashlib.sha256()
 with Path(p).open('rb') as s:
  for b in iter(lambda:s.read(1048576),b''):h.update(b)
 return h.hexdigest()
def utc():return time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime())
which=sys.argv[1];assert which in ['docs','builds'];ident='project-docs-live-20261202-02' if which=='docs' else 'old-builds-transfer-20261202-02';PACK=USB/'Packs'/ident
assert load(USB/'Library.json')['id']=='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
assert load(LOCAL/'HashResult.json')['success']
rows=[json.loads(l) for l in (LOCAL/'SourceHashes.jsonl').read_text(encoding='utf-8').splitlines()];rows=[r for r in rows if r['path'].startswith('Docs/' if which=='docs' else 'Builds/Windows/')]
assert not (PACK/'Manifest.json').exists(),'Do not replace a published pack'
known={};ars={}
for p in (USB/'Packs').glob('*/Manifest.json'):
 m=load(p)
 if m.get('diagnostic'):continue
 for a in m.get('archives',[]):ars[a['usbPath']]=a
 for f in m['files']:known.setdefault(f['sha256'],f)
# Completed checkpoints from interrupted copy attempts remain reusable, byte for byte.
for p in OP.glob('*part*.json'):
 m=load(p)
 if 'archive' not in m or 'files' not in m:continue
 a=m['archive'];ars[a['usbPath']]=a
 for f in m['files']:known.setdefault(f['sha256'],f)
PACK.mkdir(exist_ok=True)
# Preserve incomplete ZIPs outside the published library index, without deleting them.
for p in PACK.rglob('*.zip'):
 rel=p.relative_to(USB).as_posix()
 if rel not in ars:
  dest=OP/'InterruptedArchives'/(str(time.time_ns())+'-'+p.name);dest.parent.mkdir(exist_ok=True);os.rename(p,dest)
existing=set()
if which=='docs':
 for parent,dirs,names in os.walk(LIVE):
  existing.update((Path(parent)/n).relative_to(USB).as_posix() for n in names)
aliases=[];pending=[];reused=0;reusedBytes=0;intra=0
for i,row in enumerate(rows):
 src=ROOT/row['path'];s=src.stat();assert s.st_size==row['bytes'] and s.st_mtime_ns==row['mtimeNs'],'Source changed'
 rawpath='Project/'+row['path'];canonical=None
 if which=='docs' and rawpath in existing:
  canonical=dict(usbPath=rawpath,storage='file',sha256=row['sha256'],bytes=row['bytes'])
  known.setdefault(row['sha256'],canonical)
 elif row['sha256'] in known:
  canonical=known[row['sha256']];reused+=1;reusedBytes+=row['bytes']
  if canonical.get('storage')=='pending':intra+=1
 else:
  canonical=dict(storage='pending',sha256=row['sha256'],bytes=row['bytes'],sourceRow=row)
  known[row['sha256']]=canonical;pending.append(canonical)
 title=src.name;text=''
 if which=='docs' and src.suffix.lower() in ['.md','.txt'] and row['bytes']<524288:
  text=src.read_text(encoding='utf-8-sig',errors='replace');title=next((l[2:] for l in text.splitlines() if l.startswith('# ')),title)
 aliases.append((row,canonical,title,text))
groups=[];group=[];size=0
for canonical in pending:
 if group and (size+canonical['bytes']>1400000000 or len(group)>=5000):groups.append(group);group=[];size=0
 group.append(canonical);size+=canonical['bytes']
if group:groups.append(group)
save(OP/(which+'-DedupPlan.json'),dict(files=len(rows),raw=sum(1 for r,c,t,x in aliases if c.get('storage')=='file' and c['usbPath']=='Project/'+r['path']),reusedFiles=reused,reusedLogicalBytes=reusedBytes,newUniqueFiles=len(pending),newUniqueBytes=sum(r['bytes'] for r in pending),parts=len(groups)))
last=0;done=0
for i,group in enumerate(groups,1):
 name=which+'-dedup-part-%03d.zip'%i;dest=PACK/name;stage=LOCAL/'Staging'/ident/name;stage.parent.mkdir(parents=True,exist_ok=True);assert not stage.exists() and not dest.exists()
 records=[]
 with zipfile.ZipFile(stage,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=1,allowZip64=True) as z:
  for c in group:
   row=c['sourceRow'];h=hashlib.sha256()
   with (ROOT/row['path']).open('rb') as a,z.open(row['path'],'w',force_zip64=True) as b:
    for data in iter(lambda:a.read(1048576),b''):h.update(data);b.write(data)
   assert h.hexdigest()==row['sha256'],'Source changed while packing'
   c.update(storage='zip',usbPath=dest.relative_to(USB).as_posix(),member=row['path'])
   records.append(dict(originalPath=row['path'],usbPath=c['usbPath'],storage='zip',member=c['member'],bytes=row['bytes'],sha256=row['sha256'],title=Path(row['path']).name,text='',kind='document-evidence' if which=='docs' else 'old-build'));done+=1
   if time.time()-last>5:save(OP/('Progress-dedup-'+which+'.json'),dict(stage='pack-local',done=done,total=len(pending),part=i,parts=len(groups),utc=utc()));last=time.time()
 expected=sha(stage);assert stage.stat().st_size<4294967295
 save(OP/('Progress-dedup-'+which+'.json'),dict(stage='copy-sequential-to-usb',part=i,parts=len(groups),bytes=stage.stat().st_size,utc=utc()))
 shutil.copyfile(stage,dest);assert sha(dest)==expected,'Sequential USB copy mismatch'
 ar=dict(usbPath=dest.relative_to(USB).as_posix(),bytes=dest.stat().st_size,sha256=expected);ars[ar['usbPath']]=ar
 save(OP/(which+'-dedup-part-%03d.json'%i),dict(archive=ar,files=records))
 # Retire this program's checked temporary ZIP only after its external equivalent hashes match.
 assert stage.resolve().is_relative_to((LOCAL/'Staging').resolve());stage.unlink()
files=[]
for row,c,title,text in aliases:
 assert c.get('storage','file')!='pending'
 f=dict(originalPath=row['path'],usbPath=c['usbPath'],storage=c.get('storage','file'),bytes=row['bytes'],sha256=row['sha256'],title=title,text=text,kind='live-document' if which=='docs' else 'old-build')
 if f['storage']=='zip':f['member']=c['member']
 files.append(f)
used=sorted({r['usbPath'] for r in files if r['storage']=='zip'});archives=[ars[k] for k in used]
m=dict(schema=2,id=ident,format='verified-files-and-zip',sourceFolder='Docs' if which=='docs' else 'Builds/Windows',createdUtc=utc(),archives=archives,files=files,copyComplete=True,localOriginalsRetained=True,contentDeduplicated=True)
if which=='docs':m.update(liveDirectory='Project/Docs',virtualEvidence=True)
save(PACK/'Manifest.pending.json',m)
save(OP/(which+'-DedupCopyResult.json'),dict(success=True,files=len(files),bytes=sum(r['bytes'] for r in files),newArchives=len(groups),referencedArchives=len(archives),reusedFiles=reused,reusedLogicalBytes=reusedBytes,utc=utc()))
print('COPIED DEDUPLICATED',which,len(files),flush=True)
