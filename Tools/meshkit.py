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
bevel_steps=3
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
        mod=o.modifiers.new("Cut edges",'BEVEL');mod.width=bevel;mod.segments=bevel_steps;mod.harden_normals=True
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
            sub=prop if isinstance(prop,str) else name if prop else me.materials[tri.material_index].name
            ix=subs.setdefault(sub,[])
            axis=max(range(3),key=lambda i:abs((norm@tri.normal)[i]))
            for j in (tri.loops[0],tri.loops[2],tri.loops[1]):
                pos=vs[me.loops[j].vertex_index];n=ns[j]
                if prop: u,v=me.uv_layers.active.data[j].uv
                else:
                    sz=1800 if name in ("Wasp","Fan","Petrel","Rotor") else 350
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
