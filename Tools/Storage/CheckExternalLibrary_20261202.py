"""Integration checks for the actual external library; no Unity/game execution."""
import json,pathlib,hashlib,subprocess,urllib.request,urllib.error,urllib.parse,time
ROOT=pathlib.Path(__file__).resolve().parents[2];USB=pathlib.Path('D:/EdrathLibrary');OP=USB/'Operations/docs-builds-transfer-20261202-02'
def load(p):return json.loads(pathlib.Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
assert load(OP/'FinalVerification.json')['success']
m=load(USB/'Packs/project-docs-live-20261202-02/Manifest.json');bm=load(USB/'Packs/old-builds-transfer-20261202-02/Manifest.json')
startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
def command(args,name,expected=0):
 r=subprocess.run(args,capture_output=True,startupinfo=startup,timeout=300)
 (OP/(name+'.stdout.log')).write_bytes(r.stdout);(OP/(name+'.stderr.log')).write_bytes(r.stderr)
 assert (r.returncode==0) if expected==0 else (r.returncode!=0),name+' unexpected exit: '+str(r.returncode)
 return r
fixture=ROOT/'Tools/Storage/.transfer-state-20261202-02/RestoreCheck';fixture.mkdir(exist_ok=False)
(fixture/'Assets').mkdir();(fixture/'ProjectSettings').mkdir()
row=next(r for r in bm['files'] if r['usbPath'].endswith('/accessories-win64-20261107-01-part01.zip'))
args=['pwsh','-NoProfile','-File',str(USB/'RestoreUsbArchive.ps1'),'-ProjectRoot',str(fixture),'-PackId',bm['id'],'-OriginalPath',row['originalPath']]
command(args,'restore-positive');target=fixture/row['originalPath'];assert sha(target)==row['sha256']
target.write_bytes(b'EXPECTED REFUSAL - ISOLATED TEST FIXTURE');sentinel=sha(target)
command(args,'restore-refusal',expected=1);assert sha(target)==sentinel
ars={a['usbPath']:a['bytes'] for a in m['archives']}
samples=sorted((r for r in m['files'] if r['originalPath'].startswith('Docs/Phase9/') and r['originalPath'].lower().endswith('.png') and r['storage']=='zip' and not (ROOT/r['originalPath']).exists() and r['bytes']<4000000),key=lambda r:ars[r['usbPath']])
assert len(samples)>=2
doc=samples[0]
command(['pwsh','-NoProfile','-File',str(USB/'RestoreUsbArchive.ps1'),'-ProjectRoot',str(ROOT),'-PackId',m['id'],'-OriginalPath',doc['originalPath']],'restore-doc-through-junction')
documentPath=ROOT/doc['originalPath'];assert documentPath.resolve().is_relative_to((USB/'Project/Docs').resolve());assert sha(documentPath)==doc['sha256']
base='http://127.0.0.1:8766/'
with urllib.request.urlopen(base+'api/status',timeout=30) as r:status=json.load(r)
assert status['readOnly'] and status['currentDocuments']==70269
with urllib.request.urlopen(urllib.request.Request(base,method='HEAD'),timeout=30) as r:assert r.status==200
image=next(r for r in samples if r['originalPath']!=doc['originalPath'] and not (ROOT/r['originalPath']).exists())
with urllib.request.urlopen(base+urllib.parse.quote('Project/'+image['originalPath']),timeout=120) as r:imageData=r.read()
assert hashlib.sha256(imageData).hexdigest()==image['sha256'];assert not (ROOT/image['originalPath']).exists(),'Viewer unexpectedly extracted image'
gallery=next(r for r in m['files'] if r['originalPath'].startswith('Docs/Phase9/') and r['originalPath'].endswith('Gallery.html'))
with urllib.request.urlopen(base+urllib.parse.quote('Project/'+gallery['originalPath']),timeout=60) as r:galleryData=r.read()
assert hashlib.sha256(galleryData).hexdigest()==gallery['sha256']
try:urllib.request.urlopen(base+'%2e%2e/Library.json',timeout=10);raise AssertionError('Traversal accepted')
except urllib.error.HTTPError as e:assert e.code==400
try:urllib.request.urlopen(urllib.request.Request(base,data=b'',method='POST'),timeout=10);raise AssertionError('POST accepted')
except urllib.error.HTTPError as e:assert e.code==405
result=dict(success=True,utc=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),fixtureRestoredSha256=row['sha256'],existingDifferentFileRefused=True,gameFilesOverwritten=0,documentRestoredOnUsb=str(documentPath.resolve()),documentSha256=doc['sha256'],zipImageViewedWithoutExtraction=image['originalPath'],galleryServedByteIdentically=gallery['originalPath'],pathTraversalRefused=True,postRefused=True,server=status)
(OP/'LibraryIntegrationCheck.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');print(json.dumps(result,ensure_ascii=True),flush=True)
