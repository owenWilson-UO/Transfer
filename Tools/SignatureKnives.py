"""Run via local Blender MCP on Transfer's isolated rig session."""
import bpy, math
from pathlib import Path
base=Path(bpy.data.filepath).parent
assert base.name=='AnimationLab' and (base/'FPS_ARMS.fbx').exists()
proj=base.parents[1]
# Reuse the same dimensioned handle and chamfer helpers as the other lab tools.
lib=(proj/'Tools/LabModels.py').read_text()
exec(lib[lib.index("from math import"):lib.index("root = Path")])
scene=bpy.data.scenes.new('Signature knives')
bpy.context.window.scene=scene
folder=proj/'Assets/Lab/Models'
exec(lib[lib.index("def material"):lib.index("import sys")])
def steelcut(points,depth,m,b=.00055,y=0):
    profile(points,depth,m,b,y)
# Build a closed grind from transverse sections in millimetres.
# Two honed facets meet on a fine edge. The flat narrows into a single point.
for name in ('ArcKnife','EmberKnife'):
    for libdata in (bpy.data.objects,bpy.data.meshes):
        if libdata.get(name): libdata[name].name=name+' previous'
def grind(rows,point,face,bevel,lip,spine):
    vertices=[]
    faces=[]
    slots=[]
    for j,(z,l,r,h,a,b) in enumerate(rows):
        # Outline the edge, secondary bevel, central flat and swedge.
        vertices.extend([(x*.001,y*.001,z*.001) for x,y in [
            (l,0),(l+(a-l)*.23,h*.26),(a,h),(b,h),(r,0),
            (b,-h),(a,-h),(l+(a-l)*.23,-h*.26)]])
        if j:
            for k in range(8):
                u=(j-1)*8+k
                v=(j-1)*8+(k+1)%8
                faces.append((u,u+8,v+8,v))
                slots.append((2,1,0,3,3,0,1,2)[k])
    faces.append(tuple(range(8)))
    slots.append(0)
    n=len(vertices)
    vertices.append((point[0]*.001,0,point[1]*.001))
    for k in range(8):
        faces.append((n-8+k,n,n-8+(k+1)%8))
        slots.append((2,1,1,3,3,1,1,2)[k])
    mesh=bpy.data.meshes.new('Hollow grind')
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    for m in (face,bevel,lip,spine):mesh.materials.append(m)
    for f,slot in zip(mesh.polygons,slots):f.material_index=slot
    ob=bpy.data.objects.new('Ground steel',mesh)
    bpy.context.collection.objects.link(ob)
    parts.append(ob)

# Scale only the ground steel and inlays, from the guard out.
# Each cutting portion exceeds the full grip including its pommel.
def proportion(first,stretch):
    from mathutils import Matrix
    transform=Matrix.Translation((0,0,.013)) @ Matrix.Diagonal((1.32,1,stretch,1)) @ Matrix.Translation((0,0,-.013))
    for ob in parts[first:]:
        ob.data.transform(ob.matrix_world.inverted() @ transform @ ob.matrix_world)
        ob.data.update()

grip(cyan)
first=len(parts)
grind([(13,-17,17,4.6,-7,10),(86,-16,16,4.6,-7,10),
       (115,-14,13,3.7,-6,8),(144,-9,7,2.3,-3,4)],
      (0,174),dark,steel,ceramic,steel)
for s in (-1,1):
    steelcut([(-4,21),(2,28),(2,87),(-4,95)],.0011,cyan,.00018,s*.0046)
    steelcut([(4,21),(9,21),(9,75),(4,87)],.0012,ceramic,.0003,s*.0047)
    for z in (.033,.043,.053):
        block(.006,s*.0055,z,.005,.0009,.002,dark,.00025,20)
proportion(first,1.28)
blue=export('ArcKnife')
blue.location.x=.094
# Recess each hot insert into a metal-lined window.
core=material('Kiln',(.98,.20,.008),.18,.3,2)
body=material('Forged',(.038,.047,.067),.81,.29)
edge=material('Honed',(.135,.155,.195),.68,.25)
block(0,0,-.074,.034,.026,.158,body,.005)
for s in [-1,1]:
    block(.001,s*.013,-.078,.026,.006,.111,rubber,.002)
    for i in range(9):block(0,s*.016,-.121+i*.011,.024,.002,.003,dark,.0007,-18)
    disk(0,s*.017,-.133,.004,.004,edge,n=8)
block(0,0,-.144,.042,.035,.021,body,.004)
block(0,0,-.155,.035,.031,.009,core,.0018)
block(0,0,-.141,.042,.036,.003,edge,.0006)
# Angular pommel and stepped guard.
steelcut([(-30,-6),(-27,7),(-18,13),(18,13),(28,6),(25,-7),(14,-10),(-23,-10)],.036,body,.003)
for s in [-1,1]:
    disk(0,s*.021,.001,.016,.004,edge,n=12)
    disk(0,s*.024,.001,.012,.004,core)
    disk(0,s*.026,.001,.007,.003,body,n=12)
    disk(0,s*.028,.001,.003,.001,dark,n=6)
first=len(parts)
# A steeper drop point above four individually framed vents.
grind([(12,-17,17,4.5,-10,9),(91,-16,16,4.5,-10,9),
       (110,-15,12,4,-9,7),(132,-12,4,2.65,-8,1)],
      (-7,158),body,steel,core,edge)
for s in (-1,1):
    for j in range(4):
        a=21+19*j
        steelcut([(-8,a+7),(7,a),(7,a+12),(-8,a+19)],.0009,core,.00025,s*.0045)
        steelcut([(-9,a+19),(8,a+11),(8,a+18),(-9,a+26)],.0024,body,.00045,s*.005)
    steelcut([(-10,18),(-8,18),(-8,98),(-10,101)],.0024,body,.00035,s*.005)
    steelcut([(7,18),(9,18),(9,93),(7,96)],.0024,body,.00035,s*.005)
proportion(first,1.38)
orange=export('EmberKnife')
orange.location.x=-.094
# Display copies in the workbench without modifying the exported transforms.
for ob in (orange,blue):
    for mat in ob.data.materials:
        node=mat.node_tree.nodes.get("Principled BSDF")
        mat.diffuse_color=node.inputs["Base Color"].default_value
    ob.rotation_euler.x=-math.pi/2
bpy.ops.object.select_all(action='SELECT')
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.overlay.show_overlays=False
        a.spaces.active.shading.color_type='MATERIAL'
        with bpy.context.temp_override(area=a,region=next(r for r in a.regions if r.type=='WINDOW')):
            bpy.ops.view3d.view_axis(type='TOP')
            bpy.ops.view3d.view_selected(use_all_regions=False)
bpy.ops.wm.save_as_mainfile(filepath=str(base/'LongEdge.blend'))

