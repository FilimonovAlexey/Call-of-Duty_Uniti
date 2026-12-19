using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

public partial class Operation
{
    enum Mode { Brief, Live, Map, Paused, Down, Clear }
    Mode mode;
    int flags, checkpoint, kills, shots, hits, savedKills, sortie;
    bool Veteran, automatic, boarded, ambushed;
    float sensitivity,masterVolume,run,hold,download,egress,menuTime,noticeTime;
    string notice,noticeName;
    Transform[] terms,supply,fuels,blades;
    Transform gate,helicopter,mainRotor,tailRotor,objective;
    Transform focusedCache;
    int near;
    const int Relay=2;
    readonly Vector3 extraction=new(0,1.75f,83);
    readonly Vector3 spawn=new(0,.04f,-4);
    Keyboard keys=>Keyboard.current;
    Mouse mouse=>Mouse.current;
    bool Pressed(Key k)=>keys!=null&&keys[k].wasPressedThisFrame;
    bool Held(Key k)=>keys!=null&&keys[k].isPressed;
    bool Off(int j)=>(flags&(1<<j))!=0;
    bool Open=>(flags&3)==3;
    bool Defending=>Off(Relay)&&download<1;
    bool Done=>download>=1;
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static readonly Vector3 up=Vector3.up;
    Vector3 Eye=>view.transform.position;
    Vector3 Location=>player.transform.position;
    Vector3 Face=>view.transform.forward;
    float Dt=>Time.deltaTime;
    void Start()
    {
        var args=System.Environment.GetCommandLineArgs();
        automatic=args.Contains("-inspectStation");
        Application.runInBackground=automatic;
        Application.targetFrameRate=144;
        Time.timeScale=1;
        view=Camera.main;
        InitReflection();
        var level=GameObject.Find("Kestrel 09  |  North Sea").transform;
        var all=level.GetComponentsInChildren<Transform>();
        terms=new[]{"A","B","Relay"}.Select(k=>level.Find("Terminal "+k)).ToArray();
        gate=level.Find("Bulkhead");
        supply=all.Where(t=>t.name=="Supply").ToArray();
        fuels=all.Where(t=>t.name=="Fuel").ToArray();
        blades=all.Where(t=>t.name=="Blades").ToArray();
        sensitivity=PlayerPrefs.GetFloat("Sensitivity",.088f);
        masterVolume=PlayerPrefs.GetFloat("Volume",.67f);AudioListener.volume=masterVolume;
        Veteran=PlayerPrefs.GetInt("Veteran",0)==1;
        InitPilot();InitFX(all);InitHud();PrepareLabels(level);
        helicopter=Instantiate(transform.Find("Templates/Petrel"),V(22,17,68),Quaternion.Euler(2,-151,-8));
        mainRotor=helicopter.Find("Rotor");tailRotor=helicopter.Find("Tail");
        SetMode(Mode.Brief);
        if(automatic)StartCoroutine(Inspect());
    }
    void SetMode(Mode m)
    {
        mode=m;
        if(m==Mode.Brief){
            ClearSquad();
            sortie++;
            foreach(var d in swarm)if(d.t)Destroy(d.t.gameObject);
            swarm.Clear();linked=aimed=null;boarded=false;
            if(muzzle)muzzle.intensity=0;
        }
        bool pause=m==Mode.Paused||m==Mode.Map||m==Mode.Down;
        Time.timeScale=pause?0:1;
        AudioListener.pause=pause;
        bool lockMouse=(m==Mode.Live||m==Mode.Map)&&!automatic;
        Cursor.visible=!lockMouse&&!automatic;
        Cursor.lockState=lockMouse?CursorLockMode.Locked:CursorLockMode.None;
        gun.gameObject.SetActive(m!=Mode.Brief&&m!=Mode.Clear);
        if(m==Mode.Live)ignoreMouse=2;
    }
    void SavePreferences(){
        PlayerPrefs.SetFloat("Sensitivity",sensitivity);PlayerPrefs.SetFloat("Volume",masterVolume);
        PlayerPrefs.SetInt("Veteran",Veteran?1:0); PlayerPrefs.Save();
    }
    void OnApplicationFocus(bool f){if(!f&&!automatic&&mode==Mode.Live)SetMode(Mode.Paused);}
    void OnDisable(){Time.timeScale=1;AudioListener.pause=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    void Intro(){
        menuTime+=Dt;
        float j=Sin(menuTime*.16f);
        var look=V(2,5,28);
        view.transform.position=V(-32+2*j,9+.35f*j,-9+j);
        view.transform.LookAt(look);view.fieldOfView=45;
        helicopter.position=V(-14+1.3f*j,9.67f+.4f*Sin(menuTime*.86f),1+j);
        helicopter.rotation=Quaternion.Euler(4,-71+3*j,-5+1.8f*j);
    }
    void NewRun()
    {
        checkpoint=flags=savedKills=kills=shots=hits=captured=0;download=run=0;
        savedPersonnel=personnel=coverMoves=flanks=radioCalls=0;
        clearedPosts.Clear();
        if(!automatic)SavePreferences();Begin(false);
    }
    void Begin(bool retry)
    {
        SetMode(Mode.Live);
        flags=checkpoint; kills=savedKills;personnel=savedPersonnel;download=Off(Relay)?1:0;
        ambushed=false;
        foreach(var dent in dents)if(dent)Destroy(dent.gameObject);
        near=-1;hold=egress=0;boarded=false;linked=aimed=null;objective=focusedCache=null;
        var pos=spawn;
        if(Open)pos=Off(Relay)?V(0,.07f,61):V(0,.07f,55.5f);
        else if(Off(0))pos=V(-15,.06f,24);
        else if(Off(1))pos=V(14,.06f,39.8f);
        sortie++;
        ResetPilot(pos,Open||flags==0?0:Off(0)?65:-116);
        foreach(var d in swarm)if(d.t){d.t.gameObject.SetActive(false);Destroy(d.t.gameObject);}
        swarm.Clear();
        for(int j=0;j<3;j++)terms[j].Find("Online").gameObject.SetActive(!Off(j));
        gate.localPosition=V(0,Open?4.65f:0,54);
        foreach(var f in fuels)f.gameObject.SetActive(true);
        foreach(var s in supply)s.gameObject.SetActive(true);
        Physics.SyncTransforms();
        SpawnSquad();
        if(!Open){
            if(flags==0){
                Deploy(-1,3.04f,14);
            }
            if(!Off(0))Deploy(-13,2.75f,29);
            if(!Off(1))Deploy(13,2.7f,38);
            if(flags!=0)Ambush(Off(0)?0:1);
        }
        Radio(retry?"Возвращаемся к точке сохранения.": "Отключи оба глушителя. Начни с любого.",retry?"СИСТЕМА":"БОРТ  06");
    }
    void Ambush(int n){
        float x=n==0?-1:1;
        Deploy(x*7,6,n==0?34:29,false,true);
        Deploy(x*21,5,n==0?17:50,false,true);
    }
    void Intercept(){
        ambushed=true;
        Deploy(1,6.1f,87,true,true);
        Deploy(-11,5.3f,79,false,true);
        Sentry(Role.Heavy,8,87,true);
        Sentry(Role.Rifle,-7,83,true);
        Radio("Тяжёлый дрон над площадкой. Бей в оптику!");
    }
    void Checkpoint(){
        checkpoint=flags;savedKills=kills;savedPersonnel=personnel;
        foreach(var g in patrols)if(g.life<=0)clearedPosts.Add(g.home);
        Sound("confirmation_002",.65f);
    }
    void Radio(string text,string who="БОРТ  06",float time=4.1f){
        notice=text;noticeName=who;noticeTime=time;
        Sound("switch_004",.22f);
    }
    void Activate(int idx)
    {
        var p=terms[idx].position;
        flags|=1<<idx;
        terms[idx].Find("Online").gameObject.SetActive(false);
        Burst(p+up*2,new Color(.15f,.88f,1f),18);
        if(idx<2){
            Checkpoint();Wave(p,12,4,false);
            if(Open){
                Radio("Связь есть. Ворота открываются. Войди в рубку 09.");
                Sound("impactMetal_heavy_003",.8f);
            }else{
                Ambush(idx);
                Radio("Примени ЭМИ, наведи прицел на дрон и удерживай E.");
            }
        }else{
            Radio("Передаю координаты. Оставайся в рубке и прикрой канал.");
            Deploy(-3,3,70,false,true);
            Sentry(Role.Rifle,1,48,true);Sentry(Role.Scout,2,72,true);
        }
    }
    void Mission(bool interact)
    {
        run+=Dt;
        gate.localPosition=Vector3.MoveTowards(gate.localPosition,V(0,Open?4.65f:0,54),Dt*2.3f);
        float best=1e6f;
        objective=null;focusedCache=null;
        int interaction=-1;
        for(int j=0;j<3;j++){
            if(Off(j)||(j==Relay&&!Open))continue;
            float d=Vector3.Distance(terms[j].position,Location);
            if(d<best){objective=terms[j];best=d;if(d<2.68f)interaction=j;}
        }
        if(interaction<0)foreach(var c in supply){
            if(c.gameObject.activeSelf&&Vector3.Distance(c.position,Location)<2.35f) {
                focusedCache=c;interaction=3;break;
            }
        }
        var target=SelectDisabled();
        if(target!=aimed)hold=0;
        aimed=target;
        if(aimed!=null)interaction=4;
        if(near!=interaction||!interact)hold=0;
        near=interaction;
        if(near>=0&&interact&&reload<=0){
            hold+=Dt/(near==4?.62f:near==3?.43f:1.18f);
            if(hold>=1){
                if(near==4)Link();
                else if(near==3){
                    focusedCache.gameObject.SetActive(false);Ammo(true);grenades=3;hp=100;emp=0;
                    Sound("impactMetal_medium_002",.75f);Radio("Боезапас и здоровье восстановлены.","СНАБЖЕНИЕ",2);
                }
                else Activate(near);
                near=-1;hold=0;
            }
        }
        if(Defending&&InRoom){
            float last=download;
            download=Min(1,download+Dt/17);
            if(last<.44f&&download>=.44f){Deploy(0,3.2f,44,true,true);Sentry(Role.Rifle,-1,74,true);}
            if(Done){
                Checkpoint();Radio("Пакет принят. Выходи на площадку!");
            }
        }
        if(Done){
            if(!ambushed&&Location.z>=68)Intercept();
            if(!ambushed)return;
            egress+=Dt;
            if(egress>=12&&!BossAlive&&Vector3.Distance(extraction,Location)<4.7f){
                boarded=true;SetMode(Mode.Clear);Sound("confirmation_002",.8f);
            }
        }
    }
    bool InRoom=>Location.z>53.51f&&Location.z<64.5f&&Abs(Location.x)<10;
    bool BossAlive=>swarm.Any(d=>d.guardian&&d.hp>0);
    void Aircraft(){
        mainRotor.Rotate(0,Dt*1071,0);tailRotor.Rotate(0,Dt*1603,0);
        foreach(var b in blades)b.Rotate(0,0,Dt*19);
        if(mode==Mode.Brief)return;
        float u=SmoothStep(0,1,egress/12);
        if(!boarded){
            helicopter.position=Vector3.Lerp(V(42,18,120),extraction+V(0,2.98f,2),u)+up*(.33f*Sin(run*2));
            helicopter.rotation=Quaternion.Euler(5*(1-u),-89+46*(1-u),-12*(1-u));
        }else{
            egress+=Dt;
            
            helicopter.position+=V(-Min(10,egress*.32f),1.85f,1.27f)*Dt;
            view.transform.position=Vector3.Lerp(view.transform.position,V(9,7.8f,70),1-Exp(-Dt*1.8f));
            view.transform.rotation=Quaternion.Slerp(view.transform.rotation,Quaternion.LookRotation(helicopter.position-view.transform.position),1-Exp(-Dt*4));
        }
    }
    void Update(){
        if(!view)return;
        if(!automatic){
            bool enter=Pressed(Key.Enter)||Pressed(Key.NumpadEnter);
            if(mode==Mode.Brief){
                if(Pressed(Key.F1))settings=!settings;
                if(Pressed(Key.Escape)){if(settings){settings=false;SavePreferences();}else QuitGame();return;}
                if(!settings&&(enter||Pressed(Key.Space))){NewRun();return;}
                if(Pressed(Key.V))Veteran=!Veteran;
            }else if(mode==Mode.Down&& (enter||Pressed(Key.R))){Begin(true);return;}
            else if(mode==Mode.Clear&&enter){SetMode(Mode.Brief);return;}
            else if(mode==Mode.Paused){
                if(Pressed(Key.Escape)||enter){SavePreferences();SetMode(Mode.Live);return;}
                if(Pressed(Key.R)){SavePreferences();Begin(true);return;}
                if(Pressed(Key.M)){SavePreferences();SetMode(Mode.Brief);return;}
            }else if(mode==Mode.Live||mode==Mode.Map){
                if(Pressed(Key.Escape)){SetMode(Mode.Paused);return;}
                if(Held(Key.Tab)&&mode==Mode.Live)SetMode(Mode.Map);
                if(!Held(Key.Tab)&&mode==Mode.Map)SetMode(Mode.Live);
            }
        }
        if(mode==Mode.Brief)Intro();
        if(mode==Mode.Live){
            Pilot();
            if(mode!=Mode.Live)return;
            Mission(automatic?autoInteract:Held(Key.E));
            TickCombat();
            if(mode==Mode.Live)TrackSquad();
            noticeTime=Max(0,noticeTime-Dt);
        }
        Aircraft();
        Mix();
    }
}





