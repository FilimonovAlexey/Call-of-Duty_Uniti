using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    enum Role { Rifle, Scout, Marksman, Heavy, Controller }
    sealed class Guard
    {
        public Transform root,head,chest,tip;
        public Animation anim;
        public LineRenderer beam;
        public Collider helmet;
        public Role role;
        public string pose;
        public Vector3 home,goal,report,aim;
        public readonly List<Vector3> path=new();
        public float suspicion;
        public string post;
        public float side,life,max,awareness,rethink,contact,delay,stagger,cover,attack,reload,patrol,call,stepSound;
        public int burst,rounds;
        public bool seen,radio,relocate,reinforced;
        public Vector3 Center=>chest.position+up*.13f;
        public void Play(string clip,float speed=1){
            if(pose==clip&&anim.IsPlaying(clip))return;
            anim[clip].speed=speed;
            if(pose==null)anim.Play(clip);
            else anim.CrossFade(clip,.122f);
            pose=clip;
        }
    }
    DeckPaths routes;
    readonly List<Guard> patrols=new();
    readonly Dictionary<Collider,Guard> hurtBox=new();
    readonly HashSet<Vector3> clearedPosts=new();
    int personnel,savedPersonnel,coverMoves,radioCalls,flanks;
    static readonly string[] names={"ШТУРМОВИК","РАЗВЕДЧИК","СНАЙПЕР","БРОНЯ","ОПЕРАТОР"};
    static readonly Color[] bands={new(1,.24f,.05f),new(1,.63f,.04f),new(.99f,.85f,.44f),new(1,.024f,.04f),new(.57f,.31f,1)};
    void ClearSquad(){
        foreach(var g in patrols)if(g.root){
            g.root.gameObject.SetActive(false);Destroy(g.root.gameObject);
        }
        patrols.Clear();hurtBox.Clear();
    }
    void Sentry(Role role,float x,float z,bool alert=false,float floor=0){
        string post=chapter+"/"+role+"/"+x.ToString(System.Globalization.CultureInfo.InvariantCulture)+"/"+z.ToString(System.Globalization.CultureInfo.InvariantCulture)+"/"+floor;
        if(defeated.Contains(post))return;
        var p=routes.Snap(V(x,chapter==0?DeckPaths.Ground(z):floor,z));
        if(clearedPosts.Contains(p))return;
        var root=Instantiate(transform.Find("Templates/Sentinel"),p,Quaternion.Euler(0,z>Location.z?180:0,0));
        var g=new Guard{post=post,role=role,root=root,home=p,goal=p,side=x>=0?1:-1,
            anim=root.GetComponent<Animation>(),max=role==Role.Heavy?215:role==Role.Scout?75:96,
            patrol=Random.Range(1.1f,3.4f),delay=Random.Range(.74f,1.16f),rounds=12};
        g.life=g.max;
        var skin=root.GetComponent<SkinnedMeshRenderer>();
        var bones=skin.bones;
        Transform Bone(string name)=>System.Array.Find(bones,b=>b.name==name);
        g.head=Bone("Head");g.chest=Bone("Chest");
        g.tip=Bone("Socket_Hand_R").Find("PatrolRifle/Flash");
        var props=new MaterialPropertyBlock();
        var palette=skin.sharedMaterials;
        for(int i=0;i<palette.Length;i++){
            bool stripe=palette[i].name=="Stripe";
            if(!stripe&&palette[i].name!="Carrier")continue;
            props.Clear();
            var tint=bands[(int)role];
            props.SetColor("_BaseColor",stripe?tint:role==Role.Heavy?new Color(.46f,.51f,.55f):role==Role.Scout?new Color(.52f,.65f,.41f):new Color(.78f,.64f,.47f));
            if(stripe)props.SetColor("_EmissionColor",tint*.85f);
            skin.SetPropertyBlock(props,i);
        }
        void Capsule(Transform bone,float height,float radius,float mid){
            var c=bone.gameObject.AddComponent<CapsuleCollider>();
            c.center=up*mid;c.height=height;c.radius=radius;hurtBox[c]=g;
        }
        Capsule(g.chest,.48f,.202f,.102f);Capsule(Bone("Hips"),.43f,.175f,.075f);
        var helmet=g.head.gameObject.AddComponent<SphereCollider>();helmet.center=up*.126f;helmet.radius=.162f;
        g.helmet=helmet;hurtBox[helmet]=g;
        foreach(var side in new[]{"_R","_L"}){
            Capsule(Bone("UpperLeg"+side),.49f,.1f,.21f);
            Capsule(Bone("LowerLeg"+side),.47f,.088f,.20f);
            Capsule(Bone("UpperArm"+side),.34f,.093f,.108f);
            Capsule(Bone("LowerArm"+side),.26f,.069f,.104f);
        }
        if(role==Role.Heavy){
            root.localScale=V(1.2f,1.05f,1.16f);
            Instantiate(transform.Find("Templates/CeramicVest"),g.chest,false);
            g.rounds=24;
        }
        if(role==Role.Controller)Instantiate(transform.Find("Templates/UplinkPack"),g.chest,false);
        if(role==Role.Scout||role==Role.Controller)
            Instantiate(transform.Find("Templates/Optical bridge"),g.head,false);
        if(role==Role.Marksman||role==Role.Rifle)
            Instantiate(transform.Find("Templates/Bedroll"),g.chest,false);
        if(role!=Role.Heavy)Instantiate(transform.Find("Templates/Field radio"),g.chest,false);
        if(role==Role.Marksman){
            var tube=Instantiate(suppressor,g.tip,false);
            tube.localPosition=Vector3.zero;tube.localRotation=Quaternion.LookRotation(Vector3.right,Vector3.forward);
            tube.localScale=Vector3.one*1.18f;tube.gameObject.SetActive(true);
            var scope=Instantiate(lens,g.tip.parent,false);
            scope.localPosition=V(.108f,0,.176f);
            scope.localRotation=tube.localRotation;scope.localScale=Vector3.one*1.37f;
            scope.gameObject.SetActive(true);
            g.beam=Line(root,new Color(3,.12f,.015f,.65f),.019f);g.beam.enabled=false;
        }
        patrols.Add(g);g.Play("idle_rifle");g.anim.Sample();
        if(alert)Ping(g,Location,8);
    }
    void SpawnSquad(){
        ClearSquad();routes=new DeckPaths(chapter);routes.Gate(Open);
        if(chapter>0){ChapterGarrison();return;}
        if(yard)YardGarrison();
        else{
            Sentry(Role.Rifle,-1,-27);Sentry(Role.Scout,-12,-21);
            Sentry(Role.Rifle,9,-28);Sentry(Role.Heavy,2,-14);
        }
    }
    static void Ping(Guard g,Vector3 source,float seconds){
        if(g.awareness<=0)g.rethink=.06f;
        g.awareness=Max(seconds,g.awareness);g.report=source;
    }
    void Noise(Vector3 location,float radius){
        if(thunderMask>0&&radius<40&&!UnderRoof(location))radius*=.24f;
        foreach(var g in patrols){
            if(g.life<=0)continue;
            float d=Vector3.Distance(g.root.position,location);
            if(d<radius&&(!Physics.Linecast(g.head.position,location+up*.87f,Walls)||d<radius*.58f))
                {Ping(g,location,5);search=Max(search,5);}
        }
    }
    void Wound(Guard g,float power,bool head=false){
        if(g.life<=0)return;
        g.life-=power*(g.role==Role.Heavy&&!head?.82f:1);
        Ping(g,Location,7);
        g.stagger=Max(g.stagger,g.role==Role.Heavy?.09f:.18f);
        if(g.life>0){
            if(g.life<g.max*.37f){g.relocate=true;g.rethink=.12f;}
            return;
        }
        personnel++;g.path.Clear();
        if(g.beam)g.beam.enabled=false;
        foreach(var c in g.root.GetComponentsInChildren<Collider>())c.enabled=false;
        g.Play("die",1.35f);
        At("impactPunch_heavy_001",g.root.position,.4f,.73f);
    }
    void TrackSquad(){
        routes.Gate(gate.localPosition.y>2.1f);
        seenMeter=0;
        foreach(var d in swarm)if(d!=linked&&d.hp>0&&d.stun<=0)seenMeter=Max(seenMeter,d.focus);
        foreach(var g in patrols){
            if(g.life<=0)continue;
            var root=g.root;
            var p=root.position;
            Vector3 offset=Eye-(p+up*1.5f);
            float range=offset.magnitude;
            bool sniper=g.role==Role.Marksman, scout=g.role==Role.Scout,heavy=g.role==Role.Heavy;
            bool watching=g.awareness>0||range<5||Vector3.Dot(root.forward,offset.normalized)>.35f;
            float vision=sniper?46:scout?24:28;
            if(chapter==0&&Off(0))vision*=sniper?.54f:.82f;
            if(chapter==1&&alarm<=0)vision*=.64f;
            if(crouch&&g.awareness<=0)vision*=.61f;
            bool visible=watching&&range<vision&&!Physics.Linecast(p+up*1.5f,Eye,Walls);
            float identify=range<5||alarm>0?.09f:crouch?1.28f:.56f;
            g.suspicion=Clamp01(g.suspicion+Dt*(visible?1/identify:-1.28f));
            if(visible)seenMeter=Max(seenMeter,g.suspicion);
            bool sees=visible&&g.suspicion>=1;
            g.awareness=Max(0,g.awareness-Dt);g.stagger=Max(0,g.stagger-Dt);
            g.attack=Max(0,g.attack-Dt);g.rethink-=Dt;g.patrol-=Dt;g.stepSound-=Dt;
            if(g.beam)g.beam.enabled=false;
            if(sees){
                g.contact+=Dt;
                if(!g.seen)g.rethink=Min(.27f,g.rethink);
                Ping(g,Location,6.7f);
                if(g.radio){alarm=3;search=9;}
                if(!g.radio&&g.contact>.48f){
                    g.radio=true;radioCalls++;
                    RaiseAlarm(g.report);
                    At("switch_004",p,.29f,.77f);
                }
            }else{
                g.contact=0;g.burst=0;g.delay=Max(g.delay,.43f);
                if(g.awareness==0&&g.radio){
                    g.radio=false;g.call=0;routes.Navigate(g,g.home,false,patrols);g.patrol=5;
                }
            }
            g.seen=sees;
            if(g.role==Role.Controller&&!g.reinforced&&g.awareness>0&&(chapter!=0||!Off(1))&&alarm>0){
                g.call+=Dt;
                if(g.call>3.27f&&g.call<4.2f){
                    g.Play("throw_rifle",1.4f);continue;
                }
                if(g.call>=4.2f){
                    g.reinforced=true;
                    var launch=p+up*4.2f;
                    if(Physics.CheckSphere(launch,.72f,Walls))launch=p+up*2.6f;
                    Deploy(launch.x,launch.y,launch.z,false,true);
                    Radio("Оператор поднял дрон. Используй импульс.","РАЗВЕДКА",2.8f);
                }
            }
            if(g.reload>0){
                g.reload=Max(0,g.reload-Dt);
                if(g.reload==0)g.rounds=heavy?24:12;
            }
            bool investigate=g.awareness>0;
            if(investigate&&g.rethink<=0&&g.burst==0&&g.reload==0){
                routes.Navigate(g,g.report,sees,patrols);
                if(g.path.Count>0&&sees){coverMoves++;if(scout)flanks++;}
                g.rethink=sees?(scout?2.75f:3.8f):1.78f;
            }else if(!investigate&&g.patrol<=0){
                g.patrol=Random.Range(4,7f);
                routes.Navigate(g,g.home+V(Random.Range(-3,4),0,Random.Range(-3,4)),false,patrols);
            }
            g.cover=Max(0,g.cover-Dt);
            bool hide=g.cover>0&&!heavy;
            bool moving=g.path.Count>0&&g.stagger==0&&g.burst==0&&g.reload==0&&!hide;
            Vector3 facing=investigate?g.report-p:root.forward;
            if(moving){
                int i=g.path.Count-1;
                var next=g.path[i];
                var direction=next-p;
                if(!sees||Vector3.Dot(direction.normalized,facing.normalized)<.17f)facing=direction;
                float speed=!investigate?1.33f:scout?4.21f:heavy?1.85f:3.05f;
                var q=Vector3.MoveTowards(p,next,Dt*speed);
                if(chapter==0)q.y=DeckPaths.Ground(q.z)+.026f;
                if(Physics.CheckCapsule(q+up*.43f,q+up*1.46f,.27f,Walls)){
                    g.path.Clear();g.rethink=.25f;
                }else{
                    root.position=q;
                    if((next-q).sqrMagnitude<.0025f)g.path.RemoveAt(i);
                    if(g.stepSound<=0){At(chapter==2?"impactPlate_light_003":"footstep_concrete_002",p,Physics.Linecast(Eye,p+up,Walls)?.07f:.22f,1.04f);g.stepSound=investigate?.34f:.58f;}
                }
            }
            facing.y=0;
            if(facing.sqrMagnitude>.01f)root.rotation=Quaternion.RotateTowards(root.rotation,Quaternion.LookRotation(facing),Dt*348);
            bool aligned=Vector3.Dot(root.forward,offset.normalized)>.77f;
            if(g.stagger>0){g.Play("hit",1.35f);g.burst=0;g.delay=Max(.36f,g.delay);continue;}
            if(g.reload>0){g.Play("reload_rifle",1.18f);continue;}
            if(hide){g.Play("crouch_rifle");continue;}
            g.Play(g.attack>0?"fire_rifle":moving?(investigate?"run_rifle":"walk_rifle"):investigate?"aim_rifle":"idle_rifle");
            if(!sees||!aligned||g.contact<.28f)continue;
            if(!moving||!sniper)g.delay-=Dt;
            if(sniper&&g.delay<.94f){
                if(g.delay>.25f)g.aim=Eye;
                g.beam.enabled=true;
                g.beam.SetPosition(0,g.tip.position);g.beam.SetPosition(1,g.aim);
            }
            if(g.delay>0)continue;
            if(Physics.Linecast(g.tip.position,Eye,Walls)){g.rethink=Min(.28f,g.rethink);continue;}
            if(g.burst==0){g.burst=sniper?1:heavy?5:3;if(!sniper)g.aim=Eye;}
            Vector3 start=g.tip.position;
            var target=g.aim+Random.insideUnitSphere*(sniper?.1f:.41f+range*(Veteran?.009f:.018f));
            var end=target+(target-start).normalized*3;
            bool blocked=Physics.Linecast(start,end,out var hit,Walls);
            if(blocked)end=hit.point;
            if((target-Eye).sqrMagnitude<.37f&&(!blocked||hit.distance>=(Eye-start).magnitude-.08f))
                Hurt(sniper?31:heavy?6:7,p);
            Trace(start,end,new Color(3,.83f,.19f),sniper?.04f:.019f,.08f);
            Emit(sparks,start,root.forward,new Color(3,1,.26f),.29f,.067f);
            At("shot1",start,.44f,heavy?.75f:sniper?.68f:1.08f);
            g.attack=.29f;g.rounds--;g.burst--;g.delay=.127f;
            if(g.burst>0)continue;
            g.delay=(sniper?2.53f:Random.Range(1.36f,2.1f))*(Veteran?.76f:1);
            if(g.rounds<=0){
                g.reload=1.89f;At("Seat",p,.33f);
            }else if(!moving&&!heavy){
                g.cover=Random.Range(.52f,1.04f);
                if(g.rethink<1.7f||scout)g.relocate=true;
            }
        }
    }
}
