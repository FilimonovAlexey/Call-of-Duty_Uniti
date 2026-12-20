using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static void Pennant(Vector3 anchor,float scale=1){
        if(!mats.ContainsKey("Flag"))Store(new Material(Shader.Find("Breakwater/Signal pennant")),"Flag");
        var f=new Section("Signal flag",station,anchor);
        f.root.localScale=Vector3.one*scale;
        for(int i=0;i<28;i++)for(int j=0;j<4;j++){
            var p=V(-2.6f*i/28,-.58f+.29f*j,0);
            var dx=right*(-2.6f/28);var dy=up*.29f;
            f.Face("Flag",p,p+dx,p+dx+dy,p+dy);
        }
        f.Finish();f.root.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static Transform Scan(string model,Vector3 position,float angle=0,float scale=1){
        var holder=Node(model+" LOD",station,position);
        holder.localEulerAngles=up*angle;holder.localScale=Vector3.one*scale;
        var close=Place(holder,model,Vector3.zero).GetComponent<MeshRenderer>();
        var far=Place(holder,model+"_far",Vector3.zero).GetComponent<MeshRenderer>();
        far.shadowCastingMode=ShadowCastingMode.Off;
        var group=holder.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.19f,new Renderer[]{close}),new LOD(.009f,new Renderer[]{far})});
        group.RecalculateBounds();
        return holder;
    }
    static void Fixture(ShipFitting.Type kind,Vector3 p,float yaw=0,bool warm=false){
        bool light=kind==ShipFitting.Type.Strip,steam=kind==ShipFitting.Type.Steam;
        string name=kind+(warm?" amber":" cool");
        var t=Node("Service "+name,station,p,13);
        t.localEulerAngles=up*yaw;
        var f=t.gameObject.AddComponent<ShipFitting>();f.kind=kind;
        t.gameObject.AddComponent<BoxCollider>().size=light?V(1.83f,.29f,.37f):steam?V(.41f,.41f,.38f):V(.71f,.94f,.28f);
        var chassis=new Section("Frame",t);
        var bulb=new Section("Live",t);
        f.live=bulb.root.gameObject;
        if(light){
            chassis.Box("Night",up*.08f,V(1.94f,.14f,.38f));
            foreach(int i in signs){
                chassis.Box("Nickel",V(i*.91f,-.021f,0),V(.08f,.165f,.33f));
                bulb.Box(warm?"Warm":"White",V(0,-.051f,.079f*i),V(1.74f,.078f,.107f));
            }
            for(int i=-3;i<=3;i++)chassis.Box("Graphite",V(i*.259f,-.106f,0),V(.015f,.019f,.37f));
            f.lamp=Lamp(t,V(0,-.19f,0),warm?"FF9453":"87DEFF",warm?36:34,8,-up,139);
            f.lamp.cullingMask&=~(1<<8);
            Lamp(bulb.root,V(0,-.24f,0),warm?"FF8741":"55BCEB",3.8f,5.4f);
        }else if(steam){
            chassis.Pipe("Nickel",ahead*.11f,-ahead*.09f,.164f);
            chassis.Pipe("Gunmetal",-ahead*.091f,-ahead*.1f,.114f);
            bulb.Pipe("Paint",-ahead*.1f,-ahead*.164f,.194f);
            for(int i=0;i<8;i++){
                Vector3 q=V(.141f*Sin(i*PI*.25f),.141f*Cos(i*PI*.25f),-.16f);
                bulb.Pipe("Nickel",q,q-ahead*.035f,.02f,6);
            }
        }else{
            chassis.Box("Graphite",Vector3.zero,V(.71f,.94f,.21f));
            chassis.Box("Rubber",-ahead*.111f,V(.61f,.82f,.023f));
            for(int j=0;j<6;j++)chassis.Box("Bronze",V(0,.3f-.12f*j,-.129f),V(.48f,.045f,.021f));
            bulb.Box("Paint",V(0,0,-.147f),V(.59f,.79f,.04f));
            bulb.Box("LED",V(0,.22f,-.18f),V(.4f,.053f,.04f));
            bulb.Box("PaintLine",V(0,-.091f,-.174f),V(.21f,.21f,.022f),false,Quaternion.Euler(0,0,45));
            bulb.Text("!",V(0,-.084f,-.19f),.157f,0,"151A1B");
            f.lamp=Lamp(t,-ahead*.49f,"57D8FB",.275f,2.2f);
        }
        chassis.Finish(name+" housing");bulb.Finish(name+" insert");
    }
    static void Backlight(Vector3 p,string tint,float power,float dist){
        var l=Lamp(station,p,tint,power,dist,V(0,-.69f,-1),105);
        l.name="Rim";
    }
    static void WallModule(Section s,Vector3 pos,int side,int number){
        float yaw=90*side;
        s.Box("Night",pos,V(.18f,1.58f,2.25f));
        s.Box("PaintLine",pos-right*side*.1f+up*.65f,V(.041f,.063f,2.17f));
        s.Text("SYS  /  "+number.ToString("00"),pos-side*right*.119f+V(0,.38f,.49f*side),.169f,yaw,"FFE1AD",true);
        Place(station,"ValveChest",pos-right*side*.22f-ahead*side*.51f,yaw,.84f);
        for(int j=0;j<7;j++)
            s.Box("Graphite",pos-side*right*.118f+V(0,.106f-j*.102f,.544f*side),V(.08f,.052f,.71f));
    }
    static void Coaming(Section s,Vector3 a,Vector3 b,float radius){
        s.Pipe("Paint",a,b,radius);
        int count=Max(2,RoundToInt((a-b).magnitude/2.6f));
        var axis=(b-a).normalized;
        for(int j=0;j<=count;j++){
            var p=Vector3.Lerp(a,b,(j+.012f)/(count+.024f));
            s.Pipe("Steel",p-axis*.087f,p+axis*.087f,radius*1.27f);
            s.Pipe("Rubber",p-axis*.018f,p+axis*.018f,radius*1.32f);
        }
    }
    static void StationOutfit(){
        var s=new Section("Kestrel maintenance",station);
        s.Pipe("Alloy",V(6.8f,4.27f,-35),V(6.8f,8.6f,-35),.056f);
        Pennant(V(6.8f,7.89f,-35));
        foreach(int d in signs){
            for(int i=0;i<4;i++){
                float z=3+14*i;
                Scan("lifebuoy",V(d*21.85f,.78f,z),90*d);
                var p=V(d*21.6f,1.16f,z);
                s.Wire(p,p+ahead*5,.38f,.026f,"Paint");
                s.Wire(p+ahead*5,p+ahead*10,.51f);
            }
            Scan("lifebuoy",V(8.04f*d,1.87f,-35.13f));
            Place(station,"Windlass",V(d*16.65f,0,-41.7f),12*d);
            for(int j=0;j<4;j++){
                var p=V(d*16.7f,.52f,-41.6f);
                s.Wire(p,p+V(.07f*j,0,-3.6f),.28f,.032f);
            }
            WallModule(s,V(d*15.59f,1.56f,-18.84f),d,10+d);
            Fixture(ShipFitting.Type.Fuse,V(d*4.22f,1.49f,-35.18f));
            Fixture(ShipFitting.Type.Steam,V(d*2.15f,3.83f,-35.06f));
            for(int j=0;j<3;j++)Fixture(ShipFitting.Type.Strip,V(d*1.32f,3.94f,-32+j*7),0,d>0);
            Coaming(s,V(15.18f*d,2.24f,-35.24f),V(15.18f*d,.1f,-35.24f),.14f);
            s.Beam("Carbon",V(15.18f*d,2.23f,-35.24f),V(12.88f*d,2.23f,-35.24f),.24f);
            for(int i=0;i<3;i++)s.Wire(V(d*3,4.35f,-35.45f+i*.086f),V(d*14,4.34f,-35.45f+i*.086f),.57f+i*.21f,.035f);
            for(int i=0;i<6;i++){
                float x=d*(4.2f+1.9f*i);
                s.Box("Graphite",V(x,4.77f,-35.14f),V(.09f,1.66f,.13f));
                s.Box("PaintLine",V(x,5.25f,-35.14f),V(.11f,.15f,.15f));
            }
            for(int i=0;i<4;i++)s.Box("Weathering",V(d*(4.97f+2.03f*i),.23f,-35.037f),V(1.98f,.45f,.08f));
        }
        Scan("tool_cart",V(13.91f,.011f,-35.72f),-8);
        Scan("tool_cart",V(-14.54f,.01f,-15.91f),177);
        Fixture(ShipFitting.Type.Strip,V(0,3.97f,58));
        Backlight(V(0,4,-11.5f),"F39A54",126,12);
        s.Finish();
    }
    static void CapeOutfit(){
        var s=new Section("Skarv conduits",station);
        // Cable trays, supports, drains and alternating inspection bays.
        for(int i=0;i<8;i++){
            float z=-17.6f+i*4.3f;
            if(i%2==0)WallModule(s,V(-7.58f,1.48f,z),1,31+i);
            else Fixture(ShipFitting.Type.Fuse,V(-7.65f,1.38f,z),90);
            s.Box("Night",V(-15.38f,2.41f,z),V(.85f,1.11f,.13f));
            for(int k=0;k<3;k++){
                var a=V(-15,2.1f+k*.31f,z);
                s.Pipe("Alloy",a-ahead*.08f,a+ahead*.08f,.164f);
                s.Pipe("Rubber",a-ahead*.023f,a+ahead*.023f,.171f);
            }
            if(i%2==0)Fixture(ShipFitting.Type.Steam,V(-14.76f,2.41f,z),-90);
            s.Box("Weathering",V(-7.47f,.26f,z),V(.1f,.52f,4.13f));
            s.Box("Night",V(-14.6f,.009f,z),V(.47f,.014f,4.24f));
            for(int k=-12;k<=12;k++)s.Box("Steel",V(-14.6f,.021f,z+.168f*k),V(.45f,.016f,.056f));
            s.Box("PaintLine",V(-9,.012f,z),V(.09f,.012f,3.98f));
            s.Box("Amber",V(-7.64f,.28f,z),V(.078f,.068f,.54f));
        }
        Coaming(s,V(-8.49f,2.64f,-19.9f),V(-8.49f,2.64f,15.92f),.107f);
        for(int j=0;j<4;j++)s.Wire(V(-10+j*.14f,2.94f,-19.75f),V(-10+j*.14f,2.94f,15),.21f+j*.049f,.041f);
        Backlight(V(-11.69f,2.6f,7),"F8B566",64,9);
        Backlight(V(10.3f,4,-11),"FFAB6E",194,14);
        Scan("tool_cart",V(-8.44f,.01f,-13.17f),87);
        foreach(int d in signs){
            for(int j=0;j<7;j++){
                float z=-32+15*j;
                var bank=Scan("coast_rocks_02",V(32*d,-4.62f,z),d*13+j*71,.43f);
                bank.localScale=V(.42f,.82f,.43f);
                Scan("lifebuoy",V(d*19.83f,.75f,z),d*90);
            }
            for(int j=0;j<21;j++){
                float z=-39+j*5.4f;
                var rock=Scan(j%3==0?"rock_07":"boulder_01",V((22.14f+Sin(j*3))*d,-3.2f,z),j*137+d*41,j%3==0?21:4.2f);
                rock.localScale*=1+.34f*Sin(j*4.2f);
            }
        }
        // Faceted breakwater ends. Keep the two playable lanes clear.
        for(int j=0;j<8;j++){
            var r=Scan("boulder_01",V(-5.95f+j*1.68f,-.73f,-19.64f+.64f*Sin(j)),j*81,1);
            r.localScale=V(2.67f,5.3f+1.2f*Sin(j*8),2.55f);
            var cap=Scan("boulder_01",V(-5.98f+j*1.69f,2.35f,-17.8f+Sin(j*3)),j*123,1);
            cap.localScale=V(2.9f,3.96f+1.5f*Cos(j*.87f),3.91f);
        }
        var t=V(-7,0,58);
        s.Pipe("Alloy",t+up*25.82f,t+up*29,.064f);
        Pennant(t+up*28.28f);
        s.Box("Steel",t+V(0,1.51f,-3.69f),V(2.57f,3.02f,.73f));
        s.Box("Night",t+V(0,1.34f,-4.08f),V(1.91f,2.63f,.18f));
        s.Box("Paint",t+V(0,1.3f,-4.19f),V(1.67f,2.43f,.08f));
        s.Text("SKARV   03",t+V(0,1.94f,-4.24f),.216f,0,"FBEACC",true);
        s.Box("White",t+V(0,2.81f,-4.08f),V(1.57f,.081f,.31f));
        Lamp(station,t+V(0,2.64f,-4.52f),"FFAD60",43,8);
        foreach(int d in signs){
            s.Beam("Steel",t+V(2.75f+.32f*d,.12f,-3.08f),t+V(1.68f+.32f*d,21.4f,-1.92f),.086f);
        }
        for(int j=0;j<65;j++){
            var p=t+Vector3.Lerp(V(2.75f,.12f,-3.08f),V(1.68f,21.4f,-1.92f),j/65f);
            s.Beam("PaintLine",p-right*.31f,p+right*.31f,.048f);
            if(j%4==0){
                s.Beam("Steel",p,p+ahead*.76f,.093f);
                Vector3 prev=p-right*.45f;
                for(int k=1;k<=10;k++){
                    var end=p-right*.45f*Cos(k*PI/10)-ahead*.69f*Sin(k*PI/10);
                    s.Beam("Graphite",prev,end,.046f);prev=end;
                }
            }
        }
        Place(station,"Windlass",V(17.7f,0,-39.65f),32);
        s.Finish();
    }
    static void DriftOutfit(){
        var s=new Section("Drift engineering",station);
        Pennant(V(0,23.1f,55),1.23f);
        // Suspended instrument binnacles and a clear optical path through the centre.
        for(int i=0;i<6;i++){
            float z=49.6f+i*2.88f;
            s.Box("Graphite",V(0,8.17f,z),V(25.4f,.18f,.19f));
            foreach(int d in signs){
                var p=V(d*3.68f,7.58f,z);
                s.Beam("Alloy",p,p+up*.63f,.086f);
                s.Box("Night",p,V(1.39f,.63f,.171f));
                s.Box("Tint",p-ahead*.094f,V(1.274f,.51f,.046f));
                s.Text(d<0?"HDG  081°":"LOG   08.4",p-ahead*.127f,.136f,0,"71E6DA",true);
                s.Box("Amber",p+V(.53f,-.178f,-.13f),V(.09f,.049f,.037f));
            }
        }
        foreach(int d in signs){
            for(int i=0;i<3;i++){
                var p=V(d*(3.37f+i*3.35f),5.22f,63.38f);
                s.Box("Petrol",p-up*.44f,V(3.2f,1.29f,1.12f));
                s.Box("Night",p+up*.238f,V(3.24f,.155f,1.32f));
                for(int j=-1;j<=1;j++){
                    var q=p+V(j*.91f,.48f,-.096f);
                    s.Box("Gunmetal",q,V(.84f,.62f,.18f),false,Quaternion.Euler(-14,0,0));
                    s.Box("Tint",q-ahead*.103f,V(.72f,.5f,.039f),false,Quaternion.Euler(-14,0,0));
                    for(int k=0;k<4;k++)s.Box(k==1?"Amber":"LED",q+V(-.29f+k*.12f,-.136f,-.185f),V(.07f,.026f,.026f));
                }
            }
            var cradle=V(d*18.08f,3.06f,6.45f);
            Place(station,"SurvivalCraft",cradle);
            for(int i=0;i<2;i++){
                var p=cradle+ahead*(i==0?-2.68f:2.38f);
                var a=V(d*15.42f,4,p.z);
                var b=V(d*16.38f,7.82f,p.z);
                s.Beam("Hull",a,b,.34f,.5f);
                s.Beam("Hull",b,p+up*4.12f,.33f,.39f);
                s.Beam("Graphite",a+up*1.14f,p+up*4,.145f);
                s.Pipe("Steel",p+up*4.08f,p+up*2.14f,.047f);
                s.Box("PaintLine",p+up*3.91f,V(.57f,.43f,.5f));
                s.Box("Night",a+up*.4f,V(.91f,.84f,.87f));
            }
            for(int i=0;i<6;i++){
                Scan("lifebuoy",V(d*15.83f,4.76f,-10+i*15),90*d);
                var p=V(d*16.14f,-.06f,-30+i*19);
                s.Box("PaintLine",p,V(.17f,.24f,1.68f));
                s.Box("Weathering",p-up*1.27f,V(.055f,1.96f,.64f));
                s.Box("Hull",p-up*2.86f,V(.18f,.063f,.66f));
                for(int j=0;j<4;j++)s.Box("Hull",p-up*(3.13f+j*.22f),V(.18f,.05f,.27f));
            }
            Place(station,"Windlass",V(d*14.34f,0,-39.6f));
            Place(station,"Windlass",V(d*12.77f,4,69),180);
            Fixture(ShipFitting.Type.Fuse,V(d*3.52f,1.42f,-14.49f));
            for(int i=0;i<8;i++){
                float z=-8+i*5;
                var p=V(4.42f*d,1.29f,z);
                if(i%2==0)WallModule(s,p,d,i+1+(d>0?8:0));
                else{
                    Coaming(s,p+V(-.15f*d,-1.18f,1.23f),p+V(-.15f*d,1.83f,1.23f),.14f);
                    Fixture(ShipFitting.Type.Steam,p+V(-.31f*d,.39f,1.23f),d*90);
                }
                s.Text("DG – "+(i+1+(d>0?8:0)).ToString("00"),p+V(-.015f*d,1.18f,.84f*d),.24f,d*90,"F5D085",true);
                s.Box("PaintLine",V(d*3.56f,.014f,z),V(.091f,.012f,4.85f));
                for(int j=0;j<3;j++){
                    var q=V(d*(4.2f-j*.33f),3.27f,z-1.48f);
                    s.Pipe("Nickel",q,q+ahead*.14f,.18f);
                    s.Box("Gunmetal",q+up*.18f,V(.061f,.37f,.11f));
                }
            }
            for(int j=0;j<3;j++){
                float z=50+j*4.72f;
                var c=V(d*10.84f,5.71f,z);
                s.Box("Gunmetal",c,V(.25f,1.25f,1.77f));
                for(int k=0;k<9;k++){
                    var a=c+V(-.138f*d,-.45f+.109f*k,-.66f);
                    s.Beam("Tint",a,a+ahead*1.3f,.04f);
                    s.Beam(k==4?"Amber":"LED",a-right*d*.018f,a-right*d*.018f+ahead*(.17f+.54f*Abs(Sin(k*71+j))),.023f);
                }
            }
            for(int i=0;i<7;i++){
                var q=V(5*d,5.84f+i*.78f,16);
                s.Pipe("Steel",q,q+up*.1f,1.61f,28);
            }
            s.Pipe("Gunmetal",V(5*d,12.01f,16),V(5*d,12.14f,16),1.68f,28);
        }
        Backlight(V(0,3.17f,29.44f),"FF6739",93,12);
        Scan("tool_cart",V(-3.61f,.01f,4),90);
        Scan("tool_cart",V(13.6f,4.01f,46.9f),-14);
        s.Finish();
    }
}
