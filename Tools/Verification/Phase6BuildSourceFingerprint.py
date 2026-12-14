"""Bind only missing new metadata, then compare player inputs with the tested lane."""
import pathlib,json,hashlib,shutil,datetime,re
root=pathlib.Path(__file__).resolve().parents[2];lane=root/'.phase-tests/Phase5Mandate-20261114-01';e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
metas=[]
for meta in (lane/'Assets').rglob('*.meta'):
    rel=meta.relative_to(lane);target=root/rel;source_asset=root/str(rel)[:-5];lane_asset=lane/str(rel)[:-5]
    if target.exists() or not source_asset.exists():continue
    if source_asset.is_file() and digest(source_asset)!=digest(lane_asset):continue
    with target.open('xb') as dst:dst.write(meta.read_bytes())
    metas.append(rel.as_posix())
files=[];differences=[];extras=[]
def include(rel):return not re.search(r'/(Editor|Tests)(/|\.meta$)',rel)
for folder in ['Assets','Packages','ProjectSettings']:
    for p in (root/folder).rglob('*'):
        if not p.is_file():continue
        rel=p.relative_to(root).as_posix()
        if not include(rel):continue
        other=lane/rel;h=digest(p);files.append(dict(path=rel,sha256=h))
        if not other.exists() or digest(other)!=h:differences.append(rel)
    for p in (lane/folder).rglob('*'):
        if p.is_file():
            rel=p.relative_to(lane).as_posix()
            if include(rel) and not (root/rel).exists():extras.append(rel)
result=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),newMetadataBound=metas,files=files,differences=differences,laneExtras=extras,match=not differences and not extras)
(e/'BuildSourceFingerprint.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(dict(files=len(files),metadataBound=len(metas),differences=differences,extras=extras,match=result['match'])))
