using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    // QA driver is dormant unless the player is launched with -inspectStation.
    float autoYaw,autoPitch;
    bool autoJump,autoSprint,autoAim,autoFire,autoThrow,autoReload,autoPulse,autoInteract;
    Vector2 autoMove;
    
    string shotsPath;
    IEnumerator Capture(string name){
        var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        view.targetTexture=target;
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();mirror.Render();view.Render();var prev=RenderTexture.active;RenderTexture.active=target;
        var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
        frame.Apply();File.WriteAllBytes(shotsPath+name+".png",frame.EncodeToPNG());
        RenderTexture.active=prev;view.targetTexture=null;target.Release();
        Destroy(frame);Destroy(target);
        yield return null;
        yield return null;

        Debug.Log("FRAME "+name+" "+Location+" hp="+hp+" kills="+kills+" flags="+flags);
        
        yield return null;
    }
    IEnumerator Inspect()
    {
        shotsPath=Directory.GetParent(Application.dataPath).Parent.FullName+"/Shots/";
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-reverse")>=0)shotsPath+="Reverse/";
        Directory.CreateDirectory(shotsPath);
        Application.targetFrameRate=90;
        Random.InitState(97);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return Capture("01-Menu");
        Veteran=false;NewRun();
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
        while(Time.realtimeSinceStartup-start<84&&mode==Mode.Live){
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
            autoInteract=wait&&near>=0&&near<3;
            autoJump=to.magnitude>1&&player.velocity.sqrMagnitude<2&&frame%30==0&&nearest==null;autoSprint=true;autoFire=autoAim=autoPulse=false;
            Vector3 gaze=to;
            if(nearest!=null){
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
            if(!linkShot&&linked!=null){linkShot=true;yield return Capture("13-Override");}
            int image=n==a?0:n==b?1:n==relay?2:n==relay+3?3:n==relay+4?4:n==1?5:-1;
            if(image>=0&&!snapped[image]&&(to.magnitude<1.1f||autoFire||image==3)){
                snapped[image]=true;yield return Capture(new[]{"06-A","07-B","08-Comms","09-Helipad","10-Evac","11-Combat"}[image]);
            }
            yield return null;
        }
        Debug.Log($"RESULT {mode} {Location} kills={kills} flags={flags} shots={shots} hits={hits} seconds={run:F1} route={n} frames={frame} checkpoint={restored} linked={captured}");
        yield return new WaitForSecondsRealtime(1.7f);yield return Capture("12-Final");
        yield return new WaitForSecondsRealtime(.34f);
        Application.Quit();
    }
}





