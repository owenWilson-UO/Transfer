import os,json,math,bpy
from pathlib import Path
root=Path(bpy.data.filepath).parent
sc=bpy.context.scene
rig=next(o for o in sc.objects if o.type=='ARMATURE')
mesh=next(o for o in sc.objects if o.type=='MESH')
act=rig.animation_data.action
def sample(label):
    def mat(m):return [list(row) for row in m]
    out={'fps':sc.render.fps/sc.render.fps_base,'frames':list(act.frame_range),'bones':{b.name:[b.parent.name if b.parent else None,mat(rig.matrix_world@b.matrix_local)] for b in rig.data.bones},'samples':{}}
    for f in [1,10,20,30,40,50,60]:
        sc.frame_set(f)
        deps=bpy.context.evaluated_depsgraph_get()
        m=mesh.evaluated_get(deps)
        out['samples'][f]={'bones':{b.name:mat(rig.matrix_world@b.matrix) for b in rig.pose.bones},'mesh':[list(m.matrix_world@v.co) for v in m.data.vertices]}
    (root/(label+'.json')).write_text(json.dumps(out))
    sc.frame_set(1)
label="Unchanged"
old=sc
sc=bpy.data.scenes.new("RoundTrip")
bpy.context.window.scene=sc
sc.render.fps=30
try:
    bpy.ops.import_scene.fbx(filepath=str(root/(label+".fbx")),automatic_bone_orientation=False,use_anim=True,anim_offset=0)
    rig=next(o for o in sc.objects if o.type=='ARMATURE')
    mesh=next(o for o in sc.objects if o.type=='MESH')
    act=rig.animation_data.action
    print(sc.render.fps,act.frame_range,tuple(rig.scale),len(rig.data.bones),len(mesh.data.vertices))
    sample(label+'Back')
finally:
    bpy.context.window.scene=old
    for ob in list(sc.objects):bpy.data.objects.remove(ob,do_unlink=True)
    bpy.data.scenes.remove(sc)

