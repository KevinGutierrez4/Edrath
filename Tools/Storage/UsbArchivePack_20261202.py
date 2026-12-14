"""Verified USB archival copy. Never removes local originals."""
import os,sys,json,hashlib,zipfile,time,shutil,stat as stat_module,concurrent.futures,collections
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/ExternalLibrary/Transfer_20261202_01'
USB=Path('D:/EdrathLibrary')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def save(p,j):
 p=Path(p);t=Path(str(p)+'.writing');t.write_text(json.dumps(j,ensure_ascii=False,indent=2),encoding='utf-8');os.replace(t,p)
def digest(p):
 h=hashlib.sha256()
 with Path(p).open('rb') as f:
  for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
 return h.hexdigest()
def safe(base,rel):
 p=Path(os.path.abspath(os.path.join(str(base),rel)));p.relative_to(base);return p
plan=load(DOC/'Plan.json')
assert load(USB/'Library.json')['id']==plan['usbLibraryId']
ID='history-transfer-20261202-01';PACK=USB/'Packs'/ID
if sys.argv[1]=='copy':
 assert not (PACK/'Manifest.json').exists() and not (PACK/'Manifest.pending.json').exists(),'Published pack cannot be overwritten'
 PACK.mkdir(exist_ok=True);(PACK/'Archives').mkdir(exist_ok=True);files=[];archives=[];total=len(plan['files']);done=0;last=0;archive=None;sink=None;archive_bytes=0;archive_members=0;archive_name=''
 save(DOC/'DiskBefore.json',{'utc':time.time(),'C':shutil.disk_usage(ROOT)._asdict(),'D':shutil.disk_usage(USB)._asdict()})
 class StreamingSink:
  def __init__(self,p):self.file=p.open('xb',buffering=1024*1024);self.position=0
  def write(self,b):n=self.file.write(b);self.position+=n;return n
  def tell(self):return self.position
  def seek(self,*a):raise OSError('Continuous ZIP stream')
  def flush(self):return self.file.flush()
  def close(self):self.file.flush();os.fsync(self.file.fileno());self.file.close()
 def finish_zip():
  global archive,sink
  if archive is None:return
  archive.close();sink.close();p=PACK/'Archives'/archive_name
  archives.append({'usbPath':p.relative_to(USB).as_posix(),'sha256':digest(p),'bytes':p.stat().st_size});archive=None
 plan_map={r['path']:r for r in plan['files']};recovered=set()
 for archive_path in sorted((PACK/'Archives').glob('part-*.zip')):
  with zipfile.ZipFile(archive_path,'r') as previous:
   for info in previous.infolist():
    rel=info.filename;row=plan_map[rel];h=hashlib.sha256()
    with previous.open(info) as stream:
     for chunk in iter(lambda:stream.read(1024*1024),b''):h.update(chunk)
    files.append({'originalPath':rel,'usbPath':archive_path.relative_to(USB).as_posix(),'storage':'zip','member':rel,'bytes':info.file_size,'sha256':h.hexdigest(),'mtimeUtc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime(row['mtimeMs']/1000)),'title':Path(rel).name,'text':'','kind':row['kind']});recovered.add(rel)
  archives.append({'usbPath':archive_path.relative_to(USB).as_posix(),'sha256':digest(archive_path),'bytes':archive_path.stat().st_size})
 done=len(files)
 def prepare(row):
  source=safe(ROOT,row['path']);stat=os.lstat(source)
  assert stat.st_size==row['bytes'] and abs(stat.st_mtime*1000-row['mtimeMs'])<2,'Source changed: '+row['path']
  assert stat_module.S_ISREG(stat.st_mode) and not (getattr(stat,'st_file_attributes',0)&0x400)
  data=None;small_hash=None
  if stat.st_size<=1048576:
   with source.open('rb') as f:data=f.read()
   small_hash=hashlib.sha256(data).hexdigest()
   assert source.stat().st_mtime_ns==stat.st_mtime_ns,'Source changed while reading'
  return row,source,stat,data,small_hash
 def pending_rows():
  pool=concurrent.futures.ThreadPoolExecutor(max_workers=12);queue=collections.deque();todo=iter(r for r in plan['files'] if r['path'] not in recovered)
  try:
   for _ in range(48):
    row=next(todo,None)
    if row is None:break
    queue.append(pool.submit(prepare,row))
   while queue:
    future=queue.popleft();row=next(todo,None)
    if row is not None:queue.append(pool.submit(prepare,row))
    yield future.result()
  finally:pool.shutdown()
 for row,source,stat,small_data,small_hash in pending_rows():
  rel=row['path']
  h=hashlib.sha256();text='';title=source.name
  if row['kind']=='historical-media':
   dest=PACK/'Files'/rel;dest.parent.mkdir(parents=True,exist_ok=True)
   if dest.exists():
    result=small_hash or digest(source);assert dest.stat().st_size==stat.st_size and digest(dest)==result,'Existing staging file differs'
   else:
    with source.open('rb') as a,dest.open('xb') as b:
     for chunk in iter(lambda:a.read(1024*1024),b''):h.update(chunk);b.write(chunk)
    result=h.hexdigest();assert digest(dest)==result
   record={'originalPath':rel,'usbPath':dest.relative_to(USB).as_posix(),'storage':'file'}
  else:
   if archive is None or archive_bytes+stat.st_size>1500000000 or archive_members>=5000:
    finish_zip();archive_name='part-%03d.zip'%(len(archives)+1);sink=StreamingSink(PACK/'Archives'/archive_name);archive=zipfile.ZipFile(sink,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=3,allowZip64=True);archive_bytes=0;archive_members=0
   if small_data is not None:
    with archive.open(rel,'w',force_zip64=True) as b:b.write(small_data)
    result=small_hash
   else:
    with source.open('rb') as a,archive.open(rel,'w',force_zip64=True) as b:
     for chunk in iter(lambda:a.read(1024*1024),b''):h.update(chunk);b.write(chunk)
    result=h.hexdigest()
   archive_bytes+=stat.st_size;archive_members+=1
   record={'originalPath':rel,'usbPath':(PACK/'Archives'/archive_name).relative_to(USB).as_posix(),'storage':'zip','member':rel}
  if small_data is None:assert source.stat().st_size==stat.st_size and source.stat().st_mtime_ns==stat.st_mtime_ns,'Source changed while copying: '+rel
  record.update({'bytes':stat.st_size,'sha256':result,'mtimeUtc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime(stat.st_mtime)),'title':title,'text':text,'kind':row['kind']});files.append(record);done+=1
  if time.time()-last>5:
   save(DOC/'Progress.json',{'stage':'copy','done':done,'total':total,'bytesCopied':sum(f['bytes'] for f in files),'last':rel,'utc':time.time()});last=time.time()
 finish_zip();manifest={'schema':2,'id':ID,'libraryId':plan['usbLibraryId'],'sourceFolder':'Mixed reviewed history','createdUtc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),'format':'verified-files-and-zip','archives':archives,'files':files,'localOriginalsRetained':True,'copyComplete':True};save(PACK/'Manifest.pending.json',manifest);save(DOC/'CopyResult.json',{'success':True,'files':len(files),'logicalBytes':sum(f['bytes'] for f in files),'archives':len(archives),'storedArchiveBytes':sum(a['bytes'] for a in archives)})
 print('COPY COMPLETE',len(files),flush=True)
elif sys.argv[1]=='verify':
 pending=PACK/'Manifest.pending.json';manifest=load(pending if pending.exists() else PACK/'Manifest.json');opened={};done=0;last=0
 try:
  for a in manifest['archives']:assert digest(safe(USB,a['usbPath']))==a['sha256'],'Archive checksum mismatch'
  for f in manifest['files']:
   if f['storage']=='file':actual=digest(safe(USB,f['usbPath']))
   else:
    ap=f['usbPath']
    if ap not in opened:opened[ap]=zipfile.ZipFile(safe(USB,ap),'r')
    h=hashlib.sha256()
    with opened[ap].open(f['member']) as s:
     for b in iter(lambda:s.read(1024*1024),b''):h.update(b)
    actual=h.hexdigest()
   assert actual==f['sha256'],'Member mismatch: '+f['originalPath'];done+=1
   if time.time()-last>5:save(DOC/'Progress.json',{'stage':'verify','done':done,'total':len(manifest['files']),'last':f['originalPath'],'utc':time.time()});last=time.time()
 finally:
  for z in opened.values():z.close()
 manifest['verifiedUtc']=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime());save(PACK/'Manifest.json',manifest)
 save(DOC/'VerifiedCopy.json',{'success':True,'files':done,'logicalBytes':sum(f['bytes'] for f in manifest['files']),'manifestSha256':digest(PACK/'Manifest.json'),'archives':len(manifest['archives'])});print('VERIFIED',done,flush=True)
else:raise ValueError('copy or verify')
