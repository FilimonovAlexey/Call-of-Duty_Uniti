using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    // QA driver is dormant unless the player is launched with -inspectStation.
    bool simulate;
    float autoYaw,autoPitch;
    bool autoJump,autoSprint,autoAim,autoFire,autoThrow,autoReload,autoPulse,autoInteract;
    Vector2 autoMove;
    
    string shotsPath;
    IEnumerator Capture(string name){
        if(benchmark||simulate||HasArg("-noShots"))yield break;
        // A hidden player has no presentable back buffer. Include the UI in
        // diagnostic shots. Gallery pictures keep the real HUD on the display only.
        bool withoutHud=HasArg("-gallery")&&mode!=Mode.Brief;
        canvas.renderMode=withoutHud?RenderMode.ScreenSpaceOverlay:RenderMode.ScreenSpaceCamera;
        if(!withoutHud){canvas.worldCamera=view;canvas.planeDistance=.025f;}
        var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        view.targetTexture=target;
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        if(quality!=2)mirror.Render();
        view.Render();
        var prev=RenderTexture.active;RenderTexture.active=target;
        var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);frame.Apply();
        File.WriteAllBytes(shotsPath+name+".png",frame.EncodeToPNG());
        RenderTexture.active=prev;view.targetTexture=null;target.Release();
        Destroy(frame);Destroy(target);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        yield return null;
        yield return null;

        Debug.Log("FRAME "+name+" "+Location+" hp="+hp+" kills="+kills+" flags="+flags);
        
        yield return null;
    }
    IEnumerator Inspect()
    {
        shotsPath=Directory.GetParent(Application.dataPath).Parent.FullName+"/Shots/";
        if(HasArg("-gallery"))shotsPath+="Marine/";
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-reverse")>=0)shotsPath+="Reverse/";
        if(HasArg("-veteran"))shotsPath+="Veteran/";
        if(HasArg("-tour")||HasArg("-campaign"))shotsPath+=HasArg("-east")?"East/":"Voyage/";
        Directory.CreateDirectory(shotsPath);
        benchmark=HasArg("-benchmark");simulate=HasArg("-simulate");
        Application.targetFrameRate=simulate?-1:90;
        if(simulate){
            Time.captureFramerate=45;
            QualitySettings.vSyncCount=0;
            view.enabled=false;
        }
        Random.InitState(HasArg("-seed2")?47:HasArg("-seed3")?167:97);
        yield return new WaitForSeconds(1.3f);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gear")<0)yield return Capture("01-Menu");
        Veteran=HasArg("-veteran");
        if(HasArg("-sample")){yield return SamplePerformance();yield break;}
        if(HasArg("-gallery")){yield return MarineGallery();yield break;}
        if(HasArg("-checks")){yield return SmokeChecks();yield break;}
        if(HasArg("-tour")){yield return Voyage();yield break;}
        NewRun();
        if(HasArg("-gear")){
            EndMovie();ResetPilot(V(0,.04f,-4),0);
            yard=archive=true;
            yield return InspectGear();Application.Quit();yield break;
        }
        if(HasArg("-reverse")||HasArg("-skip"))EndMovie();
        else {
            yield return new WaitForSeconds(2.2f);yield return Capture("15-Approach");
            yield return new WaitForSeconds(3.56f);yield return Capture("16-Block");
            while(mode==Mode.Film)yield return null;
        }
        yield return Capture("17-Intake");
        yield return ServiceTrial();
        if(!yard||mode!=Mode.Live){
            Debug.LogError("INTAKE FAILED "+mode+" "+Location);
            yield return Capture("Blocked");Application.Quit();yield break;
        }
        autoYaw=autoPitch=0;autoMove=Vector2.zero;autoSprint=autoFire=autoAim=autoInteract=false;
        // Don't stand still in a live firefight to pose for screenshots during a
        // headless route. Use unscaled waits so a death never hangs a photo pass.
        if(!simulate&&!HasArg("-noShots")){
            if(rounds<current.capacity){autoReload=true;yield return null;autoReload=false;yield return new WaitForSecondsRealtime(2.36f);}
            yield return new WaitForSecondsRealtime(.45f);
            yield return Capture("02-Deck");
            autoAim=true;autoPitch=-5;autoYaw=-3;
            yield return new WaitForSecondsRealtime(.47f);
            yield return Capture("03-Sight");
            autoAim=false;autoPitch=0;autoYaw=0;autoFire=true;
            yield return new WaitForSecondsRealtime(.21f);
            autoFire=false;autoReload=true;yield return null;autoReload=false;
            yield return new WaitForSecondsRealtime(.61f);
            yield return Capture("04-Reload");
            yield return new WaitForSecondsRealtime(1.18f);
            if(mode!=Mode.Live){Debug.LogError("DECK PHOTO FAILED "+mode);Application.Quit(1);yield break;}
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-quick")>=0){Application.Quit();yield break;}
        SetMode(Mode.Map);yield return Capture("05-Map");
        SetMode(Mode.Paused);yield return Capture("14-Pause");SetMode(Mode.Live);
        var pts=new[]{
            V(.64f,0,10),V(-1,0,15),V(-9.97f,0,16.97f),V(-10.69f,0,21.44f),V(-15,0,24.8f),
            V(-13,0,23),V(-8,0,21.23f),V(-2,0,24),V(6,0,25),V(13,0,26),
            V(14,0,29),V(18.4f,0,31.2f),V(18.9f,0,34.7f),V(15.1f,0,39.4f),
            V(12,0,40.7f),V(9,0,43),V(2.1f,0,46.2f),V(1.25f,0,50.54f),V(0,0,55.67f),V(1.39f,0,58.6f),
            V(0,0,61.5f),V(0,0,66),V(0,0,73),V(0,0,82.6f)
        };
        bool reverse=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-reverse")>=0;
        int a=4,b=13,relay=19;
        if(reverse){
            pts=new[]{
                V(.64f,0,10),V(-1,0,15),V(-1,0,22),V(2,0,24),V(6,0,25),V(13,0,26),
                V(14,0,29),V(18.4f,0,31.2f),V(18.9f,0,34.7f),V(15.1f,0,39.4f),
                V(18.9f,0,34.7f),V(18.4f,0,31.2f),V(14,0,29),V(13,0,26),V(6,0,25),
                V(-2,0,24),V(-8,0,21.23f),V(-10.69f,0,21.44f),V(-15,0,24.8f),
                V(-13,0,23),V(-8,0,21.23f),V(-2,0,24),V(-2.5f,0,31),V(-1.2f,0,36),
                V(-3.92f,0,39),V(-3.81f,0,43.9f),V(2.1f,0,46.2f),V(1.25f,0,50.54f),
                V(0,0,55.67f),V(1.39f,0,58.6f),V(0,0,61.5f),V(0,0,66),V(0,0,73),V(0,0,82.6f)
            };
            a=18;b=9;relay=29;
        }
        int n=0,frame=0;
        float start=Time.realtimeSinceStartup;
        autoThrow=true;
        yield return null;autoThrow=false;
        bool restored=false,linkShot=false;
        bool[] snapped=new bool[6];
        while(Time.realtimeSinceStartup-start<155&&mode==Mode.Live){
            frame++;
            if(frame%160==0)Debug.Log($"ROUTE {n} {Location}  {kills} kills  {rounds}/{reserve} ammo  {flags} flags  {download} signal  {hp} hp");
            if(!restored&&flags==(reverse?2:1)){
                grace=0;Hurt(500,Eye);if(mode!=Mode.Down)Debug.LogError("Death transition failed");
                Begin(true);restored=true;
                Debug.Log("CHECKPOINT_TEST "+flags+" "+Location);
            }
            Vector3 to=pts[n]-Location;to.y=0;
            bool wait=n==a&&!Off(0)||n==b&&!Off(1)||n==relay&&!Done;
            if(!wait&&to.magnitude<.56f&&n<pts.Length-1){n++;continue;}
            var nearest=swarm.Where(d=>d!=linked&&d.hp>0&&!Physics.Linecast(Eye,d.t.position,Walls)&&Vector3.Distance(Eye,d.t.position)<30).OrderBy(d=>(d.t.position-Eye).sqrMagnitude).FirstOrDefault();
            autoInteract=wait&&near>=0&&near<3&&!waitRelease;
            autoJump=to.magnitude>1&&player.velocity.sqrMagnitude<2&&frame%30==0&&nearest==null;autoSprint=true;autoFire=autoAim=autoPulse=false;
            Vector3 gaze=to;
            Vector3 man=Vector3.zero;
            float nearSoldier=33;
            foreach(var g in patrols){
                if(g.life<=0)continue;
                Vector3 center=g.Center;
                if(Physics.Linecast(Eye,center,Walls))center=g.head.position+up*.12f;
                float range=(center-Eye).magnitude;
                if(range>=nearSoldier||Physics.Linecast(Eye,center,Walls))continue;
                nearSoldier=range;man=center-Eye;
            }
            if(man!=Vector3.zero&&(nearest==null||captured>0&&nearSoldier<Vector3.Distance(Eye,nearest.t.position))){
                gaze=man;autoAim=autoFire=true;autoSprint=false;autoJump=false;
            }else if(nearest!=null){
                gaze=nearest.t.position-Eye;autoAim=autoFire=true;autoSprint=false;autoPulse=gaze.magnitude<14;
                if(n==0&&emp<=0&&gaze.magnitude>=14){autoFire=autoAim=false;autoSprint=true;}
                if(captured==0&&!nearest.heavy&&n<4&&(nearest.stun>.83f||emp<=0&&gaze.magnitude<14)){
                    autoFire=false;autoInteract=true;
                }
            }else if(wait&&to.magnitude<.60f)gaze=terms[n==a?0:n==b?1:2].position+up*1.4f-Eye;
            if(gaze.magnitude>.03f){
                autoYaw=Atan2(gaze.x,gaze.z)*Rad2Deg;
                autoPitch=-Asin(gaze.normalized.y)*Rad2Deg;
            }
            Vector3 planar=Quaternion.Euler(0,-autoYaw,0)*to;
            autoMove=to.magnitude<.38f||autoAim?Vector2.zero:Vector2.ClampMagnitude(new Vector2(planar.x,planar.z),1);
            // Use the quiet part of the defense to reload before crossing the exposed ramp.
            autoReload=Defending&&download>.72f&&download<.89f&&rounds<18&&!autoFire;
            if(Defending&&jammer.gameObject.activeSelf){
                if(HasArg("-close"))ShutDoor();
                else if(!autoAim&&HasArg("-antenna")){
                    Vector3 v=jammer.position-Eye;
                    autoYaw=Atan2(v.x,v.z)*Rad2Deg;autoPitch=-Asin(v.normalized.y)*Rad2Deg;
                    autoAim=autoFire=true;
                }
            }
            if(!linkShot&&linked!=null){linkShot=true;yield return Capture("13-Override");}
            int image=n==a?0:n==b?1:n==relay?2:n==relay+3?3:n==relay+4?4:n==1?5:-1;
            if(image>=0&&!snapped[image]&&(to.magnitude<1.1f||autoFire||image==3)){
                snapped[image]=true;yield return Capture(new[]{"06-A","07-B","08-Comms","09-Helipad","10-Evac","11-Combat"}[image]);
            }
            yield return null;
        }
        if(mode==Mode.Film){
            yield return new WaitForSeconds(1.49f);yield return Capture("23-Rescue");
            yield return new WaitForSeconds(2.88f);yield return Capture("24-Departure");
            while(mode==Mode.Film)yield return null;
        }
        Debug.Log($"RESULT {mode} {Location} kills={kills} flags={flags} shots={shots} hits={hits} seconds={run:F1} route={n} frames={frame} checkpoint={restored} linked={captured} soldiers={personnel} covers={coverMoves} radio={radioCalls} flanks={flanks} intercepted={ambushed} archive={archive} pumps={pumps} broken={broken} cutSignal={cutSignal} shutter={shutter} phase={phaseTwo} profile={quality} veteran={Veteran} avgFPS={frame/(Time.realtimeSinceStartup-start):F1}");
        if(HasArg("-close")&&!shutter||HasArg("-antenna")&&!cutSignal||!phaseTwo)Debug.LogError("DEFENSE FAILED");
        if(mode!=Mode.Clear||!archive||pumps==SkipPumps||broken==0||!restored||flags!=7)Debug.LogError("MISSION CHECK FAILED");
        yield return new WaitForSecondsRealtime(.3f);yield return Capture("12-Final");
        if(HasArg("-campaign")&&mode==Mode.Clear){yield return Voyage();yield break;}
        yield return new WaitForSecondsRealtime(.17f);
        Application.Quit();
    }

    static bool HasArg(string flag)=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),flag)>=0;
    bool SkipPumps=>HasArg("-skipPumps")||(!HasArg("-rescue")&&HasArg("-reverse"));
    IEnumerator ServiceTrial(){
        bool reverse=SkipPumps;
        var path=reverse?new[]{V(-11,0,-42),V(-11,0,-37.5f),V(-11,0,-30),V(-10.45f,0,-25.65f),
            V(-10.45f,0,-30),V(0,0,-30),V(0,0,-13),V(0,0,-5.1f)}
            :new[]{V(0,0,-35.93f),V(0,0,-30),V(-10.45f,0,-30),V(-10.45f,0,-25.65f),
            V(-6,0,-25.35f),V(0,0,-25.1f),V(10.45f,0,-25.65f),V(0,0,-25.1f),V(0,0,-13),V(0,0,-5.1f)};
        int n=0,frames=0;
        bool interior=false,glass=false,valves=false,film=false;
        float deadline=Time.realtimeSinceStartup+66;
        while(n<path.Length&&Time.realtimeSinceStartup<deadline){
            if(mode==Mode.Film){
                if(!film){
                    film=true;autoFire=autoInteract=false;autoMove=Vector2.zero;
                    if(reverse)EndMovie();
                    else{
                        yield return new WaitForSeconds(1.01f);yield return Capture("19-Recorder");
                        yield return new WaitForSeconds(4.82f);yield return Capture("20-Pump");
                    }
                }
                yield return null;continue;
            }
            if(mode!=Mode.Live)break;
            Vector3 travel=path[n]-Location;travel.y=0;
            if(frames++%155==0)Debug.Log($"SERVICE {n} {Location} archive={archive} pump={pumps} cover={broken} hp={hp} use={near}");
            bool atGoal=n==3&&!archive||!reverse&&n==6&&!pumps;
            Vector3 look=atGoal&&travel.magnitude<.7f?(n==3?recorder:ballast).position+up*1.27f-Eye:travel;
            autoFire=autoAim=autoInteract=false;
            autoSprint=true;
            float nearest=28;
            foreach(var g in patrols){
                if(g.life<=0)continue;
                Vector3 v=g.Center-Eye;
                if(v.magnitude>nearest||Physics.Linecast(Eye,g.Center,Walls))continue;
                nearest=v.magnitude;look=v;autoFire=autoAim=true;
            }
            bool breakIt=reverse&&n==1||!reverse&&(n==4||n==5);
            if(!autoFire&&breakIt&&travel.magnitude<.55f){
                foreach(var b in panels){
                    if(!b.t.gameObject.activeSelf)continue;
                    var diff=b.t.position-Location;
                    if(diff.magnitude>(reverse?4:4.72f)||!reverse&&diff.x<0)continue;
                    look=b.t.position+up*1.35f-Eye;autoFire=true;break;
                }
            }
            if(!autoFire&&travel.magnitude<.45f){
                if(atGoal)autoInteract=true;
                else{n++;continue;}
            }
            if(look.sqrMagnitude>.001f){
                autoYaw=Atan2(look.x,look.z)*Rad2Deg;
                autoPitch=-Asin(look.normalized.y)*Rad2Deg;
            }
            autoSprint=!autoFire&&travel.magnitude>1.75f;
            Vector3 local=Quaternion.Euler(0,-autoYaw,0)*travel;
            autoMove=travel.magnitude<.35f||autoFire?Vector2.zero:Vector2.ClampMagnitude(new Vector2(local.x,local.z),1);
            if(!interior&&n==1&&Location.z> -34){interior=true;yield return Capture("18-Corridor");}
            if(!glass&&breakIt&&autoFire&&!autoAim){glass=true;yield return Capture("21-Breach");}
            if(!valves&&pumps){
                valves=true;yield return Capture("22-Reserve");
                // Roundtrip through the same payload used by the live PlayerPrefs save.
                saved=JsonUtility.FromJson<Record>(JsonUtility.ToJson(saved));Resume();
                if(!archive||!pumps||broken==0)Debug.LogError("Checkpoint persistence failed");
                Debug.Log($"RECOVERED pumps={pumps} broken={broken} at={Location}");
            }
            yield return null;
        }
        Debug.Log($"SERVICE END {mode} {Location} yard={yard} archive={archive} pumps={pumps} broken={broken}");
    }

    IEnumerator InspectGear(){
        shotsPath=Directory.GetParent(Application.dataPath).Parent.FullName+"/Shots/Gear/";
        Directory.CreateDirectory(shotsPath);
        foreach(var d in swarm)Destroy(d.t.gameObject);
        swarm.Clear();ClearSquad();
        Sentry(Role.Rifle,0,1);Sentry(Role.Heavy,-3,3);Sentry(Role.Marksman,3,3);
        grace=55;
        autoPitch=4;
        yield return new WaitForSeconds(.17f);
        yield return Capture("01-Squad");
        yield return new WaitForSeconds(1.1f);
        yield return Capture("02-Contact");
        ClearSquad();autoPitch=2;noticeTime=0;
        int mask=0;
        for(int i=0;i<4;i++){
            if(i!=0)ChangeTo(i);
            yield return new WaitForSeconds(.56f);
            yield return Capture("Kit"+i);
            autoAim=true;yield return new WaitForSeconds(.35f);
            yield return Capture("ADS"+i);
            autoFire=true;yield return null;yield return null;autoFire=autoAim=false;
            yield return new WaitForSeconds(current.delay+.13f);
            if(rounds<current.capacity&&slot==i)mask|=1<<i;
            autoReload=true;yield return null;yield return null;autoReload=false;
            yield return new WaitForSeconds(current.change*.33f);yield return Capture("Reload"+i);
            yield return new WaitForSeconds(current.change*.85f);
            if(rounds==current.capacity&&slot==i)mask|=16<<i;
        }
        ChangeTo(0);yield return new WaitForSeconds(.55f);
        grip=magnify=quiet=true;Fittings();autoPitch=0;
        yield return new WaitForSeconds(.32f);yield return Capture("Custom");
        autoAim=true;yield return new WaitForSeconds(.42f);yield return Capture("Lens");
        autoAim=false;rounds=1;autoFire=true;yield return null;yield return null;autoFire=false;
        yield return new WaitForSeconds(1.83f);yield return Capture("Empty");
        yield return new WaitForSeconds(.6f);
        bool full=rounds==current.capacity;
        ResetPilot(V(-2,.03f,8.13f),0);yield return new WaitForSeconds(.12f);
        bool vaulted=TryVault(Vector3.forward);yield return new WaitForSeconds(.56f);
        Vector3 landing=Location;
        bool climbed=vaulted&&landing.y>.7f;
        autoSprint=true;autoMove=Vector2.up;yield return new WaitForSeconds(.31f);
        yield return Capture("Sprint");
        autoSprint=false;autoMove=Vector2.zero;
        var board=panels.First(b=>!b.glass&&b.t.position.z>0);
        bool solid=board.collider.enabled&&board.collider.gameObject.activeInHierarchy;
        Blast(board.t.position+up*1.37f-Vector3.forward*1.16f,6);
        bool burst=solid&&!board.collider.gameObject.activeInHierarchy;
        RestoreBarriers();Physics.SyncTransforms();
        bool reset=board.collider.gameObject.activeInHierarchy;
        Debug.Log($"BLAST destroyed={burst} restored={reset}");
        if(mask!=255||!full||!climbed||radioCalls==0||coverMoves==0||!burst||!reset)Debug.LogError("Equipment test failed");
        Debug.Log($"GEAR mask={mask} bolt={full} vault={climbed} at={landing} contacts={radioCalls} reposition={coverMoves}");
    }
}





