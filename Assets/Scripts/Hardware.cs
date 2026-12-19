using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public partial class Operation
{
    // Reuse a bounded set of shallow impact marks, including on moving doors.
    readonly Transform[] dents=new Transform[64];
    int nextDent;
    void Scar(RaycastHit hit){
        int n=nextDent++%dents.Length;
        if(!dents[n]){
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name="Impact";obj.layer=10;
            obj.GetComponent<Collider>().enabled=false;
            var mr=obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial=arm.GetComponent<Renderer>().sharedMaterial;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            dents[n]=obj.transform;
        }
        var t=dents[n];t.SetParent(null,false);
        t.position=hit.point+hit.normal*.0018f;t.rotation=Quaternion.FromToRotation(up,hit.normal);
        float size=slot==3?.091f:.055f;
        t.localScale=V(size,.0013f,size*.86f);t.SetParent(hit.transform,true);
    }
    IEnumerator Eject(int weapon,int owner){
        if(weapon>=2){
            yield return new WaitForSeconds(weapon==2?.26f:.37f);
            if(owner!=sortie||weapon!=slot)yield break;
            Sound(weapon==2?"Rack":"Action",.54f);
        }
        var casing=Instantiate(transform.Find(weapon==2?"Templates/Shell":"Templates/Brass"));
        casing.gameObject.layer=10;
        casing.position=Eye+Face*.39f+view.transform.right*.13f-up*.085f;
        casing.localScale=Vector3.one*(weapon==1?.69f:1);
        var v=view.transform.right*Random.Range(1.65f,2.29f)+up*1.19f-Face*.41f;
        bool bounced=false;
        for(float time=0;time<1.37f&&owner==sortie;time+=Dt){
            if(Dt==0){yield return null;continue;}
            v-=up*12*Dt;
            if(Physics.Raycast(casing.position,v.normalized,out var h,v.magnitude*Dt+.008f,Walls)){
                casing.position=h.point+h.normal*.015f;
                v=Vector3.Reflect(v,h.normal)*.38f;
                if(!bounced)At("impactMetal_light_001",h.point,.107f,1.67f);
                bounced=true;
                if(v.sqrMagnitude<.24f)break;
            }else casing.position+=v*Dt;
            casing.Rotate(480*Dt,218*Dt,990*Dt);
            yield return null;
        }
        Destroy(casing.gameObject);
    }
}
