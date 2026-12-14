"""Copy and independently verify external documentation and superseded builds.

This program never deletes originals. Retirement is a separate guarded PowerShell step.
"""
import os, sys, json, hashlib, shutil, zipfile, time, concurrent.futures, mmap
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
USB = Path('D:/EdrathLibrary')
OP = USB/'Operations/docs-builds-transfer-20261202-02'
KEEP = 'edrath-f9-cumulative-20261201-04'
DOCID = 'project-docs-live-20261202-02'
BUILDID = 'old-builds-transfer-20261202-02'
LIVE = USB/'Project/Docs'
def load(p): return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def save(p, obj):
    p = Path(p); p.parent.mkdir(parents=True, exist_ok=True)
    temp = p.with_name(p.name+'.'+str(os.getpid())+'.writing')
    temp.write_text(json.dumps(obj, ensure_ascii=False, indent=2), encoding='utf-8')
    for attempt in range(100):
        try:os.replace(temp,p);break
        except PermissionError:
            if attempt==99:raise
            time.sleep(0.05)
def utc(): return time.strftime('%Y-%m-%dT%H:%M:%SZ', time.gmtime())
def sha(p):
    h=hashlib.sha256()
    with Path(p).open('rb') as s:
        for b in iter(lambda:s.read(1024*1024), b''): h.update(b)
    return h.hexdigest()
def scan(base):
    out=[]; stack=[Path(base)]
    while stack:
        p=stack.pop()
        with os.scandir(p) as entries:
            for e in entries:
                s=e.stat(follow_symlinks=False)
                if getattr(s,'st_file_attributes',0)&0x400: raise RuntimeError('Reparse point refused: '+e.path)
                if e.is_dir(follow_symlinks=False): stack.append(Path(e.path))
                elif e.is_file(follow_symlinks=False):
                    out.append({'path':Path(e.path).relative_to(ROOT).as_posix(),'bytes':s.st_size,'mtimeNs':s.st_mtime_ns})
    return sorted(out,key=lambda r:r['path'])
def progress(stage, done, total, **extra):
    save(OP/('Progress-'+str(os.getpid())+'.json'),dict(stage=stage,done=done,total=total,utc=utc(),**extra))
def check_source(row):
    p=ROOT/row['path']; s=p.stat()
    assert s.st_size==row['bytes'] and s.st_mtime_ns==row['mtimeNs'], 'Source changed: '+str(p)
    return p
class StreamingSink:
    def __init__(self,p):self.file=p.open('xb',buffering=1024*1024);self.position=0
    def write(self,b):n=self.file.write(b);self.position+=n;return n
    def tell(self):return self.position
    def seek(self,*args):raise OSError('Sequential archive stream')
    def flush(self):self.file.flush()
    def close(self):self.file.flush();os.fsync(self.file.fileno());self.file.close()
assert load(USB/'Library.json')['id']=='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
mode=sys.argv[1]
if mode=='plan':
    assert not OP.exists(), 'Fresh operation required'
    OP.mkdir(parents=True)
    assert not LIVE.exists(), 'Live destination already exists'
    docs=scan(ROOT/'Docs'); builds=[]; old=[]
    for p in sorted((ROOT/'Builds/Windows').iterdir()):
        if not p.is_dir() or p.name==KEEP: continue
        rows=scan(p)
        if rows: old.append(p.name); builds.extend(rows)
    assert (ROOT/'Builds/Windows'/KEEP/'Edrath.exe').is_file()
    assert max([r['bytes'] for r in docs],default=0)<4294967295
    assert shutil.disk_usage(USB).free>sum(r['bytes'] for r in docs+builds)+700000000
    protected=[]
    for folder in ['Assets','Packages','ProjectSettings','ArtDirection']:
        protected.extend(scan(ROOT/folder))
    protected.extend(scan(ROOT/'Builds/Windows'/KEEP))
    def protect(row): return {'path':row['path'],'bytes':row['bytes'],'sha256':sha(ROOT/row['path'])}
    with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:
        protected=list(pool.map(protect,protected))
    save(OP/'ProtectedBefore.json',protected)
    save(OP/'Plan.json',dict(utc=utc(),projectRoot=str(ROOT),libraryRoot=str(USB),liveDocs=str(LIVE),keepBuild=KEEP,oldBuilds=old,docs=docs,builds=builds,diskBefore={k:shutil.disk_usage(p)._asdict() for k,p in [('C',ROOT),('D',USB)]}))
    print(json.dumps(dict(docs=len(docs),docBytes=sum(r['bytes'] for r in docs),oldBuilds=old,buildFiles=len(builds),buildBytes=sum(r['bytes'] for r in builds),protected=len(protected))),flush=True)
elif mode=='copy-docs':
    plan=load(OP/'Plan.json'); rows=plan['docs']; pack=USB/'Packs'/DOCID
    pack.mkdir(exist_ok=True); LIVE.mkdir(parents=True,exist_ok=True)
    receipt=ROOT/'Tools/Storage/.transfer-state-20261202-02/DocsCopy.jsonl'
    receipt.parent.mkdir(parents=True,exist_ok=True)
    if not receipt.exists() and (OP/'DocsCopy.jsonl').exists(): shutil.copyfile(OP/'DocsCopy.jsonl',receipt)
    complete={}
    if receipt.exists():
        for line in receipt.read_text(encoding='utf-8').splitlines():
            r=json.loads(line); complete[r['originalPath']]=r
    pending=[r for r in rows if r['path'] not in complete]
    def copy(row):
        src=check_source(row); dest=LIVE/Path(row['path']).relative_to('Docs')
        dest.parent.mkdir(parents=True,exist_ok=True)
        before=None
        if dest.exists():
            before=sha(src)
            assert dest.stat().st_size==row['bytes'] and sha(dest)==before,'Staging differs: '+str(dest)
        else:
            tmp=dest.with_name(dest.name+'.copying')
            if tmp.exists():
                before=sha(src)
                if tmp.stat().st_size==row['bytes'] and sha(tmp)==before: os.replace(tmp,dest)
                else: os.rename(tmp,tmp.with_name(tmp.name+'.interrupted-'+str(time.time_ns())))
            if not dest.exists():
                h=hashlib.sha256()
                with src.open('rb') as a,tmp.open('xb',buffering=1024*1024) as b:
                    for data in iter(lambda:a.read(1024*1024),b''):h.update(data); b.write(data)
                before=h.hexdigest(); os.replace(tmp,dest)
        check_source(row)
        text=''; title=src.name
        if src.suffix.lower() in ['.md','.txt'] and row['bytes']<524288:
            text=src.read_text(encoding='utf-8-sig',errors='replace')
            title=next((l[2:] for l in text.splitlines() if l.startswith('# ')),title)
        return dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='file',bytes=row['bytes'],sha256=before,mtimeNs=row['mtimeNs'],title=title,text=text,kind='live-document')
    last=0; done=len(complete)
    with receipt.open('a',encoding='utf-8',buffering=1024*1024) as journal,concurrent.futures.ThreadPoolExecutor(max_workers=16) as pool:
        pending_iter=iter(pending); futures=set()
        for _ in range(48):
            row=next(pending_iter,None)
            if row: futures.add(pool.submit(copy,row))
        while futures:
            ready,futures=concurrent.futures.wait(futures,return_when=concurrent.futures.FIRST_COMPLETED)
            for future in ready:
                record=future.result(); journal.write(json.dumps(record,ensure_ascii=False)+'\n'); complete[record['originalPath']]=record; done+=1
                row=next(pending_iter,None)
                if row: futures.add(pool.submit(copy,row))
            if time.time()-last>5: journal.flush(); progress('copy-docs',done,len(rows)); last=time.time()
    shutil.copyfile(receipt,OP/'DocsCopy.jsonl')
    save(pack/'Manifest.pending.json',dict(schema=2,id=DOCID,format='verified-files-and-zip',liveDirectory='Project/Docs',sourceFolder='Docs',createdUtc=utc(),archives=[],files=list(complete.values()),copyComplete=True,localOriginalsRetained=True))
    progress('copy-docs-complete',done,len(rows)); print('DOCS COPIED',done,flush=True)
elif mode=='copy-builds-batched':
    plan=load(OP/'Plan.json');pack=USB/'Packs'/BUILDID;pack.mkdir(exist_ok=True);files=[];archives=[];recovered=set()
    for recordfile in OP.glob('*-part*.json'):
        old=load(recordfile)
        if not old.get('files') or any(r.get('kind')!='old-build' for r in old['files']):continue
        assert sha(USB/old['archive']['usbPath'])==old['archive']['sha256']
        archives.append(old['archive']);files.extend(old['files']);recovered.update(r['originalPath'] for r in old['files'])
    known={a['usbPath'] for a in archives}
    for p in pack.glob('*.zip'):
        if p.relative_to(USB).as_posix() not in known:
            dest=OP/'InterruptedArchives'/p.name;dest.parent.mkdir(exist_ok=True);assert not dest.exists();os.rename(p,dest)
    groups=[];group=[];size=0
    for row in plan['builds']:
        if row['path'] in recovered:continue
        if group and (size+row['bytes']>1500000000 or len(group)>=5000):groups.append(group);group=[];size=0
        group.append(row);size+=row['bytes']
    if group:groups.append(group)
    done=len(files);last=0
    for i,group in enumerate(groups,1):
        dest=pack/('builds-part-%03d.zip'%i);recordfile=OP/(dest.stem+'.json');assert not dest.exists()
        records=[];sink=StreamingSink(dest)
        try:
            with zipfile.ZipFile(sink,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=1,allowZip64=True) as z:
                for row in group:
                    src=check_source(row);h=hashlib.sha256()
                    with src.open('rb') as a,z.open(row['path'],'w',force_zip64=True) as b:
                        for data in iter(lambda:a.read(1024*1024),b''):h.update(data);b.write(data)
                    check_source(row);records.append(dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='zip',member=row['path'],bytes=row['bytes'],sha256=h.hexdigest(),title=src.name,text='',kind='old-build'));done+=1
                    if time.time()-last>5:progress('copy-builds',done,len(plan['builds']),part=i,parts=len(groups));last=time.time()
        finally:sink.close()
        ar=dict(usbPath=dest.relative_to(USB).as_posix(),sha256=sha(dest),bytes=dest.stat().st_size);assert ar['bytes']<4294967295
        save(recordfile,dict(archive=ar,files=records));archives.append(ar);files.extend(records)
    save(pack/'Manifest.pending.json',dict(schema=2,id=BUILDID,format='verified-files-and-zip',sourceFolder='Builds/Windows',createdUtc=utc(),archives=archives,files=files,copyComplete=True,localOriginalsRetained=True))
    print('BUILDS COPIED',len(files),flush=True)
elif mode=='copy-builds':
    plan=load(OP/'Plan.json'); pack=USB/'Packs'/BUILDID; pack.mkdir(exist_ok=True)
    assert not (pack/'Manifest.json').exists()
    files=[]; archives=[]; done=0
    for build in plan['oldBuilds']:
        rows=[r for r in plan['builds'] if r['path'].startswith('Builds/Windows/'+build+'/')]
        groups=[]; current=[]; size=0
        for row in rows:
            if current and size+row['bytes']>1500000000: groups.append(current); current=[]; size=0
            current.append(row); size+=row['bytes']
        if current: groups.append(current)
        for n,group in enumerate(groups):
            dest=pack/(build+'-part%02d.zip'%(n+1)); recordfile=OP/(dest.stem+'.json')
            if dest.exists() and recordfile.exists():
                old=load(recordfile); assert sha(dest)==old['archive']['sha256']; archives.append(old['archive']); files.extend(old['files']); done+=len(old['files']); continue
            assert not dest.exists(),'Incomplete archive requires review'
            records=[]
            sink=StreamingSink(dest)
            try:
                with zipfile.ZipFile(sink,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=3,allowZip64=True) as z:
                    for row in group:
                        src=check_source(row); h=hashlib.sha256()
                        with src.open('rb') as a,z.open(row['path'],'w',force_zip64=True) as b:
                            for data in iter(lambda:a.read(1024*1024),b''):h.update(data); b.write(data)
                        check_source(row)
                        records.append(dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='zip',member=row['path'],bytes=row['bytes'],sha256=h.hexdigest(),title=src.name,text='',kind='old-build'))
                        done+=1
                        if done%50==0:progress('copy-builds',done,len(plan['builds']),build=build)
            finally:sink.close()
            assert dest.stat().st_size<4294967295
            ar=dict(usbPath=dest.relative_to(USB).as_posix(),sha256=sha(dest),bytes=dest.stat().st_size)
            save(recordfile,dict(archive=ar,files=records)); archives.append(ar); files.extend(records)
    save(pack/'Manifest.pending.json',dict(schema=2,id=BUILDID,format='verified-files-and-zip',sourceFolder='Builds/Windows',createdUtc=utc(),archives=archives,files=files,copyComplete=True,localOriginalsRetained=True))
    progress('copy-builds-complete',done,len(plan['builds'])); print('BUILDS COPIED',done,flush=True)
elif mode=='copy-packed-docs':
    plan=load(OP/'Plan.json');rows=plan['docs'];pack=USB/'Packs'/DOCID;pack.mkdir(exist_ok=True);(pack/'Archives').mkdir(exist_ok=True)
    assert scan(ROOT/'Docs')==rows,'Source documentation changed'
    assert not (pack/'Manifest.json').exists(),'Published pack must not be overwritten'
    rows_by_rel={r['path'][5:]:r for r in rows};extra=[]
    for parent,dirs,names in os.walk(LIVE):
        for name in names:
            p=Path(parent)/name;rel=p.relative_to(LIVE).as_posix()
            if rel not in rows_by_rel:
                assert '.copying' in p.name,'Unexpected staging file'
                dest=OP/'InterruptedCopy'/rel;dest.parent.mkdir(parents=True,exist_ok=True);assert not dest.exists();os.rename(p,dest);extra.append(str(dest))
    files=[];archives=[];pending=[];done=0;last=0
    def raw_candidate(row):
        src=check_source(row);dest=LIVE/row['path'][5:];raw=src.suffix.lower() in ['.md','.txt','.html','.htm','.pdf','.svg','.docx'] or row['path'] in ['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/ExternalLibrary/Connection.json']
        if not raw and not dest.exists():return row,None
        digest=sha(src)
        if dest.exists() and (dest.stat().st_size!=row['bytes'] or sha(dest)!=digest):
            q=OP/'InterruptedCopy'/row['path'][5:];q.parent.mkdir(parents=True,exist_ok=True);assert not q.exists();os.rename(dest,q)
        if raw and not dest.exists():
            dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(src,dest);assert sha(dest)==digest
        if not dest.exists():return row,None
        text='';title=src.name
        if src.suffix.lower() in ['.md','.txt'] and row['bytes']<524288:
            text=src.read_text(encoding='utf-8-sig',errors='replace');title=next((l[2:] for l in text.splitlines() if l.startswith('# ')),title)
        return row,dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='file',bytes=row['bytes'],sha256=digest,title=title,text=text,kind='live-document')
    with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
        for row,record in pool.map(raw_candidate,rows):
            if record:files.append(record)
            else:pending.append(row)
            done+=1
            if time.time()-last>5:progress('prepare-packed-docs',done,len(rows),rawFiles=len(files));last=time.time()
    groups=[];group=[];size=0
    for row in pending:
        if group and (size+row['bytes']>1500000000 or len(group)>=8000):groups.append(group);group=[];size=0
        group.append(row);size+=row['bytes']
    if group:groups.append(group)
    done=len(files)
    for i,group in enumerate(groups,1):
        dest=pack/'Archives'/('docs-part-%03d.zip'%i);recordfile=OP/('docs-part-%03d.json'%i)
        if dest.exists() and recordfile.exists():
            old=load(recordfile);assert sha(dest)==old['archive']['sha256'];archives.append(old['archive']);files.extend(old['files']);done+=len(old['files']);continue
        assert not dest.exists(),'Incomplete archive requires review'
        records=[];sink=StreamingSink(dest)
        try:
            with zipfile.ZipFile(sink,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=1,allowZip64=True) as z:
                for row in group:
                    src=check_source(row);h=hashlib.sha256()
                    with src.open('rb') as a,z.open(row['path'],'w',force_zip64=True) as b:
                        for data in iter(lambda:a.read(1024*1024),b''):h.update(data);b.write(data)
                    check_source(row);records.append(dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='zip',member=row['path'],bytes=row['bytes'],sha256=h.hexdigest(),title=src.name,text='',kind='document-evidence'));done+=1
                    if time.time()-last>5:progress('pack-docs',done,len(rows),part=i,parts=len(groups));last=time.time()
        finally:sink.close()
        assert dest.stat().st_size<4294967295
        ar=dict(usbPath=dest.relative_to(USB).as_posix(),sha256=sha(dest),bytes=dest.stat().st_size)
        save(recordfile,dict(archive=ar,files=records));archives.append(ar);files.extend(records)
    save(pack/'Manifest.pending.json',dict(schema=2,id=DOCID,format='verified-files-and-zip',liveDirectory='Project/Docs',virtualEvidence=True,sourceFolder='Docs',createdUtc=utc(),archives=archives,files=files,copyComplete=True,localOriginalsRetained=True))
    save(OP/'PackedDocsCopyResult.json',dict(success=True,files=len(files),rawFiles=sum(r['storage']=='file' for r in files),archives=len(archives),bytes=sum(r['bytes'] for r in files),utc=utc()))
    progress('copy-docs-complete',done,len(rows));print('PACKED DOCS COPIED',len(files),flush=True)
elif mode=='index-native-docs':
    plan=load(OP/'Plan.json'); rows=plan['docs']; pack=USB/'Packs'/DOCID; pack.mkdir(exist_ok=True)
    assert scan(ROOT/'Docs')==rows,'Source documentation changed'
    expected={r['path'][5:] for r in rows}
    extra=[]
    for parent,dirs,names in os.walk(LIVE):
        for name in names:
            p=Path(parent)/name; rel=p.relative_to(LIVE).as_posix()
            if rel not in expected:
                assert '.copying' in p.name, 'Unexpected external file requires review: '+str(p)
                dest=OP/'InterruptedCopy'/rel; dest.parent.mkdir(parents=True,exist_ok=True)
                assert not dest.exists(); os.rename(p,dest); extra.append(str(dest))
    def index(row):
        src=check_source(row);dest=LIVE/row['path'][5:]
        actual=sha(src); assert dest.stat().st_size==row['bytes'] and sha(dest)==actual,'Native copy mismatch: '+row['path']
        text='';title=src.name
        if src.suffix.lower() in ['.md','.txt'] and row['bytes']<524288:
            text=src.read_text(encoding='utf-8-sig',errors='replace');title=next((l[2:] for l in text.splitlines() if l.startswith('# ')),title)
        return dict(originalPath=row['path'],usbPath=dest.relative_to(USB).as_posix(),storage='file',bytes=row['bytes'],sha256=actual,mtimeNs=row['mtimeNs'],title=title,text=text,kind='live-document')
    files=[];last=0
    with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
        for done,record in enumerate(pool.map(index,rows),1):
            files.append(record)
            if time.time()-last>5:progress('index-verify-native-docs',done,len(rows));last=time.time()
    save(pack/'Manifest.pending.json',dict(schema=2,id=DOCID,format='verified-files-and-zip',liveDirectory='Project/Docs',sourceFolder='Docs',createdUtc=utc(),archives=[],files=files,copyComplete=True,localOriginalsRetained=True))
    save(OP/'NativeCopyIndexResult.json',dict(success=True,files=len(files),interruptedStagingPreserved=extra,utc=utc()))
    print('NATIVE DOCS INDEXED AND HASH CHECKED',len(files),flush=True)
elif mode in ['verify-docs','verify-builds']:
    ident=DOCID if mode=='verify-docs' else BUILDID; pack=USB/'Packs'/ident; m=load(pack/'Manifest.pending.json'); total=len(m['files']); last=0
    if mode=='verify-docs' and not m['archives']:
        plan=load(OP/'Plan.json'); assert scan(ROOT/'Docs')==plan['docs'],'Documentation changed since planning'
        def verify(row):
            assert sha(USB/row['usbPath'])==row['sha256'],'External mismatch: '+row['originalPath']
            assert sha(ROOT/row['originalPath'])==row['sha256'],'Source mismatch: '+row['originalPath']
        with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
            for done,_ in enumerate(pool.map(verify,m['files']),1):
                if time.time()-last>5:progress(mode,done,total); last=time.time()
    else:
        done=0;verified_payloads={}
        if mode=='verify-docs':
            assert scan(ROOT/'Docs')==load(OP/'Plan.json')['docs'],'Documentation changed since planning'
        def verify_raw(row):
            assert sha(USB/row['usbPath'])==row['sha256'],'External raw mismatch'
            if mode!='verify-docs':assert sha(ROOT/row['originalPath'])==row['sha256'],'Local raw mismatch'
        raw=[r for r in m['files'] if r['storage']=='file']
        with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
            for _,result in enumerate(pool.map(verify_raw,raw),1):
                done+=1
                if time.time()-last>5:progress(mode,done,total);last=time.time()
        for archive in m['archives']:
            p=USB/archive['usbPath']
            # Reuse the same read-only mapping for whole-container and member hashes.
            # Original Docs are checked by the frozen size/mtime inventory here and
            # rehashed individually by PowerShell immediately before retirement.
            with p.open('rb') as file, mmap.mmap(file.fileno(),0,access=mmap.ACCESS_READ) as mapped:
                assert hashlib.sha256(mapped).hexdigest()==archive['sha256'],'Container hash mismatch'
                mapped.seek(0)
                with zipfile.ZipFile(mapped) as z:
                    for row in [r for r in m['files'] if r['usbPath']==archive['usbPath']]:
                        key=(archive['usbPath'],row['member'])
                        if key not in verified_payloads:
                            h=hashlib.sha256()
                            with z.open(row['member']) as s:
                                for data in iter(lambda:s.read(1024*1024),b''):h.update(data)
                            verified_payloads[key]=h.hexdigest()
                        assert verified_payloads[key]==row['sha256'],'ZIP member mismatch'
                        if mode!='verify-docs':assert sha(ROOT/row['originalPath'])==row['sha256'],'Build changed'
                        done+=1
                        if time.time()-last>5:progress(mode,done,total); last=time.time()
    assert done==total,'Not every selected file was verified'
    m['verifiedUtc']=utc(); save(pack/'Manifest.json',m)
    save(OP/(mode+'-Result.json'),dict(success=True,files=total,bytes=sum(r['bytes'] for r in m['files']),manifestSha256=sha(pack/'Manifest.json'),utc=utc()))
    progress(mode+'-complete',total,total); print('VERIFIED',ident,total,flush=True)
elif mode=='verify-protected':
    rows=load(OP/'ProtectedBefore.json')
    def check(row): assert sha(ROOT/row['path'])==row['sha256'],'Protected file changed: '+row['path']
    with concurrent.futures.ThreadPoolExecutor(max_workers=8) as pool:list(pool.map(check,rows))
    save(OP/'ProtectedAfter.json',dict(success=True,files=len(rows),utc=utc())); print('PROTECTED UNCHANGED',len(rows),flush=True)
else:raise ValueError('Unknown mode')
