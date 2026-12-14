import bpy,sys
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2];code=sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.open_mainfile(filepath=str(root/f'ArtDirection/derived/3d/DungeonExteriorSectors_v001/{code}/{code}.blend'))
for index in range(6):
    ob=bpy.data.objects[f'{code}_Part{index}'];ob.scale=Vector((1,1,1))*(2.3/max(ob.dimensions.x,ob.dimensions.z));ob.location=Vector(((index%3-1)*3.3,0,3.3 if index<3 else 0))
    text=bpy.data.curves.new('Index'+str(index),'FONT');text.body=str(index);text.size=.3;label=bpy.data.objects.new('Index'+str(index),text);bpy.context.collection.objects.link(label);label.location=(ob.location.x-1,-.8,ob.location.z-.4);label.rotation_euler=(1.5707963,0,0)
camera=bpy.data.cameras.new('Contact');go=bpy.data.objects.new('Contact',camera);bpy.context.collection.objects.link(go);go.location=(0,-20,7);direction=Vector((0,0,2.5))-go.location;go.rotation_euler=direction.to_track_quat('-Z','Y').to_euler();camera.type='ORTHO';camera.ortho_scale=11;bpy.context.scene.camera=go
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='STUDIO';s.display.shading.color_type='MATERIAL';s.display.shading.show_shadows=True;s.display.shading.show_cavity=True;s.display.shading.background_type='WORLD';s.world=bpy.data.worlds.new('ContactWorld');s.world.color=(.12,.12,.12);s.render.resolution_x=1320;s.render.resolution_y=960;s.render.resolution_percentage=100
s.render.filepath=str(root/f'Docs/Phase9/DungeonExteriorSectors_20261129_01/{code}-GeometryContact.png');bpy.ops.render.render(write_still=True)
