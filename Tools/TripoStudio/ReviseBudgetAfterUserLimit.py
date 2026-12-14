from pathlib import Path
import datetime,json,shutil

ROOT=Path(__file__).resolve().parents[2];DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01';RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
p=DOC/'ProductionManifest.json';saved=DOC/'ProductionManifest_v002_preserved.json'
if saved.exists():raise SystemExit('Budget revision already prepared; resume existing operations.')
shutil.copy2(p,saved);m=json.loads(p.read_text(encoding='utf-8'))
derived={
 'WallCap':('WallStraight','Crop coping geometry from the Tripo wall; preserve source UV and material; no new billed generation.'),
 'WallCorner':('WallStraight','Two shortened wall portions with a joining corner; derived from the same generated masonry.'),
 'WallPillar':('WallStraight','Shortened masonry slice with matching cap and corner pivot.'),
 'WallButtress':('WallStraight','Shortened/tapered masonry reinforcement from the same source, with separate geometry QA.'),
 'BridgeRailModule':('BridgeMainTimberSpan_v003','Isolate a railing section from the prepared bridge source, preserve timber texture and repeatable mating plane.'),
 'BridgePier':('BridgeBankAbutment','Derive a matching narrower support from the generated bank foundation, no redundant generation.'),
}
targets={'BridgeBankAbutment':8000,'BridgeRailModule':4000,'BridgePier':6000,
 'WallBattered':16000,'WallCorner':12000,'WallPillar':8000,'WallGate':25000,'WallCap':4000,'WallButtress':6000,
 'CliffCorner':25000,'CliffSlope':22000,'CliffShoreUndercut':25000,'RockFlat':8000,'RockUpright':10000,
 'RockSplitCluster':14000,'RootRockBank':12000,'MountainWide':28000,'MountainRidge':28000,'MountainSaddle':28000,
 'MonumentRuinedArch':28000,'MonumentTerracedRuin':28000,'TransitionCliffPass':28000,'TransitionCollapsedCauseway':24000}
archive=[]
for item in m['items']:
 old=item['id']
 if old in ['BridgeMainTimberSpan_v002','BridgeSecondaryStoneSpan','CliffStraight']:
  new={'BridgeMainTimberSpan_v002':'BridgeMainTimberSpan_v003','BridgeSecondaryStoneSpan':'BridgeSecondaryStoneSpan_v002','CliffStraight':'CliffStraight_v002'}[old]
  oldfolder=RAW/old;source=json.loads((oldfolder/'generation-op.json').read_text())['task']['model_ids'][0]
  item['id']=new;item['referenceSourceId']=old;item['referenceSourceModelId']=source
  item['referenceImage']=(oldfolder/'studio-preview.png').relative_to(ROOT).as_posix()
  if old=='BridgeMainTimberSpan_v002':
   item['referenceImage']='Docs/Phase9/TripoStudioProduction_20261125_01/Unity/studio-candidate-20261125T223823828216Z/Result/BridgeMainTimberSpan_v002-view0.png'
  item['generationInput']='image';item['targetTriangles']=25000;item['faceLimit']=28000;item['hardTriangleCeiling']=30000
  item['textureSize']=2048
  item['texture']='4K source / 2K runtime' if old=='BridgeMainTimberSpan_v002' else 'standard-2K'
  newfolder=RAW/new;newfolder.mkdir()
  prompt=newfolder/'reference-intent.txt'
  prompt.write_text('Use the recorded reference image of '+old+' to prepare an efficient 20-30k triangle candidate. Preserve the structural silhouette and consistent material identity. Image-to-model is a new generation guided by the reference; it does not guarantee identical source topology or textures.',encoding='utf-8')
  item['promptFile']=prompt.relative_to(ROOT).as_posix()
  archive.append({'id':old,'role':'high-resolution reference only','modelId':source,'runtimeEligible':False})
 elif old in targets:
  item['targetTriangles']=targets[old];item['faceLimit']=targets[old]
  item['hardTriangleCeiling']=30000
 if old in derived:
  parent,note=derived[old];item['productionMethod']=note;item['derivedFrom']=parent;item['referenceGenerationCredits']=0
 item['artBriefRevision']=3
 item['qualityGate']='20-30k main bridge range; largest environment pieces capped at 30k; smaller repeated pieces use lower targets.'
m['version']=3;m['revisionAuthority']='User: 73k es demasiado unos 20 a 30k para que no se sobre sature el juego'
m['archivedHighResolutionSources']=archive
m['generatedSourceCountPlanned']=sum(not bool(i.get('productionMethod')) for i in m['items'])
m['derivedAssetCountPlanned']=sum(bool(i.get('productionMethod')) for i in m['items'])
m['generationReferenceCredits']=sum(i['referenceGenerationCredits'] for i in m['items'])
m['productionGate']='First verify main bridge v003 within the user range, including real import/render. High-resolution sources are not runtime candidates.'
m['triangleBudgetNote']='User sets 20-30k for the main bridge. Aim around 25k, hard ceiling 30k. Other repeated pieces are lower; no remaining source target exceeds 30k. Runtime profiling/LOD acceptance still required.'
p.write_text(json.dumps(m,indent=2),encoding='utf-8')
gate=DOC/'RepresentativeQualityGate.json'
shutil.copy2(gate,DOC/'RepresentativeQualityGate_v002_preserved.json')
g=json.loads(gate.read_text());g['technicalCandidateGatePassed']=False;g['reason']='User revised performance budget; v003 must be verified first.'
gate.write_text(json.dumps(g,indent=2),encoding='utf-8')
(DOC/'UserTriangleBudget_v003.json').write_text(json.dumps({'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'quote':m['revisionAuthority'],'mainBridgeRange':[20000,30000],'mainBridgeTarget':25000,'sourceOnly':archive,'newGenerationsRequireThisBudget':True},indent=2),encoding='utf-8')
with (DOC/'ArtBrief.md').open('a',encoding='utf-8') as f:
 f.write('\n## Revisión 3 — presupuesto solicitado por el usuario\n\nEl usuario establece 20–30 mil triángulos para el puente principal: objetivo aproximado 25 mil, límite de 30 mil. La versión 73.160 queda como fuente de alta resolución, fuera de la campaña. Se conservan también los otros maestros ya generados por encima del nuevo rango. Las piezas grandes restantes no superan un objetivo de 30 mil y las pequeñas bajan a 4–16 mil. Se preparan seis piezas derivadas de fuentes Tripo relacionadas, evitando generaciones redundantes. El catálogo mantiene 28 piezas, con 22 fuentes generadas previstas y seis derivadas; referencia de generación actual 670 créditos, no cargo confirmado.\n')
print(json.dumps({'revision':3,'bridgeRange':[20000,30000],'bridgeTarget':25000,'cataloguePieces':len(m['items']),'generatedSources':m['generatedSourceCountPlanned'],'derivedPieces':m['derivedAssetCountPlanned'],'referenceGenerationCredits':m['generationReferenceCredits']}))
