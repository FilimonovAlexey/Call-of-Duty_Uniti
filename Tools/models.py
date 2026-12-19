"""Blender 4.5 authoring. Coordinates in mm, +Y forward. Outputs meshes for StationBuilder."""
import bpy, bmesh, math, struct, sys
from mathutils import Vector,Matrix
from math import sin,cos,pi,radians
from pathlib import Path
root=Path.cwd()
work=root/'Work'
out=root/'Tools'/'Meshes'
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
objs=[]
colors={'Rubber':'171c20','Alloy':'60676d','Graphite':'30383f','Bronze':'95806a','Sand':'b3a084','Nickel':'939ca2','Signal':'ef5722','Cloth':'485048','Glove':'343534','Glass':'0b222e','Eye':'ff2305','LED':'92ffeb','Ivory':'c4c5bb','Gold':'ce9237'}
def mat(k):
    if k not in bpy.data.materials:
        m=bpy.data.materials.new(k)
        m.diffuse_color=tuple((int(colors.get(k,'808080')[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    return bpy.data.materials[k]
def add(kind,m,loc,size,bevel=0,rot=(0,0,0),n=24,pts=None):
    me=bpy.data.meshes.new(m)
    bm=bmesh.new()
    if kind=='box': bmesh.ops.create_cube(bm,size=1)
    elif kind=='sphere': bmesh.ops.create_uvsphere(bm,u_segments=n,v_segments=12,radius=.5)
    elif kind=='cyl': bmesh.ops.create_cone(bm,cap_ends=True,cap_tris=False,segments=n,radius1=.5,radius2=.5,depth=1)
    else:
        verts,faces=pts
        vv=[bm.verts.new(p) for p in verts]
        for face in faces:bm.faces.new(tuple(vv[j] for j in face))
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bmesh.ops.scale(bm,verts=bm.verts[:],vec=size)
    for f in bm.faces:
        f.smooth=(kind=='sphere' or (kind=='cyl' and len(f.verts)==4))
    bm.to_mesh(me);bm.free()
    o=bpy.data.objects.new(m,me)
    bpy.context.collection.objects.link(o)
    o.location=loc;o.rotation_euler=tuple(map(radians,rot))
    o.data.materials.append(mat(m))
    if bevel:
        mod=o.modifiers.new("Cut edges",'BEVEL');mod.width=bevel;mod.segments=3;mod.harden_normals=True
        mod=o.modifiers.new("Weighted normals",'WEIGHTED_NORMAL');mod.keep_sharp=True
    objs.append(o)
    return o
def box(m,x,y,z,w,l,h,b=0,rot=(0,0,0)):return add('box',m,(x,y,z),(w,l,h),b,rot)
def ball(m,x,y,z,w,l,h,rot=(0,0,0)):return add('sphere',m,(x,y,z),(w,l,h),0,rot)
def cyl(m,x,y,z,r,h,axis='Z',b=0,n=32):return add('cyl',m,(x,y,z),(r*2,r*2,h),b,{'Z':(0,0,0),'Y':(90,0,0),'X':(0,90,0)}[axis],n)
def link(m,a,b,r,bev=0):
    v=Vector(b)-Vector(a)
    o=cyl(m,*((Vector(a)+Vector(b))*.5),r,v.length,'Z',bev,14)
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return o
def loft(m,rings,n=24,b=0,axis='Y',loc=(0,0,0),closed=False):
    # rings of (depth, radius horizontal, radius vertical, horizontal offset, vertical offset)
    vert=[];faces=[]
    for d,w,h,x,z in rings:
        for j in range(n):
            a=2*pi*(j+.5)/n
            p=(x+w*cos(a),d,z+h*sin(a))
            vert.append(p if axis=='Y' else (p[0],p[2],p[1]))
    for k in range(len(rings) if closed else len(rings)-1):
        for j in range(n):
            t=(k+1)%len(rings)
            faces.append((k*n+j,k*n+(j+1)%n,t*n+(j+1)%n,t*n+j))
    if not closed:
        faces.append(tuple(range(n)))
        faces.append(tuple(range(len(vert)-n,len(vert))))
    return add('loft',m,loc,(1,1,1),b,pts=(vert,faces))
def ring(m,x,y,z,r,inner,h,b=0,axis='Y',n=56):
    loft(m,[(d,t,t,0,0) for d,t in ((-h*.5,r),(h*.5,r),(h*.5,inner),(-h*.5,inner))],n,b,axis,(x,y,z),True)
def export(name,prop=False):
    bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get()
    subs={};vindex={};vlist=[]
    lo=Vector((1e6,)*3);hi=-lo
    for o in objs:
        ev=o.evaluated_get(dg);me=ev.to_mesh()
        trans=ev.matrix_world
        norm=trans.to_3x3().inverted().transposed()
        me.calc_loop_triangles()
        vs=[trans@v.co for v in me.vertices]
        for pos in vs:
            for i in range(3):
                lo[i]=min(lo[i],pos[i]);hi[i]=max(hi[i],pos[i])
        ns=[(norm@n.vector).normalized() for n in me.corner_normals]
        for tri in me.loop_triangles:
            sub=name if prop else me.materials[tri.material_index].name
            ix=subs.setdefault(sub,[])
            axis=max(range(3),key=lambda i:abs((norm@tri.normal)[i]))
            for j in (tri.loops[0],tri.loops[2],tri.loops[1]):
                pos=vs[me.loops[j].vertex_index];n=ns[j]
                if prop: u,v=me.uv_layers.active.data[j].uv
                else:
                    sz=350 if name in ['Carbine','Magazine','Gloves','Bolt'] else 1800
                    u,v=(pos[1 if axis==0 else 0]/sz,pos[1 if axis==2 else 2]/sz)
                s=1 if prop else .001
                a=struct.pack('<8f',pos.x*s,pos.z*s,pos.y*s,n.x,n.z,n.y,u,v)
                if a not in vindex:
                    vindex[a]=len(vlist)
                    vlist.append(a)
                ix.append(vindex[a])
        ev.to_mesh_clear()
    with (out/(name+'.meshdata')).open('wb') as f:
        f.write(struct.pack('<ii',len(vlist),len(subs)))
        for a in vlist:f.write(a)
        for m,idx in subs.items():
            f.write(bytes([len(m)])+m.encode('ascii')+struct.pack('<i',len(idx))+struct.pack('<%di'%len(idx),*idx))
    print(name,len(vlist),len(subs),lo,hi,flush=True)
    if not prop:
        group=bpy.data.collections.new(name);bpy.context.scene.collection.children.link(group)
        for o in objs:
            for c in list(o.users_collection):c.objects.unlink(o)
            group.objects.link(o)
    objs.clear()

# K-31 carbine. Separate reciprocating bolt, sight hood, detachable magazine and support arm.
box('Graphite',0,-104,0,44,172,52,8)
cyl('Rubber',0,-195,0,20,132,'Y',2)
box('Rubber',0,-213,0,49,112,59,12)
box('Bronze',0,2,0,54,230,60,8)
box('Graphite',0,7,-34,51,221,31,5)
box('Graphite',0,238,0,45,255,51,10)
box('Bronze',0,231,2,56,242,60,10)
box('Rubber',0,358,0,49,16,49,4)
box('Rubber',0,-36,-91,35,54,112,10,(-17,0,0))
box('Bronze',0,59,-49,52,94,42,6,(-6,0,0))
box('Graphite',0,62,-68,56,98,10,3,(-6,0,0))
box('Graphite',0,7,32,27,221,10,2)
box('Graphite',0,233,33,23,244,9,2)
for i in range(44):
    box('Alloy',0,-91+i*10.1,39,25,6.5,6,1)
for side in [-1,1]:
    x=side*27
    box('Sand',x,-19,7,4,169,29,2)
    box('Graphite',x*1.09,1,8,3,109,16,1.4)
    box('Rubber',x*1.14,20,8,1.2,55,12,.45)
    for d in [-82,-66,82,112,327]:
        cyl('Graphite',side*29,d,-7,5,5,'X',.8,12)
        cyl('Rubber',side*31.55,d,-7,2.9,1,'X',0,6)
    for j in range(9):
        box('Rubber',side*28,132+j*24,7,2,18,9,1)
        box('Graphite',side*25,132+j*24,24,3,17,6,1,(0,-side*46,0))
    for j in range(5): box('Alloy',side*25,-160+j*9,0,3,4,29,1,(-16,0,0))
    box('Graphite',side*28,274,-5,7,109,23,2)
    for j in range(10):box('Alloy',side*33,229+j*10,-5,6,6,25,1)
    for j in range(5):box('Ivory',side*29.4,-71+j*7,9,1,3,7,0,(10,0,0))
    box('Signal',side*29.4,-78,9,1,4,7)
    cyl('Graphite',side*25,-49,-31,9,6,'X',1)
    box('Rubber',side*29,-62,-34,6,27,8,1,(16,0,0))
cyl('Alloy',0,390,0,11,59,'Y',1)
for y,r,w in [(376,17,10),(407,16,12),(465,20,112),(519,18,10)]:
    cyl('Graphite',0,y,0,r,w,'Y',1.4)
for y in [419,423,427,431,487,491,495,499,503,507]:
    cyl('Alloy',0,y,0,20.7,1.4,'Y',.2)
cyl('Rubber',0,525,0,12,2,'Y')
cyl('Gold',0,412,0,18,4,'Y',.5)
# Sight, height 85 mm from bore.
box('Rubber',0,0,45,52,95,13,3)
box('Graphite',0,0,53,49,83,15,3)
for side in (-1,1):
    for d in [-26,26]:
        cyl('Alloy',side*28,d,48,6,7,'X',1,8)
        cyl('Rubber',side*32,d,48,3,2,'X',.3,6)
ring('Graphite',0,0,85,34,27,62,1.3)
for d in [-32,32]:
    ring('Rubber',0,d,85,36,26,12,1)
    ring('Alloy',0,d*1.19,85,33,30,2,.35)
    ring('Bronze',0,d*1.22,85,29.5,27,2,.32)
for j in range(40):
    a=j*2*pi/40
    box('Graphite',35.8*cos(a),-32,85+35.8*sin(a),2,8,2,.4,(0,-360*j/40,0))
box('Graphite',0,0,119,27,26,11,3)
for z,r,h in [(126,13,7),(130,11,1),(132,14,6)]:
    cyl('Alloy' if h==1 else 'Rubber',0,0,z,r,h,'Z',.45)
for x,r,h in [(-36,15,12),(-43,12,4),(-47,16,7),(35,12,14)]:
    cyl('Bronze' if h==4 else 'Graphite',x,0,85,r,h,'X',.7)
for j in range(24):
    a=j*pi/12
    cyl('Alloy',-47,16*cos(a),85+16*sin(a),.62,5,'X',.1,8)
box('Signal',-47,-16.5,85,4,1,3)
box('Rubber',0,-46,51,39,5,14,1.6)
for j in range(5):
    box('LED' if j<3 else 'Alloy',-11+j*5.5,-49,51,3,1,4,.3)
# offset flashlight
cyl('Graphite',-42,306,4,15,101,'Y',1)
for y in [273,302,341,349]:cyl('Alloy',-42,y,4,16,3,'Y',.5)
cyl('Rubber',-42,258,4,11,14,'Y',2)
export('Carbine')
box('Alloy',-35,-24,8,12,22,11,2)
cyl('Graphite',-49,-24,8,8,25,'X',2)
export('Bolt')
box('Rubber',0,81,-125,39,76,144,6,(-12,0,0))
for x in [-19,19]:
    for j in range(4):box('Graphite',x,50+j*17,-125,4,10,116,2,(-12,0,0))
box('Bronze',0,92,-171,43,80,20,2,(-12,0,0))
box('Graphite',0,96,-195,46,82,13,3,(-12,0,0))
export('Magazine')
# Support glove, curled fingers, wrist seals, fabric folds and forearm.
loft('Cloth',[(-184,105,99,-330,-314),(-75,91,91,-262,-253),(32,71,73,-184,-183),(56,80,74,-169,-170),(84,64,65,-150,-154),(105,68,64,-129,-135),(138,49,47,-98,-96),(171,46,46,-71,-73)],20,4)
link('Rubber',(-112,128,-106),(-80,162,-79),49,3)
link('Glove',(-108,132,-102),(-99,143,-94),51,2)
link('Bronze',(-97,143,-94),(-93,148,-90),49,1)
ball('Glove',-50,192,-52,89,106,70,(25,35,0))
ball('Rubber',-39,201,-35,55,101,69,(0,20,0))
box('Glove',-62,199,-45,32,78,58,13,(-8,25,6))
for i in range(4):
    y=173+i*20
    ball('Glove',-75,y,-33,24,21,29,(0,27,0))
    ball('Glove',-1,y,-44,86,23,31,(0,-14,0))
    ball('Glove',35,y,-25,27,22,54,(0,9,0))
    ball('Rubber',35,y,-5,24,22,25)
link('Glove',(-55,167,-33),(-43,198,9),19,4)
ball('Glove',-35,218,20,36,63,31,(11,0,-10))
ball('Rubber',-28,240,24,28,31,26)
box('Bronze',-76,177,-57,6,27,15,2,(0,28,0))
export('Gloves')

# VTOL interceptor
loft('Graphite',[(-470,87,91,0,70),(-310,216,170,0,23),(90,234,161,0,0),(316,183,126,0,0),(356,123,94,0,-3)],8,16)
box('Ivory',0,18,116,352,598,103,38,(-7,0,0))
box('Signal',0,176,150,368,96,32,10,(-7,0,0))
for s in (-1,1):
    box('Bronze',s*185,0,10,134,475,211,31)
    box('Rubber',s*201,236,8,106,24,120,10)
    for j in range(4):box('Alloy',s*200,253,j*22-26,94,15,10,2)
    for end in [-1,1]:
        x=s*510;y=end*388
        link('Graphite',(s*120,end*118,11),(x,y,84),61,9)
        link('Alloy',(s*120,end*118,-46),(x,y,34),29,4)
        ring('Graphite',x,y,88,301,273,79,6,'Z',40)
        ring('Signal',x,y,116,304,297,15,1,'Z',40)
        for a in [0,2.095,4.19]:
            link('Alloy',(x,y,70),(x+277*cos(a),y+277*sin(a),75),13)
        cyl('Rubber',x,y,90,67,100,'Z',5)
        cyl('Signal',x,y,145,43,17,'Z',3)
    cyl('Graphite',s*137,240,-138,45,366,'Y',4)
    cyl('Alloy',s*137,429,-138,38,49,'Y',4)
    cyl('Rubber',s*137,458,-138,22,17,'Y')
    box('Eye',s*203,252,50,62,8,15,3)
    link('Alloy',(s*122,-234,114),(s*184,-470,290),7)
    link('Graphite',(s*114,-180,-86),(s*146,-236,-227),17)
    link('Graphite',(s*146,-236,-227),(s*146,128,-227),17)
ball('Rubber',0,313,-20,288,255,244)
cyl('Alloy',0,423,-18,93,84,'Y',6)
cyl('Glass',0,467,-18,76,18,'Y',4)
ring('Eye',0,478,-18,68,52,6,1,'Y',32)
ball('Eye',0,483,-18,78,34,78)
export('Wasp')
for j in range(3):
    a=2*pi*j/3
    box('Rubber',sin(a)*150,cos(a)*150,0,55,224,12,5,(0,8,-120*j))
export('Fan')
# Rescue helicopter
loft('Graphite',[(-3250,455,533,0,376),(-2130,958,966,0,0),(1180,1105,1119,0,0),(2290,1044,968,0,-52),(3430,698,732,0,-279),(3880,407,390,0,-432)],16,43)
loft('Glass',[(1130,1125,873,0,180),(2270,1090,881,0,76),(3450,730,574,0,-123),(3800,457,241,0,-265)],16,28)
loft('Graphite',[(-9510,102,116,0,1430),(-3200,435,499,0,428),(-2130,702,757,0,81)],12,21)
box('Graphite',0,-9112,1880,132,801,2580,65,(-21,0,0))
box('Signal',0,-9490,2800,151,828,340,20,(-21,0,0))
box('Bronze',0,-7740,1370,3280,472,103,23)
for x in [-1,1]:
    box('Alloy',x*1041,-260,-13,98,2320,1630,45)
    box('Glass',x*1101,-328,313,66,1710,562,32)
    box('Signal',x*1102,-251,-401,58,2221,176,11)
    box('Graphite',x*1160,-815,-130,37,208,48,8)
    link('Graphite',(x*970,1421,741),(x*1130,1421,-450),53)
    link('Graphite',(x*859,1904,775),(x*1103,2200,-480),47)
    for y in (-1580,1380):
        link('Alloy',(x*816,y,-586),(x*1368,y,-1372),55)
    link('Graphite',(x*1371,-2530,-1372),(x*1371,2431,-1372),70,17)
    link('Graphite',(x*1371,2431,-1372),(x*1371,3080,-1040),70,17)
    cyl('Graphite',x*491,-806,969,372,2600,'Y',60)
    cyl('Rubber',x*491,-2145,969,225,216,'Y',18)
    ball('Eye' if x<0 else 'LED',x*1125,811,241,96,122,152)
link('Alloy',(0,1875,993),(0,3748,-78),55)
ball('Graphite',0,3107,-826,681,780,628)
cyl('LED',0,3474,-878,201,59,'Y',11)
cyl('Alloy',0,0,1271,122,1451,'Z',12)
cyl('Rubber',0,0,1821,340,175,'Z',25)
cyl('Alloy',0,-9260,2035,148,598,'X',26)
export('Petrel')
for j in range(4):
    a=j*pi*.5
    box('Rubber',sin(a)*3478,cos(a)*3478,0,301,6824,48,16,(0,4,-90*j))
    box('Sand',sin(a)*6745,cos(a)*6745,0,306,196,51,16,(0,4,-90*j))
export('Rotor')
for i,c in enumerate(bpy.context.scene.collection.children):
    if c.name in ['Wasp','Fan','Petrel','Rotor']: c.hide_viewport=True
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/'Breakwater.blend'))
for file in sorted(work.glob('*/*.gltf')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(file))
    objs[:]=[o for o in bpy.context.scene.objects if o.type=='MESH']
    export(file.stem,True)
