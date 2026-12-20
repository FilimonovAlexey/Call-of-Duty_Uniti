using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public partial class Operation
{
    ShipFitting[] fittings;
    Light[] practicals;
    Light fill,weaponRim;
    float shadowTick, sprayTick, gust, wetness;
    float windPhase;
    Vector3 lastConvoy;
    float wake;
    Transform[] merchants;

    void BindMarineSystems(Transform level){
        fittings=level.GetComponentsInChildren<ShipFitting>(true);
        practicals=level.GetComponentsInChildren<Light>(true).Where(l=>l.type==LightType.Spot).ToArray();
        merchants=convoy.Cast<Transform>().ToArray();
        lastConvoy=convoy.position;wake=0;
        wetness=chapter==2?.37f:.78f;
        shadowTick=0;
        RestoreFittings(0);
        if(!fill){
            // Forward+ uses rendering layers for local lights. Isolate the scaled
            // first-person model from the inverse-square spikes directly under fixtures.
            foreach(var r in gun.GetComponentsInChildren<Renderer>(true))r.renderingLayerMask=2u;
            sun.GetUniversalAdditionalLightData().renderingLayers=3u;
            muzzle.GetUniversalAdditionalLightData().renderingLayers=3u;
            fill=new GameObject("Soft weapon bounce").AddComponent<Light>();
            fill.transform.SetParent(view.transform,false);
            fill.transform.localPosition=V(-.27f,.17f,-.05f);
            fill.type=LightType.Point;fill.range=.67f;
            fill.cullingMask=1<<8;fill.shadows=LightShadows.None;
            fill.GetUniversalAdditionalLightData().renderingLayers=2u;
            fill.intensity=.23f;
            weaponRim=new GameObject("Weapon rim").AddComponent<Light>();
            weaponRim.transform.SetParent(view.transform,false);
            weaponRim.transform.localPosition=V(.25f,.21f,.36f);
            weaponRim.type=LightType.Point;weaponRim.range=.84f;
            weaponRim.cullingMask=1<<8;weaponRim.shadows=LightShadows.None;
            weaponRim.GetUniversalAdditionalLightData().renderingLayers=2u;
            weaponRim.intensity=.27f;
        }
        Shader.SetGlobalFloat("_Waters",chapter);
        Shader.SetGlobalFloat("_Wetness",wetness);
        Shader.SetGlobalFloat("_Wake",0);
    }
    int DamageMask(){
        int mask=0;
        for(int j=0;j<fittings.Length;j++)if(fittings[j].Broken)mask|=1<<j;
        return mask;
    }
    void RestoreFittings(int mask){
        for(int i=0;i<fittings.Length;i++){
            var f=fittings[i];
            f.Restore();
            if((mask&(1<<i))!=0){f.Trip();f.pressure=0;}
        }
    }
    void BreakFitting(ShipFitting f){
        if(f.Broken)return;
        f.Trip();shadowTick=0;
        bool pipe=f.kind==ShipFitting.Type.Steam,glass=f.kind==ShipFitting.Type.Strip;
        var p=f.transform.position;var normal=glass?-up:-f.transform.forward;
        Noise(p,pipe?12:8);
        At(glass?"GlassFall":pipe?"impactMetal_heavy_003":"glitch_003",p,.57f,pipe?.78f:1.07f);
        Burst(p+normal*.13f,pipe?new Color(.7f,.9f,1):new Color(1,.61f,.13f),reduceFlash?3:14);
        for(int j=0;j<(glass?8:4);j++){
            ref var part=ref fragments[nextShard++%fragments.Length];
            if(!part.obj){
                part.obj=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                part.obj.gameObject.layer=10;part.obj.GetComponent<Collider>().enabled=false;
                part.obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            part.obj.gameObject.SetActive(true);
            part.obj.GetComponent<Renderer>().sharedMaterial=glass?iceChip:amberChip;
            part.obj.SetPositionAndRotation(p+normal*.19f+f.transform.right*(glass?.18f*(j-3):.03f*j),f.transform.rotation);
            part.obj.localScale=glass?V(.16f,.013f,.043f):V(.045f,.06f,.04f);
            part.speed=normal*1.2f+V(Sin(31*j),Cos(9*j),Sin(j*6.88f))*2.2f;
            part.spin=V(130,237,190)*j;part.ttl=2.8f;
        }
    }
    void PracticalShadows(){
        if((shadowTick-=Dt)>0)return;
        shadowTick=.18f;
        Light a=null,b=null;
        float best=1e6f,next=best;
        if(quality!=2)foreach(var l in practicals){
            if(!l.isActiveAndEnabled)continue;
            var delta=l.transform.position-Eye;
            float score=delta.sqrMagnitude;
            if(score>42*42)continue;
            if(l.transform.parent==sweep)score*=.015f;
            if(l.shadows!=LightShadows.None)score*=.74f;
            if(score<best){b=a;next=best;a=l;best=score;}
            else if(score<next){b=l;next=score;}
        }
        foreach(var l in practicals){
            bool on=l==a||quality==0&&l==b;
            var target=on?LightShadows.Soft:LightShadows.None;
            if(l.shadows==target)continue;
            l.shadowStrength=.83f;l.shadowBias=.071f;l.shadowNormalBias=.28f;
            l.shadows=target;
        }
    }
    void MarineTick(){
        if(simulate)return;
        PracticalShadows();
        weaponRim.enabled=fill.enabled=gun.gameObject.activeInHierarchy;
        bool indoors=UnderRoof(Eye);
        fill.color=chapter==1?new Color(.57f,.82f,1):indoors?new Color(.96f,.78f,.66f):new Color(.75f,.86f,1);
        fill.intensity=Damp(fill.intensity,indoors?.36f:.2f,5);
        Color color=chapter==2?new Color(1,.64f,.34f):new Color(.57f,.77f,1);
        float nearest=36;
        if(indoors)foreach(var f in fittings){
            if(f.kind!=ShipFitting.Type.Strip||f.Broken)continue;
            var sq=(f.transform.position-Eye).sqrMagnitude;
            if(sq>=nearest)continue;
            nearest=sq;color=f.lamp.color;
        }
        weaponRim.color=Color.Lerp(weaponRim.color,color,1-Exp(-6*Dt));
        weaponRim.intensity=Damp(weaponRim.intensity,indoors?.19f+.55f*(1-nearest/36):.29f,7);
        windPhase+=Dt*(.53f+.32f*gust+.28f*storm);
        wetness=Damp(wetness,Clamp01(.14f+storm*1.63f),storm>.32f?.23f:.029f);
        Shader.SetGlobalFloat("_Wetness",wetness);
        Shader.SetGlobalFloat("_WindPhase",windPhase);
        Shader.SetGlobalFloat("_Gust",gust);
        Shader.SetGlobalVector("_SolarDir",-sun.transform.forward);
        Shader.SetGlobalColor("_HazeTint",RenderSettings.fogColor.linear);
        if(chapter==2){
            float speed=(convoy.position-lastConvoy).magnitude/Max(.0001f,Dt);
            lastConvoy=convoy.position;
            wake=Damp(wake,mode==Mode.Film&&movie==3?Clamp01(speed*.27f):0,3);
            Shader.SetGlobalFloat("_Wake",wake);
            for(int j=0;j<merchants.Length;j++){
                var t=merchants[j];var pos=t.position;
                pos.y=-4+.43f*Swell(pos.x,pos.z);t.position=pos;
                var dir=t.forward;
                Shader.SetGlobalVector(merchantKeys[j],new Vector4(pos.x,pos.z,dir.x,dir.z));
            }
        }
        bool spray=(sprayTick-=Dt)<=0;
        if(spray)sprayTick=quality==2?.11f:.048f;
        foreach(var f in fittings){
            if(f.pressure<=0)continue;
            f.pressure=Max(0,f.pressure-Dt);
            if(!spray||(f.transform.position-Eye).sqrMagnitude>32*32)continue;
            var p=f.transform.position;
            if(f.kind==ShipFitting.Type.Steam){
                var dir=-f.transform.forward;
                float flow=Min(1,f.pressure*.37f);
                Emit(haze,p+dir*.2f,(dir*2.6f+up*.8f)*flow,new Color(.7f,.88f,.99f,.46f*flow),.69f,1.12f);
                Emit(streaks,p+dir*.2f,dir*3+up*Sin(Time.time*133),new Color(.41f,.83f,1,.57f),.043f,.18f);
            }else if(!reduceFlash){
                Emit(streaks,p,V(1.9f*Sin(Time.time*63),-2.6f,-.59f),new Color(1,.41f,.07f,.84f),.062f,.26f);
            }
        }
        if(!spray||indoors||quality==2)return;
        float x=chapter==1?20.9f:chapter==2?16.58f:21.98f;
        foreach(int side in sides){
            float z=Eye.z+14+15*Sin(Time.time*1.67f+side*12);
            if(z>73||z< -43)continue;
            var p=V(x*side,-4.15f+Swell(x*side,z),z);
            if((Eye-p).sqrMagnitude>48*48||p.y< -4.06f)continue;
            Emit(haze,p,V(-.8f+side*1.1f,1.45f+storm*2,.43f),new Color(.67f,.82f,.91f,.33f),1.64f,.96f);
        }
    }
    static readonly int[] merchantKeys={Shader.PropertyToID("_MerchantA"),Shader.PropertyToID("_MerchantB"),Shader.PropertyToID("_MerchantC")};
}
