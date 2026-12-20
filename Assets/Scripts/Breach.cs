using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public partial class Operation
{
    sealed class Barrier {
        public Transform t;
        public Collider collider;
        public bool glass;
        public float strength;
    }
    struct Fragment {
        public Transform obj;
        public Vector3 speed,spin;
        public float ttl;
    }
    readonly List<Barrier> panels=new();
    readonly Fragment[] fragments=new Fragment[52];
    int nextShard,broken,savedBroken;
    Material amberChip,iceChip;
    void PrepareBarriers(Transform[] level){
        foreach(var t in level){
            if(t.name!="Pane"&&t.name!="Screen")continue;
            var b=new Barrier{t=t,glass=t.name=="Pane",collider=t.GetComponentInChildren<BoxCollider>()};
            panels.Add(b);
            if(!b.glass){
                foreach(var m in t.GetComponent<Renderer>().sharedMaterials){
                    if(m.name=="Resin")amberChip=m;
                    if(m.name=="Nickel")iceChip=m;
                }
            }
        }
    }
    void RestoreBarriers(){
        broken=savedBroken;
        for(int i=0;i<panels.Count;i++){
            var b=panels[i];
            b.t.gameObject.SetActive((broken&(1<<i))==0);
            b.strength=b.glass?1:87;
        }
        for(int i=0;i<fragments.Length;i++){
            ref var f=ref fragments[i];
            if(f.obj)f.obj.gameObject.SetActive(false);
            f.ttl=0;
        }
    }
    bool Crack(Collider collider,float damage,Vector3 where,Vector3 push){
        for(int i=0;i<panels.Count;i++){
            Barrier b=panels[i];
            if(b.collider!=collider||!b.t.gameObject.activeSelf)continue;
            b.strength-=damage;
            bool gone=b.strength<=0;
            if(gone){
                broken|=1<<i;
                b.t.gameObject.SetActive(false);
                routes?.Refresh(b.t.position,3);
                Noise(where,16);
                Emit(haze,where,up*.22f,new Color(.84f,.75f,.59f,.32f),2.6f,.96f);
            }
            At(b.glass?"GlassFall":"Splinter",where,gone?.84f:.31f,gone?1:1.42f);
            for(int n=0;n<(gone?24:4);n++){
                ref Fragment f=ref fragments[nextShard++%fragments.Length];
                if(!f.obj){
                    var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    obj.layer=10;obj.name="Fragment";obj.GetComponent<Collider>().enabled=false;
                    obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;f.obj=obj.transform;
                }
                var source=gone?b.t.TransformPoint(Random.Range(-1.38f,1.38f),Random.Range(.1f,2.68f),0):where;
                f.obj.gameObject.SetActive(true);
                f.obj.GetComponent<Renderer>().sharedMaterial=b.glass?iceChip:amberChip;
                f.obj.SetPositionAndRotation(source,b.t.rotation);
                f.obj.localScale=b.glass?V(.074f,.18f,.011f):V(.16f,gone?.58f:.135f,.038f);
                f.speed=push.normalized*Random.Range(.73f,4.1f)+Random.insideUnitSphere*2.65f+up*1.47f;
                f.spin=Random.insideUnitSphere*680;f.ttl=Random.Range(1.6f,3.8f);
            }
            return true;
        }
        return false;
    }
    void FallingParts(){
        for(int i=0;i<fragments.Length;i++){
            ref var f=ref fragments[i];
            if(f.ttl<=0)continue;
            f.ttl-=Dt;
            if(f.ttl<=0){f.obj.gameObject.SetActive(false);continue;}
            if(f.speed==Vector3.zero)continue;
            f.speed-=up*(13*Dt);
            var travel=f.speed*Dt;
            if(Physics.Linecast(f.obj.position,f.obj.position+travel,out var h,Walls)){
                f.obj.position=h.point+h.normal*.039f;
                f.speed=Vector3.Reflect(f.speed,h.normal)*.32f;
                if(f.speed.sqrMagnitude<1.14f&&h.normal.y>.7f){
                    f.speed=Vector3.zero;f.obj.rotation=Quaternion.Euler(90,i*21,0);
                }
            }else f.obj.position+=travel;
            f.obj.Rotate(f.spin*Dt);
        }
    }
    void Concussion(Vector3 source,float radius){
        foreach(var f in fittings){
            if(f.Broken||(f.transform.position-source).sqrMagnitude>radius*radius*.64f)continue;
            if(!Physics.Linecast(source,f.transform.position,Walls))BreakFitting(f);
        }
        foreach(var b in panels){
            if(!b.t.gameObject.activeSelf)continue;
            var closest=b.collider.ClosestPoint(source);
            float distance=Vector3.Distance(closest,source);
            if(distance>radius*.85f)continue;
            if(Physics.Linecast(source,closest,out var hit,Walls)&&hit.collider!=b.collider)continue;
            Crack(b.collider,170*(1-.41f*distance/radius),closest,closest-source);
        }
    }
}
