import bpy, math, random, json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'ArtDirection/derived/3d/XalkoraGrandTemple_v001'
EVIDENCE=ROOT/'.phase-work/Phase11/ExteriorIdentity/MonumentalScale'
OUT.mkdir(parents=True,exist_ok=True);EVIDENCE.mkdir(parents=True,exist_ok=True)
if (OUT/'GrandTemple.blend').exists(): raise RuntimeError('Preserve authored master')
bpy.ops.wm.read_factory_settings(use_empty=True);random.seed(7211)
stone=bpy.data.materials.new('WeatheredTempleStone');stone.diffuse_color=(.25,.28,.19,1)
parts=[]
def box(name,x,y,z,w,h,d,bevel=.08):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,-z,y));o=bpy.context.object;o.name=name;o.dimensions=(w,d,h);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Worn stone arris','BEVEL');mod.width=min(bevel,min(w,h,d)*.15);mod.segments=1;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(stone);parts.append(o);return o
def column(x,y,z,h):
    box('LotusColumnFoot',x,y+.3,z,2.8,.6,2.8,.15)
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.72,depth=h-1.3,location=(x,-z,y+h/2));o=bpy.context.object;o.name='FlutedStoneColumn';o.data.materials.append(stone);parts.append(o)
    box('LotusColumnAbacus',x,y+h-.35,z,3,.7,3,.13)
# Broad lower terraces, irregular coursed faces and deep side returns.
for tier in range(6):
    w=96-tier*9;front=tier*3;back=48-tier*1.8;bottom=tier*4
    box('TerraceStructuralMass',0,bottom+2,(front+back)/2,w,4,back-front,.18)
    box('OverhangingWeatheredCornice',0,bottom+4.05,(front+back)/2,w+1.4,.5,back-front+1,.13)
    count=max(5,int(w/3.8))
    for course in range(2):
        for i in range(count):
            width=w/count-.09;x=-w/2+(i+.5)*w/count
            box('HandLaidFrontCourse',x+random.uniform(-.04,.04),bottom+1+course*1.8,front-.34,width,1.65,.78,.09)
        side_count=max(3,int((back-front)/4.5))
        for side in [-1,1]:
            for i in range(side_count):
                box('HandLaidSideReturn',side*(w/2+.2),bottom+1+course*1.8,front+(i+.5)*(back-front)/side_count,.7,1.65,(back-front)/side_count-.1,.08)
# Tall upper sanctuary and pillared galleries; carved Tripo facade is fitted in Unity.
box('UpperSanctum',0,34,31,31,20,23,.2)
for side in [-1,1]:
    for bay in range(5):
        x=side*(20+bay*4.8);column(x,8,16,9)
    for bay in range(4):column(side*20,24,21+bay*5.5,9)
    box('LowerGalleryEntablature',side*30,17.7,16,29,1.4,5,.16)
    box('UpperGalleryEntablature',side*20,34,29,4,1.4,24,.15)
    for level in range(5):box('CornerShrineCrown',side*37,19+level*1.4,29,12-level*1.4,1.4,12-level*1.4,.11)
# Stepped roof, ridge finial and projecting sculpted roof comb.
for tier in range(9):
    box('SanctumRoofTerrace',0,44+tier*1.6,31,35-tier*2.7,1.6,27-tier*1.9,.13)
box('RoofCombSpine',0,58.9,31,7,1.4,3,.12)
for side in [-1,1]:
    for i in range(5):box('ProcessionalStairFlank',side*(8+i*.06),.4+i*.8,-8+i*1.5,1.2,.8,2,.08)
for step in range(28):box('LongCeremonialStair',0,.22+step*.43,-9+step*.98,13,.44,1.1,.035)
# Apply consistent UVs to every mesh; stone shader also supports world-space detail.
for o in parts:
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    if not o.data.uv_layers:o.data.uv_layers.new(name='StoneUV')
    uv=o.data.uv_layers.active.data
    for poly in o.data.polygons:
        normal=poly.normal;axis=max(range(3),key=lambda i:abs(normal[i]));axes=[i for i in range(3) if i!=axis]
        for li in poly.loop_indices:
            co=o.matrix_world@o.data.vertices[o.data.loops[li].vertex_index].co;uv[li].uv=(co[axes[0]]/3.5,co[axes[1]]/3.5)
    o.select_set(False)
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();model=bpy.context.object;model.name='Xalkora_GrandTerracedTemple'
bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');model.data.calc_loop_triangles()
triangles=len(model.data.loop_triangles)
if not 5000<triangles<30000:raise RuntimeError(f'Authored mesh triangle audit: {triangles}')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'GrandTemple.blend'))
bpy.ops.export_scene.fbx(filepath=str(OUT/'GrandTemple.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,add_leaf_bones=False)
report={'triangles':triangles,'objects':1,'uvLayers':len(model.data.uv_layers),'sourceDimensions':list(model.dimensions),'scope':'Authored architectural backdrop, not a new playable room; reused stone material and carved facade in Unity','creditsConsumed':0}
(EVIDENCE/'TempleGeometry.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
