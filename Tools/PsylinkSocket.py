"""Blender 3.6. Export the sealed left palm and two folding hatches in metres.
Run on an isolated scratch scene. Blender -Y is out of the palm, Z points to fingers.
"""
from pathlib import Path
import bpy
from math import sin, cos, pi
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
parts, assembly = [], []
metal, dark, shell = (bpy.data.materials.new(n) for n in ('Nickel','Carbide','Porcelain'))

def piece(mat, bevel):
    o = bpy.context.object
    o.data.materials.append(mat)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    b = o.modifiers.new('Machining', 'BEVEL')
    b.width, b.segments = bevel*.001, 2
    bpy.ops.object.convert(target='MESH')
    parts.append(o)

def disc(r, depth, height, mat, x=0, y=0, sides=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=r*.001, depth=depth*.001,
        location=(x*.001,-height*.001,y*.001), rotation=(pi/2,0,0))
    piece(mat, min(.42,depth*.22))

def plate(points, z, thickness, mat, bevel=.45):
    verts = [(x*.001,-.001*h,y*.001) for h in (z,z-thickness) for x,y in points]
    n = len(points)
    faces = [tuple(range(n)),tuple(reversed(range(n,2*n)))]
    faces += [(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)]
    mesh = bpy.data.meshes.new('Panel')
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    o = bpy.data.objects.new('Plate',mesh)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    piece(mat,bevel)

def join(name, pivot=0):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.object
    o.name = o.data.name = name
    bpy.context.scene.cursor.location = (0,-.007 if pivot else 0,pivot*.001)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    assembly.append(o)
    parts.clear()

plate([(-29,-17),(-18,-29),(18,-29),(29,-17),(29,17),(18,29),(-18,29),(-29,17)],3,13,dark,1.5)
disc(25.5,2,3.5,metal)
disc(24,2,4,dark)
disc(11,1,5,metal)
disc(9,1,5.5,dark)
for sign in (-1,1):
    for y in (-12,12):
        disc(1.65,1.8,4,metal,sign*26,y,8)
        disc(.76,.6,5,dark,sign*26,y,6)
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=.003,depth=.034,
        location=(0,-.006,sign*.026),rotation=(0,pi/2,0))
    piece(metal,.4)
join('Cradle')

for sign, name in ((1,'Distal'),(-1,'Proximal')):
    def cut(points,h,d,m,b=.45):
        plate([(sign*x,sign*y) for x,y in points],h,d,m,b)
    cut([(-24,.35),(24,.35),(24,14),(14,25),(-14,25),(-24,14)],9,3.2,metal,.72)
    cut([(-21,2),(21,2),(21,13),(12,22),(-12,22),(-21,13)],10,1.4,dark)
    cut([(-16,5),(-9,5),(0,12),(9,5),(16,5),(0,18)],10.9,1.2,shell,.25)
    for x in (-14,14):
        disc(1.25,1,10.2,metal,x,12*sign,8)
    join(name,26*sign)

bpy.ops.object.select_all(action='DESELECT')
for o in assembly: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Lab/Resources/PsySocket.fbx'),
    use_selection=True, object_types={'MESH'}, axis_forward='-Z',axis_up='Y',
    bake_space_transform=True, bake_anim=False, add_leaf_bones=False)
print([(o.name,len(o.data.vertices),tuple(round(x,4) for x in o.location)) for o in assembly])
