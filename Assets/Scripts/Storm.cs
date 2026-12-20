using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public partial class Operation
{
    AudioSource rainMix,insideMix,motorMix;
    Light sun;
    Transform[] vents;
    LineRenderer fork,branch;
    ParticleSystem drops;
    float storm=.18f,drizzle,rumble,flashTime,boltDelay=8,ventBudget,fireBudget;
    float fpsClock,displayFPS;
    int fpsFrames,quality;
    bool stats;
    UniversalRenderPipelineAsset pipeline;
    float oldScale,oldDistance;
    readonly string[] presets={"ВЫСОКИЙ","БАЛАНС","БЫСТРЫЙ"};
    bool UnderRoof(Vector3 p)=>chapter==1?p.x< -7&&p.z> -20&&p.z<16&&p.y<3.5f:
        chapter==2?(p.z> -14&&p.z<32&&p.y<4||p.z>48&&p.z<65&&Abs(p.x)<13&&p.y<8.2f):p.y<4.48f&&((p.z>=-35&&p.z<=-15&&Abs(p.x)<16)||(p.z>=54&&p.z<=64&&Abs(p.x)<10));
    void InitWeather(Transform[] level){
        speech=gameObject.AddComponent<AudioSource>();speech.priority=5;
        rainMix=Loop("Squall",.13f);insideMix=Loop("OnTin",0);motorMix=Loop("Dynamos",0,true);
        motorMix.transform.position=ballast.position;motorMix.minDistance=1.92f;
        sun=RenderSettings.sun;
        vents=System.Array.FindAll(level,t=>t.name=="Vent");
        fork=Line(transform,new Color(3.1f,4.7f,6,.86f),.19f);
        branch=Line(transform,new Color(2,3.5f,5,.65f),.076f);
        fork.enabled=branch.enabled=false;
        drops=Particles("Squall",flare,true,0);
        var renderer=drops.GetComponent<ParticleSystemRenderer>();
        renderer.velocityScale=.017f;renderer.lengthScale=1;
        pipeline=UniversalRenderPipeline.asset;
        if(pipeline){oldScale=pipeline.renderScale;oldDistance=pipeline.shadowDistance;}
        quality=automatic?0:Clamp(PlayerPrefs.GetInt("Video",0),0,2);
        if(automatic&&HasArg("-fast"))quality=2;
        if(automatic&&HasArg("-balanced"))quality=1;
        ConfigureVideo();
    }
    void ConfigureVideo(){
        if(pipeline){
            pipeline.renderScale=quality==0?1:quality==1?.87f:.74f;
            pipeline.shadowDistance=quality==0?85:quality==1?58:34;
        }
        var data=view.GetUniversalAdditionalCameraData();
        data.antialiasing=quality==2?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if(reflection){
            mirror.targetTexture=null;reflection.Release();Destroy(reflection);
        }
        int wide=quality==0?928:quality==1?640:128;
        reflection=new RenderTexture(wide,wide*9/16,24,RenderTextureFormat.DefaultHDR);
        mirror.targetTexture=reflection;Shader.SetGlobalTexture("_Mirror",reflection);
        Shader.SetGlobalFloat("_DeckMirror",quality==2?0:1);
        mirror.enabled=quality!=2;
        shadowTick=0;
        CameraGrade(mode==Mode.Film);
    }
    void FreeWeather(){
        if(pipeline){pipeline.renderScale=oldScale;pipeline.shadowDistance=oldDistance;}
        Shader.SetGlobalFloat("_Squall",0);
    }
    void Lightning(){
        Vector3 top=V(Random.value>.5f?61:-69,65,116);
        Vector3 bottom=V(top.x-25,-4,143);
        void Arc(LineRenderer l,Vector3 start,Vector3 end,int sections){
            l.enabled=true;l.positionCount=sections+1;
            for(int i=0;i<=sections;i++){
                float t=(float)i/sections;
                var noise=i==0||i==sections?Vector3.zero:Random.insideUnitSphere*2.63f;
                l.SetPosition(i,Vector3.Lerp(start,end,t)+noise);
            }
        }
        Arc(fork,top,bottom,27);Arc(branch,fork.GetPosition(13),bottom+V(29,12,4),14);
        rumble=Random.Range(1.07f,2.1f);flashTime=.35f;boltDelay=Random.Range(12,23);
    }
    void WeatherTick(){
        if(Dt<=0)return;
        float wanted=mode==Mode.Brief?.27f:Done?.047f:Open?1:flags>0?.94f:archive?.62f:.32f;
        if(chapter!=0)wanted=chapter==1?.39f+.13f*Sin(Time.time*.094f):.035f+.033f*Sin(Time.time*.081f);
        gust=Sin(.61f*Time.time+.8f*Sin(.32f*Time.time))*.64f+.36f*Sin(1.53f*Time.time);
        wanted=Clamp01(wanted*(1+.13f*gust));
        storm=Damp(storm,wanted,Done?.21f:.32f);
        bool inside=UnderRoof(Eye);
        if(storm>.52f){
            boltDelay-=Dt;
            if(boltDelay<=0)Lightning();
        }
        if(rumble>0){
            rumble-=Dt;
            if(rumble<=0){Sound("Thunder",inside?.25f:.47f);thunderMask=2.35f;}
        }
        flashTime=Max(0,flashTime-Dt);
        float glow=reduceFlash?0:SmoothStep(0,1,flashTime/.35f);
        fork.enabled=branch.enabled=!reduceFlash&&flashTime>.06f;
        sun.intensity=Lerp(3.62f,.9f,storm)+glow*3;
        sun.color=Color.Lerp(new Color(1,.67f,.39f),new Color(.65f,.82f,1),Clamp01(storm+glow));
        RenderSettings.fogDensity=.0061f+storm*.0073f;
        RenderSettings.fogColor=Color.Lerp(new Color(.66f,.66f,.72f),new Color(.33f,.439f,.53f),storm)+Color.white*(glow*.14f);
        Shader.SetGlobalFloat("_Squall",storm);
        Shader.SetGlobalFloat("_SkyFire",glow);SeaLight();
        rainMix.volume=Damp(rainMix.volume,(inside?.033f:.045f+storm*.31f)*effectsMix,4);
        ambience.volume=Damp(ambience.volume,(inside?.068f:.34f)*effectsMix,3.7f);
        insideMix.volume=Damp(insideMix.volume,(inside?.11f+.28f*storm:0)*effectsMix,5);
        motorMix.volume=Damp(motorMix.volume,(chapter==1?0:chapter==2?.72f:pumps?.59f:.18f)*effectsMix,2);
        motorMix.transform.position=chapter==2?V(0,1,14):ballast.position;
        motorMix.pitch=Damp(motorMix.pitch,pumps?1.22f:.75f,2);
        drizzle+=Min(.052f,Dt)*(quality==2?640:quality==1?1250:2000)*storm;
        var side=view.transform.right;
        while(drizzle>=1){
            drizzle-=1;
            var p=Eye+Face*Random.Range(1.3f,17)+side*Random.Range(-10f,11f)+up*Random.Range(-.7f,9.5f);
            if(UnderRoof(V(p.x,chapter==2?5:1,p.z))||p.y<.04f)continue;
            var velocity=V(-3.7f-2.28f*storm-2.1f*gust,-16.4f,.87f+gust);
            float limit=chapter==2&&p.z> -14?4:chapter==0&&p.z>=71?1.77f:0;
            float life=Min(.7f,(p.y-limit)/16.4f);
            if(life>.025f)Emit(drops,p,velocity,new Color(.73f,.86f,1,Random.Range(.16f,.38f)),Random.Range(.021f,.046f),life);
        }
        ventBudget+=Dt*11;
        if(ventBudget>=1){
            ventBudget%=1;
            foreach(var vent in vents){
                if((vent.position-Eye).sqrMagnitude>3600||vent.position.y<3&&pumps)continue;
                bool roof=vent.position.y>3;
                Emit(haze,vent.position+Random.insideUnitSphere*.12f,roof?V(-2.1f-1.5f*gust,2,.2f):V(-1,.95f,.09f),
                    new Color(.51f,.76f,.91f,.17f),roof?3.3f:1.52f,roof?2.8f:1.5f);
            }
        }
    }
    void VideoInput(){
        if(!automatic){
            if(Pressed(Key.F3))stats=!stats;
            if(Pressed(Key.F2)){
                quality=(quality+1)%3;ConfigureVideo();PlayerPrefs.SetInt("Video",quality);
                if(mode==Mode.Live)Radio("Графика   /   "+presets[quality],"СИСТЕМА",2);
            }
        }
        fpsClock+=Time.unscaledDeltaTime;fpsFrames++;
        if(fpsClock>.5f){displayFPS=fpsFrames/fpsClock;fpsClock=0;fpsFrames=0;}
    }
}
