"""Verified, compact reference copy of documents; local originals always retained."""
import os,json,time,hashlib,zipfile,concurrent.futures
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];USB=Path('D:/EdrathLibrary');ID='document-reference-20261202-01';PACK=USB/'Packs'/ID;DOC=ROOT/'Docs/ExternalLibrary/Transfer_20261202_01'
assert json.loads((USB/'Library.json').read_text())['id']=='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
assert not PACK.exists();PACK.mkdir();files=[];paths=[]
for base,dirs,names in os.walk(ROOT/'Docs'):
 dirs[:]=[d for d in dirs if not (Path(base)/d).is_symlink() and (Path(base)/d)!=ROOT/'Docs/ExternalLibrary']
 paths.extend(Path(base)/n for n in names if Path(n).suffix.lower() in ('.md','.txt'))
def prepare(source):
 before=source.stat();data=source.read_bytes();assert source.stat().st_mtime_ns==before.st_mtime_ns
 return source,data,hashlib.sha256(data).hexdigest()
archive=PACK/'Documents.zip';usbpath=archive.relative_to(USB).as_posix()
with zipfile.ZipFile(archive,'x',compression=zipfile.ZIP_DEFLATED,compresslevel=3) as z,concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
 for source,data,digest in pool.map(prepare,paths):
  rel=source.relative_to(ROOT).as_posix();z.writestr(rel,data);text=data.decode('utf-8-sig',errors='replace') if len(data)<524288 else '';title=next((s[2:].strip() for s in text.splitlines() if s.startswith('# ')),source.name)
  files.append({'originalPath':rel,'usbPath':usbpath,'storage':'zip','member':rel,'sha256':digest,'bytes':len(data),'title':title,'text':text,'kind':'reference-copy-local-retained'})
with zipfile.ZipFile(archive,'r') as z:
 for f in files:assert hashlib.sha256(z.read(f['member'])).hexdigest()==f['sha256']
archive_hash=hashlib.sha256(archive.read_bytes()).hexdigest();now=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime())
manifest={'schema':2,'id':ID,'sourceFolder':'Docs text reference snapshot','format':'verified-files-and-zip','archives':[{'usbPath':usbpath,'sha256':archive_hash,'bytes':archive.stat().st_size}],'files':files,'localOriginalsRetained':True,'createdUtc':now,'verifiedUtc':now}
(PACK/'Manifest.json').write_text(json.dumps(manifest,ensure_ascii=False),encoding='utf-8');(DOC/'DocumentReferenceResult.json').write_text(json.dumps({'success':True,'files':len(files),'bytes':sum(f['bytes'] for f in files),'storedBytes':archive.stat().st_size,'originalsRemoved':0}),encoding='utf-8');print('Document references verified',len(files))
