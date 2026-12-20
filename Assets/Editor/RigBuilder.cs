using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class StationBuilder
{
    // Bind the uniform and its equipment to the same skeleton and batch by material.
    static Transform Rig(Transform parent,string id) {
        bool hand=id=="arms";
        var root=Node(hand?"Sleeve":"Sentinel",parent,default,hand?8:12);
        using var reader=new BinaryReader(File.OpenRead("Tools/Rigs/"+id+".rig"));
        int I()=>reader.ReadInt32();
        float F()=>reader.ReadSingle();
        Vector3 P()=>V(F(),F(),F());
        var bones=new Transform[I()];
        var paths=new string[bones.Length];
        for(int i=0;i<bones.Length;i++){
            string key=reader.ReadString();
            int index=I();
            bones[i]=Node(key,index<0?root:bones[index],P(),hand?8:12);
            paths[i]=(index<0?"":paths[index]+"/")+key;
            bones[i].localRotation=new Quaternion(F(),F(),F(),F());
        }
        var vertices=new List<Vector3>();
        var normals=new List<Vector3>();
        var uv=new List<Vector2>();
        var weights=new List<BoneWeight>();
        var parts=new Dictionary<Material,List<int>>();
        List<int> Indices(Material m){
            if(!parts.TryGetValue(m,out var ix))parts[m]=ix=new();
            return ix;
        }
        int num=I();
        for(int j=0;j<num;j++){
            var idx=Indices(mats[reader.ReadString()]);
            int nv=I(),nt=I(),start=vertices.Count;
            for(int i=0;i<nv;i++){
                vertices.Add(P());normals.Add(P());uv.Add(new Vector2(F(),F()));
                weights.Add(new BoneWeight{
                    boneIndex0=reader.ReadByte(),boneIndex1=reader.ReadByte(),boneIndex2=reader.ReadByte(),boneIndex3=reader.ReadByte(),
                    weight0=F(),weight1=F(),weight2=F(),weight3=F()});
            }
            for(int i=0;i<nt;i++)idx.Add(start+I());
        }
        if(!hand)for(int i=0;i<bones.Length;i++){
            if(!models.TryGetValue("Guard_"+bones[i].name,out var kit))continue;
            var m=kit.mesh;
            int start=vertices.Count;
            vertices.AddRange(m.vertices);normals.AddRange(m.normals);uv.AddRange(m.uv);
            for(int j=0;j<m.vertexCount;j++)weights.Add(new BoneWeight{boneIndex0=i,weight0=1});
            for(int j=0;j<m.subMeshCount;j++){
                var idx=Indices(kit.surfaces[j]);
                foreach(int k in m.GetTriangles(j))idx.Add(start+k);
            }
        }
        var mesh=new Mesh{name=root.name,subMeshCount=parts.Count};
        mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
        int sub=0;
        foreach(var ix in parts.Values)mesh.SetTriangles(ix,sub++,false);
        mesh.RecalculateBounds();mesh.RecalculateTangents();
        mesh.bindposes=bones.Select(b=>b.worldToLocalMatrix*root.localToWorldMatrix).ToArray();
        mesh.boneWeights=weights.ToArray();
        var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=Save(mesh,Gen+root.name+".asset");
        skin.sharedMaterials=parts.Keys.ToArray();skin.bones=bones;skin.rootBone=bones[0];
        skin.localBounds=new Bounds(Vector3.zero,Vector3.one*(hand?3:5));skin.updateWhenOffscreen=true;
        int count=I();
        if(hand){
            skin.shadowCastingMode=ShadowCastingMode.Off;
            Place(bones[2],"Knuckle",Vector3.zero);
            Place(bones[2],"Cuff",Vector3.zero);
        } else {
            var gun=Place(bones[bones.Length-1],"PatrolRifle",Vector3.zero);
            gun.localRotation=Quaternion.LookRotation(up,ahead);
            Node("Flash",gun,V(.622f,0,.062f));
            var anim=root.gameObject.AddComponent<Animation>();
            anim.playAutomatically=false;anim.cullingType=AnimationCullingType.AlwaysAnimate;
            string[] properties={"localPosition.x","localPosition.y","localPosition.z","localRotation.x","localRotation.y","localRotation.z","localRotation.w"};
            for(int c=0;c<count;c++){
                var name=reader.ReadString();int frames=I();
                bool loop=name.StartsWith("run")||name.StartsWith("walk")||name.StartsWith("idle")||name.StartsWith("aim")||name.StartsWith("crouch");
                var clip=new AnimationClip{name=name,legacy=true,frameRate=30,wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever};
                for(int b=0;b<bones.Length-1;b++)
                    foreach(var property in properties){
                        var keys=new Keyframe[frames];
                        for(int k=0;k<frames;k++)keys[k]=new Keyframe(k/30f,F());
                        clip.SetCurve(paths[b],typeof(Transform),property,new AnimationCurve(keys));
                    }
                clip.EnsureQuaternionContinuity();
                anim.AddClip(Save(clip,Gen+name+".anim"),name);
            }
        }
        if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException(id);
        return root;
    }

    static void Loadout(Transform view,Transform templates){
        var gun=Node("K31",view,V(.164f,-.22f,.354f)*.35f,8);
        gun.localScale=Vector3.one*.35f;
        foreach(var spec in new[]{new[]{"Carbine","Magazine","Bolt"},new[]{"Nine","NineMag","NineSlide"},
            new[]{"Breaker","Shell","Pump"},new[]{"Viper","ViperMag","ViperBolt"}}){
            var root=Node(spec[0]+"Kit",gun);
            foreach(var model in spec)Place(root,model,Vector3.zero);
            root.gameObject.SetActive(spec[0]=="Carbine");
        }
        Place(gun,"Suppressor",V(0,0,.52f)).gameObject.SetActive(false);
        Place(gun,"Magnifier",V(0,.085f,-.094f)).gameObject.SetActive(false);
        Place(gun,"Foregrip",V(0,-.026f,.22f)).gameObject.SetActive(false);
        var sleeve=Rig(gun,"arms");
        var left=UnityEngine.Object.Instantiate(sleeve,gun,false);left.name="Left";
        left.localScale=V(-1,1,1);
        foreach(Transform child in gun.GetComponentsInChildren<Transform>(true))child.gameObject.layer=8;
        foreach(var mr in gun.GetComponentsInChildren<MeshRenderer>(true))mr.shadowCastingMode=ShadowCastingMode.Off;
        Rig(templates,"figure");
        FieldKit(templates);
        Place(templates,"CeramicVest",Vector3.zero);
        Place(templates,"UplinkPack",Vector3.zero);
        Place(templates,"Brass",Vector3.zero);
        Place(templates,"Shell",Vector3.zero);
    }
}
