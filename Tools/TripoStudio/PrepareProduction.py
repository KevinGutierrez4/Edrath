"""Create a recoverable, map-derived Tripo Studio production manifest."""
from pathlib import Path
import datetime
import hashlib
import json
import re
import shutil

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
BACK=ROOT/'.phase-backups/Phase9TripoProductionBefore_20261125_01'

# Targets for generation/inspection, not an assertion of an approved performance budget.
ROWS=[
('BridgeMainTimberSpan','bridges',16000,[8,2.5,6.5],
 'A broad flat timber bridge span, 8 meters long and 6 meters clear walkway width, thick worn brown oak planks, low timber side rails, massive stone supports underneath, open unobstructed entrances at both ends. Straight level walkable deck, strong horizontal silhouette.',
 'Main spans for the six existing crossings; keep existing deck profiles and supports.'),
('BridgeSecondaryStoneSpan','bridges',18000,[8,4,6.5],
 'A short broad weathered stone bridge with one masonry arch underneath, flat paved top 8 meters long and 6 meters clear width, low parapets, open ends and moss in joints. The arch is below the flat walkway, no tower or building.',
 'Alternative secondary crossing silhouette with the same road width.'),
('BridgeTimberDeckModule','bridges',6000,[4,.6,6],
 'One modular rectangular timber bridge deck, four meters long and six meters wide, thick oak planks and structural cross beams underneath. Flat continuous top, rectangular straight mating ends, no rails, no posts, no ground.',
 'Repeatable deck for variable 20-38 meter crossings; no duplicate full bridge generation.'),
('BridgeBankAbutment','bridges',5000,[6,3,3],
 'A single wide stone bridge bank abutment, stepped heavy masonry foundation with a flat rectangular top for a six meter wide timber bridge. Broad low trapezoidal mass, worn warm grey blocks and restrained moss, no bridge deck.',
 'Bank contact and road-to-bridge joins.'),
('BridgeRailModule','bridges',3000,[4,1.1,.35],
 'One straight four meter long low wooden bridge railing section, three square oak posts, two horizontal beams, coherent structural joinery, modest wear and moss at the base, no ground and no bridge deck.',
 'Reusable side safety silhouette and adjustable spans.'),
('BridgePier','bridges',5000,[1.5,4,1.5],
 'One squat strong medieval bridge support pier, stacked warm grey masonry, broad footing, flat cap, gently tapered shaft, subtle river erosion and moss at waterline, no water mesh and no bridge attached.',
 'Complement existing explicit support heights without moving river.'),
('WallStraight','walls',6000,[4,3.5,.8],
 'One freestanding straight modular defensive wall section, four meters long, three and a half meters tall, eighty centimeters thick, large warm grey stone blocks, restrained simple worn crenellations, straight vertical mating ends and flat base, no towers.',
 'Regular reusable city/ruin boundary segment.'),
('WallBattered','walls',6000,[4,3.5,.8],
 'One modular ancient stone wall section matching a four meter straight defensive wall, damaged irregular top with one missing crenellation, solid lower body and straight full-height mating edges, worn warm grey stones with sparse moss, no ground.',
 'Necessary damaged silhouette variation, not another intact wall.'),
('WallCorner','walls',5000,[2,3.5,2],
 'One modular right-angle corner of a thick medieval stone wall, two short perpendicular arms, matching warm grey masonry and simple worn crenellations, flat base, no independent tower and no surrounding scene.',
 'Corners without overlapping two complete wall sections.'),
('WallPillar','walls',5000,[1.2,4.2,1.2],
 'One square medieval masonry wall joining pillar, warm grey stone, strong flat base and simple wider cap, slightly taller than a three and a half meter wall, restrained moss, no statue, no symbols, no ground plane.',
 'Joint cover and height transitions along curved settlement rings.'),
('WallGate','walls',14000,[8,6,2],
 'A broad ruined medieval stone gateway, open central arch six meters clear across, two squat side piers and a simple top lintel, matching warm grey masonry, subtle moss and roots, no door, no tower, no heraldry and no text.',
 'Existing service and road entrances; no new quest gate.'),
('WallCap','walls',2500,[4,.35,1],
 'One straight modular worn stone coping cap, four meters long and one meter wide, broad flat coping slabs with slight chips and moss in seams, low horizontal rectangular silhouette, straight mating ends, no wall underneath.',
 'Cover seams and finish low walls using a reusable cap.'),
('WallButtress','walls',3500,[1.2,3,1.4],
 'One low medieval stone wall buttress, warm grey stacked masonry, flat vertical rear face, inclined outer face, broad rectangular footing, chipped cap and sparse moss, no wall attached, no ground.',
 'Separate reinforcement detail for long walls and ruins.'),
('CliffStraight','cliffs',14000,[12,10,4],
 'One large irregular natural cliff segment, broad vertical stratified warm grey rock face twelve meters wide, ten meters high and four meters deep, broken upper edge, substantial thick volume and a flat buried base. Moss on sheltered ledges, no thin plane.',
 'Natural map boundaries and elevation faces.'),
('CliffCorner','cliffs',16000,[10,9,10],
 'One massive convex rock cliff corner with two perpendicular craggy faces joined naturally, warm grey sedimentary strata, thick volumetric rock, uneven top, muted moss pockets, broad buried foundation, no ground plane.',
 'Turn coast/cliff boundaries without a repeated straight row.'),
('CliffSlope','cliffs',16000,[12,8,8],
 'One broad sloping rocky escarpment, wedge shaped thick terrain rock transitioning from a high crag at the rear to a low broken toe at the front, warm grey layered stone with muted moss ledges, irregular asymmetric silhouette, no vegetation trees.',
 'Natural transition between flat forest and cliff faces.'),
('CliffShoreUndercut','cliffs',16000,[14,7,8],
 'One broad low dark coastal cliff rock formation, weathered layered warm grey stone with shallow undercut at the foot, wide flat ledges and irregular overhangs, solid thick volume, dark damp base and muted moss, no water or beach mesh.',
 'Eastern coast replacement candidate for the rejected regular monolith row.'),
('RockFlat','rocks',6000,[7,2,5],
 'One broad flat asymmetric rock outcrop, low horizontal warm grey stone slab with layered fractures, chunky beveled edges, moss patches confined to sheltered upper pockets, substantial volume, no tall spire, no floor plane.',
 'Low coast silhouette and ground contact accents.'),
('RockUpright','rocks',7000,[4,7,3],
 'One asymmetric upright rock formation, two fused chunky warm grey crags of unequal height, large readable silhouette, layered cracks, a broad grounded foot and sparse muted moss, no needle-like thin spikes and no floor.',
 'Occasional vertical landmark, not a repeated coastline fence.'),
('RockSplitCluster','rocks',9000,[7,5,6],
 'A connected cluster of three chunky split boulders of different sizes, broad stable footprint, deep readable cracks, warm grey stone with muted green moss pockets, asymmetric composition and substantial volumes, no surrounding ground.',
 'Break repetition across valley/coast/bridge-bank dressing.'),
('RootRockBank','rocks',8000,[6,4,4],
 'One weathered rock bank with thick old brown tree roots wrapping over a warm grey stone mass, broad grounded footprint, clear rock and root separation, muted green moss and restrained vegetation, no living tree canopy and no floor.',
 'Tie geological boundaries into the existing withered forest identity.'),
('MountainWide','mountains',24000,[60,40,35],
 'One broad distant mountain massif with three connected peaks of different heights, layered warm grey rock, rounded eroded ridges mixed with angular crags, wide grounded base, muted green foothill patches, no snow, no buildings and no terrain plane.',
 'Regional skyline with a broad silhouette instead of scaled monoliths.'),
('MountainRidge','mountains',26000,[80,32,30],
 'One long low mountain ridge with an asymmetric serrated skyline, several connected warm grey rocky shoulders and a broad continuous base, layered erosion, muted moss on lower ledges, no isolated repeated cones, no snow and no buildings.',
 'Long natural boundary mass for the regional outer perimeter.'),
('MountainSaddle','mountains',24000,[65,35,35],
 'One wide mountain formation with two unequal rocky peaks and a clear deep saddle between them, warm grey weathered stone, substantial connected base, muted moss at lower elevations, no snow, no gate and no road mesh.',
 'Backdrop framing the future continental passage without opening it.'),
('MonumentRuinedArch','monuments',20000,[14,14,6],
 'A monumental ancient ruined stone arch, two massive uneven masonry piers and a partially chipped curved lintel, warm grey blocks wrapped by a few old roots, restrained moss and an open readable void, no statues, writing, symbols or invented heraldry.',
 'Generic existing-ruin focal point, no new narrative identity.'),
('MonumentTerracedRuin','monuments',22000,[18,12,16],
 'A monumental ruined terraced stone foundation with broad stairs, broken low walls and a few thick fallen pillars, warm grey masonry, old roots and muted moss, readable stepped silhouette, no intact temple, no religious symbols, no writing.',
 'Modular ruin mass for reserved points, preserving existing interaction IDs.'),
('TransitionCliffPass','transition',22000,[18,16,12],
 'A natural passage framed by two unequal massive rocky shoulders with a central low opening blocked by a thick fallen rock slab, warm grey strata and old roots, broad stable base, no snow, no portal effects, no sign and no people.',
 'Veldrath-side visual frontier only; no Nivoria scene or traversal mechanic.'),
('TransitionCollapsedCauseway','transition',14000,[16,5,6],
 'A short ruined ancient stone causeway ending in an irregular broken edge, broad flat top with damaged low parapets, warm grey masonry and thick roots at its grounded end, strong lateral silhouette, no water mesh, no destination land and no magic portal.',
 'Optional coastal frontier terminus connected visually to the approved coast.'),
]

def main():
    if DOC.exists() or RAW.exists() or BACK.exists():
        raise SystemExit('Existing production checkpoint; resume, never reset.')
    BACK.mkdir(parents=True)
    protected=['Docs/DevelopmentRoadmap/CurrentTaskState.json',
               'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',
               'ArtDirection/assets.jsonl','Assets/Scenes/VeldrathReference.unity',
               'Packages/manifest.json','Packages/packages-lock.json',
               'ProjectSettings/TimeManager.asset','ProjectSettings/ProjectSettings.asset',
               'ProjectSettings/UnityConnectSettings.asset']
    files=[]
    for n in protected:
        p=ROOT/n
        if p.is_file():
            target=BACK/n;target.parent.mkdir(parents=True,exist_ok=True)
            shutil.copy2(p,target)
            files.append({'path':n,'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),
                          'bytes':p.stat().st_size})
    (BACK/'Manifest.json').write_text(json.dumps({'files':files},indent=2),encoding='utf-8')
    DOC.mkdir(parents=True);RAW.mkdir(parents=True)
    common=('Same coherent stylized fantasy environment kit for Veldrath, a withered green forest with ancient ruins. '
            'Warm charcoal grey stone, weathered dark brown oak, muted olive and sage moss. '
            'Painterly restrained 2K textures, chunky readable forms for a 2.5D pixel-art character world, '
            'clean substantial geometry, no photorealism, no tiny noisy details, no floating disconnected pieces, '
            'no characters, no logos or lettering, isolated single asset, no ground or background geometry.')
    items=[]
    for name,group,tris,size,subject,reason in ROWS:
        folder=RAW/name;folder.mkdir()
        prompt=subject+' '+common
        assert len(prompt)<=2000
        (folder/'prompt.txt').write_text(prompt,encoding='utf-8')
        items.append({'id':name,'group':group,'need':reason,'targetTriangles':tris,
                      'targetSizeMetersXYZ':size,'promptFile':(folder/'prompt.txt').relative_to(ROOT).as_posix(),
                      'family':'hd','modelVersion':'v3.1-20260211','texture':'standard-2K',
                      'pbr':True,'referenceGenerationCredits':30,'status':'planned',
                      'qualityGate':'Not generated or visually approved'})
    p=ROOT/'Assets/Game/Data/Phase9Veldrath/VisualCorrections_v001/BridgeContact_v002/RiverNetwork.asset'
    text=p.read_text(encoding='utf-8-sig')
    bridges=[]
    for m in re.finditer(r'- Id: (veldrath\.bridge\.\d+)\s+RoadId: ([^\n]+)\s+.*?Width: ([\d.]+)\s+Length: ([\d.]+)',text,re.S):
        bridges.append({'id':m[1],'road':m[2].strip(),'width':float(m[3]),'length':float(m[4])})
    manifest={'version':1,'createdUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
      'scope':'Produce and prepare candidates for Veldrath F9; preserve approved originals, no F10.',
      'authority':'User: PRODUCCION AUTONOMA DE ASSETS CON TRIPO STUDIO, 2026-11-25',
      'server':'tripo-studio','modelCount':len(items),'generationReferenceCredits':sum(x['referenceGenerationCredits'] for x in items),
      'creditsAreLiveQuote':False,'balanceIsQueryable':False,
      'exportNote':'Owned-model export has non-credit rules with account/format/quota restrictions; no entitlement or remaining quota assumed.',
      'productionGate':'Generate and export the first bridge; inspect source and Unity-importable output before admitting further assets.',
      'triangleBudgetNote':'No numeric class ranges were found in the supplied production request or GDD. These are provisional generation/QA targets derived from asset scale; not approved performance budgets.',
      'mapEvidence':{'bridges':bridges,'roadWidth':6,'riverWidth':8,
        'firstSettlementRadius':68,'secondSettlementRadius':54,
        'futureVeldrathSideAnchorXZ':[595.2,570.4],
        'sources':['Docs/Phase9/RegionMetrics.md','Docs/Phase9/RegionalWaterImplementationPlan.md',
                   'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01/SourceInstruction.original.txt',
                   p.relative_to(ROOT).as_posix()]},'items':items}
    (DOC/'ProductionManifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
    (DOC/'ProductionState.json').write_text(json.dumps({'status':'planning and first quality gate','closed':False,
                   'generated':0,'acceptedTechnical':0,'humanArtApproval':False},indent=2),encoding='utf-8')
    brief='# Veldrath — Tripo Studio, especificación de producción candidata\n\n'
    brief+='Colección de 28 fuentes, no aprobación artística ni cierre de F9. Piedra gris cálida, madera oscura, musgo oliva/salvia; formas legibles junto al protagonista Pixel Art. Sin nuevo canon, nombres, Nivoria ni cambios de cámara.\n\n'
    brief+='Los seis puentes conservan su ancho de 6 m, trazado, apoyos y progreso. Las piezas nuevas no sustituyen automáticamente las colisiones probadas. Muros sobre retícula 1/2/4 m, pivotes de esquina; rocas con base central. Escala y orientación se corrigen en wrappers, nunca en el actor.\n\n'
    brief+='Primero se comprueba una fuente y su exportación FBX antes de producción ampliada. Se conservan GLB/preview originales y cada intento fallido. Las imágenes de Studio por sí solas no certifican UV, normales, colisiones ni calidad del modelo exportado.\n\n'
    brief+='Los objetivos de triángulos del manifiesto son provisionales: no se localizaron rangos numéricos aprobados en el encargo suministrado. Se medirán los conteos reales; no se simula una aprobación de presupuesto.\n'
    (DOC/'ArtBrief.md').write_text(brief,encoding='utf-8')
    # Add only a new root property, retaining every previous byte/value below it.
    state=ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json'
    prior=state.read_text(encoding='utf-8-sig')
    prop={'authority':'User autonomous Studio production 2026-11-25',
          'status':'In progress; see live ProductionState.json; no phase closure.',
          'manifest':(DOC/'ProductionManifest.json').relative_to(ROOT).as_posix(),
          'progress':(DOC/'ProductionState.json').relative_to(ROOT).as_posix(),
          'report':(DOC/'ProductionReport.md').relative_to(ROOT).as_posix(),
          'backup':(BACK/'Manifest.json').relative_to(ROOT).as_posix()}
    original=json.loads(prior);assert 'phase9TripoStudioProductionTask' not in original
    first=prior.index('{')+1
    revised=prior[:first]+'\n    "phase9TripoStudioProductionTask": '+json.dumps(prop,ensure_ascii=True,indent=4)+','+prior[first:]
    result=json.loads(revised);assert {k:v for k,v in result.items() if k!='phase9TripoStudioProductionTask'}==original
    state.write_text(revised,encoding='utf-8')
    log=ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'
    with log.open('a',encoding='utf-8') as f:
        f.write('\n\n## 2026-11-25 — Producción autónoma Tripo Studio para Veldrath\n\n')
        f.write('Autorización expresa del usuario para generar, descargar y preparar una colección completa. Se leen art-asset-registry, unity-3d-models y referencias de importación/clases/registro; la receta tripo-game-asset de API comercial no se usa para gastar créditos de API. Se siguen los contratos y documentación del servidor Studio OAuth. Manifiesto: `Docs/Phase9/TripoStudioProduction_20261125_01/ProductionManifest.json`. Primer gate pendiente, ningún modelo de esta colección generado al registrar este inicio. No equivale a integración en campaña ni a aprobación humana.\n')
    print(json.dumps({'manifest':str(DOC/'ProductionManifest.json'),'count':len(items),
                      'referenceCredits':manifest['generationReferenceCredits'],'actualBridges':bridges,'backup':str(BACK)}))

if __name__=='__main__':main()
