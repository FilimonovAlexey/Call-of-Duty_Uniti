using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Operation
{
    CharacterController player;
    Transform gun,magazine,arm,bolt;
    Light muzzle;
    Vector3 velocity,slideVector;
    float hp,hitTime,yaw,pitch,recoil,rifleKick,zoom,step,eyeHeight,swayX,swayY,sprint,slide,slideLock;
    float burstHeat, nextShot,reload,grenadeTime,emp,empFlash,mark,fall,impactSide,grace;
    int rounds,reserve,grenades,ignoreMouse,stepIndex;
    bool crouch,killMark,weakMark;
    const int Walls=(1<<0)|(1<<9);
    const int Targets=Walls|(1<<11)|(1<<12);
    const float EmpCycle=14;
    float Damp(float a,float b,float rate)=>Lerp(a,b,1-Exp(-rate*Dt));
    void InitPilot()
    {
        var obj=new GameObject("Operator"){layer=8};
        player=obj.AddComponent<CharacterController>();
        player.radius=.32f;player.height=1.81f;player.center=up*.91f;player.stepOffset=.36f;player.skinWidth=.035f;player.slopeLimit=48;
        gun=view.transform.Find("K31");InitLoadout();
        view.transform.SetParent(player.transform,true);
        muzzle=new GameObject("Muzzle glow").AddComponent<Light>();muzzle.type=LightType.Point;muzzle.range=4;
        muzzle.color=new Color(1,.49f,.14f);muzzle.intensity=0;
    }
    void ResetPilot(Vector3 p,float heading)
    {
        player.enabled=false;player.transform.position=p;player.enabled=true;
        yaw=heading;pitch=0;hp=100;eyeHeight=1.64f;
        ResetLoadout();grenades=3;
        burstHeat=0;grace=1.4f;stepIndex=0;velocity=Vector3.zero;crouch=false;
        hitTime=nextShot=reload=grenadeTime=emp=empFlash=mark=zoom=recoil=rifleKick=slide=slideLock=sprint=step=fall=0;
        muzzle.intensity=0;
        view.fieldOfView=68;view.transform.localPosition=up*eyeHeight;
        view.transform.rotation=Quaternion.Euler(0,yaw,0);
    }
    void Pilot()
    {
        attachment=Max(0,attachment-Dt);kickClock+=Dt;SelectGear();
        var delta=automatic||ignoreMouse>0||mouse==null?Vector2.zero:mouse.delta.ReadValue()*sensitivity;
        if(ignoreMouse>0)ignoreMouse--;
        yaw+=Clamp(delta.x,-42,42)*Lerp(1,SightFov/86f,zoom);
        pitch=Clamp(pitch-Clamp(delta.y,-42,42)*Lerp(1,SightFov/86f,zoom),-85,85);
        if(automatic){yaw=autoYaw;pitch=autoPitch;}
        Vector2 move=automatic?autoMove:new Vector2((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0));
        var wish=Quaternion.Euler(0,yaw,0)*V(move.normalized.x,0,move.normalized.y)*Clamp01(move.magnitude);
        var fire=automatic?autoFire:mouse!=null&&mouse.leftButton.isPressed;
        bool aim=(automatic?autoAim:mouse!=null&&mouse.rightButton.isPressed)&&reload<=0&&slide<=0&&grenadeTime<=0&&swap<=0&&climb<=0&&attachment<=0;
        bool fast=(automatic?autoSprint:Held(Key.LeftShift))&&move.y>.3f&&!fire&&!aim&&reload<=0&&swap==0&&climb==0;
        bool low=!automatic&&(Held(Key.LeftCtrl)||Held(Key.C));
        slideLock-=Dt;
        if(slideLock<=0&&fast&&(Pressed(Key.LeftCtrl)||Pressed(Key.C))&&player.isGrounded&&!automatic){
            slide=.74f;slideLock=1.22f;slideVector=wish;
            Sound("impactPlate_light_003",.54f);
        }
        slide=Max(0,slide-Dt);
        crouch=low||slide>0||Physics.CheckSphere(Location+up*1.56f,.25f,Walls);
        player.height=crouch?1.13f:1.81f;player.center=up*(player.height*.5f+.007f);
        sprint=Damp(sprint,fast&&!crouch?1:0,10);
        zoom=Damp(zoom,aim?1:0,16);
        float speed=crouch?2.55f:fast?7.8f:aim?3.12f:4.82f;
        var target=slide>0?slideVector*(4+slide*8.6f)+wish: wish*speed;
        velocity=Vector3.MoveTowards(velocity,target,Dt*(player.isGrounded?39:14));
        if(player.isGrounded){
            if(fall< -6.8f){Sound("footstep_concrete_003",.68f);rifleKick+=.41f;}
            fall=-2.4f;
            if(!crouch&&climb==0&&(automatic?autoJump:Pressed(Key.Space))&&!TryVault(wish))fall=6.3f;
        }else fall=Max(-32,fall-20*Dt);
        if(climb>0)Vault();else player.Move((velocity+up*fall)*Dt);
        if(Location.y< -3)Hurt(200,Eye+up);
        float walk=player.isGrounded?Clamp01(velocity.magnitude/4):0;
        if(walk>.1f&&slide<=0){
            step+=Dt*(velocity.magnitude*2.06f+.54f);
            if(FloorToInt(step/PI)>stepIndex){
                stepIndex=FloorToInt(step/PI);
                Sound(chapter==2?"impactPlate_light_003":"footstep_concrete_00"+(stepIndex%4),crouch?.09f:.18f+walk*.17f);
                if(!crouch)Noise(Location,fast?10:3.2f);
            }
        }else stepIndex=FloorToInt(step/PI);
        eyeHeight=Damp(eyeHeight,slide>0?.72f:crouch?.99f:1.64f,14);
        float bob=(steady?0:1)*walk*(1-.8f*zoom);
        burstHeat=Max(0,burstHeat-Dt*(kickClock>.15f?5:.4f));
        recoil=Damp(recoil,0,slot==3?6:11);
        rifleKick=Damp(rifleKick,0,17);
        swayX=Damp(swayX,Clamp(delta.x,-3,3),13);
        swayY=Damp(swayY,Clamp(delta.y,-3,3),13);
        view.transform.localPosition=up*(eyeHeight+Sin(2*step)*.018f*bob);
        view.transform.rotation=Quaternion.Euler(pitch-recoil,yaw,steady?0:-move.x*(1-zoom)*1.22f+slide*8+rifleKick*.34f);
        view.fieldOfView=Lerp(fieldAngle,SightFov,zoom)+(steady?0:5*sprint+slide*6+rifleKick*.46f);
        nextShot=nextShot>0?Max(-Dt,nextShot-Dt):0;
        grenadeTime=Max(0,grenadeTime-Dt);grace-=Dt;
        mark=Max(0,mark-Dt);hitTime=Max(0,hitTime-Dt);
        emp=Max(0,emp-Dt);empFlash=Max(0,empFlash-Dt);
        if(hitTime<=0&&hp>0)hp=Min(100,hp+Dt*23);
        muzzle.intensity=Max(0,muzzle.intensity-Dt*550);
        Load(fire);
        if(emp<=0&&(automatic?autoPulse:Pressed(Key.Q))){
            emp=EmpCycle;empFlash=.6f;
            Wave(Eye,18,5.5f,true);Sound("forceField_001",.71f);
        }
        if((automatic?autoThrow:Pressed(Key.G))&&grenades>0&&reload<=0&&grenadeTime==0&&swap<=0&&climb<=0){
            grenades--;grenadeTime=.61f;StartCoroutine(Toss(Eye,Face));
        }
        InspectWeapon(aim||fire||fast);
        AnimateRifle(bob);
        if(fire&&(slot!=1||!heldFire)&&nextShot<=0&&rounds>0&&reload==0&&grenadeTime<=0&&swap<=0&&climb<=0&&attachment<=0){
            nextShot=current.delay+(heldFire?Max(-.025f,nextShot):0);
            rounds--;shots++;kickClock=0;
            float spread=(1-zoom)*(.009f+.014f*walk)+(slot==3?.00035f:.0015f)+rifleKick*.005f;
            Shoot(slot==2?.057f-.018f*zoom:spread*(Supported?.76f:1));
        }
        heldFire=fire;
    }
    void Shoot(float spread)
    {
        var origin=gun.TransformPoint(0,0,current.length+(Silenced?.123f:.008f));
        bool contact=false,crit=false,lethal=false;
        for(int i=0;i<current.pellets;i++){
            var direction=(Face+Random.insideUnitSphere*spread).normalized;
            var end=Eye+direction*135;
            if(Physics.Raycast(Eye,direction,out var hit,135,Targets|(1<<13),QueryTriggerInteraction.Ignore)){
                end=hit.point;
                float power=current.damage;
                if(slot==0)power*=Lerp(1,.72f,InverseLerp(Silenced?12:19,44,hit.distance));
                if(slot==1)power*=Lerp(1,.61f,InverseLerp(9,26,hit.distance));
                if(slot==2)power*=Lerp(1,.32f,InverseLerp(10,25,hit.distance));
                if(hit.transform.gameObject.layer==12){
                    if(hurtBox.TryGetValue(hit.collider,out var guard)&&guard.life>0){
                        bool head=hit.collider==guard.helmet;
                        contact=true;crit|=head;
                        Wound(guard,power*(head?2.9f:1),head);
                        lethal|=guard.life<=0;
                    }
                }else if(hit.transform.gameObject.layer==11){
                    var d=swarm.Find(x=>x.t==hit.transform);
                    if(d!=null){
                        var local=d.t.InverseTransformPoint(end);
                        bool weak=d.exposed?Abs(local.x)>.31f:Abs(local.x)<.205f&&Abs(local.y)<.168f&&local.z>.36f;
                        crit|=weak;contact=true;Damage(d,weak?power*2.35f:power);lethal|=d.hp<=0;
                    }
                }else if(hit.collider.TryGetComponent<ShipFitting>(out var fitting))BreakFitting(fitting);
                else if(hit.transform.IsChildOf(jammer))DisableJammer();
                else if(hit.transform.IsChildOf(breaker))Sabotage();
                else if(hit.transform.name=="Fuel")Ignite(hit.transform);
                else if(!Crack(hit.collider,slot==2?power*2:power,end,direction)&&i<3){
                    Scar(hit);
                    if(i==0)At(hit.transform.gameObject.layer==9?"impactPlate_light_003":"impactMetal_light_001",end,.28f,Random.Range(.84f,1.24f));
                }
                if(i<3)Burst(end+hit.normal*.041f,new Color(1,.53f,.21f),crit?10:4);
            }
            if(i<3)Trace(origin,end,new Color(2.9f,1.23f,.39f,.87f),slot==2?.011f:.019f,.039f);
        }
        if(contact){
            hits++;mark=.17f;weakMark=crit;killMark=lethal;
            Sound(lethal?"impactMetal_003":"click_002",lethal?.4f:.48f);
        }
        Emit(sparks,origin,Face*.88f,new Color(2.35f,1.61f,.58f),Silenced?.033f:.105f,.05f);
        Emit(haze,origin,up*.53f+Face*.31f,new Color(.76f,.82f,.87f,.31f),.09f,.37f);
        muzzle.transform.position=Eye+Face*.8f+view.transform.right*.17f;
        muzzle.intensity=reduceFlash?0:Silenced?3:21;
        if(slot==0)burstHeat=Min(1,burstHeat+.2f);
        barrelHeat=Min(1,barrelHeat+(slot==0?.208f:slot==1?.28f:.65f));
        var kick=current.kick*(Supported?.76f:1)*(crouch?.78f:1)*(slot==0?.87f+.55f*burstHeat:1);
        recoil=Min(4.6f,recoil+kick*(zoom>.6f?.63f:.94f));
        rifleKick=Min(2.4f,rifleKick+kick);
        yaw+=(Random.Range(-.13f,.13f)+Sin(shots*.82f)*burstHeat*.21f)*kick;pitch=Max(-85,pitch-.13f*kick);
        At("shot"+Random.Range(0,3),Eye,Silenced?.25f:.56f,(Silenced?1.37f:1)*(slot==3?.62f:slot==2?.71f:slot==1?1.14f:1));
        if(slot>=2)Sound("lowFrequency_explosion_000",.29f);
        StartCoroutine(Eject(slot,sortie));
        Noise(Location,Silenced?slot==1?4:8:slot==3?48:31);
    }
    void Hurt(float damage,Vector3 from){
        if(hp<=0||mode!=Mode.Live||grace>0)return;
        hp=Max(0,hp-damage*(Veteran?1.36f:1));hitTime=3.7f;
        var side=view.transform.InverseTransformDirection(from-Eye);
        impactSide=Atan2(side.x,side.z)*Rad2Deg;
        Sound("impactPunch_heavy_001",.54f);
        if(hp<=0)SetMode(Mode.Down);
    }
}


