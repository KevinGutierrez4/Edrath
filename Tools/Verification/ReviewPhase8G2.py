"""Browser review and preservation of G2 concept art; no Unity/runtime execution."""
import pathlib,json,hashlib,datetime,subprocess,sys,shutil,re,html
from html.parser import HTMLParser
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/ProposalG2';A=R/'ArtDirection/candidates/Phase8AtlasG2'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def dump(p,v):
    assert not p.exists(),str(p)
    p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf-8')
def now():return datetime.datetime.now(datetime.timezone.utc).isoformat()
if sys.argv[1]=='browser':
    browser=pathlib.Path('C:/Program Files/Google/Chrome/Application/chrome.exe');assert browser.is_file()
    rows=[]
    for key in ['world','xalkora']:
        png=E/('gallery-'+key+'.png');dom=E/('gallery-'+key+'.html');log=E/('gallery-'+key+'.browser.log');assert not png.exists() and not dom.exists()
        profile=R/'Temp'/('Phase8G2Chrome-'+key);url=(D/'WorldMapReview/index.html').as_uri()+'?region='+key
        cmd=[str(browser),'--headless=new','--disable-gpu','--disable-background-networking','--disable-extensions','--no-first-run','--no-default-browser-check','--no-pings','--hide-scrollbars','--window-size=1600,1200','--force-device-scale-factor=1','--run-all-compositor-stages-before-draw','--virtual-time-budget=1500','--user-data-dir='+str(profile),'--screenshot='+str(png),'--dump-dom',url]
        with dom.open('w',encoding='utf-8') as out,log.open('w',encoding='utf-8') as err:code=subprocess.run(cmd,cwd=R,stdout=out,stderr=err,timeout=60).returncode
        body=dom.read_text(encoding='utf-8');assert code==0 and png.is_file() and 'Atlas ilustrado' in body
        if key=='world':assert body.count('class="card"')==4
        else:assert 'xalkora-v002.png' in body and body.count('class="item"')==6
        rows.append(dict(view=key,exitCode=code,png=png.relative_to(R).as_posix(),sha256=sha(png),dom=dom.relative_to(R).as_posix()))
        print(key,'browser render and DOM verified',flush=True)
    dump(E/'BrowserReview.json',dict(utc=now(),scope='Actual browser rendering of concept review; not Unity QA or gameplay screenshots.',views=rows))
elif sys.argv[1]=='final':
    assert not (E/'Delivery.json').exists()
    # Record actual browser QA images as one asset before freezing the review package.
    browser=read(E/'BrowserReview.json');assert len(browser['views'])==2
    atlas=read(D/'GeographicProposalG2.json');selected=[v['image'] for v in atlas['regions']]
    item=dict(id='phase8/atlas-g2/browser-review/v001',kind='qa-sheet',source='authored',status='candidate',
      files=[dict(path=v['png'],role='preview') for v in browser['views']],inputs=selected+['Docs/Phase8/WorldMapReview/index.html'],
      parent=['phase8/atlas-g2/'+r['id']+'/'+r['version'] for r in atlas['regions']],
      tool=dict(skill='game-designer',script='Tools/Verification/ReviewPhase8G2.py'),
      note='Headless browser screenshots inspected for G2 review layout, not Unity evidence. Cities/geography and final art remain unapproved.')
    p=E/'Registry-browser-review.json';dump(p,item)
    result=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(R),'--json',str(p)],capture_output=True,text=True)
    (E/'Registry-browser-review-result.txt').write_text(result.stdout+result.stderr,encoding='utf-8');assert result.returncode==0,result.stdout+result.stderr
    usage=R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md';marker='### F8 — revisión ilustrada G2 con ciudades'
    assert marker not in usage.read_text(encoding='utf-8-sig')
    entry='''

### F8 — revisión ilustrada G2 con ciudades (2026-11-16)

- Usuario pidió más diseño, construcciones/ciudades en cada mapa y mayor complejidad; no aprobó G1. Se realizó revisión visual G2, sin convertir ubicaciones/ciudades en canon ni implementar Unity antes de aprobación.
- Skills imagegen (integrada, prompts/referencias leídos) y art-asset-registry (SKILL, esquema y workflow leídos) aplicadas. Sin CLI/API externa ni instalaciones. Se consultaron estado/maestro/matriz y dirección artística; la paleta/identidad del protagonista no cambia.
- Cinco generaciones nativas: cuatro regiones y corrección puntual v002 de ciudad Xal’Kora, porque v001 repetía la catedral/recinto de Veldrath. Cinco originales, prompts y hashes conservados; cuatro ilustraciones seleccionadas, ocho propuestas de conjuntos urbanos sin nombres/lore. Dieciséis nombres canónicos separados de S1/S2.
- Galería documental con vista de cuatro continentes, detalle, zoom/pan y consulta de referencias de ilustración. Revisión real del navegador de overview/Xal’Kora y DOM; no se atribuye a Unity. Sin nuevas pruebas Edit/Play/build/player. No F9 ni cierreF8; aprobación geográfica/artística pendientes.
- G1 y variantes anteriores recuperables. Ledger append-only: cinco fuentes candidate y una QA de navegador; revisión de hashes acotada a esos registros, no aprobación ni saneamiento del ledger global histórico. Fuentes/prompts:ArtDirection/candidates/Phase8AtlasG2; informe/acta:Docs/Phase8/G2DesignReview.md y Evidence/ProposalG2/Delivery.json.
'''
    with usage.open('ab') as f:f.write(entry.encode('utf-8'))
    before=read(D/'Evidence/ProposalG1/ProtectedUnitySource.json');after={p.relative_to(R).as_posix():sha(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (R/folder).rglob('*') if p.is_file()}
    changed=[p for p,h in before.items() if after.get(p)!=h];added=[p for p in after if p not in before];assert not changed and not added,(changed,added)
    B=R/'.phase-backups/Phase8G2Before_20261116_01';originalLedger=(B/'ArtDirection/assets.jsonl').read_bytes();ledger=(R/'ArtDirection/assets.jsonl').read_bytes();assert ledger.startswith(originalLedger)
    originalUsage=(B/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').read_bytes();assert usage.read_bytes().startswith(originalUsage)
    latest={}
    for line in ledger.decode('utf-8').splitlines():
        v=json.loads(line);latest[v['id']]=v
    records=[v for k,v in latest.items() if k.startswith('phase8/atlas-g2/')];assert len(records)==6
    drift=[f['path'] for v in records for f in v['files'] if sha(R/f['path'])!=f['sha256']];assert not drift
    for v in records:
        for source in v.get('inputs',[]):assert sha(R/source['path'])==source['sha256']
        if 'prompt_file' in v.get('params',{}):assert sha(R/v['params']['prompt_file'])==v['params']['prompt_sha256']
    for p in (B/'Docs/Phase8/WorldMapReview').glob('*.svg'):assert sha(p)==sha(D/'WorldMapReview'/p.name)
    initial=read(D/'Evidence/ProposalG1/InitialAuditReceipt.json')
    protected=[v for v in initial['documents'] if v['path'].startswith(('Docs/DevelopmentRoadmap/CurrentTask','Docs/DevelopmentRoadmap/Definitive','Docs/Checklists/','Docs/VisualAuditAndCamera/GDD'))]
    assert all(sha(R/v['path'])==v['sha256'] for v in protected)
    names=[d['name'] for r in atlas['regions'] for d in r['dungeons']];g1=read(D/'GeographicProposalG1.json');assert names==[d['name'] for r in g1['regions'] for d in r['dungeons']] and len(set(names))==16
    links=[];missing=[]
    def check(source,target):
        target=html.unescape(target).split('#')[0].split('?')[0]
        if not target or re.match(r'^[a-z]+:',target,re.I) or target.endswith('Delivery.json'):return
        links.append(dict(source=source.relative_to(D).as_posix(),target=target))
        if not (source.parent/target).resolve().exists():missing.append(links[-1])
    for p in D.glob('*.md'):
        for target in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf-8')):check(p,target.strip('<>'))
    class Links(HTMLParser):
        def handle_starttag(self,tag,attrs):
            for k,v in attrs:
                if k in ['href','src'] and v:check(D/'WorldMapReview/index.html',v)
    Links().feed((D/'WorldMapReview/index.html').read_text(encoding='utf-8'));assert not missing,missing
    # Dynamic image paths are checked from the data actually embedded in the viewer.
    assert all((R/p).is_file() for p in selected)
    dump(E/'VisualReview.json',dict(utc=now(),humanApproval=False,selected=selected,inspectedGenerations=5,
       observations=['All five imagegen outputs inspected; four chosen for the review.','Cities with streets/blocks and secondary building groups visible in all four selected maps.','XalKora v002 removes the repeated central European cathedral/circular plan in favor of stepped tree-integrated architecture.','Browser overview and XalKora detail inspected; images are document concepts, not screenshots of Unity.'],limits=['Geography is a reinterpretation, not an exact pixel/coordinate-preserving rendering of G1.','Cities and architectural motifs have no approved proper names/lore or gameplay services.','No runtime map, new Unity tests, build or human artistic approval in this revision.']))
    folder=R/'.phase-backups/Phase8G2ForReview_20261116_01';assert not folder.exists();folder.mkdir();files=[]
    paths=[p for base in [D,A] for p in base.rglob('*') if p.is_file()]+list((R/'Tools/Verification').glob('*Phase8G2*.py'))+[R/'ArtDirection/assets.jsonl',usage]
    for p in sorted(paths):
        rel=p.relative_to(R).as_posix();target=folder/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target);h=sha(p);assert sha(target)==h;files.append(dict(path=rel,sha256=h,bytes=p.stat().st_size))
    report=dict(utc=now(),status='G2_VISUAL_REVIEW_PENDING',geographyApproved=False,humanApproval=False,phase8Complete=False,
      selectedImages=selected,generatedImages=5,regionalViews=4,settlementProposals=8,canonicalDungeons=16,
      unitySourceFilesChecked=len(after),unityChanges=changed,unityAdded=added,protectedDocumentsUnchanged=True,
      ledgerAppendOnly=True,usageAppendOnly=True,scopedRegistryEntries=len(records),scopedHashErrors=drift,
      browserViews=len(browser['views']),linksChecked=len(links),missingLinks=missing,
      newUnityTests=False,newBuild=False,checkpoint=folder.relative_to(R).as_posix(),filesCount=len(files),files=files,backupVerified=True,
      exclusions=['Generated Delivery/Manifest themselves.'])
    dump(folder/'Manifest.json',report);dump(E/'Delivery.json',report)
    print(json.dumps({k:v for k,v in report.items() if k!='files'}),flush=True)
else:raise ValueError(sys.argv[1])
