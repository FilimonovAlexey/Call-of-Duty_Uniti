using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    readonly List<float> timings=new();
    bool benchmark;
    RenderTexture sampleTarget;
    float measureFrom;
    void Measure(){
        if(!benchmark||mode!=Mode.Live||Time.unscaledTime<measureFrom||simulate)return;
        timings.Add(Time.unscaledDeltaTime*1000);
    }
    void FinishMetric(){
        if(!benchmark||timings.Count<10)return;
        timings.Sort();
        Debug.Log($"BENCH {chapter} {Screen.width}x{Screen.height} gpu={SystemInfo.graphicsDeviceName} cpu={SystemInfo.processorType} memory={SystemInfo.systemMemorySize} preset={quality} count={timings.Count} median={timings[timings.Count/2]:F2} p95={timings[CeilToInt(timings.Count*.95f)-1]:F2} allocatedMB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576}");
        timings.Clear();
    }
    // Repeat the same pan with live AI and full rendering. No screenshots during sampling.
    IEnumerator SamplePerformance(){
        Application.targetFrameRate=144;
        sampleTarget=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        view.enabled=false;view.targetTexture=sampleTarget;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=view;canvas.planeDistance=.025f;
        for(int part=0;part<3;part++){
            for(int preset=0;preset<3;preset++){
                quality=preset;ConfigureVideo();
                for(int i=0;i<3;i++){
                    Random.InitState(97);
                    saved=new Record{version=2,chapter=part,access=true,archive=part==0,yard=part==0,
                        pumps=true,posts=new(),cleared=new()};
                    Resume();
                    ResetPilot(part==0?V(0,.07f,-4):part==1?V(0,.07f,-39):V(11.7f,4.08f,-11),0);
                    measureFrom=Time.unscaledTime+1.5f;
                    grace=12;storm=part==0?.86f:part==1?.37f:.025f;
                    autoMove=Vector2.zero;
                    for(float t=0;t<6;t+=Dt){
                        autoYaw=28*Sin((t-1.5f)*PI*.44f)-(part==2?17:0);
                        autoPitch=-3*Cos(t*2);
                        autoFire=t>2&&t<4;autoAim=t>3.1f&&t<4;
                        yield return null;
                    }
                    autoAim=autoFire=false;FinishMetric();
                    if(i==0){
                        var previous=RenderTexture.active;RenderTexture.active=sampleTarget;
                        var patch=new Texture2D(64,64,TextureFormat.RGB24,false);
                        patch.ReadPixels(new Rect(Screen.width/2-32,Screen.height/2-32,64,64),0,0);
                        int min=766,max=-1;
                        foreach(var c in patch.GetPixels32()){
                            int sum=c.r+c.g+c.b;min=Min(min,sum);max=Max(max,sum);
                        }
                        RenderTexture.active=previous;Destroy(patch);
                        if(max-min<8){Debug.LogError("FAILED blank benchmark image");Application.Quit(1);yield break;}
                        Debug.Log($"DRAWN {part} preset={preset} sample={min}-{max}");
                    }
                }
            }
        }
        view.targetTexture=null;sampleTarget.Release();Destroy(sampleTarget);sampleTarget=null;
        Debug.Log("PROFILE COMPLETE");
        Application.Quit();
    }
    IEnumerator SmokeChecks(){
        int failures=0;
        void Check(bool result,string test){
            if(result)Debug.Log("VERIFY "+test);else{Debug.LogError("FAILED "+test);failures++;}
        }
        yield return Capture("Main");
        settings=true;yield return Capture("Options");settings=false;
        chaptersOpen=true;yield return Capture("Chapters");chaptersOpen=false;
        const string legacy="{\"archive\":true,\"yard\":true,\"flags\":1,\"broken\":2,\"pumps\":true,\"cleared\":[]}";
        saved=JsonUtility.FromJson<Record>(legacy);
        RequestNew();yield return Capture("Confirm");
        Check(confirmReset&&saved!=null&&saved.flags==1,"reset has confirmation");
        confirmReset=false;Resume();
        Check(archive&&yard&&flags==1&&pumps&&broken==2,"1.0 checkpoint");
        Check(!Reach(terms[2],1.35f),"no activation through walls");
        Checkpoint();
        var before=saved;
        SetMode(Mode.Brief);Replay(1);EndMovie();Checkpoint();SetMode(Mode.Brief);
        Check(saved==before&&!replay,"chapter replay keeps campaign");
        Check(chapter==0&&platform.gameObject.activeInHierarchy&&!ship.gameObject.activeInHierarchy&&!cape.gameObject.activeInHierarchy,"exclusive world");
        Replay(2);EndMovie();
        var dummy=new Guard{root=new GameObject("Probe").transform};
        dummy.root.position=V(0,0,29);
        routes.Navigate(dummy,V(0,4,46),false,patrols);
        Check(dummy.goal.y>3.8f&&dummy.path.Count>0,"AI climbs internal gangway");
        dummy.root.position=V(12,4,-8);
        routes.Navigate(dummy,V(12,0,-29),false,patrols);
        Check(dummy.goal.y<.25f&&dummy.path.Count>0,"AI descends external ramp");
        Check(routes.Snap(V(1,4,18)).y>3.8f&&routes.Snap(V(1,0,18)).y<.25f,"overlapping floors");
        Destroy(dummy.root.gameObject);
        ResetPilot(V(10,4.06f,11),0);
        Deploy(10,6,16);
        aimed=swarm[swarm.Count-1];Link();DroneCommand(Order.Scan);
        linked.delay=0;Escort(linked);
        Check(order==Order.Scan&&linked.delay<=0,"recon holds fire");
        DroneCommand(Order.Cover);
        Check(order==Order.Cover&&Vector3.Distance(sector,Eye)>2,"sector assignment");
        UseDrone();
        Check(stage==1&&linked.friendly==0&&!shutterDoor.gameObject.activeSelf,"drone relay");
        SetMode(Mode.Brief);Replay(0);EndMovie();
        archive=yard=true;pumps=false;flags=3;Checkpoint();Begin(true);
        ResetPilot(V(1.39f,.044f,58.6f),0);near=Relay;hold=1;
        Mission(true);Check(waitRelease&&warned&&!Off(2),"pump choice blocks continuous input");
        Mission(false);hold=1;Mission(true);
        Check(Off(2),"intentional second input");
        download=.2999f;Mission(false);Physics.SyncTransforms();
        Check(jammer.gameObject.activeSelf&&Physics.Linecast(Eye,jammer.position,out var h,Targets)&&h.transform.IsChildOf(jammer),"scrambler line of sight");
        ShutDoor();Check(shutter,"shutter");
        SetMode(Mode.Brief);Replay(1);EndMovie();UnlockCape(0);
        ResetPilot(V(10,.05f,43),0);Physics.SyncTransforms();
        Check(Physics.Linecast(Eye,breaker.position,out var b,Targets)&&b.transform.IsChildOf(breaker),"remote sabotage");
        Sabotage();Check(stage==2,"isolator");
        for(int i=0;i<3;i++){
            SetMode(Mode.Brief);Replay(i);EndMovie();
            Check(fittings.Length>0&&fittings.Length<=32,"fixture mask capacity "+i);
            int kinds=0;
            foreach(var f in fittings){
                if((kinds&(1<<(int)f.kind))!=0)continue;
                kinds|=1<<(int)f.kind;
                BreakFitting(f);
                Check(f.Broken&&(!f.lamp||!f.lamp.enabled)&&!f.GetComponent<Collider>().enabled,"trip "+i+" "+f.kind);
            }
            int m=DamageMask();
            Check(kinds==7&&m!=0,"fixture types "+i);
            RestoreFittings(0);Check(DamageMask()==0,"intact "+i);
            RestoreFittings(m);Check(DamageMask()==m,"restored damage "+i);
        }
        Debug.Log("RIG failures="+failures);
        yield return null;
        Application.Quit(failures);
    }
}
