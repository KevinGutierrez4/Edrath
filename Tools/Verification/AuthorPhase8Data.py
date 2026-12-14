"""Derive editable runtime cartography from approved G2; no scene or asset YAML edits."""
import json,pathlib,math,datetime
R=pathlib.Path(__file__).resolve().parents[2]
g=json.loads((R/'Docs/Phase8/GeographicProposalG2.json').read_text(encoding='utf-8-sig'))
assert g['geographyApproved']
bosses=['Ciervo de las Mil Raíces','Reina del Invierno Hueco','Madre de las Esporas','Azhakar, Heraldo del Vacío']
cores=['Savia','Escarcha','Germinación','la Llama Primordial']
regions=[]
def v(x,y):return dict(x=x,y=y)
for i,r in enumerate(g['regions']):
    sites=[]
    for d in r['dungeons']:
        u,t=d['imageUV'];sites.append(dict(id=d['id'],name=d['name'],regionId=r['id'],sceneId='',kind=0,principal=d['principal'],uv=v(u,1-t),worldXZ=v(0,0),discoveryRadius=0))
    for j,d in enumerate(r['cities']):
        u,t=d['imageUV'];sites.append(dict(id=d['id'],name='Ciudad' if j==0 else 'Asentamiento',regionId=r['id'],sceneId='',kind=1,principal=False,uv=v(u,1-t),worldXZ=v(0,0),discoveryRadius=0))
    if i==0:
        locations=[('rest.entry','Descanso de entrada',2,0,-4),('rest.clearing','Descanso del claro',2,-1,80)]
        locations += [(f'herb.{j+1}','Plantas',3,x,z) for j,(x,z) in enumerate([(3,8),(13,27),(-19,19),(-25,38),(24,34),(31,58),(9,65),(-5,78)])]
        locations += [('ore.1','Mineral',3,-29,36),('ore.2','Mineral',3,32,51),('chest','Cofre',4,-23,17),('workbench','Mesa de trabajo',4,-6,-3)]
        for key,name,kind,x,z in locations:sites.append(dict(id='veldrath.reference.'+key,name=name,regionId=r['id'],sceneId='veldrath-reference-v001',kind=kind,principal=False,uv=v(.24+x/960,.36+(z-44)/1120),worldXZ=v(x,z),discoveryRadius=3.5))
    # Approved silhouette is kept editable. Coast traces are cartography, never physical terrain claims.
    traces=[[(.07,.20),(.16,.15),(.25,.13),(.35,.07),(.49,.03),(.60,.01),(.70,.04),(.80,.02),(.87,.09),(.92,.20),(.89,.30),(.94,.37),(.98,.47),(.97,.60),(.92,.66),(.94,.73),(.86,.80),(.77,.86),(.67,.92),(.56,.96),(.46,.94),(.37,.92),(.29,.88),(.18,.89),(.10,.82),(.02,.75),(.05,.66),(.02,.57),(.05,.48),(.02,.39),(.05,.30)],
      [(.07,.23),(.15,.14),(.24,.09),(.31,.02),(.40,.08),(.49,.04),(.58,.08),(.68,.02),(.79,.05),(.85,.14),(.93,.20),(.91,.30),(.98,.38),(.94,.51),(.98,.58),(.92,.69),(.88,.77),(.79,.84),(.72,.83),(.62,.94),(.52,.91),(.46,.97),(.34,.91),(.26,.86),(.16,.90),(.08,.82),(.04,.69),(.10,.60),(.03,.49),(.06,.39)],
      [(.04,.28),(.11,.17),(.22,.11),(.29,.08),(.37,.02),(.48,.06),(.60,.02),(.72,.04),(.84,.08),(.91,.17),(.96,.28),(.92,.39),(.98,.45),(.95,.56),(.88,.64),(.90,.72),(.80,.78),(.72,.89),(.63,.91),(.54,.96),(.44,.93),(.35,.95),(.25,.87),(.16,.85),(.07,.78),(.03,.68),(.07,.57),(.02,.46),(.06,.37)],
      [(.04,.21),(.15,.14),(.24,.06),(.35,.10),(.44,.03),(.54,.02),(.66,.06),(.76,.03),(.86,.11),(.93,.22),(.90,.31),(.97,.41),(.94,.52),(.99,.63),(.90,.72),(.86,.83),(.77,.86),(.66,.94),(.55,.91),(.46,.98),(.35,.92),(.24,.94),(.16,.85),(.08,.84),(.02,.75),(.07,.64),(.02,.54),(.06,.43),(.03,.33)]]
    coast=[v(x,1-y) for x,y in traces[i]]
    regions.append(dict(id=r['id'],name=r['name'],biome=r['biome'],minimumLevel=1+i*10,maximumLevel=10+i*10,boss=bosses[i],coreId=r['id']+'.core',coreName='Núcleo de '+cores[i],worldCentre=v(-76 if i%2==0 else 76,52 if i<2 else -52),coast=coast,sites=sites))
out=R/'Assets/Game/Resources/WorldAtlasG2.json';out.parent.mkdir(parents=True,exist_ok=True)
out.write_text(json.dumps(dict(version=1,approval='Docs/Phase8/G2Approval_20261116.json',regions=regions),ensure_ascii=False,indent=2),encoding='utf-8')
p=R/'Assets/Game/Scripts/Runtime/Exploration/ExplorationSession.cs'
s=p.read_text();s=s.replace('sceneId!="phase7-veldrath-reference"','sceneId!=Edrath.Core.PhaseSevenScenes.ReferenceId');p.write_text(s,encoding='utf-8')
progress=R/'Docs/Phase8/ImplementationProgress.md'
progress.write_text('''# Fase 8 — implementación en curso

Base G2 aprobada por Kevin: «si estan muy bien»; [acta](G2Approval_20261116.json). Se continúa el encargo de F8. No se inicia F9 ni se conceden nombres, misiones o interiores nuevos a las ciudades.

Punto de recuperación: `.phase-backups/Phase8ImplementationBefore_20261116_01/Manifest.json`, 6267 archivos copiados y verificados antes de modificar código. No se modifican GDD, checklist maestro ni las autoridades históricas.

Se añaden catálogo cartográfico editable, conocimiento de exploración y contribución opcional al guardado existente. La CLI beta13 no detecta el Editor por ausencia de Pipeline; se conserva la instancia real abierta y los puentes locales existentes. No se instalan paquetes.

Pendientes: terminar presentación y controles del atlas, comprobar integración con F7/menú/guardado, ejecutar pruebas EditMode/PlayMode, build Windows real, capturas, revisión visual, medidas de rendimiento e informe. Ninguna de esas pruebas se cuenta todavía como aprobada.

Los informes y capturas G1/G2 anteriores son propuestas documentales, no evidencia de ejecución del atlas en Unity. Las ciudades son símbolos cartográficos sin nombre propio; no son ciudades jugables. La posición del jugador solo se proyectará desde la zona F7 existente. Consultar otros continentes no los descubre ni los desbloquea.
''',encoding='utf-8')
print(json.dumps(dict(regions=len(regions),dungeons=sum(s['kind']==0 for r in regions for s in r['sites']),sites=sum(len(r['sites']) for r in regions))))
