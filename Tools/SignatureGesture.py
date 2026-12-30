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
act=bpy.data.actions.new("Transfer | Rise, invert, pinch, cast")
rig.animation_data.action=act
sc.frame_start=1
sc.frame_end=61
sc.render.fps=60
# Frame, palm pitch, forearm twist, index, middle, ring, pinky, thumb.
keys=[
 (1,0,0,0,0,0,0,0),(4,-6,-4,0,0,0,0,0),(7,10,4,.22,.28,.38,.48,.36),
 (10,14,7,.80,.82,.76,.69,.84),(15,6,2,.89,.77,.68,.58,1),
 (19,1,-3,.71,.64,.49,.36,.84),(22,-4,-6,.22,.28,.53,.57,.26),
 (24,-7,-8,.03,.13,.47,.56,.06),(27,-4,-6,.04,.15,.53,.61,.03),
 (31,-6,-9,.04,.15,.53,.61,.03),(33,-2,-7,.05,.17,.51,.56,.09),
 (36,13,4,.70,.65,.70,.65,.72),(40,17,12,1,.93,.84,.68,1),
 (45,10,9,.94,.84,.68,.53,.86),(53,1,2,.58,.46,.39,.3,.5),
 (61,0,0,0,0,0,0,0)]
# Target directions expressed in Unity wrist coordinates. The local X
# coordinate is mirrored by the FBX conversion. Keep the original segment
# lengths and bind rotations, including the thumb's metacarpal twist.
grasp={
    'Index': [(-.07,.55,.83),(-.06,-.36,.93),(.07,-.975,.22)],
    'Middle': [(-.03,.52,.85),(-.06,-.37,.93),(.02,-.99,.145)],
    'Ring': [(.02,.47,.88),(-.04,-.30,.954),(-.08,-.94,.34)],
    'Pinky': [(.02,.43,.90),(-.06,-.34,.94),(-.13,-.87,.47)],
    'Thumb': [(-.53,.5,.685),(.05,.51,.85),(.97,.20,.10)]
}
pinch={
    'Index':[(-.085,.91,.41),(-.1,.39,.91),(-.07,-.74,.67)],
    'Middle':[(.05,.57,.82),(.06,-.40,.92),(.02,-.98,.22)],
    'Ring':[(.1,.43,.90),(.03,-.52,.85),(-.02,-.99,-.15)],
    'Pinky':[(.12,.43,.89),(.01,-.61,.79),(-.07,-.95,-.29)],
    'Thumb':[(-.56,.64,.53),(.10,.81,.57),(.21,.97,.08)]
}
def hand_keys(side,frame,opening):
    for d,digit in enumerate(('Index','Middle','Ring','Pinky','Thumb')):
        parent=Quaternion()
        previous=Quaternion()
        for k in range(3):
            p=rig.pose.bones['mixamorig8:'+side+'Hand'+digit+str(k+1)]
            rest=basis[p.name]
            sign=-1 if side=='Right' else 1
            x,y,z=grasp[digit][k]
            target=Vector((x*sign,y,z)).normalized()
            if side=='Right':
                x,y,z=pinch[digit][k]
                caught=Vector((-x,y,z)).normalized()
                spread=Vector(((d-1.4)*.11,1,.105+.12*k)) if d!=4 else Vector((.72,.67,.24))
                if frame<=19 or frame>=45:
                    target=target.slerp(spread.normalized(),opening[d])
                else:
                    amount={22:.25,24:0,27:0,31:0,33:.04,36:.64,40:1}[frame]
                    target=caught.slerp(spread.normalized(),amount)
            original=previous @ rest
            absolute=(original @ Vector((0,1,0))).rotation_difference(target) @ original
            p.rotation_quaternion=initial[p.name] @ rest.inverted() @ parent.inverted() @ absolute
            p.keyframe_insert('rotation_quaternion',frame=frame,group=p.name)
            parent=absolute
            previous=original

for f,pitch,roll,*opening in keys:
    p=rig.pose.bones['mixamorig8:RightHand']
    p.rotation_quaternion=initial[p.name] @ Quaternion((1,0,0),math.radians(pitch)) @ Quaternion((0,1,0),math.radians(roll))
    p.keyframe_insert('rotation_quaternion',frame=f,group=p.name)
    hand_keys('Right',f,opening)
    if f in (1,61): hand_keys('Left',f,opening)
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
bpy.ops.export_scene.fbx(filepath=str(folder/'SignatureHand.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False,add_leaf_bones=False,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP')
print(act.name,len(act.fcurves),len(act.fcurves[0].keyframe_points),sc.render.fps)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Clasp.blend'))
