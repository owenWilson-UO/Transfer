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
def export(label):
    sc.frame_start=1
    sc.frame_end=60
    sc.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(root/(label+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False,add_leaf_bones=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP')
from mathutils import Quaternion
original=act
act=act.copy()
act.name='Review_RightHand_LocalRoll'
rig.animation_data.action=act
bone=rig.pose.bones['mixamorig8:RightHand']
path=bone.path_from_id('rotation_quaternion')
curves=[act.fcurves.find(path,index=i) for i in range(4)]
assert all(curves)
# Bake a compact raised-cosine pulse with zero velocity at the endpoints.
for f in range(10,51):
    q=Quaternion([original.fcurves.find(path,index=i).evaluate(f) for i in range(4)])
    q=q@Quaternion((0,1,0),math.radians(9)*math.sin(math.pi*(f-10)/40)**2)
    for curve,val in zip(curves,q):
        key=curve.keyframe_points.insert(f,val,options={'FAST'})
        key.interpolation='BEZIER'
        key.handle_left_type=key.handle_right_type='AUTO_CLAMPED'
for curve in curves:curve.update()
print(path,[len(c.keyframe_points) for c in curves])
sample('Adjusted')
export('Pulse')
sc.frame_set(30)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'PoseTest.blend'))

