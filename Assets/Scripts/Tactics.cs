using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Operation
{
    enum Order { Follow, Scan, Cover }
    Order order;
    Transform jammer,breaker;
    Light[] deckLights;
    float thunderMask,alarm,search,seenMeter;
    int calls;
    bool shutter,cutSignal,phaseTwo;
    Vector3 sector;
    void ResetTactics(){
        alarm=search=seenMeter=thunderMask=0;
        shutter=cutSignal=phaseTwo=false;
        order=Order.Follow;
        jammer.gameObject.SetActive(false);
        breaker.gameObject.SetActive(false);
        foreach(var l in deckLights)l.enabled=!Off(0);
    }
    void TacticalInput(){
        thunderMask=Max(0,thunderMask-Dt);
        alarm=Max(0,alarm-Dt);search=Max(0,search-Dt);
        if(!automatic&&Pressed(Key.F)&&chapter==0&&Defending&&InRoom&&download>=.3f&&!shutter&&!cutSignal)
            ShutDoor();
        if(chapter==1&&!automatic&&Pressed(Key.N)){
            nightVision=!nightVision;Sound("switch_004",.48f);
        }
        if(linked==null||automatic)return;
        if(Pressed(Key.Z))DroneCommand(Order.Scan);
        if(Pressed(Key.H))DroneCommand(Order.Cover);
        if(Pressed(Key.J))UseDrone();
    }
    void ShutDoor(){
        if(Location.z<55){Radio("Отойди от южного входа.");return;}
        shutter=true;
        jammer.gameObject.SetActive(false);
        At("Servo",gate.position,.94f);
        Radio("Южная створка закрыта. Прикрой северный выход.");
    }
    void DisableJammer(){
        if(!jammer.gameObject.activeSelf)return;
        cutSignal=true;
        Boom(jammer.position,1);
        jammer.gameObject.SetActive(false);
        Radio("Помехи сняты. Передача ускорена.","СВЯЗЬ");
    }
    void BreakShield(Interceptor d){
        d.exposed=phaseTwo=true;
        d.hp=185;d.stun=1.23f;d.volley=0;d.lockTime=0;
        d.beam.enabled=false;
        Burst(d.t.position,Color.cyan,30);
        At("GlassFall",d.t.position,.83f);
        d.t.Find("Couplers").gameObject.SetActive(true);
        Say("Blind","Сорвали щит! Добей боковые модули.");
    }
    void RaiseAlarm(Vector3 point){
        if(search<=0)calls++;
        alarm=3.3f;search=10;
        foreach(var g in patrols){
            if(g.life<=0||(g.root.position-point).sqrMagnitude>32*32)continue;
            Vector3 report=point;
            if(g.role==Role.Scout&&!g.seen)report.x+=g.side*5;
            Ping(g,report,8);
        }
    }
    void DroneCommand(Order next){
        if(linked==null)return;
        order=order==next?Order.Follow:next;
        sector=Physics.Raycast(Eye,Face,out var hit,21,Walls)?hit.point-Face*1.1f:Eye+Face*17;
        if(order==Order.Cover)sector.y=Clamp(sector.y,Location.y+1.65f,Location.y+4);
        Sound("switch_004",.65f);
    }
    void UseDrone(){
        if(linked==null||linked.friendly<=0)return;
        if(chapter==0&&jammer.gameObject.activeSelf)DisableJammer();
        else if(chapter==1&&stage==0&&Vector3.Distance(Eye,panelsAt[0].position)<24)UnlockCape(0);
        else if(chapter==2&&stage==0&&Vector3.Distance(Eye,panelsAt[1].position)<24)UnlockShip(1);
        else {Radio("Нет доступного реле в радиусе 24 м.","ДРОН");return;}
        linked.friendly=0;
    }
    bool Scanned(Vector3 pos)=>linked!=null&&order==Order.Scan&&
        (linked.t.position-pos).sqrMagnitude<22*22&&!Physics.Linecast(linked.t.position,pos,Walls);
    void TacticalDisplay(){
        string state=alarm>0?"ТРЕВОГА":search>0?"ПОИСК":seenMeter>0?"ОБНАРУЖЕНИЕ":"СКРЫТНО";
        var c=alarm>0?orange:search>0||seenMeter>0?gold:blue;
        Label(state,X,94,14,c,mono,1);
        if(seenMeter>0&&alarm<=0)RectFill(X-58,108,116*seenMeter,3,c);
        if(chapter==1&&nightVision){
            RectFill(0,0,W,H,new Color(.01f,.124f,.067f,.44f),edge);
            Label("ПНВ  /  АКТИВЕН",W-49,216,16,blue,mono,2);
        }
        if(thunderMask>0)Label("ГРОМ  /  ШУМ СКРЫТ",X,126,14,blue,mono,1);
        if(linked!=null){
            string action=order==Order.Scan?"РАЗВЕДКА":order==Order.Cover?"ПРИКРЫТИЕ":"ВЕДОМЫЙ";
            Label(action+"    "+CeilToInt(linked.friendly)+" с",W-49,116,16,linked.friendly<3?orange:blue,mono,2);
            Label(binds[6]+"  ОБЗОР    "+binds[7]+"  СЕКТОР    "+binds[8]+"  РЕЛЕ",W-49,185,14,blue,mono,2);
            if(order==Order.Cover)Marker(sector,"+",blue);
            if(order==Order.Scan)foreach(var g in patrols)
                if(g.life>0&&Scanned(g.Center))Marker(g.Center,"!",orange,true);
        }
        if(chapter==0&&Defending&&jammer.gameObject.activeSelf){
            Marker(jammer.position,"!",orange);
            Label("Уничтожьте красную антенну на юге   /   "+binds[5]+"  Закрыть створку",X,158,17,gold,body,1);
        }
        if(phaseTwo&&BossAlive)Label("II    /    БОКОВЫЕ МОДУЛИ",X,141,16,orange,mono,1);
        if(chapter>0)ChapterDisplay();
    }
}
