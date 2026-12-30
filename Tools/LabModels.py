"""Run with Blender 3.6 in background from the project root. All sizes in metres."""
from pathlib import Path
from math import pi, sin, cos, radians
import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
folder = root / 'Assets' / 'Lab' / 'Models'
folder.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def material(name, rgb, metal=0, rough=.35, glow=0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes.get('Principled BSDF')
    m.diffuse_color = (*rgb, 1)
    for key, val in [('Base Color', m.diffuse_color), ('Metallic', metal), ('Roughness', rough),
                     ('Emission', m.diffuse_color), ('Emission Strength', glow)]:
        p.inputs[key].default_value = val
    return m

ceramic = material('Porcelain', (.75,.78,.75), .23, .26)
steel = material('Nickel', (.36,.42,.48), .87, .24)
dark = material('Carbide', (.044,.063,.084), .77, .29)
rubber = material('Seal', (.011,.019,.027), .04, .59)
cyan = material('TransferBlue', (.006,.57,1), .16,.18, 3)
ember = material('IgnitionAmber', (1,.095,.006), .25,.27, 3)
violet = material('LinkViolet', (.47,.092,1), .22,.25, 3)
brass = material('Copper', (.69,.25,.085), .78, .3)
parts = []

def finish(m, bevel, angle=0):
    o = bpy.context.object
    o.data.materials.append(m)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if bevel:
        o.data.use_auto_smooth = True
        b = o.modifiers.new('Machined edge', 'BEVEL')
        b.width, b.segments, b.harden_normals = bevel, 2, True
        b.limit_method = 'ANGLE'
        o.modifiers.new('Faces', 'WEIGHTED_NORMAL')
        bpy.ops.object.convert(target='MESH')
    o.rotation_euler.y = radians(angle)
    parts.append(o)
    return o

def block(x,y,z,w,d,h,m=ceramic,b=.002,a=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    bpy.context.object.dimensions = w,d,h
    return finish(m,b,a)

def disk(x,y,z,r,d,m,axis=1,n=20):
    rot = [(0,pi/2,0),(pi/2,0,0),(0,0,0)][axis]
    bpy.ops.mesh.primitive_cylinder_add(vertices=n, radius=r, depth=d, location=(x,y,z), rotation=rot)
    return finish(m,min(.0015,d*.18,r*.2))

def profile(points, thickness, m, bevel=.001, y=0):
    mesh = bpy.data.meshes.new('Panel')
    verts = [(x*.001,y+s*thickness/2,z*.001) for s in [-1,1] for x,z in points]
    n = len(points)
    faces = [tuple(range(n)),tuple(reversed(range(n,2*n)))]
    faces.extend((i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n))
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    obj = bpy.data.objects.new('Cut',mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    return finish(m,bevel)

def export(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = o.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,
        object_types={'MESH'}, axis_forward='-Z',axis_up='Y',bake_space_transform=True,
        use_mesh_modifiers=True, bake_anim=False, add_leaf_bones=False)
    print(name, len(o.data.vertices), 'vertices', tuple(o.dimensions))
    parts.clear()
    return o

def grip(accent):
    block(0,0,-.074,.034,.026,.158,dark,.005)
    for s in [-1,1]:
        block(.001,s*.013,-.078,.026,.006,.111,rubber,.002)
        for i in range(9):
            block(0,s*.016,-.121+i*.011,.024,.002,.003,dark,.0007,-18)
        block(-.012,s*.016,-.07,.002,.002,.064,accent,.00045)
        for z in [-.142,-.013]:
            disk(0,s*.015,z,.004,.004,steel,n=8)
    block(0,0,-.15,.042,.032,.021,ceramic,.004)
    block(0,0,-.141,.039,.031,.003,accent,.0006)
    block(0,0,.003,.066,.038,.021,steel,.005)
    block(0,0,.013,.056,.033,.007,dark)
    for s in [-1,1]:
        disk(0,s*.019,.002,.012,.004,dark)
        disk(0,s*.022,.002,.008,.003,accent)
        disk(0,s*.024,.002,.005,.002,steel,n=6)

import sys
worker = '--worker' in sys.argv
unit_only = worker or '--unit' in sys.argv
if not unit_only:
    grip(cyan)
    profile([(-22,15),(22,15),(23,139),(-14,230),(-22,216)],.013,steel,.002)
    profile([(-21,16),(17,16),(17,134),(-14,215),(-21,208)],.017,dark)
    profile([(-24,18),(-4,18),(-4,144),(-19,190),(-24,186)],.023,ceramic,.002)
    for s in [-1,1]:
        profile([(0,26),(9,37),(9,129),(0,158)],.002,cyan,.0004,s*.009)
        for z in [.038,.051,.064]: block(-.014,s*.012,z,.011,.002,.004,dark,.0006,23)
        disk(-.014,s*.012,.105,.003,.002,steel,n=6)
    transfer = export('Transfer')

    grip(ember)
    profile([(-26,15),(21,15),(29,130),(6,205),(-19,157),(-26,137)],.019,dark,.003)
    profile([(17,24),(30,27),(34,125),(6,205),(21,128)],.012,steel,.002)
    profile([(-30,16),(-12,16),(-11,116),(-27,140)],.029,ceramic,.002)
    for s in [-1,1]:
        profile([(-6,24),(9,30),(16,115),(6,183),(-5,125)],.004,ember,.001,s*.010)
        for i in range(6):
            block(.005,s*.014,.037+i*.014,.029,.006,.006,brass,.001,-18)
        for z in [.029,.089]: disk(-.02,s*.015,z,.003,.002,dark,n=6)
        block(-.022,s*.015,.058,.005,.002,.025,ember,.0005)
    ignition = export('Ignition')

    # Open central magnetic bearing, three independent latching jaws.
    for r,t,m in [(.071,.012,dark),(.057,.004,violet),(.08,.003,steel),(.032,.006,steel),(.021,.003,violet)]:
        bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=48,
            minor_segments=8,rotation=(pi/2,0,0))
        finish(m,0)
    for i in range(3):
        a = i*2*pi/3
        def radial(x,z): return x*cos(a)+z*sin(a),z*cos(a)-x*sin(a)
        for dx,r,w,d,h,m in [(0,.057,.022,.025,.06,dark),(0,.088,.049,.032,.057,ceramic),
                              (0,.113,.036,.035,.016,steel),(0,.105,.044,.036,.004,violet)]:
            x,z=radial(dx,r)
            block(x,0,z,w,d,h,m,.003,i*120)
        x,z=radial(0,.081)
        for s in [-1,1]:
            disk(x,s*.017,z,.012,.005,dark,n=12)
            disk(x,s*.02,z,.007,.002,violet,n=6)
    link = export('Psylink')


# The same source builds the studio portrait and the in-game FBX.
exec(compile((root/'Tools/CalibrationSuit.py').read_bytes(),'CalibrationSuit.py','exec'))
if unit_only:
    if '--studio' in sys.argv:
        exec(compile((root/'Tools/UnitPortrait.py').read_bytes(),'UnitPortrait.py','exec'))
        portrait()
    sys.exit(0)

# Studio proof, using the same geometry as the exported files.
robot.location=(-.69,0,-.81)
robot.rotation_euler.z=radians(14)
for i,obj in enumerate([transfer,ignition,link]):
    obj.location=(.025+i*.45,0,.055)
    obj.scale=(2.23,)*3
    obj.rotation_euler=(0,radians(16),radians(-19))
block(0,.36,0,6,.06,4,dark,.01)
block(0,0,-.85,6,5,.06,dark,.01)
def aim(o,at): o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size,color in [((-2,-3,3),290,3,(.83,.92,1)),((2,-1,1),110,1.7,(1,.85,.68)),((0,.15,2),200,1,(.53,.8,1))]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    l=bpy.context.object
    l.data.energy,l.data.size,l.data.color=power,size,color
    aim(l,(0,0,0))
bpy.ops.object.camera_add(location=(.15,-5,.29))
scene.camera=bpy.context.object
aim(scene.camera,(.076,0,.105))
scene.camera.data.type='ORTHO'
scene.camera.data.ortho_scale=2.68
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.26,.3,.36)
scene.render.engine='CYCLES'
scene.cycles.samples=8
scene.cycles.use_denoising=True
scene.render.resolution_x,scene.render.resolution_y=1440,1080
scene.render.filepath=str(root/'Logs'/'LabModels.png')
bpy.ops.render.render(write_still=True)
