using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    const string LegacyKey="Kestrel.checkpoint.v1";
    string SaveKey=>automatic?"North.QA.checkpoint":"North.checkpoint.v2";
    bool SaveAllowed=>!replay&&(!automatic||HasArg("-saveTest"));
    readonly HashSet<string> defeated=new();
    [System.Serializable]
    sealed class Record {
        public int version,chapter,stage,lane,calls;
        public bool frequencies,access,directed,atStart;
        public List<string> posts;
        public int flags,broken,personnel,kills,shots,hits,captured;
        public int damagedFittings;
        public bool archive,pumps,yard,veteran;
        public float time;
        public List<Vector3> cleared;
    }
    Record saved,activeSlot;
    bool archive,pumps,yard;
    Transform lockDoor,recorder,ballast,valve,boat;
    float checkpointToast;
    bool pumpAvailable=>archive&&!pumps&&!Off(Relay);
    void InitRecovery(Transform level,Transform[] all){
        recorder=level.Find("Recorder");ballast=level.Find("Ballast");
        valve=ballast.Find("Pump wheel");lockDoor=level.Find("Lock 07");
        boat=level.Find("Lifeboat");boat.gameObject.SetActive(false);
        PrepareBarriers(all);
        if(SaveAllowed){
            saved=ReadRecord(SaveKey)??ReadRecord(SaveKey+".previous");
            if(saved==null&&!automatic&&!PlayerPrefs.HasKey(SaveKey+".migrated")){
                saved=ReadRecord(LegacyKey);
                if(saved!=null)StoreProgress();
            }
        }
    }
    Record ReadRecord(string key){
        if(!PlayerPrefs.HasKey(key))return null;
        try{
            var r=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(key));
            if(r==null||r.cleared==null||r.chapter<0||r.chapter>2||r.stage<0||r.stage>2)return null;
            if(r.chapter==0&&(!r.archive||r.flags<0||r.flags>7||(r.flags>=4&&r.flags!=7)))return null;
            if(r.version!=2&&r.version!=0)return null;
            return r;
        }catch(System.ArgumentException){return null;}
    }
    void StoreProgress(bool fresh=false){
        if(!SaveAllowed)return;
        if(fresh||saved==null)PlayerPrefs.DeleteKey(SaveKey+".previous");
        else if(ReadRecord(SaveKey)!=null)PlayerPrefs.SetString(SaveKey+".previous",PlayerPrefs.GetString(SaveKey));
        if(saved!=null)PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(saved));
        else PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.SetInt(SaveKey+".migrated",1);
        PlayerPrefs.Save();
    }
    void Resume(){
        if(saved==null)return;
        chapter=saved.chapter;pumps=saved.pumps;frequencies=saved.frequencies;calls=saved.calls;
        Veteran=saved.veteran;
        shots=saved.shots;hits=saved.hits;captured=saved.captured;run=saved.time;
        Begin(true);
    }
    void WriteCheckpoint(){
        saved=new Record{version=2,chapter=chapter,stage=stage,lane=lane,frequencies=frequencies,
            access=access,directed=directed,calls=calls,posts=new List<string>(defeated),flags=flags,archive=archive,pumps=pumps,yard=yard,veteran=Veteran,
            personnel=personnel,kills=kills,broken=broken,time=run,shots=shots,hits=hits,captured=captured,
            damagedFittings=DamageMask(),cleared=new List<Vector3>(clearedPosts)};
        checkpointToast=2.5f;
        StoreProgress();
    }
    void RestoreProgress(bool retry){
        var data=retry?saved:null;
        stage=data?.stage??0;lane=data?.lane??0;directed=data?.directed??false;
        access=data?.access??(chapter==1&&pumps);
        if(data!=null){frequencies=data.frequencies;pumps=data.pumps;}
        defeated.Clear();
        if(data?.posts!=null)foreach(var id in data.posts)defeated.Add(id);
        checkpoint=data?.flags??0;savedPersonnel=data?.personnel??0;savedKills=data?.kills??0;
        archive=data?.archive??false;if(chapter==0)pumps=data?.pumps??false;yard=data?.yard??false;
        savedBroken=data?.broken??0;
        clearedPosts.Clear();
        if(data!=null)foreach(var p in data.cleared)clearedPosts.Add(p);
        checkpointToast=0;RestoreBarriers();
        RestoreFittings(data?.damagedFittings??0);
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
            Say("Split","Левый узел гасит свет. Правый блокирует вызов дронов.");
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
