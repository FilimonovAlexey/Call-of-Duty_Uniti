using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public partial class Operation
{
    AudioSource fx,ambience,music,drums,rotor;
    AudioSource[] voices;
    int voiceIndex;
    readonly Dictionary<string,AudioClip> sounds=new();
    ParticleSystem sparks,haze,streaks;
    Transform[] flames;
    float pressure;
    AudioSource Loop(string id,float volume,bool spatial=false)
    {
        var s=new GameObject(id).AddComponent<AudioSource>();
        s.transform.SetParent(transform,false);s.clip=sounds[id];s.loop=true;
        s.spatialBlend=spatial?1:0;s.volume=volume;s.minDistance=8;s.dopplerLevel=.25f;
        s.Play();return s;
    }
    void Sound(string id,float volume){
        fx.PlayOneShot(sounds[id],volume*effectsMix);
    }
    void At(string id,Vector3 p,float volume,float pitch=1){
        var s=voices[voiceIndex++%voices.Length];
        s.transform.position=p;s.pitch=pitch;s.clip=sounds[id];s.volume=volume*effectsMix;s.Play();
    }
    readonly Light[] flashes=new Light[5];
    readonly LineRenderer[] traces=new LineRenderer[32];
    readonly float[] flashEnd=new float[5],traceEnd=new float[32];
    int flashCursor,traceCursor;
    void Mix(){
        for(int i=0;i<traces.Length;i++)if(traces[i]&&traceEnd[i]<Time.time&&traces[i].enabled)traces[i].enabled=false;
        for(int i=0;i<flashes.Length;i++)if(flashes[i]&&flashEnd[i]<Time.time&&flashes[i].enabled)flashes[i].enabled=false;
        rotor.transform.position=helicopter.position;
        float a=0;
        if(mode==Mode.Live)foreach(var d in swarm)if(d.hp>0&&d.alert&&Vector3.Distance(Eye,d.t.position)<26)a=1;
        if(mode==Mode.Live)foreach(var g in patrols)if(g.life>0&&g.seen)a=1;
        pressure=Damp(pressure,Defending?1:a,1.5f);
        float duck=captionLife>0?.48f:1;
        music.volume=Damp(music.volume,(mode==Mode.Brief?.49f:mode==Mode.Clear?.58f:.29f)*duck*musicMix,2);
        drums.volume=.27f*pressure*duck*musicMix;rotor.volume=(mode==Mode.Brief?.3f:.61f)*duck*effectsMix;
        if(Dt<=0)return;
        fireBudget+=Dt*48;
        if(fireBudget<1)return;
        fireBudget%=1;
        if(chapter==0)foreach(var t in flames){
            var p=t.position;
            float size=2.52f+.63f*Sin(Time.time*9.6f+p.x);
            Emit(sparks,p,V(-1.3f,5,0)+Random.insideUnitSphere,new Color(1,.31f,.036f,.9f),size,.49f);
            Emit(sparks,p,V(-.53f,3,0),new Color(1,.66f,.14f),size*.75f,.38f);
            if(Random.value<.25f)Emit(haze,p+up*1.63f,V(-2.5f,4,1)+Random.insideUnitSphere,new Color(.47f,.32f,.28f,.1f),4.3f,3);
        }
        if(Random.value<.27f)Emit(haze,V(Random.Range(-19f,22f),Random.Range(.1f,.45f),Random.Range(-3,74)),
           V(-1.71f,.22f,.52f),new Color(.61f,.83f,.91f,.067f),Random.Range(3.5f,8.1f),4.3f);
    }
    void InitFX(Transform[] all){
        foreach(var clip in Resources.LoadAll<AudioClip>("Sound"))sounds[clip.name]=clip;
        fx=gameObject.AddComponent<AudioSource>();fx.spatialBlend=0;
        ambience=Loop("Surf",.42f);music=Loop("Undertow",.42f);drums=Loop("Pursuit",0);rotor=Loop("Rotor",.41f,true);
        var list=new List<Transform>();foreach(var t in all)if(t.name=="Flame")list.Add(t);flames=list.ToArray();
        voices=new AudioSource[20];
        for(int i=0;i<voices.Length;i++){
            var s=new GameObject("Spatial sound").AddComponent<AudioSource>();
            s.transform.SetParent(transform,false);s.spatialBlend=1;s.minDistance=6;s.dopplerLevel=0;voices[i]=s;
        }
        sparks=Particles("Ignition",flare,false,0);
        haze=Particles("Vapour",smoke,false,0);
        streaks=Particles("Spray",flare,true,.06f);
    }
    ParticleSystem Particles(string title,Material mat,bool stretched,float gravity)
    {
        var obj=new GameObject(title){layer=10};
        var sys=obj.AddComponent<ParticleSystem>();
        sys.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=sys.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startSpeed=0;main.gravityModifier=gravity;main.maxParticles=2800;
        var emission=sys.emission;emission.enabled=false;
        var shape=sys.shape;shape.enabled=false;
        var rend=sys.GetComponent<ParticleSystemRenderer>();rend.sharedMaterial=mat;
        if(stretched){rend.renderMode=ParticleSystemRenderMode.Stretch;rend.velocityScale=.022f;rend.lengthScale=2.83f;}
        var col=sys.colorOverLifetime;col.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.78f,.25f),new GradientAlphaKey(0,1)});
        col.color=gradient;
        sys.Play();return sys;
    }
    static void Emit(ParticleSystem sys,Vector3 p,Vector3 v,Color c,float size,float lifetime){
        sys.Emit(new ParticleSystem.EmitParams{position=p,velocity=v,startColor=c,startSize=size,startLifetime=lifetime},1);
    }
    void Burst(Vector3 point,Color color,int total)
    {
        for(int i=0;i<total;i++){
            var v=Random.insideUnitSphere*6.35f;
            Emit(streaks,point,v,color,Random.Range(.024f,.105f),Random.Range(.1f,.34f));
        }
        Emit(sparks,point,Vector3.zero,color,.33f,.24f);
        Emit(haze,point,up,new Color(.79f,.7f,.58f,.49f),.74f,.54f);
    }
    void Boom(Vector3 p,float size)
    {
        At("explosionCrunch_001",p,.76f,Random.Range(.86f,1.12f));
        At("lowFrequency_explosion_000",p,.87f,.91f);
        Burst(p,new Color(1,.62f,.19f),48);
        for(int j=0;j<22;j++){
            Vector3 f=Random.insideUnitSphere;
            Emit(sparks,p+f*size*.46f,f*size+up,new Color(1,Random.Range(.21f,.69f),.069f),size*1.5f,.37f);
            Emit(haze,p+f*size,V(-1.3f,1.8f,0)+f,new Color(.62f,.45f,.31f,.38f),size*1.67f,1.61f);
        }
        int id=flashCursor++%flashes.Length;
        var flash=flashes[id];
        if(!flash)flash=flashes[id]=new GameObject("Detonation").AddComponent<Light>();
        flash.enabled=true;flashEnd[id]=Time.time+.109f;
        flash.type=LightType.Point;flash.transform.position=p;flash.color=new Color(1,.32f,.049f);
        flash.range=10*size;flash.intensity=(reduceFlash?18:125)*size;
    }
    LineRenderer Line(Transform parent,Color c,float width){
        var obj=new GameObject("Optical trace"){layer=10};obj.transform.SetParent(parent,false);
        var l=obj.AddComponent<LineRenderer>();l.sharedMaterial=trail;l.startColor=c;l.endColor=c;
        l.widthMultiplier=width;l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;
        l.positionCount=2;return l;
    }
    void Trace(Vector3 a,Vector3 b,Color c,float width,float time){
        int id=traceCursor++%traces.Length;
        var l=traces[id];
        if(!l)l=traces[id]=Line(transform,c,width);
        l.enabled=true;l.startColor=c;l.endColor=c;l.widthMultiplier=width;
        l.SetPosition(0,a);l.SetPosition(1,b);traceEnd[id]=Time.time+time;
    }
}

