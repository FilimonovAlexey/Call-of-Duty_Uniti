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
    float nextShot,reload,grenadeTime,emp,empFlash,mark,fall,impactSide,grace;
    int rounds,reserve,grenades,ignoreMouse,stepIndex;
    bool crouch,killMark,weakMark;
    const int Walls=(1<<0)|(1<<9);
    const int Targets=Walls|(1<<11);
    const float Cycle=1.68f, EmpCycle=14;
    float Damp(float a,float b,float rate)=>Lerp(a,b,1-Exp(-rate*Dt));
    void InitPilot()
    {
        var obj=new GameObject("Operator"){layer=8};
        player=obj.AddComponent<CharacterController>();
        player.radius=.32f;player.height=1.81f;player.center=up*.91f;player.stepOffset=.36f;player.skinWidth=.035f;player.slopeLimit=48;
        gun=view.transform.Find("K31");magazine=gun.Find("Magazine");arm=gun.Find("Gloves");bolt=gun.Find("Bolt");
        view.transform.SetParent(player.transform,true);
        muzzle=new GameObject("Muzzle glow").AddComponent<Light>();muzzle.type=LightType.Point;muzzle.range=4;
        muzzle.color=new Color(1,.49f,.14f);muzzle.intensity=0;
    }
    void ResetPilot(Vector3 p,float heading)
    {
        player.enabled=false;player.transform.position=p;player.enabled=true;
        yaw=heading;pitch=0;hp=100;eyeHeight=1.64f;
        rounds=30;reserve=150;grenades=3;
        grace=1.4f;stepIndex=0;velocity=Vector3.zero;crouch=false;
        hitTime=nextShot=reload=grenadeTime=emp=empFlash=mark=zoom=recoil=rifleKick=slide=slideLock=sprint=step=fall=0;
        muzzle.intensity=0;
        view.fieldOfView=68;view.transform.localPosition=up*eyeHeight;
        view.transform.rotation=Quaternion.Euler(0,yaw,0);
    }
    void Pilot()
    {
        var delta=automatic||ignoreMouse>0||mouse==null?Vector2.zero:mouse.delta.ReadValue()*sensitivity;
        if(ignoreMouse>0)ignoreMouse--;
        yaw+=Clamp(delta.x,-42,42)*(1-zoom*.47f);
        pitch=Clamp(pitch-Clamp(delta.y,-42,42)*(1-zoom*.47f),-85,85);
        if(automatic){yaw=autoYaw;pitch=autoPitch;}
        Vector2 move=automatic?autoMove:new Vector2((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0));
        var wish=Quaternion.Euler(0,yaw,0)*V(move.normalized.x,0,move.normalized.y)*Clamp01(move.magnitude);
        var fire=automatic?autoFire:mouse!=null&&mouse.leftButton.isPressed;
        bool aim=(automatic?autoAim:mouse!=null&&mouse.rightButton.isPressed)&&reload<=0&&slide<=0&&grenadeTime<=0;
        bool fast=(automatic?autoSprint:Held(Key.LeftShift))&&move.y>.3f&&!fire&&!aim&&reload<=0;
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
            if(!crouch&&(automatic?autoJump:Pressed(Key.Space)))fall=6.3f;
        }else fall=Max(-32,fall-20*Dt);
        player.Move((velocity+up*fall)*Dt);
        if(Location.y< -3)Hurt(200,Eye+up);
        float walk=player.isGrounded?Clamp01(velocity.magnitude/4):0;
        if(walk>.1f&&slide<=0){
            step+=Dt*(velocity.magnitude*2.06f+.54f);
            if(FloorToInt(step/PI)>stepIndex){
                stepIndex=FloorToInt(step/PI);
                Sound("footstep_concrete_00"+(stepIndex%4),.18f+walk*.17f);
            }
        }else stepIndex=FloorToInt(step/PI);
        eyeHeight=Damp(eyeHeight,slide>0?.72f:crouch?.99f:1.64f,14);
        float bob=walk*(1-.8f*zoom);
        recoil=Damp(recoil,0,11);
        rifleKick=Damp(rifleKick,0,17);
        swayX=Damp(swayX,Clamp(delta.x,-3,3),13);
        swayY=Damp(swayY,Clamp(delta.y,-3,3),13);
        view.transform.localPosition=up*(eyeHeight+Sin(2*step)*.018f*bob);
        view.transform.rotation=Quaternion.Euler(pitch-recoil,yaw,-move.x*(1-zoom)*1.22f+slide*8+rifleKick*.34f);
        view.fieldOfView=68+5*sprint+slide*6-22*zoom+rifleKick*.46f;
        nextShot=Max(-.08f,nextShot-Dt);
        grenadeTime=Max(0,grenadeTime-Dt);grace-=Dt;
        mark=Max(0,mark-Dt);hitTime=Max(0,hitTime-Dt);
        emp=Max(0,emp-Dt);empFlash=Max(0,empFlash-Dt);
        if(hitTime<=0&&hp>0)hp=Min(100,hp+Dt*23);
        muzzle.intensity=Max(0,muzzle.intensity-Dt*550);
        if(reload>0){
            float prev=reload;reload=Max(0,reload-Dt);
            if(prev>1.39f&&reload<=1.39f)Sound("impactMetal_light_001",.66f);
            if(prev>.52f&&reload<=.52f)Sound("impactMetal_medium_002",.66f);
            if(prev>.27f&&reload<=.27f)Sound("switch_004",.49f);
            if(reload==0){int n=Min(30-rounds,reserve);rounds+=n;reserve-=n;}
        }
        if(((!automatic&&Pressed(Key.R))||rounds==0||autoReload)&&rounds<30&&reserve>0&&reload<=0&&grenadeTime<=0){
            reload=Cycle;
        }
        if(emp<=0&&(automatic?autoPulse:Pressed(Key.Q))){
            emp=EmpCycle;empFlash=.6f;
            Wave(Eye,18,5.5f,true);Sound("forceField_001",.71f);
        }
        if((automatic?autoThrow:Pressed(Key.G))&&grenades>0&&reload<=0&&grenadeTime==0){
            grenades--;grenadeTime=.61f;StartCoroutine(Toss(Eye,Face));
        }
        float cycle=reload>0?1-reload/Cycle:0;
        float change=SmoothStep(0,1,Sin(cycle*PI));
        float pull=SmoothStep(0,1,Clamp01((cycle-.13f)*6))*SmoothStep(0,1,Clamp01((.744f-cycle)*6));
        var rest=V(.164f,-.22f,.354f);
        float free=1-zoom;
        float dip=Sin(grenadeTime/.61f*PI);
        gun.localPosition=.35f*(Vector3.Lerp(rest,V(0,-.085f,.271f),zoom)+
            V((.009f*Sin(step)*bob-.0044f*swayX)*free-.053f*change,
            (.008f*Cos(step*2)*bob+.003f*Sin(run*2)+.0045f*swayY)*free-.043f*sprint+.013f*rifleKick-.16f*dip+.046f*change,
            -.018f*rifleKick-.035f*sprint+.07f*change));
        gun.localRotation=Quaternion.Euler((-3.2f+1.28f*Cos(step*2)*bob+12*sprint)*free-2*rifleKick-7*change+dip*24,
            (-10-13*sprint-swayX*.57f)*free+change*17,
            (-3+swayX*.36f+sprint*14)*free+change*46-slide*21);
        magazine.localPosition=V(-.026f,-.337f,-.06f)*pull;
        arm.localPosition=V(-.049f,-.10f,-.126f)*change+V(0,-.31f,-.07f)*pull;
        bolt.localPosition=V(0,0,-.042f*rifleKick);
        if(fire&&nextShot<=0&&rounds>0&&reload==0&&grenadeTime<=0){
            nextShot=Max(0,nextShot+.087f);rounds--;shots++;
            Shoot((1-zoom)*(.009f+.014f*walk)+.0015f+rifleKick*.005f);
        }
    }
    void Shoot(float spread)
    {
        Vector3 direction=(Face+Random.insideUnitSphere*spread).normalized;
        var origin=gun.TransformPoint(0,0,.531f);
        var end=Eye+direction*135;
        if(Physics.Raycast(Eye,direction,out var hit,135,Targets,QueryTriggerInteraction.Ignore)){
            end=hit.point;
            var d=swarm.Find(x=>x.t==hit.transform);
            bool weak=false;
            if(d!=null){
                var local=d.t.InverseTransformPoint(end);
                weak=Abs(local.x)<.205f&&Abs(local.y)<.168f&&local.z>.36f;
                hits++;mark=.17f;weakMark=weak;
                Damage(d,weak?80:34);killMark=d.hp<=0;
                Sound(killMark?"impactMetal_003":"click_002",killMark?.4f:.48f);
            }
            else if(hit.transform.name=="Fuel")Ignite(hit.transform);
            Burst(end+hit.normal*.08f,new Color(1,.51f,.17f),weak?12:5);
        }
        Trace(origin,end,new Color(2.9f,1.23f,.39f,.87f),.021f,.045f);
        Emit(sparks,origin,Face*.88f,new Color(2.35f,1.61f,.58f),.105f,.05f);
        muzzle.transform.position=Eye+Face*.8f+view.transform.right*.17f;
        muzzle.intensity=21;
        recoil=Min(3.1f,recoil+(zoom>.6f?.63f:.94f));
        rifleKick=Min(1.5f,rifleKick+1);
        yaw+=Random.Range(-.23f,.23f);pitch-=.098f;
        Sound("shot"+Random.Range(0,3),.54f);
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


