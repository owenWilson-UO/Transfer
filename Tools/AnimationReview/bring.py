from pathlib import Path
import json
root=Path(bpy.app.driver_namespace['transfer_scratch'])
assert not (root/'RigCopy.blend').exists() and not bpy.data.filepath and set(bpy.data.objects.keys())=={'Cube','Light','Camera'}
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
bpy.context.scene.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(root/'FPS_ARMS.fbx'),automatic_bone_orientation=False,use_anim=True,anim_offset=0)
print([(ob.name,ob.type,tuple(ob.scale)) for ob in bpy.context.scene.objects])
print([(a.name,tuple(a.frame_range),len(a.fcurves)) for a in bpy.data.actions])
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
print(rig.name,len(rig.data.bones),rig.animation_data.action if rig.animation_data else None)
bpy.context.view_layer.objects.active=rig
bpy.context.scene.frame_set(1)
bpy.ops.object.select_all(action='SELECT')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.overlay.show_overlays=False
        with bpy.context.temp_override(area=a,region=next(r for r in a.regions if r.type=='WINDOW')):
            bpy.ops.view3d.view_selected(use_all_regions=False)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'RigCopy.blend'))
