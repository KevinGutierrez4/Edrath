import hashlib,json,pathlib,sys
ROOT=pathlib.Path(r'C:/Users/Kevin/EDRARH');BASE=ROOT/'.phase-evidence/VfxSkillsSetup_20261208';BASE.mkdir(parents=True,exist_ok=True)
def digest(p):
    h=hashlib.sha256()
    with p.open('rb') as f:
        for data in iter(lambda:f.read(2**20),b''):h.update(data)
    return h.hexdigest()
if sys.argv[1]=='before':
    out=BASE/'ProtectedBefore.json'
    if out.exists():raise RuntimeError('Preserve baseline')
    files=[]
    for folder in ['Assets','Packages','ProjectSettings']:
        for p in sorted((ROOT/folder).rglob('*')):
            if p.is_file():files.append({'path':p.relative_to(ROOT).as_posix(),'bytes':p.stat().st_size,'sha256':digest(p)})
    out.write_text(json.dumps(files,indent=2),encoding='utf8');print(json.dumps({'files':len(files),'bytes':sum(f['bytes'] for f in files)}))
else:
    before=json.loads((BASE/'ProtectedBefore.json').read_text(encoding='utf8'));changed=[]
    for f in before:
        p=ROOT/f['path']
        if not p.exists() or p.stat().st_size!=f['bytes'] or digest(p)!=f['sha256']:changed.append(f['path'])
    old={f['path'] for f in before};added=[p.relative_to(ROOT).as_posix() for folder in ['Assets','Packages','ProjectSettings'] for p in (ROOT/folder).rglob('*') if p.is_file() and p.relative_to(ROOT).as_posix() not in old]
    result={'success':not changed and not added,'checked':len(before),'changed':changed,'added':added}
    (BASE/'ProtectedAfter.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result));sys.exit(0 if result['success'] else 2)
