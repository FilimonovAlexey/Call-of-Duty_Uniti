using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Operation
{
    sealed class Weapon
    {
        public readonly string id, name, action;
        public readonly int capacity, stock, pellets;
        public readonly float delay, damage, kick, length, sight, ads, change;
        public int magazine, spare;
        public Transform model;
        public Weapon(string id,string name,string action,int capacity,int stock,float delay,float damage,
            float kick,float length,float sight,float ads,float change,int pellets=1){
            this.id=id;this.name=name;this.action=action;this.capacity=capacity;this.stock=stock;
            this.delay=delay;this.damage=damage;this.kick=kick;this.length=length;this.sight=sight;
            this.ads=ads;this.change=change;this.pellets=pellets;
        }
    }
    readonly Weapon[] kits={
        new("Carbine","K-31","АВТО",30,150,.087f,34,1,.526f,.085f,46,1.65f),
        new("Nine","N-9","ОДИН",15,75,.135f,48,.87f,.121f,.029f,50,1.26f),
        new("Breaker","БУРЯ","ПОМПА",6,36,.78f,25,2.2f,.568f,.051f,53,.53f,9),
        new("Viper","V-8","ЗАТВОР",5,30,1.09f,164,2.45f,.73f,.091f,19,2.06f)
    };
    Weapon current=>kits[slot];
    int slot, requested;
    float swapLength=.43f,swap, kickClock, Cycle=1, climb, attachment;
    float inspection,barrelHeat,smokeClock;
    bool dry, continuing, heldFire, changed;
    bool quiet, grip, magnify;
    bool Silenced=>quiet&&slot!=2;
    bool Supported=>grip&&(slot==0||slot==3);
    float SightFov=>slot==0&&magnify?29:slot==3&&magnify?12:current.ads;
    Vector3 climbStart,climbEnd;
    Transform suppressor,handle,lens;
    HandPose offHand,trigger;
    sealed class HandPose
    {
        readonly Transform upper,elbow,wrist,gunRoot,cuff;
        public readonly Transform padding;
        readonly Transform[] joints=new Transform[15];
        readonly Vector3 axis,humerus;
        readonly float sign;
        public HandPose(Transform obj,bool left){
            sign=left?-1:1;
            var bones=obj.GetComponent<SkinnedMeshRenderer>().bones;
            upper=bones[0];elbow=bones[1];wrist=bones[2];gunRoot=obj.parent;
            axis=wrist.localPosition;humerus=elbow.localPosition;
            padding=wrist.Find("Knuckle");
            cuff=wrist.Find("Cuff");cuff.localScale=Vector3.one*.86f;
            padding.localPosition=V(-.006f,-.004f,0);
            padding.localScale=V(.89f,.94f,.94f);
            int i=0;
            foreach(string k in new[]{"index","middle","ring","pinky","thumb"}){
                for(int j=1;j<=3;j++){
                    string name=(k=="thumb"?"":"f_")+k+"_"+j;
                    joints[i++]=System.Array.Find(bones,b=>b.name==name);
                }
            }
        }
        public void Set(Vector3 pos,float roll,float curl,float squeeze,float turn=0){
            pos.x*=sign;
            var q=Quaternion.Euler(7,turn,roll);
            // Pivot the forearm around the grip, not around the gun's origin.
            var shoulder=Quaternion.Inverse(gunRoot.localRotation)*(V(sign*.29f,-.45f,-.06f)-gunRoot.localPosition/.35f);
            shoulder.x*=sign;
            var path=(pos-shoulder).normalized;
            var rotate=Quaternion.FromToRotation(axis.normalized,path);
            var armRotation=Quaternion.FromToRotation(humerus.normalized,path);
            upper.SetLocalPositionAndRotation(pos-rotate*axis-armRotation*humerus,armRotation);
            elbow.localRotation=Quaternion.Inverse(armRotation)*rotate;
            wrist.localRotation=Quaternion.Inverse(rotate)*q;
            cuff.localRotation=Quaternion.Inverse(q)*Quaternion.LookRotation(path,up);
            for(int j=0;j<4;j++){
                float flex=j==0&&sign>0?.56f+squeeze*.35f:curl;
                joints[j*3].localRotation=Quaternion.Euler((j-1.5f)*2,-(10+flex*45),0);
                joints[j*3+1].localRotation=Quaternion.Euler(0,-(9+flex*58),0);
                joints[j*3+2].localRotation=Quaternion.Euler(0,-flex*46,0);
            }
            joints[12].localRotation=Quaternion.Euler(7,-6*curl,14*curl);
            joints[13].localRotation=Quaternion.Euler(14,27*curl,0);
            joints[14].localRotation=Quaternion.Euler(8,27*curl,0);
        }
    }
    void InitLoadout(){
        foreach(var k in kits)k.model=gun.Find(k.id+"Kit");
        trigger=new HandPose(gun.Find("Sleeve"),false);
        offHand=new HandPose(gun.Find("Left"),true);
        arm=gun.Find("Left");
        suppressor=gun.Find("Suppressor");handle=gun.Find("Foregrip");lens=gun.Find("Magnifier");
    }
    void Ammo(bool box){
        foreach(var w in kits){w.magazine=w.capacity;w.spare=w.stock+(box?w.capacity:0);}
        rounds=current.capacity;reserve=current.spare;
    }
    void ResetLoadout(){
        inspection=barrelHeat=smokeClock=0;
        slot=requested=0;swap=climb=attachment=0;kickClock=4;
        heldFire=false;Ammo(false);Equip(0);
    }
    void Equip(int index){
        current.magazine=rounds;current.spare=reserve;
        slot=index;
        inspection=barrelHeat=0;
        trigger.padding.gameObject.SetActive(index!=1);
        offHand.padding.gameObject.SetActive(index!=1);
        foreach(var w in kits)w.model.gameObject.SetActive(w==current);
        magazine=current.model.GetChild(1);bolt=current.model.GetChild(2);
        rounds=current.magazine;reserve=current.spare;
        nextShot=0;kickClock=4;rifleKick=0;
        Fittings();
    }
    void Fittings(){
        handle.gameObject.SetActive(Supported);
        handle.localPosition=slot==0?V(0,-.026f,.21f):V(0,-.042f,.219f);
        suppressor.gameObject.SetActive(Silenced);
        suppressor.localPosition=V(0,0,current.length-.003f);
        suppressor.localScale=Vector3.one*(slot==1?.71f:1);
        lens.gameObject.SetActive(magnify&&slot==0);
    }
    void ChangeTo(int index){
        if(slot==index||swap>0||grenadeTime>0||climb>0)return;
        reload=0;requested=index;swap=swapLength=index==1?.235f:index==3?.52f:.41f;changed=false;Sound("switch_004",.51f);
    }
    void SelectGear(){
        if(swap>0){
            swap=Max(0,swap-Dt);
            if(!changed&&swap<swapLength*.52f){changed=true;Equip(requested);Sound("impactMetal_light_001",.38f);}
            return;
        }
        if(automatic||grenadeTime>0||climb>0)return;
        float wheel=mouse!=null?mouse.scroll.ReadValue().y:0;
        int key=Pressed(Key.Digit1)?0:Pressed(Key.Digit2)?1:Pressed(Key.Digit3)?2:Pressed(Key.Digit4)?3:
            Abs(wheel)>.01f?(slot+(wheel>0?3:1))%4:-1;
        if(key>=0){ChangeTo(key);return;}
        if(reload>0||attachment>0)return;
        if(Pressed(Key.T)&&slot!=2)quiet=!quiet;
        else if(Pressed(Key.B)&&(slot==0||slot==3))grip=!grip;
        else if(Pressed(Key.X)&&(slot==0||slot==3))magnify=!magnify;
        else return;
        Fittings();attachment=.32f;Sound("switch_004",.54f);
    }
    void StartLoad(bool more=false){
        dry=rounds==0;continuing=more;
        Cycle=current.change+(dry&&slot!=2?.38f:0);
        reload=Cycle;
        if(slot==2)At("Breech",Eye,.56f,1.32f);
    }
    void Load(bool fire){
        if(slot==2&&reload>0&&fire&&rounds>0){reload=0;return;}
        if(reload>0){
            float prev=reload;reload=Max(0,reload-Dt);
            if(slot!=2){
                if(prev>Cycle*.83f&&reload<=Cycle*.83f)Sound(slot==1?"Drop":"Release",.62f);
                if(prev>Cycle*.37f&&reload<=Cycle*.37f)Sound(slot==1?"Lock":"Seat",.69f);
                if(prev>Cycle*.22f&&reload<=Cycle*.22f&&dry)At("Action",Eye,.62f,1.26f);
            }
            if(reload<=0){
                int n=Min(slot==2?1:current.capacity-rounds,reserve);
                rounds+=n;reserve-=n;
                if(slot==2&&rounds<6&&reserve>0&&!fire)StartLoad(true);
            }
        }
        if(((!automatic&&Pressed(Key.R))||rounds==0||autoReload)&&rounds<current.capacity&&reserve>0
            &&reload<=0&&grenadeTime<=0&&swap==0&&climb<=0&&nextShot<.26f)StartLoad();
    }
    static float Ease(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    void InspectWeapon(bool interrupt){
        inspection=Max(0,inspection-Dt);
        if(interrupt||reload>0||swap>0||climb>0||grenadeTime>0||attachment>0||sprint>.12f||slide>0){
            inspection=0;return;
        }
        if(!automatic&&inspection==0&&(Pressed(Key.F4)||(System.Array.IndexOf(binds,Key.I)<0&&Pressed(Key.I)))){
            inspection=2.18f;Sound("switch_004",.35f);
        }
    }
    void AnimateRifle(float bob){
        float check=1-inspection/2.18f;
        float present=Ease(0,.20f,check)*(1-Ease(.76f,1,check));
        float turn=Ease(.35f,.58f,check);
        float cycle=reload>0?1-reload/Cycle:0;
        float c=Ease(0,.24f,cycle)*(1-Ease(.73f,1,cycle));
        float grab=Ease(.025f,.19f,cycle)*(1-Ease(.72f,.925f,cycle));
        float pull=Ease(.18f,.41f,cycle)*(1-Ease(.49f,.697f,cycle));
        float rack=dry&&slot!=2?Ease(.75f,.84f,cycle)*(1-Ease(.84f,.95f,cycle)):0;
        float pump=Ease(.14f,.31f,kickClock)*(1-Ease(.39f,.54f,kickClock));
        float lift=Sin(swap*PI/swapLength);
        float vault=Sin(climb*PI);
        float dip=Sin(grenadeTime/.61f*PI)+Sin(attachment/.32f*PI)*.47f;
        float free=1-zoom;
        float draw=requested==1?lift:0;
        float slap=dry&&slot!=2?Ease(.58f,.69f,cycle)*(1-Ease(.69f,.79f,cycle)):0;
        var rest=slot switch {1=>V(.132f,-.173f,.381f),2=>V(.183f,-.189f,.427f),3=>V(.183f,-.218f,.415f),_=>V(.164f,-.211f,.385f)};
        float depth=slot switch{1=>.406f,2=>.376f,3=>.412f,_=>magnify?.337f:.284f};
        if(slot==2&&reload>0){
            c=continuing?1:Ease(0,.36f,cycle);
            if(rounds==current.capacity-1||reserve==1)c*=1-Ease(.78f,1,cycle);
            grab=c;
        }
        gun.localPosition=.35f*(Vector3.Lerp(rest,V(0,-current.sight,depth),zoom)+
            V((.009f*Sin(step)*bob-.0044f*swayX)*free+.011f*c+.066f*sprint+.08f*vault-.12f*draw,
            (.008f*Cos(step*2)*bob+.003f*Sin(run*2)+.0045f*swayY)*free+.019f*sprint+.012f*rifleKick-.16f*dip+.107f*c+.024f*slap-.38f*lift-.19f*vault,
            -.017f*rifleKick+.043f*sprint+.127f*c+.1f*lift));
        gun.localRotation=Quaternion.Euler((-3.2f+1.28f*Cos(step*2)*bob-39*sprint)*free-2.1f*rifleKick-8*c+dip*24+lift*39+vault*32,
            (-10-13*sprint-swayX*.57f)*free-c*19+15*lift,
            (-3+swayX*.36f-sprint*25)*free-c*(slot==2?71:47)-slide*21-26*lift-17*draw+5*slap);
        if(present>0){
            gun.localPosition+=.35f*present*V(.014f,.123f,.154f);
            gun.localRotation*=Quaternion.Euler(-9*present,-31*present,(-51+79*turn)*present);
        }
        magazine.localPosition=V(-.022f,dry?-.31f:-.213f,-.034f)*pull+up*(.012f*slap);
        magazine.localRotation=Quaternion.Euler(0,pull*14,pull*-13);
        float action=slot==2?pump:slot==3?Ease(.21f,.42f,kickClock)*(1-Ease(.56f,.76f,kickClock)):Clamp01(rifleKick*1.8f);
        if(slot==1&&rounds==0)action=1-Ease(.79f,.86f,cycle);
        bolt.localPosition=V(0,0,-(slot==2?.096f:slot==3?.085f:.041f)*Max(action,rack));
        bolt.localRotation=Quaternion.Euler(0,0,slot==3?-48*action:0);
        trigger.Set(V(.033f,slot==1?-.086f:-.073f,(slot==3?-.169f:slot==2?-.147f:-.124f)),1,.86f,Clamp01(rifleKick*3));
        Vector3 grasp=slot==1?V(-.042f,-.09f,-.129f):Supported?V(-.036f,-.085f,.109f):V(-.029f,slot==2?-.075f:-.046f,slot==2?.158f-pump*.096f:.118f);
        var cargo=V(-.043f,slot==1?-.123f:-.137f,slot==1?-.135f:.009f)+magazine.localPosition;
        if(slot==2){
            magazine.gameObject.SetActive(reload>0&&cycle<.85f);
            magazine.localPosition=Vector3.Lerp(V(-.066f,-.174f,-.099f),V(0,-.043f,.071f),Ease(.08f,.79f,cycle));
            magazine.localRotation=Quaternion.Euler(19*(1-cycle),0,0);
            cargo=magazine.localPosition+V(-.034f,-.022f,-.068f);
            if(!continuing)grab*=Ease(0,.24f,cycle);
        }
        grasp=Vector3.Lerp(grasp,cargo,grab)+V(-.1f,-.05f,.06f)*draw;
        grasp=Vector3.Lerp(grasp,V(-.074f,-.006f,-.11f-rack*.065f),rack);
        grasp=Vector3.Lerp(grasp,V(-.32f,-.07f,.26f),vault);
        float flex=.83f-.58f*Sin(grab*PI)-.66f*vault;
        if(present>0&&slot!=1){
            grasp=Vector3.Lerp(grasp,V(-.049f,-.076f,.048f),present*(1-turn));
            flex-=.32f*present*(1-turn);
        }
        offHand.Set(grasp,((slot==1||Supported)?-3:-48)*(1-grab)-20*vault,flex,0,(slot==1?1:-9)*(1-grab));
        barrelHeat=Max(0,barrelHeat-Dt*.36f);
        if(barrelHeat>.38f&&kickClock>.11f&&(smokeClock-=Dt)<=0&&quality!=2&&!simulate){
            smokeClock=.047f;
            var tip=gun.TransformPoint(0,0,current.length+(Silenced?.132f:.006f));
            Emit(haze,tip,up*.21f+view.transform.right*(.042f*Sin(Time.time*13)-.055f*gust),
                new Color(.64f,.72f,.8f,barrelHeat*.18f),.045f,.41f);
        }
    }

    bool TryVault(Vector3 wish){
        if(wish.sqrMagnitude<.45f||reload>0||grenadeTime>0||swap>0)return false;
        var dir=wish.normalized;
        if(!Physics.Raycast(Location+up*.44f,dir,out var edgeHit,1.12f,Walls))return false;
        if(!Physics.Raycast(edgeHit.point+dir*.16f+up*1.1f,-up,out var top,1.23f,Walls))return false;
        float height=top.point.y-Location.y;
        if(height<.45f||height>1.29f||top.normal.y<.83f)return false;
        var end=top.point+dir*.28f+up*.052f;
        if(Physics.CheckCapsule(end+up*.33f,end+up*1.5f,.312f,Walls)||
           Physics.CheckCapsule(Eye,Location+up*(height+1.87f),.29f,Walls))return false;
        climbStart=Location;climbEnd=end;climb=1;fall=0;velocity=Vector3.zero;
        Sound("impactPlate_light_003",.47f);return true;
    }
    void Vault(){
        climb=Max(0,climb-Dt/.47f);
        var p=Vector3.Lerp(climbStart,climbEnd,Ease(.34f,1,1-climb));
        p.y=Lerp(climbStart.y,climbEnd.y,Ease(0,.44f,1-climb))+.071f*Sin(PI*climb);
        player.Move(p-Location);
    }
}
