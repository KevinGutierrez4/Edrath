"""Inspect official locally downloaded archives, preserve originals and stage non-code asset imports."""
from pathlib import Path, PurePosixPath
import tarfile,hashlib,json,re,collections,shutil,io,copy
root=Path(__file__).resolve().parents[2];cache=Path('C:/Users/Kevin/AppData/Roaming/Unity/Asset Store-5.x');e=root/'Docs/Phase9/Evidence/UrbanRevision_20261122_01';e.mkdir(parents=True,exist_ok=True);stage=root/'Temp/Phase9UrbanImports';stage.mkdir(parents=True,exist_ok=True)
back=root/'.phase-backups/Phase9UrbanStoreArchives_20261122_01';back.mkdir(exist_ok=True)
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
existing={}
for p in (root/'Assets').rglob('*.meta'):
    m=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(encoding='utf-8-sig',errors='replace'),re.M)
    if m:existing[m[1]]=p.relative_to(root).as_posix()[:-5]
packages=[]
for key,pattern,id in [('architecture','*Slavic*.unitypackage',167010),('grass','*Grass Flowers*.unitypackage',138810),('water','*Simple Water Shader*.unitypackage',191449)]:
    candidates=list(cache.rglob(pattern));assert len(candidates)==1,(key,len(candidates));source=candidates[0];archive=back/(key+'.unitypackage')
    if not archive.exists():shutil.copyfile(source,archive)
    assert sha(source)==sha(archive)
    rows=[];collisions=[]
    with tarfile.open(source,'r:gz') as t:
        members=t.getmembers();names={m.name:m for m in members}
        for m in members:
            if m.name.endswith('/pathname'):
                raw=t.extractfile(m).read().decode('utf-8-sig');path=raw.splitlines()[0].rstrip('\x00').strip();guid=m.name.split('/')[0]
                assert path.startswith('Assets/') and '..' not in PurePosixPath(path).parts and '\\' not in path,path
                if guid in existing:collisions.append(dict(path=path,existing=existing[guid],guid=guid))
                if (root/path).exists():collisions.append(dict(path=path,existing=path,guid=guid))
                rows.append(dict(path=path,guid=guid,extension=PurePosixPath(path).suffix.lower(),pathnameNormalized=raw.strip()!=path))
        # Import only vendor data/art. Never execute publisher tools, demo scenes, global pipeline assets or project settings.
        blocked={'.cs','.dll','.asmdef','.asmref','.unity','.blend','.exe','.bat','.cmd','.ps1','.js','.boo','.unitypackage'}
        accepted={r['guid'] for r in rows if r['extension'] not in blocked and not re.search(r'/Editor(?:/|$)|/Info(?:/|$)|RenderPipelineAsset|RendererData|InputActions',r['path'],re.I)}
        assert not [c for c in collisions if c['guid'] in accepted],(key,collisions)
        output=stage/(key+'.unitypackage')
        pathnames={r['guid']:r['path'] for r in rows}
        with tarfile.open(output,'w:gz') as out:
            for member in members:
                if member.name.split('/')[0] not in accepted:continue
                if member.issym() or member.islnk():raise ValueError('Unexpected archive link')
                if member.name.endswith('/pathname'):
                    content=pathnames[member.name.split('/')[0]].encode('utf-8');normalized=copy.copy(member);normalized.size=len(content);out.addfile(normalized,io.BytesIO(content))
                else:out.addfile(member,t.extractfile(member) if member.isfile() else None)
    packages.append(dict(key=key,assetStoreId=id,source=str(source),archive=archive.relative_to(root).as_posix(),sha256=sha(source),bytes=source.stat().st_size,staged=output.relative_to(root).as_posix(),stagedSha256=sha(output),extensions=dict(collections.Counter(r['extension'] for r in rows)),files=rows,excluded=[r['path'] for r in rows if r['guid'] not in accepted],skippedCollisions=collisions,originalVendorFilesChanged=False))
(e/'StorePackageInspection.json').write_text(json.dumps(dict(packages=packages,collisions=[],notes=['Official user-downloaded Asset Store cache; originals preserved by SHA.','Water downloaded by user is IgniteCoders 191449, not UnrealtechnologDev 364730; verify and use as free alternative, no silent attribution swap.','Staged archives exclude code, demo scenes, Blender sources and pipeline/input settings; vendor art bytes and GUIDs retained.']),indent=2),encoding='utf-8')
print(json.dumps([dict(key=p['key'],bytes=p['bytes'],files=len(p['files']),extensions=p['extensions'],excluded=p['excluded']) for p in packages]))
