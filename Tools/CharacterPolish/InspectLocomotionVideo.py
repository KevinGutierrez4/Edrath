"""Read user video with Blender's existing bundled decoder; no Unity/UI focus."""
import bpy,json,sys,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[2]
source=Path('C:/Users/Kevin/Videos/Captures/Edrath · animaciones del protagonista - Google Chrome 2026-12-03 09-25-20.mp4')
out=root/'ArtDirection/review/CharacterLocomotion_MouseReview_20261203_01'
out.mkdir(parents=True,exist_ok=True)
clip=bpy.data.movieclips.load(str(source))
fps=float(clip.fps)
scene=bpy.context.scene
scene.render.fps=round(fps);scene.render.fps_base=round(fps)/fps
editor=scene.sequence_editor_create()
strip=editor.strips.new_movie('UserReview',str(source),channel=1,frame_start=1)
scene.render.resolution_x=int(clip.size[0]);scene.render.resolution_y=int(clip.size[1]);scene.render.resolution_percentage=75
scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGBA';scene.render.use_sequencer=True
scene.view_settings.view_transform='Standard';scene.view_settings.look='None';scene.sequencer_colorspace_settings.name='sRGB'
duration=clip.frame_duration/fps
metadata=dict(source=str(source),sha256=hashlib.sha256(source.read_bytes()).hexdigest(),width=clip.size[0],height=clip.size[1],fps=fps,frames=clip.frame_duration,seconds=duration,method='Existing Blender bundled video decoder, offscreen sequencer renders; no installed dependencies')
(out/'VideoMetadata.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
print('VIDEO_METADATA '+json.dumps(metadata),flush=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
times=[float(t) for t in args] if args else list(range(0,int(duration)+1,5))
for seconds in times:
    if seconds>=duration:continue
    scene.frame_set(1+round(seconds*fps));scene.render.filepath=str(out/f'frame-{seconds:07.2f}.png')
    bpy.ops.render.render(write_still=True)
print('REVIEW_FRAMES '+json.dumps(times),flush=True)
