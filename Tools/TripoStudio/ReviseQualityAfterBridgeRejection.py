from pathlib import Path
import datetime,json,shutil

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
manifest=DOC/'ProductionManifest.json'
backup=DOC/'ProductionManifest_v001_preserved.json'
if backup.exists():raise SystemExit('Quality revision already prepared; resume, do not reset.')
shutil.copy2(manifest,backup)
d=json.loads(manifest.read_text(encoding='utf-8'))
targets={
 'BridgeSecondaryStoneSpan':60000,'BridgeTimberDeckModule':24000,'BridgeBankAbutment':20000,
 'BridgeRailModule':12000,'BridgePier':18000,'WallStraight':22000,'WallBattered':24000,
 'WallCorner':20000,'WallPillar':18000,'WallGate':60000,'WallCap':8000,'WallButtress':18000,
 'CliffStraight':60000,'CliffCorner':65000,'CliffSlope':60000,'CliffShoreUndercut':65000,
 'RockFlat':20000,'RockUpright':24000,'RockSplitCluster':28000,'RootRockBank':28000,
 'MountainWide':90000,'MountainRidge':100000,'MountainSaddle':90000,
 'MonumentRuinedArch':80000,'MonumentTerracedRuin':90000,
 'TransitionCliffPass':80000,'TransitionCollapsedCauseway':65000,
}
common=('Coherent professional fantasy game environment art for Veldrath, an old green withered forest with ancient ruins. '
        'High geometric detail and complete three-dimensional volume, carefully bevelled edges, nuanced weathering, restrained sculpted detail and clean topology. '
        'Natural dark weathered oak, warm desaturated grey stone and subtle dark olive moss only in sheltered crevices. '
        'Stylized realism suitable beside detailed pixel-art characters, not a chunky toy, not blocky low-poly, not flat-shaded large facets, not bright lime-green moss. '
        'Physically plausible construction, readable silhouette, high-quality PBR surfaces. Isolated asset only, no background geometry, no floor plane, no people, no lettering or logos.')
for item in d['items']:
    oldprompt=(ROOT/item['promptFile']).read_text(encoding='utf-8')
    subject=oldprompt.split('Same coherent stylized fantasy environment kit')[0].strip()
    if item['id']=='BridgeMainTimberSpan':
        item['id']='BridgeMainTimberSpan_v002';item['targetTriangles']=80000
        item['targetSizeMetersXYZ']=[12,4,7]
        item['textureQuality']='detailed';item['textureSize']=4096
        item['texture']='detailed-4K';item['referenceGenerationCredits']=40
        subject=('A professionally modelled medieval timber bridge, a twelve meter straight span and SIX METERS CLEAR WALKWAY WIDTH, broad proportions. '
                 'A flat continuous deck made of individually defined oak planks, four coherent longitudinal supporting beams with cross braces, '
                 'continuous well-built timber guardrails at both sides with regularly spaced posts and real joinery. '
                 'Two solid fitted-stone abutments underneath at the ends, not heaps of loose cube stones. '
                 'Stone blocks fit tightly in convincing masonry bonds. Refined edge bevels, wood splits, iron fasteners, realistic age and restrained moss. '
                 'Open unobstructed approaches at both ends. The upper walking surface must be flat and broad. '
                 'No roof, no towers, no disconnected floating beams.')
        folder=RAW/item['id'];folder.mkdir()
    else:
        folder=RAW/item['id'];item['targetTriangles']=targets[item['id']]
        item['textureQuality']='standard';item['textureSize']=2048
    prompt=subject+' '+common
    assert len(prompt)<=2000,(item['id'],len(prompt))
    path=folder/'prompt-v002.txt';path.write_text(prompt,encoding='utf-8')
    item['promptFile']=path.relative_to(ROOT).as_posix();item['artBriefRevision']=2
    item['qualityGate']='Awaiting representative high-quality bridge review; original bridge rejected by user.'
    if item['id']=='WallCap':
        item['productionMethod']='derive from the Tripo wall source locally, preserve UV/material; no redundant generation'
        item['referenceGenerationCredits']=0
d['version']=2
d['revisionAuthority']='User: que tenga poligonaje el puente se ve horrible'
d['generationReferenceCredits']=sum(i['referenceGenerationCredits'] for i in d['items'])
d['generatedSourceCountPlanned']=27;d['derivedAssetCountPlanned']=1
d['productionGate']='High-detail bridge v002 and actual export/import review first; no expansion of rejected toy-like appearance.'
manifest.write_text(json.dumps(d,indent=2),encoding='utf-8')
rejection={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
 'source':'Explicit human feedback in chat','asset':'BridgeMainTimberSpan',
 'quote':'que tenga poligonaje el puente se ve horrible',
 'result':'rejected; preserve source, preview, export and task IDs',
 'revision':'BridgeMainTimberSpan_v002','targetTriangles':80000,'textureSize':4096,
 'note':'Higher density alone is insufficient: revise proportions, fitted masonry, joinery and restrained moss.'}
(DOC/'HumanBridgeRejection_v001.json').write_text(json.dumps(rejection,indent=2,ensure_ascii=False),encoding='utf-8')
with (DOC/'ArtBrief.md').open('a',encoding='utf-8') as f:
 f.write('\n## Revisión 2 — rechazo humano del puente\n\nEl usuario rechaza la apariencia del primer puente y pide más poligonaje. Se conserva la fuente anterior y se prepara otra versión con objetivo 80.000 triángulos y textura 4K. La colección se orienta a realismo estilizado profesional, sin aspecto de juguete, piedras apiladas ni musgo verde chillón. Los demás objetivos suben según clase. El remate de muro se derivará localmente de la fuente del muro para evitar una generación redundante. Referencia total del catálogo revisado: 820 créditos de generación; no es un cargo confirmado ni incluye intentos históricos.\n')
with (ROOT/'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md').open('a',encoding='utf-8') as f:
 f.write('\n\n### Tripo Studio — corrección de calidad del puente\n\nEl primer puente tiene 15.356 triángulos, UV/normales y tres mapas PBR; exportación FBX real completada. El usuario lo rechaza visualmente: esa evidencia invalida su uso como referencia pese al éxito técnico. Se conserva y se prepara v002 de 80.000 triángulos/4K, con corrección de proporciones y construcción. No se amplía la producción con el aspecto rechazado.\n')
print(json.dumps({'revision':2,'catalogueReferenceCredits':d['generationReferenceCredits'],'newBridge':'BridgeMainTimberSpan_v002','targetTriangles':80000,'textureSize':4096,'generatedSourcesPlanned':27,'derivedAssetsPlanned':1}))
