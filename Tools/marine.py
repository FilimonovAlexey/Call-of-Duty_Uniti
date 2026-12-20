"""Run in Blender from the repository root after fetch.py. +Y forward, millimetres."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path.cwd()/'Tools'))
import meshkit
from meshkit import *
meshkit.bevel_steps=2
colors.update({'Paint':'f35725','PaintLine':'ebbd40','Night':'243544','Steel':'848c98','Hull':'d9e4e7','Petrol':'147378','Gunmetal':'292a30'})

# Totally enclosed survival craft with a raised pilot house and lifting eyes.
def hull(material,section):
    loft(material,[(y,x,z,0,h) for y,x,z,h in section],20)
hull('Paint',[(-3500,280,240,1050),(-3200,1030,730,1030),(-2400,1240,950,1020),
              (1650,1240,980,1050),(2820,930,760,1140),(3550,170,270,1370)])
hull('Rubber',[(-3510,320,95,1020),(-3210,1070,85,1020),(-2400,1280,90,1010),
               (1650,1280,90,1020),(2820,980,86,1100),(3570,197,90,1300)])
box('Paint',0,-1290,2000,1590,1830,1110,275)
box('Hull',0,-1290,2540,1580,1800,94,46)
for side in (-1,1):
    for y in (-1710,-940):
        box('Rubber',side*788,y,2200,40,674,396,19)
        box('Glass',side*812,y,2200,32,603,320,15)
    for y in (-2640,0,1490,2510):
        box('Ivory',side*(1080 if abs(y)<1800 else 935),y,1490,62,265,335,28,(0,side*-30,0))
    for y in (-2650,2370):
        box('Glass',side*355,y,1760,550,470,90,42)
    for y in (-2190,-710,730,2210):
        link('Alloy',(side*1280,y,1010),(side*1310,y+80,630),30)
        link('Alloy',(side*1310,y+80,630),(side*1310,y+1140,630),30)
        link('Alloy',(side*1310,y+1140,630),(side*1280,y+1260,1010),30)
    box('Glass',side*339,-378,2200,574,38,339,17)
for y in (-2680,2380):
    box('Steel',0,y,1860,240,210,380,40)
    ring('PaintLine',0,y,2090,144,85,100,6,n=16)
cyl('Beacon',0,-1170,2650,80,140,b=10)
export('SurvivalCraft')

# Windlass on a flanged bed. Wound cable, drum brakes, shaft and gear cover.
box('Night',0,0,70,1550,870,140,33)
for i in range(-6,7):
    cyl('Rubber',i*60,0,550,315,58,'X',9,20)
for d in (-1,1):
    cyl('PaintLine',d*421,0,550,427,55,'X',11,24)
    box('Steel',d*530,0,332,120,552,570,47)
    cyl('Petrol',d*555,0,550,224,181,'X',15,20)
    cyl('Alloy',d*690,0,550,106,175,'X',13,16)
    for j in range(8):
        a=pi*j/4
        cyl('Nickel',d*657,151*cos(a),550+151*sin(a),20,29,'X',0,6)
    for y in (-341,341):
        cyl('Alloy',d*653,y,145,39,51,'Z',0,6)
export('Windlass')

# Valve chest with round pressure gauge and guard. Front faces local -Z in Unity.
box('Petrol',0,0,0,960,220,1040,58)
box('Gunmetal',0,-124,32,849,51,896,23)
for x in (-202,202):
    cyl('Nickel',x,-180,197,168,90,'Y',12)
    cyl('Ivory',x,-229,197,140,15,'Y',4)
    for i in range(11):
        a=(i-5)*.43
        box('Rubber',x+112*sin(a),-239,197+112*cos(a),7,6,21,0,(0,a*180/pi,0))
    link('Signal',(x,-249,197),(x+(-56 if x<0 else 82),-249,258),10)
    cyl('Gunmetal',x,-253,197,21,22,'Y',2)
    cyl('Alloy',x,-201,-191,72,171,'Y',9)
    ring('Paint',x,-304,-191,168,140,44,6,n=24)
    for i in range(3):
        a=i*pi*2/3
        link('Paint',(x,-305,-191),(x+153*cos(a),-305,-191+153*sin(a)),14)
for x in (-361,361):
    for h in (-360,407):cyl('Alloy',x,-156,h,28,16,'Y',0,6)
export('ValveChest')

# Ribbed field cuff. Origin at wrist, sleeve extends along local -Z in Unity.
for i in range(5):
    cyl('Rubber',0,-34-i*7,0,47-i*.5,7,'Y',1,16)
box('Cordura',0,-50,42,63,39,9,3)
box('Graphite',0,-50,47,25,24,6,2)
for i in (-1,1):box('Stripe',i*19,-50,47,4,19,2)
export('Cuff')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Tools'/'Marine.blend'))

# Keep the original UVs. A separate low LOD reuses each scan's textures.
for name,budget in [('lifebuoy',6000),('tool_cart',10000),('rock_07',3600),('boulder_01',7500),('coast_rocks_02',24500)]:
    if '--only-boulder' in sys.argv and name!='boulder_01':continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(work/name/(name+'.gltf')))
    sources=[o for o in bpy.context.scene.objects if o.type=='MESH']
    for o in sources:
        if name=='boulder_01':
            bm=bmesh.new()
            bm.from_mesh(o.data)
            bmesh.ops.remove_doubles(bm,verts=bm.verts[:],dist=.00012)
            bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
            for face in bm.faces:face.smooth=True
            bm.to_mesh(o.data)
            bm.free()
        if len(o.data.polygons)>budget:
            mod=o.modifiers.new('Silhouette','DECIMATE')
            mod.ratio=budget/len(o.data.polygons)
            bpy.context.view_layer.objects.active=o
            bpy.ops.object.modifier_apply(modifier=mod.name)
    for suffix in ('','_far'):
        if suffix:
            for o in sources:o.modifiers.new('Distant','DECIMATE').ratio=.16
        objs[:]=sources
        export(name+suffix,name)
