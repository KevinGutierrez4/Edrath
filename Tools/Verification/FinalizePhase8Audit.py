"""Preserve a documentary review package and prove no Unity/GDD/master changes."""
import pathlib,hashlib,json,datetime,re,html,shutil,xml.etree.ElementTree as ET,py_compile
from html.parser import HTMLParser
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/ProposalG1'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def dump(p,v):
    assert not p.exists(),str(p)
    p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf-8')
assert not (E/'DocumentaryDelivery.json').exists()
usage=R/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md';mark='### F8 — auditoría y propuesta geográfica G1 (2026-11-16)'
assert mark not in usage.read_text(encoding='utf-8-sig')
entry='''

### F8 — auditoría y propuesta geográfica G1 (2026-11-16)

- Solicitudes7c966ae4/eaa1eea5 idénticas por hash, conservadas en Docs/Phase8. Se consultaron estado/maestro original y vigente, extracción GDDv3, cierresF4–F7, SkillsCatalog/matriz/registro, escenas y código real de guardado/entrada/modal/inventario/F7. La nueva autorización F8 no cierra pendientes humanos anteriores ni modifica los documentos maestros.
- Skill realmente aplicada: game-designer; SKILL y referencia system-design leídas. No se cargó ni instaló una colección. PowerShell/rg y Python locales para auditoría/generación documental; Edge/Chrome headless instalados para rasterizar SVG propios; view_image para inspeccionar cinco mapas. Sin servicios externos ni instalaciones.
- Resultado:6187 hashes de Unity antes/después y299 archivos Unity del deltaF7 contrastados con su checkpoint. Se conservan actor, cámara/Cinemachine, controles, combate,20CartoonFX,C1/C2 y guardado actual. No se ejecutó Unity/TestRunner/build/player nuevo en esta auditoría; resultadosF7 son históricos.
- GeografíaG1 propuesta con cincoSVG, cuatro relieves/siluetas y16 nombres del GDD. No Assets ni coordenadas de juego integradas. GDD fija nombres/niveles/orden y guardian+núcleo para avanzar; no costas/coordenadas/escala/medio de viaje. Continent/materialCore del inventario no son certificaciones de exploración o guardianes.
- Comprobaciones documentales:5SVG parseados,16 centros en tierra y anclaF7 interior; primera posiciónNivoriaD4 fuera de costa conservada y corregida. Revisión visual corrigió símbolos recortados. Edge segundo pase no cerró dentro de90s; evidencia parcial conservada. Chrome final con perfiles aislados produjo5/5 PNG, salida0. No son capturas ni pruebas de un atlas Unity.
- Respaldos:Phase8AuditBefore,ProposalG1Draft,ProposalG1BeforeLabelFix,AuditReportBeforeReview y ProposalG1ForReview; manifiestos y acta final en Docs/Phase8/Evidence/ProposalG1. GDD/maestro/estado central sin edición. No se borraron archivos/backups ni se inicióF9.
- Punto de continuación: aprobación geográfica solicitada expresamente por §§4/6 y orden3–4 del encargo. G1 y arquitectura entregadas; implementación/EditMode/PlayMode/buildF8 pendientes. No se presenta esta pausa de diseño como F8 terminada ni como aprobación artística.
'''
with usage.open('ab') as f:f.write(entry.encode('utf-8'))
baseline=read(E/'ProtectedUnitySource.json')
current={p.relative_to(R).as_posix():sha(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (R/folder).rglob('*') if p.is_file()}
differences=[p for p,h in baseline.items() if current.get(p)!=h];added=[p for p in current if p not in baseline]
assert not differences and not added,(differences,added)
receipt=read(E/'InitialAuditReceipt.json')
documentChanges=[p['path'] for p in receipt['documents'] if p['path']!='Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md' and sha(R/p['path'])!=p['sha256']]
assert not documentChanges,documentChanges
oldUsage=R/'.phase-backups/Phase8AuditBefore_20261116_01/Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
assert usage.read_bytes().startswith(oldUsage.read_bytes())
geo=read(E/'ProposalGeometryCheck-03.json');assert len(geo['dungeons'])==16 and all(d['insideProposedLand'] for d in geo['dungeons']) and geo['reference7InsideProposedLand']
renders=read(E/'RasterRevision3/ProposalRendering.json');assert len(renders['files'])==5 and all(v['exitCode']==0 and sha(R/v['png'])==v['sha256'] for v in renders['files'])
for p in (R/'Tools/Verification').glob('*Phase8*.py'):py_compile.compile(str(p),doraise=True)
links=[];missing=[]
def check(source,target):
    target=html.unescape(target).split('#')[0]
    if not target or re.match(r'^[a-z]+:',target,re.I):return
    if target.endswith('DocumentaryDelivery.json'):return # This receipt is written after inventory.
    links.append(dict(source=source.relative_to(D).as_posix(),target=target))
    if not (source.parent/target).resolve().is_file():missing.append(links[-1])
for p in D.glob('*.md'):
    for target in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf-8')):check(p,target.strip('<>'))
class Links(HTMLParser):
    def handle_starttag(self,tag,attrs):
        for k,v in attrs:
            if k in ['href','src']:check(D/'WorldMapReview/index.html',v)
Links().feed((D/'WorldMapReview/index.html').read_text(encoding='utf-8'))
assert not missing,missing
dump(E/'ProposalVisualReview.json',dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),technicalReview=True,humanApproval=False,
    inspected=[v['png'] for v in renders['files']],observations=['All five final proposal images inspected through view_image.','Names/sidebar and16 map symbols are readable; coastline-near symbols now complete.','F7 candidate pin inside southwest Veldrath.','Images are schematic geography documents; final commercial art, runtime interaction and human geography approval remain pending.']))
folder=R/'.phase-backups/Phase8ProposalG1ForReview_20261116_01';assert not folder.exists();folder.mkdir()
files=list(p for p in D.rglob('*') if p.is_file())+list((R/'Tools/Verification').glob('*Phase8*.py'))+[usage];inventory=[]
for p in sorted(files):
    rel=p.relative_to(R).as_posix();target=folder/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
    h=sha(p);assert sha(target)==h;inventory.append(dict(path=rel,sha256=h,bytes=p.stat().st_size))
data=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='GEOGRAPHY_APPROVAL_PENDING',geographyApproved=False,phase8Complete=False,
    unitySourceFilesChecked=len(current),unityChanges=differences,unityAdded=added,protectedDocumentChanges=documentChanges,
    usageAppendOnly=True,linksChecked=len(links),missingLinks=missing,svgDocuments=5,canonicalDungeons=16,
    noNewUnityTests=True,noNewBuild=True,noNewRuntimeImplementation=True,technicalImageReview=True,humanArtApproval=False,
    checkpoint=folder.relative_to(R).as_posix(),files=inventory,filesCount=len(inventory),backupVerified=True,
    excludedFromCheckpoint=['This generated receipt and manifest themselves.'],approvalSource='Docs/Phase8/SourceInstruction.original.txt:137,193,417')
dump(folder/'Manifest.json',data);dump(E/'DocumentaryDelivery.json',data)
print(json.dumps({k:v for k,v in data.items() if k not in ['files']}),flush=True)
