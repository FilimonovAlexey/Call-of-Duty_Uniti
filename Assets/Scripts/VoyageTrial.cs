using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Runs the same controller, interaction checks, shot traces and campaign saves as manual play.
public partial class Operation
{
    bool Alternate=>HasArg("-east");
    IEnumerator Voyage(){
        if(HasArg("-cold")){
            if(saved==null){Debug.LogError("SAVE FAILED");Application.Quit(1);yield break;}
            Resume();
            Debug.Log($"SAVE loaded chapter={chapter} stage={stage} lane={lane} crew={pumps} codes={frequencies}");
        }else if(mode==Mode.Clear)ContinueCampaign();
        else{
            chapter=HasArg("-ship")?2:1;
            pumps=!HasArg("-lost");frequencies=chapter==2&&!HasArg("-cut");
            saved=new Record{version=2,chapter=chapter,pumps=pumps,access=pumps,frequencies=frequencies,veteran=Veteran,cleared=new(),posts=new()};
            Resume();PlayMovie(1);
        }
        for(;;){
            int part=chapter;
            autoReload=false;autoMove=Vector2.zero;autoPitch=autoYaw=0;autoJump=autoThrow=autoAim=autoFire=autoInteract=autoPulse=autoSprint=false;
            if(mode==Mode.Film){
                if(HasArg("-skip"))EndMovie();
                else{
                    yield return new WaitForSeconds(1.92f);yield return Capture("Intro"+part);
                    yield return new WaitForSeconds(4.4f);yield return Capture("Landing"+part);
                    while(mode==Mode.Film)yield return null;
                }
            }
            yield return new WaitForSeconds(.13f);
            yield return Capture("Spawn"+part);
            if(HasArg("-views")){
                SetMode(Mode.Map);yield return Capture("Map"+part);SetMode(Mode.Live);
                if(chapter==1){nightVision=true;yield return Capture("NVG");nightVision=false;}
            }
            var path=new List<(Vector3 p,int task)>();
            void Go(float x,float z,int task=-1)=>path.Add((V(x,0,z),task));
            if(chapter==1){
                if(stage==0){
                    if(Alternate){
                        Go(12,-39);Go(12,-33);Go(12,-24);Go(12,-14);Go(12,0);Go(12,6.3f,1);
                    }else{
                        if(!access){Go(9,-37);Go(9,-32.7f,4);Go(0,-34);}
                        Go(-12,-39);Go(-12,-23);Go(-12,-10);Go(-12,6.3f,0);
                    }
                }
                if(stage<=1){
                    if(!frequencies){
                        Go(lane==1||Alternate?10:-10,6);Go(lane==1||Alternate?10:-10,17);
                        Go(0,17);Go(0,24);
                        if(!HasArg("-cut")){Go(0,32);Go(-12,33);Go(-12,35.4f,2);}
                    }
                    if(!HasArg("-cut")||frequencies){Go(-5,35);Go(0,35);}
                    Go(0,44);Go(10,46);Go(10,47.2f,3);
                }
                Go(5,46);Go(3,52);Go(3,64);Go(0,68);
            }else{
                if(stage==0){
                    if(Alternate){
                        Go(12,-40);Go(12,-26);Go(12,-12);Go(12,4);Go(12,18);Go(10,22.25f,1);
                    }else{
                        Go(0,-20);Go(0,-5);Go(-2.51f,4);Go(-2.52f,12);Go(2.62f,16);
                        Go(2.62f,23.5f);Go(-2,24.3f,0);
                    }
                }
                if(stage<=1){
                    if(Alternate||lane==1){
                        Go(11,22);Go(12,29);Go(12,43);Go(10,45);Go(0,46);
                    }else{Go(0,24);Go(0,32);Go(0,45);}
                }
                Go(0,51);Go(0,58);
                if(frequencies&&!HasArg("-manual")){Go(-7,58.3f,2);Go(-5.4f,60.6f,5);}
                else Go(7,58.3f,3);
            }
            int n=0,frame=0;
            float until=Time.realtimeSinceStartup+119;float started=run;
            bool restored=false,once=false;
            while(mode==Mode.Live&&Time.realtimeSinceStartup<until&&run-started<125){
                if(HasArg("-writeTest")&&stage==1&&chapter==1&&frequencies){
                    Debug.Log("SAVE closed after server");Application.Quit();yield break;
                }
                if(!restored&&stage==1&&HasArg("-retry")){
                    restored=true;grace=0;Hurt(500,Eye);Begin(true);Debug.Log($"VERIFY retry chapter={part} at={Location}");
                }
                var (goal,id)=path[n];
                var delta=goal-Location;delta.y=0;
                if(id==5&&frame%140==0&&Physics.Linecast(Eye,Course,out var wall,Walls))
                    Debug.LogWarning("BLOCKED "+wall.transform.name+" "+wall.point);
                if(frame++%140==0)Debug.Log($"VOYAGE {part} step={n} task={id} stage={stage} at={Location} near={near} hp={hp:F0} ammo={rounds}/{reserve} angle={beamLock:F2}");
                bool ready=id<0||id==4&&access||id<2&&stage>0||id==2&&(part==1?frequencies:directed)||id==3&&part==1&&stage==2;
                if(ready&&delta.magnitude<.53f&&n+1<path.Count){n++;continue;}
                bool align=id==5&&delta.magnitude<.7f;
                var aim=align?Course-Eye:delta;
                autoFire=autoPulse=autoInteract=autoJump=false;
                autoAim=align;float best=33;
                foreach(var g in patrols){
                    if(g.life<=0)continue;
                    var p=g.Center;
                    if(Physics.Linecast(Eye,p,Walls))p=g.head.position+up*.14f;
                    if((p-Eye).magnitude>=best||Physics.Linecast(Eye,p,Walls))continue;
                    aim=p-Eye;autoAim=autoFire=true;best=aim.magnitude;
                }
                foreach(var d in swarm){
                    if(d.hp<=0||d==linked)continue;
                    var p=d.t.position;
                    if((p-Eye).magnitude>=best||Physics.Linecast(Eye,p,Walls))continue;
                    aim=p-Eye;autoAim=autoFire=true;best=aim.magnitude;autoPulse=best<17;
                }
                autoInteract=!ready&&near==id+10&&delta.magnitude<.74f;
                autoSprint=delta.magnitude>1.8f&&!autoAim;
                if(!autoFire&&id>=0&&id<5&&delta.magnitude<.85f)aim=panelsAt[id].position+up*1.18f-Eye;
                if(aim.magnitude>.03f){autoYaw=Atan2(aim.x,aim.z)*Rad2Deg;autoPitch=-Asin(aim.normalized.y)*Rad2Deg;}
                var relative=Quaternion.Euler(0,-autoYaw,0)*delta;
                autoMove=autoAim||delta.magnitude<.38f?Vector2.zero:Vector2.ClampMagnitude(new Vector2(relative.x,relative.z),1);
                if(part==1&&n==3&&Location.z> -5&&Location.z< -4.4f&&!autoFire&&!Alternate&&!HasArg("-noShots"))yield return Capture("Tunnel");
                if(part==2&&Location.z>3&&Location.z<3.55f&&!autoFire&&!HasArg("-noShots"))yield return Capture("Deck"+part);
                if(!once&&Location.z>22){once=true;yield return Capture("Combat"+part);}
                if(align&&beamLock>.37f&&beamLock<.41f&&!HasArg("-noShots"))yield return Capture("Target");
                yield return null;
            }
            autoMove=Vector2.zero;autoInteract=autoFire=autoAim=autoPulse=false;
            if(mode==Mode.Film){
                if(HasArg("-skip"))EndMovie();
                else{yield return new WaitForSeconds(2.2f);yield return Capture("Exit"+part);while(mode==Mode.Film)yield return null;}
            }
            Debug.Log($"END chapter={part} mode={mode} stage={stage} step={n} pos={Location} crew={pumps} codes={frequencies} directed={directed} lane={lane} hp={hp} seconds={run} soldiers={personnel} shots={shots} drones={kills}");
            if(mode!=Mode.Clear){Debug.LogError("VOYAGE FAILED");yield return Capture("Failed"+part);Application.Quit(1);yield break;}
            yield return Capture("Report"+part);
            if(part==2||HasArg("-capeOnly"))break;
            ContinueCampaign();
        }
        Application.Quit();
    }
}
