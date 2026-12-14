"""Record an actual visual review; checkpoint the F7 delta without deleting anything."""
import pathlib,json,hashlib,datetime,sys,shutil,re,html
from html.parser import HTMLParser
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase7';E=D/'Evidence/20261116-01'
BUILD='phase7-veldrath-20261116-05';NATIVE='native-f7-20261116-03'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(p,v):
    assert not p.exists(),f'Preserve existing evidence: {p}'
    p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf-8')
def now():return datetime.datetime.now(datetime.timezone.utc).isoformat()
action=sys.argv[1]
if action=='review':
    previous=read(E/'phase7-veldrath-20261116-04.source.json');current=read(E/(BUILD+'.source.json'))
    changed=[k for k in previous if previous[k]!=current.get(k)]
    added=[k for k in current if k not in previous]
    assert changed==['Assets/Game/Scripts/Phase7/Runtime/VeldrathPerformance.cs']
    buildsettings=(R/'ProjectSettings/EditorBuildSettings.asset').read_text(encoding='utf-8-sig')
    assert all('InitTestScene' in k and k not in buildsettings for k in added)
    names=['01-entrance-window.png','03-dense-west-window.png','07-moss-rocks-window.png',
           '09-walking-window.png','10-chest-ui-window.png','11-combat-window.png',
           '12-rest-ui-window.png','overlap-dense-west.png','overlap-dense-west-grass-only.png']
    files=[E/NATIVE/n for n in names]+[E/('NativeReviewSheet-'+NATIVE+'.png'),E/'SpriteLibrary.png',E/'IntegerPresentationCheck-02.json']
    result=read(E/NATIVE/'result.json');assert result['completed'] and result['failed']==0
    write(E/'NativeVisualReview.json',dict(utc=now(),reviewed=True,humanApproval=False,
        reviewer='Codex technical image inspection through view_image; not human artistic acceptance',
        build=BUILD,native=NATIVE,files=[dict(path=p.relative_to(R).as_posix(),sha256=sha(p)) for p in files],
        observations=[
            'Native entrance/path/forest/roots/plants/POI/walk/chest/combat/metrics inspected in the final-run contact sheet; dense forest, rocks, chest, combat, walking, entrance and rest also inspected at native size.',
            'Forest atmosphere and distinct path visible; standing/walking actor rests on terrain; new plants use clipped transparency, and no No cameras rendering state is shown.',
            'New lower notice clears the Mandato HUD; rest and chest panels are readable. Actual inventory coins are displayed after gameplay.',
            'Final grass-only alpha witness is nonempty; combined coverage includes ground vegetation. Numerical sum controls are recorded separately.',
            'All 25 derived vegetation sprites inspected in the technical library sheet; integer-presentation measurements are separate from native-window UI review.'
        ],limits=[
            'Native desktop framebuffer is 1280x720. Four larger/aspect-ratio images are offscreen world renders, not physical-window UI acceptance.',
            'Dense foreground roots/vegetation can occlude parts of the actor or props at some angles. Visual density, pixel-art cohesion and game feel remain for human review; no claim of universal unobstructed readability.',
            'Existing world-space enemy labels and hit numbers may overlap during combat. Existing prototype enemy art/balance are not final Veldrath content.',
            'A still-image review does not approve every animation frame or every camera angle, nor physical DS4/Alt+Tab.'
        ],sourceComparison=dict(changed=changed,added=added,
            addedSceneStatus='Unregistered test-runner scene and meta retained in the lane snapshot; absent from build scene list, not part of the playable map.')))
    print('Technical visual review recorded; humanApproval=false.',flush=True)
elif action=='checkpoint':
    folder=R/'.phase-backups/Phase7Delivered_20261116_01';assert not folder.exists()
    assert (D/'Gallery.html').is_file() and read(E/'NativeVisualReview.json')['reviewed']
    baseline=read(R/'.phase-backups/Phase7Before_20261116_01/Manifest.json')
    before={v['path']:v['sha256'] for v in baseline['files']};selected={}
    for base in ['Assets','Packages','ProjectSettings']:
        for p in (R/base).rglob('*'):
            if p.is_file():
                rel=p.relative_to(R).as_posix();h=sha(p)
                if before.get(rel)!=h:selected[rel]=(p,h,'new' if rel not in before else 'modified')
    for base in [D,R/'ArtDirection/candidates/Phase7Vegetation_v001']:
        for p in base.rglob('*'):
            if p.is_file():selected[p.relative_to(R).as_posix()]=(p,sha(p),'evidence/documentation/source-art')
    for p in (R/'Tools').rglob('*Phase7*'):
        if p.is_file():selected[p.relative_to(R).as_posix()]=(p,sha(p),'tool')
    for rel in ['ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',f'Builds/Windows/{BUILD}/Abrir-Veldrath.cmd']:
        p=R/rel;selected[rel]=(p,sha(p),'ledger/usage/launcher')
    folder.mkdir();files=[]
    for rel,(p,h,kind) in sorted(selected.items()):
        target=folder/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
        assert sha(target)==h and sha(p)==h,rel
        files.append(dict(path=rel,sha256=h,bytes=p.stat().st_size,kind=kind))
    artifacts=[dict(path=p.relative_to(R).as_posix(),bytes=p.stat().st_size,sha256=sha(p)) for p in (R/'Builds/Windows'/BUILD).rglob('*') if p.is_file()]
    manifest=dict(utc=now(),checkpoint=folder.relative_to(R).as_posix(),baseline='.phase-backups/Phase7Before_20261116_01/Manifest.json',
        purpose='Recover unchanged source from the verified baseline and changed/new files from this delta. Build retained separately in main and isolated lane.',
        files=files,filesCount=len(files),bytes=sum(f['bytes'] for f in files),backupVerified=True,
        build=BUILD,buildArtifacts=artifacts,buildArtifactsCount=len(artifacts),phaseClosed=False,humanApproval=False,
        exclusions=['Generated Manifest/FinalCheckpoint themselves; subsequent documentation-validation receipt. No source/evidence deletions.'])
    write(folder/'Manifest.json',manifest);write(E/'FinalCheckpoint.json',manifest)
    print(json.dumps(dict(files=len(files),bytes=manifest['bytes'],buildArtifacts=len(artifacts),backupVerified=True)),flush=True)
elif action=='validate':
    missing=[];links=[]
    def check(source,target):
        target=html.unescape(target).split('#')[0]
        if not target or re.match(r'^[a-z]+:',target,re.I):return
        p=(source.parent/target).resolve();links.append(dict(source=source.name,target=target))
        if not p.is_file():missing.append(dict(source=source.name,target=target))
    for p in D.glob('*.md'):
        for target in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf-8')):check(p,target.strip('<>'))
    class Links(HTMLParser):
        def handle_starttag(self,tag,attrs):
            for key,value in attrs:
                if key in ['href','src']:check(D/'Gallery.html',value)
    Links().feed((D/'Gallery.html').read_text(encoding='utf-8'))
    checkpoint=read(E/'FinalCheckpoint.json');folder=R/checkpoint['checkpoint']
    changed=[v['path'] for v in checkpoint['files'] if not (R/v['path']).is_file() or sha(R/v['path'])!=v['sha256'] or sha(folder/v['path'])!=v['sha256']]
    data=dict(utc=now(),linksChecked=len(links),missing=missing,checkpointFiles=len(checkpoint['files']),checkpointDifferences=changed)
    write(E/'DocumentationValidation.json',data);print(json.dumps(data),flush=True)
    assert not missing and not changed
else:raise ValueError(action)
