"""Unit 07 and W-03. Run LabModels.py with -- --worker for the maintenance variant.
+Z is up and -Y is forward."""
from math import copysign, exp, atan2, sqrt

fabric = material('Coverall',(.91,.134,.012),0,.77)
binding = material('Piping',(.41,.042,.006),0,.72)
tape = material('Retroreflective',(.82,.81,.68),.21,.46)
yellow = material('Calibration',(.99,.62,.015),.02,.38)
lens = material('Optic',(.003,.011,.016),.36,.135)
if worker:
    fabric = material('Maintenance',(.03,.17,.23),0,.77)
    binding = dark
    safety = material('Hardhat',(1,.62,.01),.05,.4)
# Woven highlights in the close-up. Unity uses the garment's tiled UVs.
nodes=fabric.node_tree.nodes
links=fabric.node_tree.links
noise=nodes.new('ShaderNodeTexNoise')
noise.inputs['Scale'].default_value=390
bump=nodes.new('ShaderNodeBump')
bump.inputs['Strength'].default_value=.32
bump.inputs['Distance'].default_value=.001
links.new(noise.outputs['Fac'],bump.inputs['Height'])
links.new(bump.outputs['Normal'],nodes.get('Principled BSDF').inputs['Normal'])

def surface(label,v,f,m,coords=None,smooth=True):
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata(v,[],f)
    mesh.update()
    if coords:
        uv=mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            uv.data[loop.index].uv=coords[loop.vertex_index]
    for face in mesh.polygons: face.use_smooth=smooth
    obj=bpy.data.objects.new(label,mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(m)
    parts.append(obj)
    return obj

def spow(x,n):return copysign(abs(x)**n,x)

# Sections give height, half width, depth and fore/aft offset. Diagonal
# tension creases bunch near the elastic ends and soften over the flat panels.
def shell(x,sections,m=fabric,n=36,e=.82,fold=0,phase=0,sub=1):
    v=[];f=[];uv=[]
    lo,hi=sections[0][0],sections[-1][0]
    rings=[]
    for a,b in zip(sections,sections[1:]):
        for k in range(sub):rings.append([i+(j-i)*k/sub for i,j in zip(a,b)])
    rings.append(sections[-1])
    for j,row in enumerate(rings):
        z,w,d=row[:3]
        offset=row[3] if len(row)>3 else 0
        t=(z-lo)/(hi-lo)
        for i in range(n+1):
            a=2*pi*i/n
            u=a+phase+x
            cr=(.5+.5*cos(2*pi*t))**2
            pleat=sin((z-lo)*106+3.6*sin(u*2)+1.7*sin(u*3+t*6))
            valley=exp(-14*(pleat-.66)**2)
            r=1+fold*sin(pi*t)**.45*(.042*sin(u*7+2*t)+.031*cos(a*11-3*t)+
                (.033+.115*cr)*(pleat-.82*valley)+.031*sin(4*u+36*t))
            if m==fabric and abs(x)>.05:
                # Keep loose fabric inside the sewn hems.
                cuffs=[(.578,.055,.078),(.258,.031,.069),(.221,.024,.069)] if z<.97 and abs(x)<.2 else [(.887,.034,.059),(1.18,.037,.074),(1.317,.04,.071)]
                for center,h,limit in cuffs:
                    blend=max(0,min(1,(h-abs(z-center))*130))
                    r=min(r, r*(1-blend)+blend*limit/w)
            v.append((x+w*spow(sin(a),e)*r,offset-d*spow(cos(a),e)*r,z))
            uv.append((i/n*(6 if n>=44 else 3),z*5))
            b=len(v)-1
            if i and j:f.append((b-n-2,b-n-1,b,b-1))
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n-1,len(v)-1))])
    return surface('Panel',v,f,m,uv)

def band(x,z,w,d,h,m,offset=0,e=.83):
    return shell(x,[(z-h/2,w*.973,d*.973,offset),(z-h*.4,w,d,offset),
        (z+h*.4,w,d,offset),(z+h/2,w*.973,d*.973,offset)],m,32,e)

def cord(points,r,m):
    curve=bpy.data.curves.new('Welt','CURVE')
    curve.dimensions='3D';curve.bevel_depth=r;curve.bevel_resolution=1;curve.resolution_u=3
    spline=curve.splines.new('POLY');spline.points.add(len(points)-1)
    for pt,xyz in zip(spline.points,points):pt.co=(*xyz,1)
    o=bpy.data.objects.new('Welt',curve)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH')
    finish(m,0)

def datum(x,y,z,r,side=0):
    if worker:
        if side:
            disk(x,y,z,r,.006,dark,0,32)
            disk(x+side*.004,y,z,r*.71,.006,safety,0,24)
            disk(x+side*.008,y,z,r*.42,.005,rubber,0,6)
        else:
            block(x,y,z,.123,.008,.046,dark,.003)
            stencil("W-03",x,y-.005,z,.032,safety)
        return
    # Quartered tracking target on the crash-test chassis.
    disk(x,y,z,r*1.1,.003,rubber,0 if side else 1,32)
    for k in [0,2]:
        v=[]
        for i in range(12):
            a=pi*.5*(k+i/11)
            u,w=(r*cos(a),r*sin(a)) if i else (0,0)
            v.append((x+.002*side,y+u,z+w) if side else (x+u,y-.002,z+w))
        v.insert(1,(x+.002*side,y+(-1)**(k//2)*r,z) if side else (x+(-1)**(k//2)*r,y-.002,z))
        surface('Datum',v,[tuple(range(len(v))) if side>=0 else tuple(reversed(range(len(v))))],yellow,None,False)

def stencil(text,x,y,z,size,m):
    bpy.ops.object.text_add(location=(x,y,z),rotation=(pi/2,0,0))
    t=bpy.context.object.data
    t.body=text
    t.size=size
    t.align_x='CENTER'
    t.align_y='CENTER'
    t.space_character=1.13
    t.resolution_u=3
    t.extrude=.00025
    bpy.ops.object.convert(target='MESH')
    finish(m,0)

def rivet(x,y,z,side=0):
    disk(x,y,z,.005,.003,steel,0 if side else 1,10)
    disk(x+side*.0016,y if side else y-.0016,z,.0026,.0008,rubber,0 if side else 1,6)

def hard_hat():
    # The flared brim extends forward over the visor. Keep the complete
    # assembly above the neck so WorkerRig binds it to the head.
    band(0,1.75,.119,.133,.02,rubber)
    shell(0,[(1.747,.141,.17,-.024),(1.749,.149,.182,-.03),
             (1.757,.149,.182,-.03),(1.762,.145,.179,-.03),
             (1.766,.129,.148,0),(1.799,.128,.145,0),
             (1.831,.119,.134,0),(1.86,.1,.113,0),
             (1.88,.066,.079,0),(1.885,.035,.056,0),
             (1.886,.005,.009,0)],safety,64,.86)
    # Molded longitudinal ribs and a wraparound reflective band.
    for i in [-1,0,1]:
        x=i*.055
        drop=abs(i)*.009
        pts=[(x,y,z-drop) for y,z in [(-.121,1.835),(-.104,1.86),
            (-.072,1.881),(-.041,1.886),(.044,1.886),(.072,1.881),
            (.104,1.86),(.122,1.83)]]
        cord(pts,.009 if i else .014,safety)
    band(0,1.791,.13,.147,.018,tape)
    for s in [-1,1]:
        block(s*.13,.018,1.78,.016,.051,.033,dark,.004)
        rivet(s*.139,.018,1.78,s)
    block(0,-.147,1.801,.094,.034,.059,rubber,.009)
    block(0,-.166,1.801,.077,.009,.043,steel,.004)
    block(0,-.172,1.801,.067,.006,.032,lens,.002)
    for i in [-1,0,1]:
        block(.02*i,-.176,1.801,.016,.004,.021,material_lamp,.001)

if worker:
    material_lamp=material("Light",(1,.95,.8),0,.3,2)
    hard_hat()

# Floating porcelain cranium, two-piece jaw, laminated viewing window.
shell(0,[(1.594,.045,.066,-.027),(1.607,.062,.079,-.023),(1.648,.085,.096,-.014),
    (1.686,.101,.109,-.006),(1.757,.103,.117,0),(1.795,.092,.105,.004),
    (1.82,.065,.078,.005),(1.83,.033,.039,.005),(1.832,.007,.013,.005)],rubber,56,.83)
shell(0,[(1.731,.104,.119,-.003),(1.747,.108,.12,-.003),(1.764,.107,.12,-.001),(1.781,.103,.117,0),(1.796,.096,.111,.001),
    (1.808,.088,.102,.002),(1.819,.077,.09,.003),(1.828,.063,.074,.004),(1.835,.048,.057,.005),
    (1.841,.019,.024,.004),(1.842,.004,.005,.004)],ceramic,56,.84)
shell(0,[(1.674,.095,.112,-.007),(1.686,.103,.12,-.005),(1.721,.106,.119,-.005),
    (1.729,.105,.116,-.004)],lens,56,.71)
shell(0,[(1.598,.046,.069,-.032),(1.605,.058,.078,-.029),(1.642,.083,.098,-.02),
    (1.657,.091,.105,-.014),(1.67,.095,.107,-.009)],ceramic,48,.68)
# Curved sensor band, split by a black camera iris.
for s in [-1,1]:
    pts=[(s*(.018+.004*k),-.1265+.014*(k/14)**2,1.703+.002*(k/14)**2) for k in range(15)]
    cord(pts,.0032,cyan)
    for k in range(3):
        block(s*(.036+.008*k),-.114+k*.001,1.641,.003,.005,.016, dark,.0009,s*14)
    for r,d,m,x in [(.055,.019,dark,.098),(.046,.018,steel,.105),(.041,.012,ceramic,.113)]:
        disk(s*x,0,1.707,r,d,m,0,32)
    datum(s*.120,0,1.707,.033,s)
    rivet(s*.098,-.066,1.755,s)
    rivet(s*.067,-.099,1.647)
    cord([(s*.097,-.051,1.748),(s*.094,-.051,1.78),(s*.087,-.05,1.797),
          (s*.067,-.049,1.82),(s*.044,-.046,1.832),(s*.02,-.044,1.838),
          (0,-.043,1.84)],.0011,dark)
    block(s*.084,.055,1.68,.026,.042,.055,steel,.009)
disk(0,-.125,1.703,.017,.007,steel,n=36)
disk(0,-.129,1.703,.014,.005,cyan,n=32)
disk(0,-.132,1.703,.010,.004,lens,n=32)
disk(.003,-.134,1.707,.003,.002,tape,n=10)
for i in range(4):block(0,-.1195,1.634+i*.006,.031+i*.003,.005,.0028,rubber,.0007)
for k in range(5):disk(0,0,1.536+k*.014,.062+(.005 if k%2 else 0),.015,steel if k%2 else rubber,2,32)
# Torso and pelvis. The lower overlap hides the moving waist seam.
shell(0,[(.856,.125,.08),(.887,.168,.108),(.951,.188,.124),(1.012,.182,.117),
    (1.052,.171,.112),(1.108,.153,.1),(1.158,.154,.111),(1.214,.169,.128)],
    fabric,48,.78,.74,1,6)
shell(0,[(1.07,.164,.113),(1.112,.165,.115),(1.16,.159,.111),(1.219,.17,.124),
    (1.309,.196,.139),(1.39,.216,.145),(1.45,.217,.132),(1.478,.192,.115),
    (1.505,.142,.095),(1.522,.076,.072)],fabric,56,.81,.54,.2,5)
band(0,1.508,.119,.112,.052,binding)
band(0,1.531,.111,.101,.019,fabric)
band(0,1.542,.094,.087,.01,rubber)
band(0,1.034,.187,.125,.067,rubber)
band(0,1.034,.191,.127,.041,dark)
block(0,-.128,1.034,.093,.018,.057,steel,.008)
block(0,-.14,1.034,.068,.009,.036,rubber,.004)
block(0,-.147,1.034,.041,.003,.009,brass,.001)
zipper=[(0,-y,z) for z,y in [(1.065,.121),(1.128,.122),(1.16,.118),(1.219,.132),(1.31,.148),(1.39,.15),(1.45,.14),(1.488,.115),(1.521,.107)]]
cord(zipper,.006,binding)
cord([(x,y-.004,z) for x,y,z in zipper],.0033,dark)
block(0,-.135,1.465,.013,.012,.043,steel,.003)
for s in [-1,1]:
    x=s*.101
    block(x,-.124,1.307,.111,.044,.109,binding,.009)
    block(x,-.144,1.307,.103,.013,.099,fabric,.006)
    block(x,-.15,1.35,.11,.011,.032,binding,.004)
    rivet(x,-.157,1.346)
    cord([(s*.04,-.11,1.489),(s*.093,-.126,1.461),(s*.164,-.113,1.435),(s*.219,-.061,1.425)],.005,tape)
    block(s*.147,-.094,1.038,.039,.058,.089,binding,.005)
    block(s*.147,-.124,1.036,.025,.006,.048,steel,.003)
block(.104,-.136,1.403,.105,.022,.041,rubber,.004)
for i in range(13):block(.065+i*.006,-.148,1.403,.002+(i%3)*.001,.002,.023 if i%4 else .016,tape,.0001)
datum(-.092,-.156,1.408,.036)
# A zipped service hatch and a spine registration target.
block(0,.132,1.363,.208,.039,.15,binding,.014)
block(0,.15,1.365,.191,.014,.133,fabric,.008)
block(0,.159,1.373,.123,.01,.099,dark,.006)
for k in range(5):
    block(0,.165,1.399-.013*k,.083,.004,.006,rubber,.001)
for s in [-1,1]:
    for k in range(2):disk(s*.051,.165,1.41-k*.075,.005,.004,steel,n=10)
    cord([(s*.058,.089,1.505),(s*.099,.113,1.461),(s*.159,.109,1.436),(s*.21,.06,1.42)],.005,tape)
    for xx in [.052,.15]:
        block(s*xx,-.151,1.299,.0016,.002,.076,binding,.0004)
    block(s*.101,-.151,1.26,.097,.002,.0016,binding,.0004)
    block(s*.101,-.151,1.33,.097,.003,.0035,dark,.001)
    block(s*.101,-.156,1.362,.098,.002,.0012,fabric,.0003)
for j in range(7):
    block(0,.117,1.087+j*.015,.087,.014,.008,binding,.002)
block(-.101,-.154,1.308,.086,.006,.032,rubber,.003)
stencil("SVC" if worker else "TEST",-.101,-.158,1.308,.024,tape)
for s in (-1,1):
    for k in range(9):
        block(s*(.062+k*.0095),-.153,1.269,.005,.001,.0013,tape,0)
    for j in range(3):
        block(s*.152,-.126,1.027+j*.009,.018,.004,.003,rubber,.0005)
    block(s*.073,-.123,1.035,.019,.027,.076,binding,.003)
block(.104,-.152,1.308,.076,.008,.039,dark,.003)
for i in range(3):block(.085+i*.019,-.157,1.308,.011,.003,.018,cyan if i<2 else steel,.0005)

if worker:
    band(0,1.142,.173,.127,.065,safety)
    band(0,1.142,.175,.129,.026,tape)
for s in [-1,1]:
    x=s*.107
    # Gathered trouser legs and service pockets.
    shell(x,[(.542,.074,.076),(.583,.091,.098),(.644,.087,.098),(.747,.097,.112),
        (.834,.103,.119),(.904,.096,.11),(.945,.086,.095)],fabric,36,.87,.87,s,6)
    band(x,.578,.092,.101,.031,binding)
    block(x+s*.073,-.041,.747,.074,.138,.151,binding,.015)
    block(x+s*.092,-.045,.748,.047,.13,.138,fabric,.01)
    block(x+s*.114,-.045,.795,.014,.129,.035,binding,.004)
    block(x+s*.111,-.061,.727,.011,.073,.027,dark,.002)
    for j in range(4):
        block(x+s*.118,-.083+j*.012,.727,.003,.005,.016,tape,.0004)
    rivet(x+s*.123,-.045,.79,s)
    shell(x,[(.179,.063,.071),(.206,.079,.078),(.275,.074,.079),(.372,.081,.094),
        (.429,.077,.088),(.477,.068,.071)],fabric,36,.89,.92,s+.6,7)
    band(x,.258,.083,.087,.033,tape)
    band(x,.221,.082,.086,.024,binding)
    band(x,.188,.074,.08,.037,dark)
    disk(x,0,.496,.078,.136,rubber,0,28)
    disk(x+s*.069,0,.496,.057,.017,steel,0,24)
    disk(x+s*.082,0,.496,.037,.01,dark,0,20)
    block(x,-.079,.491,.138,.072,.146,rubber,.025)
    block(x,-.108,.491,.126,.046,.119,ceramic,.021)
    block(x,-.133,.487,.074,.009,.013,steel,.002)
    rivet(x+.046,-.128,.52)
    rivet(x-.046,-.128,.52)
    for k in range(3):
        block(x,-.126,.462+k*.005,.041,.012,.002,rubber,.0003)
    # Layered heel, toe cap, rubber tread.
    disk(x,0,.149,.058,.122,steel,0,24)
    band(x,.126,.078,.086,.053,rubber)
    block(x,-.043,.046,.152,.275,.081,rubber,.022)
    block(x,-.046,.08,.148,.27,.071,dark,.022)
    block(x,-.121,.086,.15,.122,.062,ceramic,.019)
    block(x,.044,.092,.149,.1,.089,steel,.018)
    for j in range(7):block(x,-.16+j*.037,.011,.138,.029,.022,dark,.004)
    # Sleeved arms, exposed elbow cartridges, half gauntlets.
    x=s*.286
    shell(x,[(1.147,.067,.071),(1.174,.084,.089),(1.206,.079,.089),(1.292,.075,.088),
        (1.376,.083,.099),(1.428,.094,.105),(1.468,.085,.089),(1.496,.054,.065),
        (1.503,.021,.03)],fabric,36,.93,.8,s+.2,5)
    band(x,1.18,.088,.097,.041,binding)
    if worker:
        band(x,1.317,.09,.101,.067,safety)
        band(x,1.317,.092,.103,.027,tape)
    else:
        band(x,1.317,.083,.097,.027,tape)
        band(x,1.341,.084,.099,.012,binding)
    disk(x+s*.081,0,1.41,.055,.036,rubber,0,32)
    datum(x+s*.102,0,1.41,.041,s)
    disk(x,0,1.113,.061,.134,rubber,0,24)
    disk(x+s*.067,0,1.113,.042,.013,steel,0,20)
    disk(x+s*.074,0,1.113,.023,.009,dark,0,10)
    shell(x,[(.862,.056,.061),(.893,.071,.079),(.93,.063,.072),(.997,.078,.086),
        (1.043,.076,.086),(1.072,.06,.067)],fabric,32,.86,1,s+.7,6)
    band(x,.887,.076,.08,.043,binding)
    band(x,.862,.066,.073,.027,rubber)
    band(x,.841,.061,.066,.017,steel)
    band(x,.82,.056,.059,.03,rubber)
    band(x,.973,.083,.094,.016,binding)
    band(x,.957,.081,.092,.012,tape)
    band(x,.813,.057,.061,.007,cyan)
    block(x,0,.759,.084,.112,.107,rubber,.016)
    block(x+s*.032,0,.758,.04,.107,.084,ceramic,.012)
    for j in range(4):
        for k in range(3):
            block(x-s*(.004*k+.008*k*k),-.044+j*.029,.705-k*.028+(.008 if j==3 else 0),
                .028,.024,.031,steel if k==1 else rubber,.005,s*(9+17*k))
        disk(x+s*.015,-.044+j*.029,.711,.011,.019,dark,0,12)
    block(x-s*.032,-.065,.752,.035,.037,.067,dark,.007,s*26)
    block(x-s*.048,-.064,.715,.027,.029,.041,steel,.005,-s*19)
robot=export("Worker03" if worker else "Unit07")

