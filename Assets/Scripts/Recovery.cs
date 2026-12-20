using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    const string SaveKey="Kestrel.checkpoint.v1";
    [System.Serializable]
    sealed class Record {
        public int flags,broken,personnel,kills,shots,hits,captured;
        public bool archive,pumps,yard,veteran;
        public float time;
        public List<Vector3> cleared;
    }
    Record saved;
    bool archive,pumps,yard;
    Transform lockDoor,recorder,ballast,valve,boat;
    float checkpointToast;
    bool pumpAvailable=>archive&&!pumps&&!Off(Relay);
    void InitRecovery(Transform level,Transform[] all){
        recorder=level.Find("Recorder");ballast=level.Find("Ballast");
        valve=ballast.Find("Pump wheel");lockDoor=level.Find("Lock 07");
        boat=level.Find("Lifeboat");boat.gameObject.SetActive(false);
        PrepareBarriers(all);
        if(!automatic&&PlayerPrefs.HasKey(SaveKey)){
            try{saved=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(SaveKey));}
            catch(System.ArgumentException){saved=null;}
            if(saved!=null&&(saved.cleared==null||!saved.archive))saved=null;
        }
    }
    void Resume(){
        if(saved==null)return;
        Veteran=saved.veteran;
        shots=saved.shots;hits=saved.hits;captured=saved.captured;run=saved.time;
        Begin(true);
    }
    void WriteCheckpoint(){
        saved=new Record{flags=flags,archive=archive,pumps=pumps,yard=yard,veteran=Veteran,
            personnel=personnel,kills=kills,broken=broken,time=run,shots=shots,hits=hits,captured=captured,
            cleared=new List<Vector3>(clearedPosts)};
        checkpointToast=2.5f;
        if(!automatic){
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(saved));PlayerPrefs.Save();
        }
    }
    void RestoreProgress(bool retry){
        var data=retry?saved:null;
        checkpoint=data?.flags??0;savedPersonnel=data?.personnel??0;savedKills=data?.kills??0;
        archive=data?.archive??false;pumps=data?.pumps??false;yard=data?.yard??false;
        savedBroken=data?.broken??0;
        clearedPosts.Clear();
        if(data!=null)foreach(var p in data.cleared)clearedPosts.Add(p);
        checkpointToast=0;RestoreBarriers();
        lockDoor.localPosition=V(0,archive?4.47f:0,-9.34f);
        doorReady=archive;
        recorder.Find("Flight case").gameObject.SetActive(!archive);
        valve.localRotation=Quaternion.Euler(0,0,pumps?85:0);
        boat.gameObject.SetActive(false);
        speech.Stop();movie=0;
    }
    void ArchiveAction(int action){
        if(action==5){
            archive=true;
            recorder.Find("Flight case").gameObject.SetActive(false);
            Checkpoint();
            PlayMovie(2);
        }else{
            pumps=true;
            Burst(valve.position,Color.cyan,18);
            At("Servo",ballast.position,.7f);
            hp=100;Ammo(true);grenades=3;
            Checkpoint();
            Say("Drain","Насосы заработали. Идём к спасательному катеру!",true);
        }
    }
    bool doorReady;
    void IntakeTick(){
        checkpointToast=Max(0,checkpointToast-Dt);
        if(archive&&!doorReady){
            var dest=V(0,4.47f,-9.34f);
            lockDoor.localPosition=Vector3.MoveTowards(lockDoor.localPosition,dest,Dt*2.94f);
            if(lockDoor.localPosition==dest){
                doorReady=true;Physics.SyncTransforms();routes.Refresh(lockDoor.position,4);
            }
        }
        if(pumpAvailable)valve.localRotation=Quaternion.AngleAxis(near==6?hold*445:0,Vector3.forward);
        if(archive&&!yard&&Location.z> -8.7f){
            yard=true;YardGarrison();
            Checkpoint();
            Say("Deck","Выход на палубу открыт. Отключи оба глушителя.");
        }
        FallingParts();
    }
    int ServiceUse(){
        bool Close(Transform t) {
            var point=t.position+V(0,1.4f,-.91f);
            return (point-Eye).sqrMagnitude<2.62f*2.62f&&!Physics.Linecast(Eye,point,Walls);
        }
        if(!archive&&Close(recorder))return 5;
        if(pumpAvailable&&Close(ballast))return 6;
        return -1;
    }
    void YardGarrison(){
        if(Open)return;
        if(flags==0){
            Sentry(Role.Rifle,-2,11);Sentry(Role.Scout,5,15);
            Deploy(-1,3.04f,14);
            // Leave a window for an EMP or a sprint into cover as the deck opens.
            swarm[swarm.Count-1].delay+=Veteran?.46f:1.38f;
        }
        if(!Off(0)){
            Sentry(Role.Rifle,-12,22);Sentry(Role.Controller,-17,29);
            Deploy(-13,2.75f,29);
        }
        if(!Off(1)){
            Sentry(Role.Scout,12,37);Sentry(Role.Marksman,17,45);
            Deploy(13,2.7f,38);
        }
        Sentry(Role.Heavy,-3,47);
        if(flags!=0)Ambush(Off(0)?0:1);
    }
}
