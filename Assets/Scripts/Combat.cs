using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Operation
{
    sealed class Interceptor
    {
        public Transform t;
        public Transform[] fans;
        public LineRenderer beam;
        public Light sensor;
        public bool heavy,alert,guardian,exposed;
        public float lost,focus;
        public Vector3 home,lockPoint;
        public float phase,hp,delay,stun,lockTime,panic,friendly;
        public int volley;
    }
    readonly List<Interceptor> swarm=new();
    void Deploy(float x,float y,float z,bool heavy=false,bool alert=false){
        var p=V(x,y,z);
        var body=Instantiate(transform.Find("Templates/Wasp"),p,Quaternion.Euler(0,180,0));
        body.gameObject.layer=11;
        if(heavy)body.localScale*=1.7f;
        var light=new GameObject("Threat").AddComponent<Light>();
        light.transform.SetParent(body,false);light.transform.localPosition=V(0,-.06f,.63f);
        light.color=new Color(1,.08f,.013f);light.range=heavy?6:4.5f;light.intensity=6;
        var beam=Line(body,new Color(1,.05f,.03f,.4f),.023f);
        beam.enabled=false;
        var d=new Interceptor{t=body,home=p,heavy=heavy,sensor=light,alert=alert,beam=beam,guardian=heavy&&(chapter==2||z>75),
            hp=heavy?375:94,phase=Random.Range(0f,6f),delay=Random.Range(.77f,1.96f)};
        d.fans=new Transform[4];for(int i=0;i<4;i++)d.fans[i]=body.GetChild(i);
        if(d.guardian){var parts=Instantiate(couplers,body,false);parts.name="Couplers";}
        swarm.Add(d);
    }
    void Damage(Interceptor d,float power){
        if(d.hp<=0)return;
        d.hp-=power;d.alert=true;d.panic=.16f;
        if(d.guardian&&!d.exposed&&d.hp<=185){BreakShield(d);return;}
        if(d.hp>0)return;
        kills++;
        var p=d.t.position;
        d.t.gameObject.SetActive(false);
        Destroy(d.t.gameObject,.18f);
        Boom(p,d.heavy?2:1);
        if(d.guardian&&chapter==2)HelmOrders();
        else if(d.guardian)Say("Green","Вижу твой маяк. Иду на посадку.");
    }
    void TickCombat()
    {
        for(int j=swarm.Count-1;j>=0;j--){
            var d=swarm[j];
            if(d.hp<=0){swarm.RemoveAt(j);continue;}
            var t=d.t;var p=t.position;
            for(int i=0;i<4;i++)d.fans[i].Rotate(0,(i%2==0?1:-1)*Dt*(d.stun>0?85:1680),0);
            if(d==linked){Escort(d);continue;}
            d.stun=Max(0,d.stun-Dt);d.panic=Max(0,d.panic-Dt);
            var to=Eye-p;var dist=to.magnitude;
            bool clear=!Physics.Linecast(p,Eye,Walls);
            bool sight=clear&&dist<(alarm>0?30:crouch?9:chapter==1?15:22);
            d.focus=Clamp01(d.focus+Dt*(sight?crouch?.74f:1.72f:-1.6f));
            if(d.focus>=1&&!d.alert){d.alert=true;RaiseAlarm(Location);}
            d.lost=sight?0:d.lost+Dt;
            if(!d.guardian&&d.lost>6&&!Defending)d.alert=false;
            float cycle=run*1.18f+d.phase;
            var status=V(Sin(cycle*.85f)*1.76f,Sin(cycle*1.45f)*.36f,Cos(cycle*.8f)*1.17f);
            var target=d.home+status;
            float speed=d.heavy?3.9f:5.3f;
            d.beam.enabled=false;
            if(d.stun>0){
                d.lockTime=0;d.volley=0;d.sensor.intensity=1;d.delay=.74f;
                d.sensor.color=Color.cyan;
                target=p+V(.06f*Sin(cycle),Clamp((Location.y+1.37f)-p.y,-1.3f,.21f),.06f);
                t.rotation=Quaternion.Slerp(t.rotation,Quaternion.Euler(18,t.eulerAngles.y,23),Dt*3);
            }else{
                d.sensor.color=new Color(1,.06f,.01f);
                d.sensor.intensity=d.panic>0?25:5;
                var facing=Quaternion.LookRotation(to.normalized);
                t.rotation=Quaternion.Slerp(t.rotation,facing*Quaternion.Euler(d.panic*58,0,Sin(cycle)*7),1-Exp(-8*Dt));
                if(d.alert){
                    var dir=Vector3.ProjectOnPlane(-to,up).normalized;
                    float orbit=d.heavy?13.8f:9.65f;
                    target=Location+dir*orbit+up*(d.heavy?4.8f:3.32f)+status+
                        Vector3.Cross(dir,up)*(3.1f*Sin(.77f*cycle));
                    if(!clear)target=d.home+status;
                    target.y=Clamp(target.y,Location.y+1.9f,Location.y+6.8f);
                    // Keep the lines of fire through the two entrances of the communications room.
                    if(chapter==0&&InRoom&&p.z>40&&p.z<84&&!d.guardian)
                        target=V(Sin(cycle*.72f)*1.68f,2.57f+status.y,p.z<59?51:66.9f);
                    if(d.guardian){
                        target=d.home+V((d.exposed?7.3f:4.7f)*Sin(cycle*(d.exposed?1.1f:.51f)),status.y*2-(d.exposed?1.1f:0),-3+3*Cos(.5f*cycle));
                        if(d.exposed){speed=7;d.sensor.color=Color.yellow;}
                    }
                    if(dist<32&&clear){
                        d.delay-=Dt;
                        if(d.delay<=0){
                            speed=.8f;
                            if(d.lockTime==0){
                                d.lockPoint=Eye;
                                At("error_006",p,.34f,1.12f);
                            }
                            d.lockTime+=Dt;
                            float time=d.exposed?.83f:d.heavy?1.36f:Veteran?.74f:1.03f;
                            if(d.lockTime<time*.66f)d.lockPoint=Vector3.Lerp(d.lockPoint,Eye,Dt*9);
                            var eye=t.TransformPoint(0,-.02f,.51f);
                            d.beam.enabled=true;d.beam.SetPosition(0,eye);d.beam.SetPosition(1,d.lockPoint);
                            d.beam.widthMultiplier=.014f+.033f*Clamp01(d.lockTime/time);
                            d.sensor.intensity=12+d.lockTime*17;
                            if(d.lockTime>time+d.volley*.104f){
                                var aim=d.lockPoint+Random.insideUnitSphere*(d.heavy?.64f:.42f);
                                Vector3 end=aim+(aim-p).normalized*1.52f;
                                if(Physics.Linecast(p,end,out var impact,Walls))end=impact.point;
                                Trace(eye,end,new Color(4,.29f,.08f),.064f,.1f);
                                At("shot2",eye,.4f,d.heavy?.58f:.87f);
                                if((aim-Eye).magnitude<(d.heavy?1.1f:.82f))Hurt(d.heavy?11:8,p);
                                d.volley++;
                                if(d.volley>=(d.heavy?4:3)){
                                    d.delay=Random.Range(1.63f,2.94f)*(Veteran?.77f:1);
                                    d.lockTime=0;d.volley=0;
                                }
                            }
                        }
                    }else{
                        d.lockTime=0;d.volley=0;d.delay=Max(.41f,d.delay);
                    }
                }
            }
            foreach(var other in swarm){
                if(other==d||other.hp<=0)continue;
                var away=p-other.t.position;float n=away.magnitude;
                if(n<2.38f)target+=away.normalized*(2.38f-n)*1.84f;
            }
            var path=Vector3.ClampMagnitude(target-p,speed*Dt);
            float r=d.heavy?.72f:.41f;
            bool Block(Vector3 dir)=>Physics.SphereCast(p,r,dir.normalized,out _,dir.magnitude+.043f,Walls);
            if(Block(path)){
                var climb=up*speed*Dt;
                if(d.stun>0)path=Vector3.zero;
                else if(p.y<8.1f&&!Block(climb))path=climb;
                else{
                    var alt=Vector3.Cross(path,up);
                    path=!Block(alt)?alt:!Block(-alt)?-alt:Vector3.zero;
                }
            }
            t.position=p+path;
        }
    }
    void Wave(Vector3 point,float radius,float duration,bool dmg){
        foreach(var d in swarm){
            if(d==linked||d.hp<=0||Vector3.Distance(point,d.t.position)>radius)continue;
            if(dmg&&Physics.Linecast(point,d.t.position,Walls))continue;
            d.stun=d.heavy?duration*.62f:duration;
            d.alert=true;
            Burst(d.t.position,Color.cyan,14);
            if(dmg)Damage(d,25);
        }
        StartCoroutine(Ring(point-up*.83f,radius));
    }
    IEnumerator Ring(Vector3 at,float radius){
        var l=Line(null,new Color(.19f,2,2.4f,.72f),.075f);
        l.positionCount=64;l.loop=true;
        for(float t=0;t<.65f;t+=Dt){
            float r=Lerp(.2f,radius,t/.65f);
            for(int i=0;i<64;i++){
                var a=i*PI/32;
                l.SetPosition(i,at+V(Sin(a)*r,.07f*Sin(a*7+t*9),Cos(a)*r));
            }
            l.widthMultiplier=.19f*(1-t/.65f);
            yield return null;
        }
        Destroy(l.gameObject);
    }
    void Ignite(Transform tank){
        if(!tank.gameObject.activeSelf)return;
        tank.gameObject.SetActive(false);
        Blast(tank.position+up*.86f,7.6f);
    }
    void Blast(Vector3 p,float radius){
        Boom(p,2);
        Noise(p,42);
        if(jammer.gameObject.activeSelf&&(p-jammer.position).magnitude<radius)DisableJammer();
        if(breaker.gameObject.activeSelf&&(p-breaker.position).magnitude<radius)Sabotage();
        Concussion(p,radius);
        foreach(var g in patrols){
            if(g.life<=0)continue;
            float r=Vector3.Distance(p,g.Center);
            if(r>radius||Physics.Linecast(p,g.Center,Walls))continue;
            Wound(g,Lerp(222,48,r/radius));killMark=g.life<=0;weakMark=false;mark=.21f;
        }
        foreach(var d in swarm){
            if(d==linked||d.hp<=0)continue;
            float r=Vector3.Distance(p,d.t.position);
            if(r>radius||Physics.Linecast(p,d.t.position,Walls))continue;
            Damage(d,Lerp(272,80,r/radius));killMark=d.hp<=0;weakMark=false;mark=.21f;
        }
        float dist=Vector3.Distance(Eye,p);
        if(dist<radius&&!Physics.Linecast(p,Eye,Walls))Hurt(81*(1-dist/radius),p);
        foreach(var f in fuels)if(f.gameObject.activeSelf&&(f.position-p).magnitude<radius*.75f)Ignite(f);
    }
    IEnumerator Toss(Vector3 p,Vector3 direction){
        int owner=sortie;
        yield return new WaitForSeconds(.15f);
        if(owner!=sortie)yield break;
        var item=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        item.layer=10;item.name="Fragmentation";item.transform.localScale=V(.106f,.132f,.106f);
        item.GetComponent<Collider>().enabled=false;
        item.GetComponent<Renderer>().sharedMaterial=arm.GetComponent<Renderer>().sharedMaterial;
        var v=direction*19+up*4.3f;
        Sound("switch_004",.6f);
        for(float time=0;time<1.86f;time+=Dt){
            if(owner!=sortie){Destroy(item);yield break;}
            v-=up*14*Dt;
            if(Physics.SphereCast(p,.084f,v.normalized,out var hit,v.magnitude*Dt+.01f,Targets)){
                p=hit.point+hit.normal*.105f;
                if(hit.transform.gameObject.layer==11||hit.transform.gameObject.layer==12)break;
                if(v.magnitude>2)At("impactPlate_light_003",p,.55f,1.26f);
                v=Vector3.Reflect(v,hit.normal)*.44f;
            }else p+=v*Dt;
            item.transform.position=p;
            Emit(sparks,p,Vector3.zero,new Color(1,.24f,.024f),.21f,.09f);
            yield return null;
        }
        Destroy(item);if(owner==sortie)Blast(p,7.8f);
    }
}



