"""Key the wielding hand on the copied rig, one frame per sixtieth."""
from pathlib import Path
import bpy,math
from mathutils import Quaternion,Vector
root=Path(bpy.data.filepath).parent
assert root.name=='AnimationLab'
sc=bpy.data.scenes['Scene']
bpy.context.window.scene=sc
rig=next(o for o in sc.objects if o.type=='ARMATURE')
mesh=next(o for o in sc.objects if o.type=='MESH')
source=bpy.data.actions.get('Arms_Rig|Scene')
assert source
rig.animation_data.action=source
sc.frame_set(1)
poses=list(rig.pose.bones)
initial={p.name:p.rotation_quaternion.copy() for p in poses}
basis={p.name:p.parent.matrix.to_quaternion().inverted()@p.matrix.to_quaternion() for p in poses if p.parent}
act=bpy.data.actions.new("Transfer | Drift, drive, receive, ignite, direct")
rig.animation_data.action=act
sc.frame_start=1
sc.frame_end=61
sc.render.fps=60
# Frames 1..11 form the relaxed breathing arc. 21 gathers the fingers
# for a stride, 26 closes the running fist, 29 skims the wall,
# 31 receives energy,
# 41..51 point, 61 extends the thumb.
# Curl is expressed in absolute phalanx angles relative to the wrist.
keys=[
 (1, (15,25,31,36), .096, 0),
 (6, (18,26,29,37), .105, 0),
 (11,(13,21,27,32), .115, 0),
 (21,(36,44,49,51), .06, 0),
 (26,(69,72,74,76), .024, 1),
 (29,(2,2,3,4), .225, 0),
 (31,(4,8,11,15), .24, 0),
 (36,(5,32,40,44), .13, .52),
 (41,(0,57,63,66), .06, .96),
 (46,(0,61,65,68), .05, 1),
 (51,(0,58,64,65), .05, 1),
 (56,(0,62,64,67), .045, .48),
 (61,(0,63,65,68), .04, 0)]
for f,curls,spread,tuck in keys:
    for side,sign in (('Right',-1),('Left',1)):
        for d,digit in enumerate(('Index','Middle','Ring','Pinky','Thumb')):
            prev=Quaternion()
            parent=Quaternion()
            for k in range(3):
                p=rig.pose.bones['mixamorig8:'+side+'Hand'+digit+str(k+1)]
                rest=basis[p.name]
                if d==4:
                    thumb=[(-.61,.58,.54),(-.34,.63,.61),(.09,.83,.49)]
                    if f==29:
                        thumb=[(-.79,.62,.01),(-.73,.68,.01),(-.55,.84,-.015)]
                    if f>=56:
                        thumb=[(-.89,.33,.24),(-.90,.42,.08),(-.84,.54,.04)]
                    folded=[(-.36,.64,.72),(.18,.63,.81),(.87,.36,.29)]
                    if f==26:
                        # Lay the thumb across the outside of the curled fingers.
                        folded=[(-.41,.63,.74),(.16,.48,.87),(.92,.31,.22)]
                    x,y,z=Vector(thumb[k]).lerp(Vector(folded[k]),tuck)
                    target=Vector((x*sign,y,z)).normalized()
                else:
                    curl=curls[d]
                    a=math.radians(curl*(1,2.08,2.62)[k])
                    x=(d-1.45)*spread*sign*(1-k*.29)*min(1,curl/9)
                    if f==29:
                        # Splay without curling the glove tips into the surface.
                        x=(d-1.45)*spread*sign*(1-k*.14)
                    target=Vector((x,math.cos(a),math.sin(a))).normalized()
                original=prev@rest
                absolute=(original@Vector((0,1,0))).rotation_difference(target)@original
                q=initial[p.name]@rest.inverted()@parent.inverted()@absolute
                q.make_compatible(p.rotation_quaternion)
                p.rotation_quaternion=q
                p.keyframe_insert('rotation_quaternion',frame=f,group=p.name)
                parent=absolute
                prev=original
for curve in act.fcurves:
    for p in curve.keyframe_points:
        p.interpolation='BEZIER'
        p.handle_left_type=p.handle_right_type='AUTO_CLAMPED'
    curve.update()
sc.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active=rig
folder=root.parents[1]/'Assets/Editor/TransferProbe'
bpy.ops.export_scene.fbx(filepath=str(folder/'ChannelHands.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False,add_leaf_bones=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP')
print(act.name,len(act.fcurves),len(act.fcurves[0].keyframe_points),sc.render.fps)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ChannelHands.blend'))
