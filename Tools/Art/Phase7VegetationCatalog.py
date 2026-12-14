"""Prepare one prompt per new raster asset. Does not generate substitutes."""
import pathlib,json
root=pathlib.Path(__file__).resolve().parents[2];out=root/'ArtDirection/candidates/Phase7Vegetation_v001';out.mkdir(parents=True,exist_ok=True)
rows=[
('DryTree','one tall dead deciduous tree, thick tapering trunk, bare angular branches, exposed base roots',6.6,False),
('TwistedTree','one ancient twisted tree, contorted asymmetrical trunk and sparse dead branches, hollow knot, no face',5.8,False),
('WitheredTree','one tall partially withered tree, broken ragged canopy of muted olive leaves, many bare branches',7.2,False),
('FallenLog','one fallen decaying log lying horizontally, cracked broken end, restrained dark moss, broad readable silhouette',1.1,False),
('ExposedRoots','one broad tangled set of exposed old tree roots, bark brown, spreading low, no tree crown',.7,True),
('DarkShrub','one dark forest shrub, irregular rounded silhouette, clustered muted leaves and dry twigs',1.15,False),
('WitheredFern','one withered fern with drooping segmented fronds, olive brown and dark green, recognizable fronds',.8,False),
('Broadleaf','one broadleaf woodland plant with five broad ragged leaves, low stem, muted blue green',.75,False),
('VioletBuds','one withered woodland plant with several small dusky violet buds, dark stems, sparse small leaves',.65,False),
('ForestThicket','one tangled forest thicket, thin interlaced woody stems, sparse dark foliage, irregular top',1.25,False),
('DryGrass','one clump of dry brown grass, irregular pointed blades, sparse bending stems',.45,False),
('DarkGrass','one clump of dark muted green grass, many angular blades, readable silhouette',.38,False),
('TallGrass','one tuft of tall withered grass, long bent dark blades and a few dry seed heads',.85,False),
('SmallFlowers','one small woodland plant with a few tiny pale desaturated flowers, dark leaves, low asymmetric silhouette',.35,False),
('Mushrooms','one small cluster of woodland mushrooms, three uneven grey brown caps, short stems, no glow',.28,False),
('HarvestPlant','one recognizable low harvestable herb, three pairs of serrated muted green leaves, a small seed head',.5,False),
('Vines','one hanging tangle of sparse forest vines, thin dark brown ropes with occasional muted olive leaves, separated trailing strands',1.8,False),
('SmallRoots','one small tangled patch of thin exposed brown roots, low spreading horizontal shape',.23,True),
('DryLeaves','one small scattered group of dry brown leaves, distinct irregular leaf shapes, top down oblique view',.2,True),
('CorruptedPlant','one withered twisted thorn plant with tiny dark purple lesions, restrained violet accent, no magic aura or face',.65,False),
('FlowerGroup','one small irregular group of five woodland flowers, tiny dusty cream and muted violet petals, dark stems and leaves',.42,False),
('DryTreeB','one tall dead tree with a leaning trunk and split crown, asymmetrical broken branches, distinct from a straight tree',5.9,False),
('TwistedTreeB','one old low twisted tree leaning opposite with hooked bare branches and a few dying olive leaves',5.5,False),
('DarkShrubB','one wide low forest shrub with a gap in its irregular dark olive foliage and some protruding dry stems',.8,False),
('DarkGrassB','one sparse low clump of dark grass, bent angular blades swept to one side',.3,False),
]
base='''Use case: stylized-concept. Production game sprite, Edrath: El Último Mandato, dark fantasy 2.5D environment. Subject: {subject}. ONE isolated specimen, entire silhouette visible with margin, base at bottom center. Three-quarter front view suitable for a vertical SpriteRenderer in a 3D forest. Genuine carefully clustered low-resolution pixel art, crisp square pixels, limited ramp shading, no antialiasing or smooth gradients. Match a detailed 116-pixel tall RPG protagonist at 64 pixels/metre; vegetation scale {height} metres. Environmental palette only: #11151D #1E242B #303940 #4B555B #66716F #8A958A #B1BBA4 #D9DFC4 #172A25 #284235 #3F5B42 #64805A #2A2324 #45352D #674B38 #916C49 #273743 #3C5362 #607A85 #93AAAC #2C203C #523252 #8A5279 #C78DAB. Restrained illumination from upper left, readable silhouette. Genuinely transparent background, clear alpha holes between branches/leaves. No backdrop, no ground patch, no painted shadow, no border, no UI, no lettering, no icons, no people, no objects other than the specified vegetation. Not vector, anime, illustration, 3D render, neon green or photorealism. Pixel forms must remain legible when reduced to game resolution. Output a single transparent PNG.'''
data=[]
for name,subject,height,ground in rows:
    prompt=base.format(subject=subject,height=height)
    if ground:prompt=prompt.replace('Three-quarter front view suitable for a vertical SpriteRenderer in a 3D forest.','Shallow oblique top view suitable for a ground-aligned sprite on 3D terrain, spread horizontally.')
    path=out/(name+'.prompt.txt');path.write_text(prompt,encoding='utf-8');data.append(dict(name=name,subject=subject,height=height,ground=ground,prompt=path.relative_to(root).as_posix()))
(out/'Catalog.json').write_text(json.dumps(data,indent=2),encoding='utf-8');print(f'{len(data)} individual prompts prepared; no generated images yet.')
