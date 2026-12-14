import os,json,re,gzip,hashlib,urllib.parse
from pathlib import Path
from html.parser import HTMLParser
root=Path(__file__).resolve().parents[2];doc=root/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01'
protected=set();protected_dirs=set();refs=[]
def norm(p):return str(p.resolve()).casefold()
def add(raw,owner):
    if raw.startswith(('https:','http:','data:','mailto:','#')):return
    value=urllib.parse.unquote(raw.split('#')[0].split('?')[0]).strip('<> ')
    p=Path(value) if Path(value).is_absolute() else owner.parent/value
    if not p.exists():return
    if p.is_file() and p.suffix.lower() in ('.png','.jpg','.jpeg','.webp'):protected.add(norm(p));refs.append(p.relative_to(root).as_posix()) if p.is_relative_to(root) else None
    elif p.is_dir() and re.fullmatch('[0-9a-f]{32}',p.name):protected_dirs.add(norm(p))
class Links(HTMLParser):
    def handle_starttag(self,tag,attrs):
        for k,v in attrs:
            if k in ('src','href') and v:add(v,self.owner)
for base in [root/'Docs',root/'ArtDirection']:
    for current,dirs,names in os.walk(base):
        dirs[:]=[d for d in dirs if d not in ('Before','BeforeMetadata','BeforeMetadataUpdate') and not d.startswith(('Storage','EvidenceDedup','UnusedCleanup'))]
        for name in names:
            p=Path(current)/name
            if p.suffix.lower() not in ('.md','.html'):continue
            text=p.read_text(encoding='utf-8-sig',errors='replace')
            if p.suffix.lower()=='.html':
                parser=Links();parser.owner=p;parser.feed(text)
            else:
                for m in re.finditer(r'\]\(([^)\n]+)\)',text):add(m.group(1),p)
with (root/'ArtDirection/assets.jsonl').open(encoding='utf-8-sig') as f:
    for line in f:
        if not line.strip():continue
        record=json.loads(line)
        for item in record.get('files',[]):
            p=root/item['path'];protected.add(norm(p))
def sha(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        while b:=f.read(1024*1024):h.update(b)
    return h.hexdigest()
targets=[];runs=[];preserved=[]
for base in sorted((root/'Docs/Phase9').glob('*/Play')):
    successful=[]
    for folder in base.iterdir():
        if not folder.is_dir() or not re.fullmatch('[0-9a-f]{32}',folder.name):continue
        marker=None
        result=folder/'Result.json'
        if result.is_file():
            try:
                j=json.loads(result.read_text(encoding='utf-8-sig'));marker='Result.json success/completed true' if j.get('success') is True or j.get('completed') is True else None
            except (ValueError,AttributeError):pass
        if marker is None and (folder/'Scope.txt').is_file() and 'FirstLamentExterior_' in str(base):marker='Scope.txt completion marker written after final assertions'
        if marker:successful.append((folder,marker))
    successful.sort(key=lambda v:v[0].stat().st_mtime,reverse=True)
    for folder,marker in successful[:2]:preserved.append(folder.relative_to(root).as_posix())
    for folder,marker in successful[2:]:
        if norm(folder) in protected_dirs:continue
        selected=[]
        for p in folder.rglob('*.png'):
            if norm(p) in protected:continue
            if any('before' in part.casefold() or 'after' in part.casefold() or 'compar' in part.casefold() or 'baseline' in part.casefold() for part in p.relative_to(folder).parts[:-1]):continue
            s=p.stat();selected.append(dict(path=p.relative_to(root).as_posix(),bytes=s.st_size,sha256=sha(p),ino=str(s.st_ino),links=s.st_nlink,run=folder.relative_to(root).as_posix(),reason='Unregistered/unlinked capture from older successful PlayMode run; two latest successful runs, all negative runs, XML/JSON/logs, explicit gallery images and before/after directories retained.'))
        targets.extend(selected);runs.append(dict(path=folder.relative_to(root).as_posix(),completionProof=marker,captures=len(selected)))
out=dict(authority='User requests deletion of unused project files and images, 30/11/2026',targets=targets,runs=runs,preservedLatestSuccessfulRuns=preserved,protectedRegistryAndDocumentPaths=len(protected),existingImageReferences=sorted(set(refs)),logicalBytes=sum(v['bytes'] for v in targets))
with gzip.open(doc/'RetiredCapturesPlan.json.gz','wt',encoding='utf-8') as f:json.dump(out,f,separators=(',',':'))
(doc/'CapturesSummary.json').write_text(json.dumps({k:v for k,v in out.items() if k not in ('targets','existingImageReferences')},indent=2),encoding='utf-8');print(json.dumps(dict(images=len(targets),logicalBytes=out['logicalBytes'],runs=runs),indent=2))
