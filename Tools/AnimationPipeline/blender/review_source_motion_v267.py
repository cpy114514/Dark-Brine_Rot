"""Render the selected motion source, separate from production assets."""
import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from common import slot_for
from render_animation_preview import render
root=Path(__file__).resolve().parents[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
source = Path(args[0]).resolve() if args else root / 'ArtSource/Combat/v268/Sahur_Aerial_Diagonal_Chop_02.fbx'
bpy.ops.import_scene.fbx(filepath=str(source))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
a=bpy.data.actions[0]
out=Path(args[1]).resolve() if len(args)>1 else root/'.codex/motion-review-v267/current-preview'
render(rig,a,out,[1,16,31,46,61,76,91,106,121,136,151,166,179],slot_for(a,rig),resolution=320)
