"""Blender 3.6, scratch scene. Dimensions below are in the Unity wrist frame in mm.
The UVs encode the metal or lens ID and the cross section for ChargeGlass.shader.
"""
from pathlib import Path
from math import sin, cos, pi, radians
import bpy, bmesh

root = Path(__file__).resolve().parents[1]
names = ('Capacitors','LinkMeter','ThermalPlate','IgniterTip')
for name in names:
    old = bpy.data.objects.get(name)
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
hardware = []
vertices, faces, labels = [], [], []

def sweep(fn, profile, segments, start=0, end=2*pi):
    """Sweep a closed cross-section along the cuff, a lens or a finger."""
    loop = end-start >= 2*pi-.0001
    rows = segments if loop else segments+1
    base, stride = len(vertices), len(profile)
    for i in range(rows):
        a = start+(end-start)*i/segments
        for radius, y, *_ in profile:
            x, y, z = fn(radius,y,a)
            vertices.append((-.001*x,-.001*z,.001*y))
    for i in range(segments):
        a, b = base+i*stride, base+(i+1)%rows*stride
        for j, (_,_,kind,u) in enumerate(profile):
            k = (j+1)%stride
            faces.append((a+j,b+j,b+k,a+k))
            v = profile[k][3]
            labels.append([(kind,u),(kind,u),(kind,v),(kind,v)])
    if not loop:
        for i in (0,segments):
            faces.append(tuple(base+i*stride+k for k in range(stride)))
            labels.append([(0,0)]*stride)

def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    uv = mesh.uv_layers.new(name='Cut')
    for p, coords in zip(mesh.polygons,labels):
        for k, st in zip(p.loop_indices,coords):
            uv.data[k].uv = st
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    hardware.append(obj)
    print(name,len(vertices),'verts',len(faces),'faces')
    vertices.clear()
    faces.clear()
    labels.clear()

def band(r,y,a):
    return r*cos(a),y,r*sin(a)

# Interchangeable inserts in the forearm's 27 mm receiver. The remaining
# wrist bearing and the illuminated shoulder are part of the skinned arm.
def cuff():
    sweep(band,[(41,-13,0,0),(45,-13,-2,0),(46.6,-11.4,0,0),
                (46.6,11.4,-2,0),(45,13,0,0),(41,13,0,0)],48)
    for s in (-1,1):
        y = 10.6*s
        sweep(band,[(46,y-.55,0,0),(46.9,y-.55,-1,0),(46.9,y+.55,0,0),(46,y+.55,0,0)],48)

cuff()
for i in range(3):
    angle = radians((i-1)*38)
    def lamp(r,h,a):
        # Orient the three sockets around the thumb side of the right wrist.
        x, z = -45.5*cos(angle),45.5*sin(angle)
        return (x-h*cos(angle)+r*cos(a)*sin(angle),
                r*sin(a),z+h*sin(angle)+r*cos(a)*cos(angle))
    sweep(lamp,[(.01,-3,0,0),(11.55,-3,-2,0),(11.55,2.65,-1,0),(10.6,3.9,0,0),
                (9.7,3.9,-2,0),(9.1,3.4,-1,0),(8.45,4.25,0,0),
                (7.6,4.25,0,0),(7.6,3,0,0),(.01,3,0,0)],16)
    sweep(lamp,[(.01,2,0,0),(7.42,2,i+1,1),(7.42,4.7,i+1,.99),
                (6.5,6.8,i+1,.88),(4.3,8,i+1,.58),(2,8.6,i+1,.27),
                (.01,8.7,0,0)],20)
# Ribbed service plates on the back of the powered wrist.
for j in range(-3,4):
    a = j*pi/6
    sweep(band,[(46,-9,0,0),(47,-9,-1,0),(48.3,-7,-2,0),(48.3,7,-1,0),
                (47,9,0,0),(46,9,0,0)],5,a-.225,a+.225)
    for y in (-3,0,3):
        sweep(band,[(48,y-.6,0,0),(48.6,y-.6,0,0),(48.6,y+.6,0,0),(48,y+.6,0,0)],4,a-.13,a+.13)
finish(names[0])

cuff()
# A single closed lens per charge, with a gunmetal shoulder between lenses.
for i in range(3):
    y = (i-1)*6.45
    sweep(band,[(45,y-3.05,0,0),(46.7,y-3.05,-2,0),(47.4,y-2.28,4+i,0),
                (47.65,y-1.49,4+i,.16),(47.65,y+1.49,4+i,.84),
                (47.4,y+2.28,-2,1),(46.7,y+3.05,0,0),(45,y+3.05,0,0)],64)
finish(names[1])

def finger(r,y,a):
    return 1.116*r*cos(a),y,1.116*r*sin(a)
# Hot sections are separate from the gasket at each joint.
sweep(finger,[(9.7,-10,0,0),(11.73,-10,-2,0),(12.48,-8.95,7,0),
    (12.6,-7.6,7,.12),(12.6,7.6,7,.88),(12.48,8.95,-2,1),
    (11.73,10,0,0),(9.7,10,0,0)],8,pi/8,2*pi+pi/8)
# Graphite joint breaks, twin copper sealing rings and four ceramic rails.
# IDs -3 and -4 are passive parts. They never count as another charge.
for side in (-1,1):
    y=side*8.15
    sweep(finger,[(12.1,y-1.38,0,0),(12.88,y-1.38,-3,0),
        (13.3,y-.82,-3,0),(13.3,y+.82,-2,0),(12.75,y+1.38,0,0),
        (12.1,y+1.38,0,0)],12)
for k in range(4):
    a=k*pi*.5+pi/4
    sweep(finger,[(11.8,-7.35,0,0),(13.36,-7.35,-4,0),(13.36,7.35,-2,0),
        (11.8,7.35,0,0)],2,a-.114,a+.114)
finish(names[2])

# Concentric focusing aperture on the distal phalanx, recessed under the rim.
sweep(band,[(7.5,8,0,0),(13.7,8,-2,0),(13.7,11.2,-4,0),
    (11.6,13.7,-3,0),(8.6,13.7,-2,0),(7.5,12.2,0,0)],12)
sweep(band,[(.02,10,0,0),(8.1,10,7,0),(8.1,12.25,7,.06),
    (5.8,12.85,7,.25),(.02,12.85,0,.5)],16)
finish(names[3])

bpy.ops.object.select_all(action='DESELECT')
for obj in hardware:
    obj.select_set(True)
bpy.context.view_layer.objects.active=hardware[0]
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Lab/Resources/ChargeHardware.fbx'),
    use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    bake_space_transform=True,bake_anim=False,add_leaf_bones=False)
