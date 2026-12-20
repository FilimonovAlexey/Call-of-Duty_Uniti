using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static void AddChapters(Operation game, Transform templates){
        var first=station;
        var common=Node("North Sea",null);
        foreach(string id in new[]{"Sea surface","Sun","Grade"})first.Find(id).SetParent(common,true);
        var weak=new Section("Couplers",templates);
        foreach(int d in signs){
            weak.Box("Eye",V(d*.49f,.034f,.505f),V(.326f,.22f,.11f));
            for(int i=-1;i<=1;i++)weak.Box("Amber",V(d*.49f,.079f*i,.572f),V(.256f,.029f,.07f));
        }
        weak.Finish();game.couplers=weak.root;weak.root.gameObject.SetActive(false);
        TargetUnit("Scrambler",V(-.8f,2.15f,51.3f));
        station=game.cape=Node("Skarv  |  Cape",null);
        BuildCape();
        station.gameObject.SetActive(false);
        station=game.ship=Node("Drift  |  Command",null);
        BuildDrift();
        station.gameObject.SetActive(false);station=first;
    }
    static void TargetUnit(string name,Vector3 pos){
        var s=new Section(name,station,pos);
        s.Box("Rubber",Vector3.zero,V(.76f,.96f,.62f),true);
        foreach(int d in signs){
            s.Box("Beacon",V(0,0,d*.34f),V(.64f,.83f,.09f));
            for(int j=-2;j<=2;j++)s.Box("Steel",V(0,j*.16f,d*.39f),V(.72f,.033f,.03f));
            s.Pipe("Nickel",V(d*.24f,.36f,0),V(d*.24f,1.2f,0),.04f);
            s.Pipe("Eye",V(d*.24f,1.2f,0),V(d*.24f,1.4f,0),.055f);
        }
        s.Pipe("Carbon",V(0,-2.2f,0),Vector3.zero,.146f);
        Lamp(s.root,up*.68f,"FF4222",29,6);
        s.Finish();
    }
    static void PanelUnit(int n,Vector3 pos,string label,float yaw=0){
        var s=new Section("Point "+n,station,pos,yaw);
        s.Box("Graphite",V(0,.86f,0),V(1.67f,1.72f,.8f),true);
        s.Box("Rubber",V(0,1.24f,-.421f),V(1.52f,.72f,.112f));
        s.Box("Tint",V(-.17f,1.26f,-.492f),V(1.03f,.58f,.041f));
        for(int i=0;i<11;i++)s.Box("LED",V(-.61f+i*.086f,1.09f,-.523f),V(.049f,.042f,.036f));
        s.Text(label,V(-.164f,1.35f,-.524f),.155f,0,"A7FFFF",true);
        foreach(int d in signs){
            s.Box("Paint",V(d*.794f,.84f,-.42f),V(.095f,1.68f,.079f));
            for(int j=0;j<6;j++)s.Box("Carbon",V(0,.18f+j*.11f,d*.414f),V(1.18f,.066f,.065f));
        }
        for(int i=0;i<3;i++)s.Box(i==1?"Warm":"Alloy",V(.545f,1.066f+i*.165f,-.5f),V(.21f,.102f,.069f));
        s.Finish("North console "+label);
        var on=new Section("Active",s.root);
        on.Box("Amber",up*1.78f,V(1.68f,.11f,.79f));Lamp(on.root,V(0,2,-.9f),"FFAA4D",22,5);
        on.Finish("Active panel");
    }
    static void Supplies(Vector3 p){
        var obj=Place(station,"old_military_crate",p,0,1,true);obj.name="Supply";
        var b=new Section("Kit",obj);
        b.Box("Night",up*.42f,V(1.54f,.56f,.97f),true);
        b.Box("LED",V(0,.7f,-.48f),V(1.4f,.04f,.06f));b.Text("+   AMMO   +",V(0,.446f,-.5f),.156f,0,"88FFFF",true);
        b.Finish("Northern stores");
    }
    static void CoverAt(float x,float y,float z,float yaw=0){
        var p=V(x,y,z);
        Place(station,"concrete_road_barrier_02",p,yaw,1.3f,true);
        Place(station,"barrel_03",p+right*1.74f,32,1,true);
        var tank=Place(station,"propane_tank",p-right*1.63f,36,1.56f,true);tank.name="Fuel";
    }
    static void GateAssembly(Section s,float z,float h,float half,string id){
        foreach(int d in signs){
            var p=V(d*(half+3)*.5f,h+2,z);
            s.Box("Sheet",p,V(half-3,4,.56f),true);
            s.Box("Paint",p-up*.84f-ahead*.29f,V(half-3,.54f,.06f));
            s.Box("Gunmetal",V(d*3.28f,h+2,z),V(.54f,4,.9f));
            for(int i=0;i<10;i++)s.Box("PaintLine",V(d*3.28f,h+.16f+i*.4f,z-.47f),V(.38f,.14f,.06f));
            Lamp(station,V(d*3,h+3.6f,z-1),"FF7C39",96,9);
        }
        s.Box("Night",V(0,h+4.47f,z),V(half*2,.98f,.93f),true);
        s.Text(id,V(0,h+4.44f,z-.49f),.42f);
        var g=new Section("Lock",station,V(0,h,z));
        g.Box("Steel",up*2,V(6,4,.35f),true);
        for(int i=0;i<10;i++)g.Box("Carbon",V(0,.24f+i*.38f,-.19f),V(5.92f,.095f,.078f));
        g.Box("Beacon",V(0,2,-.25f),V(2.8f,.13f,.06f));g.Finish("Port shutter");
    }
    static void FloorPlate(string id,float x,float y,float z,float width,float depth){
        var s=new Section(id,station,V(x,y,z),0,9);
        s.Box("Tarmac",-up*.19f,V(width,.38f,depth),true);
        float w=width*.5f,l=depth*.5f;
        s.Face("Film",V(-w,.005f,l),V(w,.005f,l),V(w,.005f,-l),V(-w,.005f,-l));
        for(int i=0;i<depth;i+=4)s.Box("Steel",V(0,.006f,i-l),V(width,.01f,.04f));
        foreach(int d in signs)s.Box("PaintLine",V(d*(w-.64f),.009f,0),V(.103f,.01f,depth));
        s.Finish();
    }
    static void Bastion(Section s,Vector3 p,float r,float h,int seed){
        int n=r>20?18:24,layers=r>20?5:7;
        Vector3 Tip(int j,int row){
            j%=n;
            float t=row/(float)layers,a=j*2*PI/n+.048f*Sin(seed+row*1.7f);
            float k=r*(1+.135f*Sin(j*31+seed)+.084f*Cos(3*a+seed)+.088f*Sin(11*j+2.8f*row)-.61f*t*t);
            float relief=.081f*Sin(j*3.7f+seed)+.047f*Cos(j*9+row+seed);
            return p+V(k*Cos(a)+r*.16f*t*Cos(seed),h*(t+relief),k*Sin(a)+r*.13f*t*Sin(seed));
        }
        for(int j=0;j<n;j++){
            for(int k=0;k<layers;k++){
                var a=Tip(j,k);var b=Tip(j,k+1);var c=Tip(j+1,k+1);var d=Tip(j+1,k);
                string m=b.y< -1?"Tidal rock":"Cliff";
                s.Face(m,a,b,c,c);s.Face(m,a,c,d,d);
            }
            var peak=p+up*(h*1.098f);
            s.Face("Cliff",Tip(j,layers),peak,peak,Tip(j+1,layers));
        }
    }
    static void BuildCape(){
        Surface("Cliff","C9DCFA",.01f,.47f,"rock_face_03",.112f,1.47f);
        Surface("Tidal rock","7892B4",.01f,.76f,"rock_face_03",.14f,1.2f);
        FloorPlate("Skarv quay",0,0,15,40,118);
        var s=new Section("Skarv cliffs",station);
        s.Box("Piers",V(0,-3,15),V(39.9f,5.5f,117.9f));
        foreach(int d in signs){
            Rail(s,V(20*d,0,-44),V(20*d,0,74));
            for(int i=0;i<20;i++)Bastion(s,V((26+3*Sin(i))*d,-6,-33+i*5),6+i%3,8+5*Cos(i*1.7f)+7*(d<0?1:0),i+d);
            for(int i=0;i<12;i++)Bastion(s,V(d*(79+19*Sin(i)),-12,i*24-95),32,32+22*Sin(i+4),i);
        }
        Rail(s,V(-20,0,-44),V(20,0,-44));Rail(s,V(-20,0,74),V(20,0,74));
        for(int j=0;j<6;j++)Bastion(s,V(0,-3,-16+6*j),7.6f,12+3*Sin(j*21),j);
        s.Box("Cliff",V(0,1.88f,-2),V(14.8f,3.76f,36),true);
        s.Box("Piers",V(-13.7f,3.55f,-2),V(12.6f,.62f,36),true);
        s.Box("Cliff",V(-18,1.67f,-2),V(4,3.34f,36),true);
        var door=new Section("Tunnel seal",station,V(-11.7f,0,-20));
        door.Box("Sheet",up*1.71f,V(8.6f,3.42f,.4f),true);
        door.Text("LOCKED   /   K",V(0,1.66f,-.22f),.42f,0,"FFBA66",true);
        door.Finish();
        for(int i=0;i<9;i++){
            float z=-19.7f+4.3f*i;
            s.Box("Steel",V(-11.7f,3.08f,z),V(8.6f,.42f,.22f));
            foreach(int d in signs)s.Box("Graphite",V(-11.7f+4.1f*d,1.52f,z),V(.32f,3.08f,.46f),true);
            Fixture(ShipFitting.Type.Strip,V(-12,2.776f,z),0,i==3||i==7);
        }
        for(int j=0;j<3;j++)s.Pipe(j==1?"Paint":"Steel",V(-15,2.1f+j*.31f,-20),V(-15,2.1f+j*.31f,16),.128f);
        s.Box("Night",V(-11.7f,3.88f,-20),V(9,1,.5f));s.Text("01    /    ACCESS",V(-11.7f,3.88f,-20.28f),.44f);
        for(int i=0;i<8;i++){
            var a=V(19,0,-25+i*6);
            s.Box("Steel",a+up*.59f,V(.26f,1.18f,.29f));
            s.Box("Warm",a+up*1.27f,V(.26f,.19f,.29f));
            if(i>0)s.Wire(a+up*1.13f,a+up*1.13f-ahead*6,.31f);
        }
        GateAssembly(s,20,0,20,"SKARV     /     02");
        s.Box("Night",V(0,6,20),V(1.2f,2.2f,1.2f));
        var beam=Node("Searchlight",station,V(0,6.91f,19));
        Lamp(beam,Vector3.zero,"FFE3A6",5500,57,ahead,25);
        Store(new Material(Shader.Find("Breakwater/Light shaft")),"Shaft");
        var ray=new Section("Search cone",beam);
        ray.Pipe("Shaft",ahead*.21f,ahead*42,.41f,36,false,9.1f);ray.Finish();
        var flash=new Section("Beacon lens",station,V(-7,23,58));
        flash.Pipe("Shaft",ahead*1.89f,ahead*92,1.3f,48,false,7.1f);flash.Finish();
        Lamp(flash.root,ahead*2,"FFBC79",6200,93,ahead,10);
        var cone=new Section("Lens cage",beam);
        cone.Pipe("Steel",-ahead*.72f,ahead*.12f,.52f,24);
        cone.Pipe("White",ahead*.13f,ahead*.18f,.47f,24);cone.Finish();
        PanelUnit(4,V(9,0,-31),"KEY");PanelUnit(0,V(-12,0,8),"WEST");PanelUnit(1,V(12,0,8),"EAST");
        PanelUnit(2,V(-12,0,37),"DATA");PanelUnit(3,V(10,0,49),"LINK");
        TargetUnit("Isolator",V(10,2.84f,49));
        for(int i=0;i<4;i++){
            var a=V(8+(i%2)*4,0,50+i/2*4);
            s.Beam("Steel",a,V(10,17,52),.24f);
            s.Wire(a+up*12,V(-7,14,58),2);
            for(int j=0;j<6;j++)s.Box("Paint",V(10,j*2+4,52),V(3.5f-j*.44f,.11f,3.5f-j*.44f));
        }
        Dish(s,V(10,15,52),3.5f,215,29);
        var tower=V(-7,0,58);
        s.Hit(tower+up*11,V(6.1f,22,6.1f));
        for(int i=0;i<5;i++)s.Pipe(i%2==0?"Piers":"Paint",tower+up*4.22f*i,tower+up*4.22f*(i+1),3.8f-.36f*i,36,true,3.44f-.36f*i);
        s.Pipe("Steel",tower+up*21,tower+up*21.6f,3.58f,36);
        s.Pipe("Warm",tower+up*21.6f,tower+up*24.4f,1.7f,32);
        s.Pipe("Paint",tower+up*24.4f,tower+up*26,2.65f,32,true,.19f);
        for(int j=0;j<16;j++){
            float a=j*PI/8;
            var p=tower+V(Sin(a),0,Cos(a))*2;
            s.Beam("Night",p+up*21.6f,p+up*24.4f,.14f);
            var q=tower+V(Sin(a),0,Cos(a))*3.45f;
            s.Beam("Carbon",q+up*21.6f,q+up*22.7f,.055f);
            s.Beam("Steel",q+up*22.7f,tower+V(Sin(a+PI/8)*3.45f,22.7f,Cos(a+PI/8)*3.45f),.071f);
        }
        Lamp(station,tower+V(0,22.5f,-2.4f),"FF8834",560,18);
        Lamp(station,V(4,3,-36),"9BD8FF",88,16);
        Lamp(station,V(-11,3,-22),"46DEFF",126,13);
        Lamp(station,V(1,3,48),"FFD48E",198,17);
        Lamp(station,V(-3,6,50),"5398FF",272,17);
        for(int j=0;j<14;j++){
            float z=-40+j*4;
            s.Box("Petrol",V(-15.36f,.045f,z),V(.35f,.09f,1.05f));
            s.Box("LED",V(-15.36f,.1f,z),V(.11f,.024f,.69f));
        }
        CapeOutfit();
        for(int j=0;j<24;j++){
            float a=PI*j/12;
            s.Box("Amber",V(4*Sin(a),.028f,68+4*Cos(a)),V(.7f,.022f,.16f),false,Quaternion.Euler(0,a*Rad2Deg,0));
        }
        Container("S1",-5,-29,11,"Blue",720);Container("S2",6,29,0,"Paint",907);
        Container("S3",-10,44,0,"Blue",901);Container("S4",14,57,0,"RedSheet",539);
        foreach(var p in new[]{V(-7,0,-34),V(15,0,-10),V(-6,0,26),V(4,0,38),V(-2,0,52),V(8,0,63)})CoverAt(p.x,0,p.z);
        foreach(var p in new[]{V(-14,0,-5),V(17,0,2),V(-16,0,36),V(14,0,47)})Place(station,"portable_generator",p,0,1.55f,true);
        Supplies(V(-8,0,-24));Supplies(V(5,0,25));Supplies(V(-6,0,49));
        Flood(10,-17,-33,62);Flood(11,18,-27,-47);Flood(12,-16,31,45);Flood(13,16,39,-41);Flood(14,11,70,210);
        s.Finish();
    }
}
