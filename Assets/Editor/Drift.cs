using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static void Gangway(Section s,float x,float z,float half){
        var q=Quaternion.Euler(-Atan(1f/3)*Rad2Deg,0,0);
        s.Box("Steel",V(x,1.87f,z+6),V(half*2,.26f,12.74f),true,q);
        for(int i=0;i<36;i++){
            s.Box(i%6==0?"PaintLine":"Graphite",V(x,i/9f+.024f,z+i/3f),V(half*2,.047f,.095f),false,q);
        }
        foreach(int d in signs){
            var a=V(x+d*half,0,z);var b=a+V(0,4,12);
            s.Beam("PaintLine",a+up*1.12f,b+up*1.12f,.075f);
            s.Beam("Graphite",a+up*.61f,b+up*.61f,.067f);
            for(int j=0;j<7;j++)s.Box("Night",Vector3.Lerp(a,b,j/6f)+up*.55f,V(.12f,1.1f,.12f));
            s.Hit((a+b)*.5f+up*.45f,V(.1f,1.4f,12.44f),q);
        }
    }
    static void Convoy(){
        var f=Node("Convoy",station,V(10,0,121));
        for(int i=0;i<3;i++){
            var s=new Section("Merchant "+i,f,V(i==0?0:i==1?42:-39,-4,40*i),i==0?-25:7);
            s.Box("Night",V(0,1.1f,0),V(10,4,43));
            s.Box("Paint",V(0,.23f,0),V(10.07f,.65f,43.1f));
            s.Box("Hull",V(0,6.43f,-13),V(8.3f,6.73f,8));
            s.Box("Steel",V(0,10,-13),V(11,1.63f,6.1f));
            s.Box("Warm",V(0,10,-13),V(11.1f,.55f,6.32f));
            s.Box("Night",V(-2,11.7f,-17),V(2,4,2));s.Box("Paint",V(-2,13.7f,-17),V(2,1.42f,2));
            s.Pipe("Steel",V(0,10,-13),V(0,19,-13),.17f);
            s.Box("Beacon",V(0,19,-13),Vector3.one*.54f);
            for(int j=0;j<6;j++){
                s.Box(j%2==0?"RedSheet":"Blue",V(0,4.64f,-6+4*j),V(8,3,3.79f));
                s.Box("Warm",V(5,3,-6+4*j),Vector3.one*.23f);
            }
            s.Finish("Cargo steamer");
        }
    }
    static void ShipBow(Section s){
        foreach(int side in signs){
            Vector3 Span(int i,float height){
                float t=i/12f;
                return V(side*(16-15.8f*t*t),height,74+t*(16+height*.54f));
            }
            for(int i=0;i<12;i++){
                int a=side>0?i:i+1,b=side>0?i+1:i;
                foreach(var band in new[]{(-6f,-2.35f,"Paint"),(-2.35f,3.47f,"Night"),(3.47f,4f,"Blue")}){
                    s.Face(band.Item3,Span(a,band.Item1),Span(a,band.Item2),Span(b,band.Item2),Span(b,band.Item1));
                }
                s.Face("Steel",Span(a,4),Span(b,4),Span(b,4)-side*right*Abs(Span(b,4).x),Span(a,4)-side*right*Abs(Span(a,4).x));
                var p=Span(i,4);
                s.Beam("Steel",p,p+up,.09f);
                s.Beam("PaintLine",p+up,Span(i+1,4)+up,.08f);
            }
            for(int j=0;j<25;j++){
                var p=V(16.04f*side,1.6f,-11+j*3.25f);
                s.Box("Steel",p,V(.11f,1.03f,1.43f));
                s.Box(j%4==0?"Amber":"Glass",p+right*.084f*side,V(.1f,.74f,1.17f));
                s.Box("Night",p+right*.146f*side,V(.1f,.73f,.062f));
            }
            s.Box("Graphite",V(16.11f*side,-.29f,15),V(.25f,.44f,117.8f));
            for(int j=0;j<10;j++)s.Box("Rubber",V(16.24f*side,-1.15f,-37+j*11),V(.5f,3.74f,.86f));
            for(int j=0;j<5;j++){
                float z=-40+5*j;
                s.Box("Steel",V(side*15.2f,.3f,z),V(.48f,.61f,.48f));
                s.Box("Warm",V(side*15.2f,.68f,z),V(.31f,.13f,.31f));
                s.Box("PaintLine",V(side*2.4f,.012f,z),V(.16f,.018f,2.3f));
            }
        }
    }
    static void BuildDrift(){
        FloorPlate("Drift hull",0,0,0,32,88);
        FloorPlate("Upper aft",0,4,9,32,46);
        foreach(int d in signs)FloorPlate("Upper walk "+d,d*9.5f,4,38,13,12);
        FloorPlate("Forecastle",0,4,59,32,30);
        var s=new Section("Drift ribbing",station);
        s.Box("Night",V(0,-3,15),V(32,5.48f,118));
        s.Box("Paint",V(0,-3.57f,15),V(32.27f,1.07f,118.15f));
        s.Box("Blue",V(0,1.78f,59),V(32,3.76f,30),true);
        Rail(s,V(-16,0,-44),V(16,0,-44));
        Rail(s,V(-16,4,74),V(16,4,74),false);
        s.Hit(V(0,4.54f,74),V(32,1.08f,.13f));
        // Movement stop above the railing must leave the optical link to the convoy clear.
        var stop=Node("Bow boundary",station,V(0,6,74),8).gameObject.AddComponent<BoxCollider>();
        stop.size=V(32,4,.1f);
        ShipBow(s);
        foreach(int d in signs){
            float x=d*16;
            Rail(s,V(x,0,-44),V(x,0,-14));
            Rail(s,V(x,4,-14),V(x,4,74));
            s.Box("Sheet",V(d*15.88f,1.88f,15),V(.25f,3.76f,58),true);
            s.Box("Hull",V(d*9,1.83f,-14),V(14,3.66f,.42f),true);
            s.Box("Paint",V(d*8.8f,2,-14.26f),V(13.58f,.76f,.12f));
            s.Text("ENGINE",V(d*5,1.97f,-14.34f),.46f);
            s.Box("Night",V(d*9.5f,1.85f,32),V(13,3.7f,.34f),true);
            s.Box("PaintLine",V(3.28f*d,5.22f,32),V(.12f,2.46f,.24f));
            Gangway(s,d*12,-26,2.25f);
            for(int i=0;i<8;i++){
                var p=V(d*7,0,-8+i*5);
                s.Box("Graphite",p+up*1.45f,V(4.8f,2.9f,3.9f),true);
                s.Box("Petrol",p+up*2,V(4.88f,1.56f,3.93f));
                for(int j=0;j<8;j++){
                    s.Box("Steel",p+V(-2.49f*d,1.09f,j*.41f-1.42f),V(.11f,1.8f,.16f));
                    s.Box("LED",p+V(-2.5f*d,2.4f,j*.41f-1.42f),V(.13f,.064f,.21f));
                }
                s.Pipe("Steel",p+up*2.9f,p+up*3.67f,.82f,18);
                for(int j=0;j<3;j++)s.Pipe(j==0?"Paint":"Alloy",p+V(-d*(2.8f+j*.33f),3.27f,-2.5f),p+V(-d*(2.8f+j*.33f),3.27f,2.51f),.14f);
                s.Box("Carbon",V(0,3.51f,p.z),V(32,.17f,.32f));
                if(i%2==0){
                    bool red=(i==2||i==6);
                    s.Box(red?"Beacon":"White",V(d*1.82f,3.31f,p.z),V(1.66f,.1f,.27f));
                    Lamp(station,V(d*1.82f,3.1f,p.z),red?"FF481F":"66DCFF",67,8);
                }
            }
            for(int i=0;i<6;i++){
                var p=V(d*15.1f,4,i*10-9);
                s.Box("Steel",p+up*1.4f,V(.22f,2.8f,.22f),true);
                s.Box("White",p+up*2.83f,V(.27f,.24f,.27f));
                s.Box("Paint",p+V(-d*.31f,.025f,0),V(.14f,.02f,8.4f));
            }
        }
        Gangway(s,0,32,3);
        Container("D1",-6,-28,90,"Paint",451);
        Container("D2",6,-28,90,"Blue",387);
        Container("D3",6,-3,5,"Paint",104,4);
        Container("D4",-6,-1,90,"Blue",808,4);
        Container("D5",0,12,0,"Hull",511,4);
        Container("D6",-9,23,0,"RedSheet",611,4);
        Container("D7",7,31,0,"Blue",152,4);
        Container("D8",-9,23,0,"Blue",159,6.68f);
        for(int i=0;i<2;i++){
            float x=i==0?-5:5;
            s.Pipe("Graphite",V(x,4,16),V(x,12,16),1.55f,24);
            s.Pipe("Paint",V(x,10,16),V(x,11.2f,16),1.56f,24);
            s.Hit(V(x,8,16),V(2.84f,8,2.84f));
            Node("Vent",station,V(x,12,16));
            s.Box("Steel",V(x,4.85f,16),V(3.4f,1.7f,3.4f));
        }
        foreach(var p in new[]{V(-6,0,-36),V(6,0,-17),V(1,0,9),V(-1,0,21),V(-11,4,7),V(7,4,10),V(-7,4,40),V(9,4,39),V(7,4,56)})CoverAt(p.x,p.y,p.z);
        GateAssembly(s,48,4,16,"BRIDGE     /     06");
        foreach(int d in signs){
            s.Box("Hull",V(d*13,6.32f,56),V(.44f,4.64f,16),true);
            for(int i=0;i<6;i++){
                s.Box("Steel",V(d*12.71f,6.3f,49+i*2.65f),V(.36f,4.6f,.28f));
                s.Box("Blue",V(11.6f*d,4.57f,50+i*2.52f),V(2,1.14f,2.25f),true);
                s.Box("Tint",V(11.6f*d,5.61f,50+i*2.52f),V(1.43f,1,1.49f));
                s.Box("LED",V(10.87f*d,5.76f,50+i*2.52f),V(.1f,.63f,1.27f));
            }
            s.Box("Paint",V(d*6.8f,7.46f,47.61f),V(11,.47f,.14f));
            s.Box("Night",V(d*6.9f,4.6f,64),V(10.4f,1.2f,.37f),true);
            s.Box("White",V(d*6.4f,8.12f,56),V(.38f,.08f,14));
            Lamp(station,V(d*6,7.87f,56),"88D6FF",185,12);
            for(int k=0;k<3;k++)s.Beam("Steel",V(d*(2+k*4.7f),4,64),V(d*(2+k*4.7f),8.32f,65.3f),.24f);
        }
        s.Box("Steel",V(0,8.54f,56.45f),V(27.81f,.55f,18.31f),true);
        s.Box("Night",V(0,10.4f,55),V(6,3.42f,7));
        s.Pipe("Steel",V(0,10,55),V(0,25,55),.58f,18,true,.14f);
        for(int i=0;i<5;i++){
            s.Box("Carbon",V(0,12+i*2.6f,55),V(15-i*2,.33f,.65f));
            foreach(int d in signs)s.Wire(V(d*(7-i),12+i*2.6f,55),V(0,24,55),.56f);
        }
        Dish(s,V(-6,16,55),2.66f,188,16);Dish(s,V(5,13,55),2.31f,64,35);
        s.Box("Eye",V(0,25,55),Vector3.one*.41f);
        s.Text("D R I F T",V(0,10,51.47f),1.19f,0,"FFFFFF");
        Lamp(station,V(0,3,-17),"FFD198",118,10);
        PanelUnit(0,V(-2,0,26),"ENGINE");PanelUnit(1,V(10,4,24),"CARGO");
        PanelUnit(2,V(-7,4,60),"RADIO");PanelUnit(3,V(7,4,60),"POWER");
        Supplies(V(-4,0,-20));Supplies(V(3,0,27));Supplies(V(-10,4,28));Supplies(V(-5,4,51));
        s.Finish();Convoy();
    }
}
