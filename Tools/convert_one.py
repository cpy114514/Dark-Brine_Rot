# Blender headless FBX exporter.
# Usage: blender -b input.blend --python convert_one.py -- output.fbx
import bpy
import sys

output = sys.argv[-1]
bpy.ops.export_scene.fbx(
    filepath=output,
    use_selection=False,
    apply_unit_scale=True,
    bake_space_transform=True,
    object_types={'MESH', 'ARMATURE'},
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    use_tspace=True,
)
print("FBX_OK:", output)