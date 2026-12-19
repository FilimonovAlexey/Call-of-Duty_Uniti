"""Convert the two bundled CC0 glTF skins to the native Unity builder format.
Requires numpy and scipy. Only the selected rifle clips are retained.
"""
from pathlib import Path
from struct import pack, unpack_from
import json
import numpy as np
from scipy.spatial.transform import Rotation, Slerp

base = Path(__file__).resolve().parent
out = base/'Rigs'
out.mkdir(exist_ok=True)

def string(s):
    return bytes([len(s)])+s.encode('ascii')

def unit(v):
    return v/np.linalg.norm(v)

def convert(name, hands=False):
    raw=(base/'Source'/(name+'.glb')).read_bytes()
    n=unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+n])
    def read(i):
        a=doc['accessors'][i]
        v=doc['bufferViews'][a['bufferView']]
        offset=28+n+v.get('byteOffset',0)+a.get('byteOffset',0)
        dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        k={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        return np.frombuffer(raw,dtype,count=a['count']*k,offset=offset).reshape(-1,k)
    nodes=doc['nodes']
    bones=doc['skins'][0]['joints']
    parents={c:i for i,node in enumerate(nodes) for c in node.get('children',[])}
    if not hands: bones.append(next(i for i,node in enumerate(nodes) if node['name']=='Socket_Hand_R'))
    names=[nodes[i]['name'] for i in bones]
    par=[bones.index(parents[i]) if parents[i] in bones else -1 for i in bones]
    poses=[]
    for j,i in enumerate(bones):
        p=nodes[i]
        a=np.eye(4)
        a[:3,3]=p.get('translation',[0,0,0])
        a[:3,:3]=Rotation.from_quat(p.get('rotation',[0,0,0,1])).as_matrix()
        poses.append(poses[par[j]]@a if par[j]>=0 else a)
    flip=np.diag([-1,1,1])
    offset=np.zeros(3)
    if hands:
        def at(s): return poses[names.index(s)][:3,3]
        offset=at('hand')
        z=unit(at('f_middle_1')-offset)
        u=unit(at('f_index_1')-at('f_pinky_1'))
        x=-unit(np.cross(u,z))
        flip=np.array([x,unit(np.cross(x,z)),z])
    with (out/(name+'.rig')).open('wb') as f:
        def emit(*args): f.write(pack('<%df'%len(args),*args))
        f.write(pack('<i',len(bones)))
        for j,i in enumerate(bones):
            f.write(string(names[j])+pack('<i',par[j]))
            if hands:
                emit(*(flip@(poses[j][:3,3]-(offset if par[j]<0 else poses[par[j]][:3,3]))),0,0,0,1)
            else:
                emit(*(flip@nodes[i].get('translation',[0,0,0])))
                x,y,z,w=nodes[i].get('rotation',[0,0,0,1]);emit(x,-y,-z,w)
        parts=doc['meshes'][0]['primitives']
        f.write(pack('<i',len(parts)))
        for m,part in enumerate(parts):
            a={k:read(i) for k,i in part['attributes'].items()}
            material=(['Glove','Cloth'] if hands else ['Cloth','Glove','Rubber','Rubber','Graphite'])[m]
            pts=(a['POSITION']-offset)@flip.T
            norms=a['NORMAL']@flip.T
            index=read(part['indices']).reshape(-1,3)[:,::-1]
            f.write(string(material)+pack('<ii',len(pts),index.size))
            for pos,norm,joint,weight in zip(pts,norms,a['JOINTS_0'],a['WEIGHTS_0']):
                emit(*pos,*norm,pos[2]*4,(pos[1]+pos[0]*.52)*4)
                f.write(pack('<4B4f',*joint,*weight))
            f.write(index.astype('<i4').tobytes())
        clips=[c for c in doc.get('animations',[]) if c['name'] in
            ['idle_rifle','aim_rifle','fire_rifle','walk_rifle','run_rifle','crouch_rifle','reload_rifle','hit','die','throw_rifle']]
        f.write(pack('<i',len(clips)))
        for clip in clips:
            duration=max(read(s['input'])[-1,0] for s in clip['samplers'])
            t=np.linspace(0,duration,int(round(duration*30))+1)
            f.write(string(clip['name'])+pack('<i',len(t)))
            data=np.zeros((len(bones)-1,7,len(t)))
            for channel in clip['channels']:
                target=channel['target']
                if target['path']=='scale':continue
                j=bones.index(target['node'])
                s=clip['samplers'][channel['sampler']]
                time=read(s['input'])[:,0]
                val=read(s['output'])
                if target['path']=='translation':
                    for k in range(3): data[j,k]=np.interp(t,time,val[:,k])*(-1 if not k else 1)
                else:
                    q=val*[1,-1,-1,1]
                    if len(time)>1:q=Slerp(time,Rotation.from_quat(q))(t.clip(time.min(),time.max())).as_quat()
                    for k in range(1,len(q)):
                        if np.dot(q[k],q[k-1])<0:q[k]*=-1
                    data[j,3:]=q.T
            assert np.all(np.linalg.norm(data[:,3:],axis=1)>.99)
            f.write(data.astype('<f4').tobytes())
        print(name,len(bones),'bones,',len(clips),'clips')
convert('figure')
convert('arms',True)
