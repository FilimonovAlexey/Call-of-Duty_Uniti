using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    // A disabled scout can be re-keyed through the sight. Heavy interceptors are shielded.
    Interceptor linked,aimed;
    int captured;
    const float LinkSeconds=18f;
    Interceptor SelectDisabled(){
        Interceptor candidate=null;
        float alignment=.966f;
        if(zoom<.42f||linked!=null)return null;
        foreach(var d in swarm){
            if(d.hp<=0||d.heavy||d.stun<=0)continue;
            var dir=d.t.position-Eye;
            float dot=Vector3.Dot(dir.normalized,Face);
            if(dot<alignment||dir.sqrMagnitude>22*22||Physics.Linecast(Eye,d.t.position,Walls))continue;
            alignment=dot;candidate=d;
        }
        return candidate;
    }
    void Link(){
        var d=aimed;
        linked=d;order=Order.Follow;
        d.stun=0;d.lockTime=0;d.delay=.39f;d.friendly=LinkSeconds;
        d.t.gameObject.layer=10;
        d.sensor.color=new Color(.03f,.82f,1);d.sensor.intensity=14;
        var body=d.t.GetComponent<MeshRenderer>();
        var palette=body.sharedMaterials;
        Material accent=null;
        foreach(var a in helicopter.GetComponent<MeshRenderer>().sharedMaterials)
            if(a.name=="LED")accent=a;
        if(accent)for(int j=0;j<palette.Length;j++)if(palette[j].name=="Eye"||palette[j].name=="Signal")palette[j]=accent;
        body.sharedMaterials=palette;d.beam.enabled=false;captured++;
        Burst(d.t.position,Color.cyan,22);
        Sound("confirmation_002",.54f);
        Radio("Дрон под контролем. Прикрываю на 18 секунд.","ПЕРЕХВАТ",3.1f);
    }
    void Escort(Interceptor drone){
        if(drone.friendly>3&&drone.friendly-Dt<=3)Sound("error_006",.36f);
        drone.friendly-=Dt;
        if(drone.friendly<=0){
            Burst(drone.t.position,Color.cyan,18);drone.hp=0;linked=null;
            Destroy(drone.t.gameObject);return;
        }
        var obj=drone.t;
        Vector3 pos=obj.position;
        float closest=27;
        Interceptor target=null;
        foreach(var enemy in swarm){
            if(enemy==drone||enemy.hp<=0)continue;
            float dist=(enemy.t.position-pos).magnitude;
            if((order!=Order.Cover||(enemy.t.position-sector).sqrMagnitude<144)&&dist<closest&&!Physics.Linecast(pos,enemy.t.position,Walls)){
                closest=dist;target=enemy;
            }
        }
        Guard sentry=null;
        foreach(var g in patrols){
            if(g.life<=0)continue;
            float d=(g.Center-pos).magnitude;
            if((order!=Order.Cover||(g.Center-sector).sqrMagnitude<144)&&d<closest&&!Physics.Linecast(pos,g.Center,Walls)){closest=d;sentry=g;target=null;}
        }
        var follow=Eye+Quaternion.Euler(0,yaw,0)*V(-2.52f,1.73f,1.8f);
        if(order==Order.Cover)follow=sector;
        if(order==Order.Scan)follow=Eye+Face*5+up*1.65f;
        var delta=follow-pos;
        if(Physics.SphereCast(pos,.42f,delta.normalized,out var obstruction,Min(delta.magnitude,1.3f),Walls)){
            delta=Vector3.ProjectOnPlane(delta,obstruction.normal);
            if(pos.y<6.5f)delta+=up*1.4f;
        }
        var shift=Vector3.ClampMagnitude(delta,Dt*(delta.magnitude>7?8.3f:3.7f));
        if(!Physics.SphereCast(pos,.42f,shift.normalized,out _,shift.magnitude+.05f,Walls))obj.position+=shift;
        var aimAt=target!=null?target.t.position:sentry!=null?sentry.Center:pos+Face;
        var direction=aimAt-pos;
        obj.rotation=Quaternion.Slerp(obj.rotation,Quaternion.LookRotation(direction),Dt*11);
        drone.delay-=Dt;
        if(order==Order.Scan||(target==null&&sentry==null)||drone.delay>0)return;
        drone.delay=.54f;
        Trace(obj.TransformPoint(0,0,.53f),aimAt,new Color(.12f,1.8f,2.3f),.044f,.14f);
        At("shot1",pos,.27f,1.57f);Burst(aimAt,Color.cyan,7);
        if(target!=null)Damage(target,32);else Wound(sentry,27);
    }
}
