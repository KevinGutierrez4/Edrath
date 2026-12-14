"""Stage inspected art bytes outside Assets for a synchronous, hash-checked Editor commit."""
from pathlib import Path,PurePosixPath
import tarfile,hashlib,json
root=Path(__file__).resolve().parents[2];e=root/'Docs/Phase9/Evidence/UrbanRevision_20261122_01';payload=root/'Temp/Phase9UrbanPayload';rows=[]
for key in ['architecture','grass','water']:
    with tarfile.open(root/('Temp/Phase9UrbanImports/'+key+'.unitypackage'),'r:gz') as tar:
        members={m.name:m for m in tar.getmembers()};paths={}
        for name,m in members.items():
            if name.endswith('/pathname'):paths[name.split('/')[0]]=tar.extractfile(m).read().decode('utf-8-sig').splitlines()[0].strip()
        for guid,path in paths.items():
            assert path.startswith('Assets/') and '..' not in PurePosixPath(path).parts and '\\' not in path,path
            assert (root/'Assets').resolve() in (root/path).resolve().parents
            asset=members.get(guid+'/asset');meta=members.get(guid+'/asset.meta')
            if asset is None:(payload/path).mkdir(parents=True,exist_ok=True)
            for member,relative in [(asset,path),(meta,path+'.meta')]:
                if member is None:continue
                content=tar.extractfile(member).read();target=payload/relative;target.parent.mkdir(parents=True,exist_ok=True)
                if target.exists():assert target.read_bytes()==content
                else:target.write_bytes(content)
                rows.append(dict(path=relative,source=target.relative_to(root).as_posix(),sha256=hashlib.sha256(content).hexdigest(),package=key))
(e/'VerifiedPayload.json').write_text(json.dumps(dict(files=rows),indent=2),encoding='utf-8');print('Verified payload files:',len(rows))
initial=e/'StoreImport01.json';retained=e/'StoreImport01_initial-empty.json'
if initial.exists() and not retained.exists():retained.write_bytes(initial.read_bytes())
