using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    public Transform cape,ship,couplers;
    Transform platform,convoy,sweep,shutterDoor,tunnel;
    Transform[] panelsAt,homeSupply,homeFuel;
    readonly string[] chapters={"КЕСТРЕЛ","МАЯК","ДРЕЙФ"};
    int chapter,stage,lane;
    bool replay,chaptersOpen,frequencies,access,directed,nightVision;
    float beamLock,sweepContact;
    static readonly Vector3 pickup=new(0,.05f,68);
    void InitCampaign(Transform level){
        platform=level;homeSupply=supply;homeFuel=fuels;
        jammer=platform.Find("Scrambler");
        breaker=cape.Find("Isolator");
        deckLights=level.GetComponentsInChildren<Light>().Where(l=>l.transform.parent.name.StartsWith("Mast ")).ToArray();
        convoy=ship.Find("Convoy");sweep=cape.Find("Searchlight");tunnel=cape.Find("Tunnel seal");
        cape.gameObject.SetActive(true);ship.gameObject.SetActive(true);
        PrepareLabels(cape);PrepareLabels(ship);
        SelectWorld();
        LoadOptions();
    }
    void SelectWorld(){
        platform.gameObject.SetActive(chapter==0);
        cape.gameObject.SetActive(chapter==1);ship.gameObject.SetActive(chapter==2);
        nightVision=false;
        if(chapter==0){
            supply=homeSupply;fuels=homeFuel;
        }else{
            var root=chapter==1?cape:ship;
            shutterDoor=root.Find("Lock");
            var all=root.GetComponentsInChildren<Transform>(true);
            supply=all.Where(t=>t.name=="Supply").ToArray();
            fuels=all.Where(t=>t.name=="Fuel").ToArray();
            panelsAt=Enumerable.Range(0,chapter==1?5:4).Select(i=>root.Find("Point "+i)).ToArray();
        }
        SetSky();
        BindMarineSystems(chapter==0?platform:chapter==1?cape:ship);
    }
    void Replay(int id){
        replay=true;activeSlot=saved;chapter=id;chaptersOpen=false;
        pumps=activeSlot?.pumps??PlayerPrefs.GetInt("North.crew",1)==1;
        frequencies=id==2&&(activeSlot?.chapter==2?activeSlot.frequencies:PlayerPrefs.GetInt("North.codes",1)==1);
        if(id==0)pumps=false;
        NewRun();
    }
    void CompleteChapter(){
        FinishMetric();
        if(replay){saved=null;return;}
        if(!automatic){
            PlayerPrefs.SetInt("North.crew",pumps?1:0);
            if(chapter>0)PlayerPrefs.SetInt("North.codes",frequencies?1:0);
        }
        saved=chapter==2?null:new Record{version=2,atStart=true,chapter=chapter+1,veteran=Veteran,
            pumps=pumps,access=pumps,frequencies=frequencies,time=run,captured=captured,
            personnel=personnel,kills=kills,shots=shots,hits=hits,calls=calls,
            posts=new(),cleared=new()};
        StoreProgress();
    }
    void MenuResume(){
        bool intro=saved.chapter>0&&saved.atStart;
        Resume();
        if(intro)PlayMovie(1);
    }
    void ContinueCampaign(){
        if(replay||chapter==2||saved==null){SetMode(Mode.Brief);return;}
        Resume();PlayMovie(1);
    }
    Vector3 ChapterSpawn(){
        if(stage==0)return V(0,.07f,-41);
        if(chapter==1)return stage==2?V(8,.06f,46):frequencies?V(-12,.07f,35):V(lane==0?-12:12,.07f,6);
        return stage==2?V(0,4.08f,49):lane==0?V(0,.08f,24):V(10,4.08f,22);
    }
    void ResetChapter(){
        beamLock=sweepContact=0;
        if(chapter==0)return;
        shutterDoor.gameObject.SetActive(stage==0);
        tunnel.gameObject.SetActive(!access);
        breaker.gameObject.SetActive(chapter==1&&stage==1);
        sweep.gameObject.SetActive(chapter==1&&stage==0);
        if(chapter==1&&stage==0)sweep.LookAt(V(12,0,-8));
        convoy.localPosition=V(10,0,121);
        convoy.localRotation=Quaternion.identity;
        foreach(var p in panelsAt)p.Find("Active").gameObject.SetActive(CanUse(System.Array.IndexOf(panelsAt,p)));
    }
    void ChapterGarrison(){
        if(chapter==1){
            Sentry(Role.Rifle,12,-23);Sentry(Role.Scout,16,-12);
            Sentry(Role.Marksman,10,13);Sentry(Role.Rifle,-13,12);Sentry(Role.Controller,16,4);
            if(stage==0)Deploy(14,3,-5);
            if(stage>=1)CapePatrol();
            if(stage==2)PierPatrol();
        }else{
            Sentry(Role.Scout,5,-30);Sentry(Role.Rifle,-8,-19);
            Sentry(Role.Heavy,4,5);Sentry(Role.Scout,-4,18);Sentry(Role.Rifle,3,26);
            Sentry(Role.Marksman,-9,14,false,4);Sentry(Role.Rifle,12,6,false,4);
            Sentry(Role.Controller,-10,22,!frequencies,4);Sentry(Role.Scout,11,28,false,4);
            if(stage==0)Deploy(5,8,4,false,!frequencies);
            if(stage>=1)BridgePatrol();
        }
    }
    void CapePatrol(){
        Sentry(Role.Scout,-8,27);Sentry(Role.Rifle,7,34);Sentry(Role.Heavy,13,45);
        Sentry(Role.Controller,-14,44);Sentry(Role.Marksman,1,57);
        if(stage==1)Deploy(2,4,39);
    }
    void PierPatrol(){
        Sentry(Role.Rifle,-4,63,true);Sentry(Role.Scout,5,60,true);
        if(frequencies)Deploy(-6,5,59,false,true);
    }
    void BridgePatrol(){
        Sentry(Role.Heavy,6,46,true,4);Sentry(Role.Scout,-7,55,true,4);
        Sentry(Role.Rifle,6,62,false,4);
        if(stage==1)Deploy(0,9,43,true,true);
    }
    void MoveLock(){
        shutterDoor.gameObject.SetActive(false);
        Physics.SyncTransforms();routes.Refresh(shutterDoor.position,19);
        At("Servo",shutterDoor.position,.78f);
    }
    void UnlockCape(int side){
        if(stage!=0)return;
        lane=side;stage=1;MoveLock();
        sweep.gameObject.SetActive(false);breaker.gameObject.SetActive(true);
        CapePatrol();Checkpoint();
        Say("Breaker","Проход открыт. На западе сервер. Скопируй частоты до подрыва.");
    }
    void UnlockShip(int side){
        if(stage!=0)return;
        lane=side;stage=1;MoveLock();BridgePatrol();Checkpoint();
        Say("Helm","Мостик открыт. Сначала сбей перехватчик над рубкой.");
    }
    void HelmOrders(){
        stage=2;Checkpoint();
        if(frequencies)Say("Rudder","У антенны наведи прицел на головной корабль. Держи луч!");
        else Say("KillPower","Аварийный выключатель на мостике. Обесточь передатчик!");
    }
    void Sabotage(){
        if(chapter!=1||stage!=1)return;
        breaker.gameObject.SetActive(false);
        Boom(breaker.position,2);stage=2;egress=0;
        RaiseAlarm(breaker.position);
        PierPatrol();Checkpoint();
        Say("Trace","Передатчик на ледоколе. Заберу тебя на северном причале.");
    }
    bool CanUse(int i){
        if(i<2)return stage==0;
        if(chapter==1)return i==4?!access&&stage==0:stage==1&&(i!=2||!frequencies);
        return stage==2&&(i==3||frequencies);
    }
    void UsePoint(int i){
        if(!CanUse(i))return;
        if(chapter==1){
            if(i<2)UnlockCape(i);
            if(i==2){
                frequencies=true;Checkpoint();
                if(pumps)Say("Channel","Частоты у нас. Проложим судам безопасный маршрут.",true);
                else Say("Charge","Поставь заряд у вышки или разбей красный изолятор.");
            }
            if(i==3)Sabotage();
            if(i==4){
                access=true;tunnel.gameObject.SetActive(false);Physics.SyncTransforms();routes.Refresh(tunnel.position,6);
                Radio("Западный тоннель открыт.","ДОСТУП");Checkpoint();
            }
        }else if(i<2)UnlockShip(i);
        else if(i==2){
            directed=true;beamLock=0;Say("Rudder","Наведи прицел на головной корабль. Держи луч!");
        }else{directed=false;PlayMovie(3);}
    }
    void SearchBeam(){
        var t=sweep;
        var axis=V(11+7*Sin(run*.65f),0,-11+8*Sin(run*.79f))-t.position;
        t.rotation=Quaternion.LookRotation(axis);
        var v=Eye-t.position;
        bool lit=Vector3.Dot(v.normalized,axis.normalized)>.976f&&!Physics.Linecast(t.position,Eye,Walls);
        sweepContact=Clamp01(sweepContact+Dt*(lit?1.64f:-2));
        if(sweepContact>=1&&alarm<=0){RaiseAlarm(Location);At("error_006",Eye,.6f);}
    }
    Vector3 Course=>convoy.GetChild(0).TransformPoint(V(0,10,-13));
    void ChapterTick(bool interact){
        run+=Dt;
        if(chapter==1&&stage==0)SearchBeam();
        if(chapter==2&&directed){
            bool locked=Vector3.Dot(Face,(Course-Eye).normalized)>.994f&&zoom>.6f&&
                !Physics.Linecast(Eye,Course,Walls)&&(Location-panelsAt[2].position).magnitude<5;
            beamLock=Clamp01(beamLock+Dt*(locked?.45f:-.26f));
            if(locked)Trace(panelsAt[2].position+up*2,Course,Color.cyan,.04f,.08f);
            if(beamLock>=1){PlayMovie(3);return;}
        }
        int action=-1;
        for(int i=0;i<panelsAt.Length;i++){
            var t=panelsAt[i];bool available=CanUse(i)&&!(chapter==2&&i==2&&directed);
            t.Find("Active").gameObject.SetActive(available);
            if(available&&(t.position-Location).sqrMagnitude<6.76f&&Reach(t,1.2f))action=10+i;
        }
        focusedCache=null;
        if(action<0)foreach(var t in supply)if(t.gameObject.activeSelf&&(t.position-Location).sqrMagnitude<5.3f&&Reach(t,.58f)){
            action=3;focusedCache=t;break;
        }
        var drone=SelectDisabled();
        if(aimed!=drone)hold=0;
        aimed=drone;
        if(aimed!=null)action=4;
        if(near!=action||!interact)hold=0;
        near=action;
        if(near>=0&&interact&&reload<=0){
            hold+=Dt/(near==12&&chapter==1?3.5f:near==4?.62f:1.02f);
            if(hold>=1){
                if(near==4)Link();
                else if(near==3){focusedCache.gameObject.SetActive(false);Ammo(true);hp=100;grenades=3;emp=0;}
                else UsePoint(near-10);
                hold=0;near=-1;
                if(mode!=Mode.Live)return;
                Sound("confirmation_002",.6f);
            }
        }
        if(chapter==1&&stage==2){
            egress+=Dt;
            if(egress>6&&Vector3.Distance(Location,pickup)<4)PlayMovie(3);
        }
    }
}
