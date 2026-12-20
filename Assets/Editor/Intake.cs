using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    // All doors use the same 3 m clear opening. Breakable inserts get their own collider.
    static void Insert(Section frame,Vector3 p,float yaw,bool glass){
        var q=Quaternion.Euler(0,yaw,0);
        var a=new Section(glass?"Pane":"Screen",station,p,yaw);
        foreach(int side in signs){
            var at=p+q*V(side*1.56f,1.4f,0);
            frame.Box("Night",at,V(.14f,2.8f,.42f),true,q);
            for(int j=0;j<4;j++)frame.Box("PaintLine",at+up*(j*.26f-1.23f),V(.15f,.135f,.43f),false,q);
        }
        frame.Box("Night",p+up*2.91f,V(3.26f,.22f,.45f),true,q);
        frame.Box(glass?"LED":"Warm",p+up*2.9f,V(1.45f,.061f,.49f),false,q);
        a.Hit(up*1.4f,V(2.96f,2.8f,.11f));
        if(glass){
            a.Face("Laminated",V(-1.48f,0,0),V(1.48f,0,0),V(1.48f,2.8f,0),V(-1.48f,2.8f,0));
        }else{
            for(int j=0;j<10;j++){
                a.Box(j%3==0?"Bronze":"Resin",V(-1.332f+.296f*j,1.4f,0),V(.28f,2.78f,.089f));
                foreach(int d in signs)a.Box("Nickel",V(-1.332f+.296f*j,1.4f+d,0),V(.046f,.041f,.11f));
            }
            foreach(int d in signs){
                a.Box("Night",V(0,1.4f+d,0),V(2.95f,.11f,.14f));
                a.Beam("PaintLine",V(-1.22f,.28f,.12f*d),V(1.22f,2.52f,.12f*d),.091f,.077f);
                a.Beam("PaintLine",V(-1.22f,2.52f,.12f*d),V(1.22f,.28f,.12f*d),.091f,.077f);
            }
        }
        a.Finish(glass?"Security glass":"Shoring");
    }

    static void Services(){
        SurfaceDeck("Intake quay",V(0,0,-27),36,36,0);
        var s=new Section("Service block",station);
        Rail(s,V(-18,0,-45),V(18,0,-45));
        foreach(int d in signs){
            float x=10*d;
            Rail(s,V(18*d,0,-45),V(18*d,0,-9));
            s.Box("Steel",V(d*10.6f,2.18f,-9.31f),V(14.8f,4.36f,.61f),true);
            s.Box("Paint",V(d*10.6f,3.57f,-9.63f),V(14.73f,.75f,.077f));
            s.Box("White",V(3.34f*d,1.87f,-9.66f),V(.086f,3.74f,.15f));
            s.Text("DECK    /    09",V(8*d,3.6f,-9.69f),.43f);
            s.Box("Piers",V(15.85f*d,2.2f,-25),V(.31f,4.4f,20),true);
            s.Box("Sheet",V(d*9.3f,2.2f,-15.14f),V(13.4f,4.4f,.28f),true);
            s.Box("Piers",V(d*6.05f,2.2f,-34.86f),V(6.9f,4.4f,.28f),true);
            s.Box("Piers",V(d*14.25f,2.2f,-34.86f),V(3.5f,4.4f,.28f),true);
            s.Box("Night",V(d*11,3.6f,-34.86f),V(3,1.6f,.28f),true);
            s.Box("Petrol",V(d*9.28f,3.89f,-35.13f),V(13.47f,1.04f,.26f));
            s.Text(d<0?"01    /    АРХИВ":"02    /    НАСОСНАЯ",V(x,3.89f,-35.29f),.5f);
            Insert(s,V(11*d,0,-34.86f),0,false);
            Lamp(s.root,V(10*d,3.33f,-36.2f),"FEB366",63,8);
            Place(station,"barrel_03",V(d*7,0,-39),14,1,true);
            Place(station,"portable_generator",V(d*5,0,-37.6f),25,1.28f,true);
            Place(station,"concrete_road_barrier_02",V(d*2.62f,0,-38),7*d,1,true);
            s.Box("PaintLine",V(2.38f*d,.012f,-27),V(.083f,.01f,35.4f));
            s.Box("Night",V(3.04f*d,2.14f,-35.26f),V(.65f,4.28f,.54f),true);
            s.Box("Warm",V(2.69f*d,2.24f,-35.49f),V(.073f,3.56f,.067f));
            for(int n=0;n<9;n++)
                s.Box("PaintLine",V(3.04f*d,.2f+n*.37f,-35.55f),V(.57f,.166f,.026f),false,Quaternion.Euler(0,0,d*18));
            for(int n=0;n<6;n++){
                float z=-34.25f+n*3.7f;
                s.Box("Night",V(3.74f*d,2.12f,z),V(.4f,4.24f,.21f),true);
                s.Box("Night",V(9.67f*d,4.07f,z),V(12,.28f,.21f));
                s.Box("White",V(6.72f*d,3.87f,z),V(3.7f,.069f,.16f));
                s.Box("Graphite",V(3.49f*d,1,z),V(.105f,1.76f,.25f));
            }
            foreach(float z in new[]{-33.25f,-27.5f,-22.5f,-16.75f}){
                s.Box("Hull",V(d*4,2.18f,z),V(.25f,4.36f,Abs(z+25)>6?3.5f:2),true);
                s.Box(d>0?"Paint":"Petrol",V(d*4,1.37f,z),V(.29f,.47f,Abs(z+25)>6?3.5f:2));
            }
            s.Box("Night",V(d*4,3.61f,-25),V(.29f,1.62f,14),true);
            Insert(s,V(d*4,0,-25),90,true);
            s.Text(d>0?"02   /   PUMP":"01   /   DATA",V(d*3.83f,3.46f,-30),.4f,90*d);
            for(int j=0;j<3;j++){
                var a=V(d*(1.7f+j*.45f),3.86f,-34.9f);
                s.Pipe(j==1?"Paint":"Carbon",a,a+ahead*19.8f,.142f);
                for(int k=0;k<8;k++)s.Pipe("Nickel",a+ahead*(k*2.5f),a+ahead*(k*2.5f+.1f),.178f);
            }
            for(int j=0;j<5;j++){
                var p=V(d*11.81f,0,-32.5f+j*3.7f);
                s.Pipe("Steel",p+up*3.5f,p+up*3.7f,.37f);
                s.Pipe(d<0?"LED":"Warm",p+up*3.43f,p+up*3.5f,.31f);
                s.Pipe("Graphite",p+up*3.7f,p+up*4.31f,.06f);
                Lamp(s.root,p+up*3.27f,d<0?"71DFFF":"FFAE6A",48,7);
            }
            s.Box("Night",V(4.9f*d,2.25f,-35.02f),V(2.38f,1.83f,.1f));
            s.Text("07",V(4.9f*d,2.27f,-35.1f),1.21f);
            s.Box("Night",V(10*d,1.49f,-15.37f),V(10,2.98f,.27f),true);
            s.Text(d<0?"01     АРХИВ":"02     НАСОСНАЯ",V(10*d,2.14f,-15.55f),.75f);
            for(int i=0;i<9;i++)s.Box(d<0?"LED":"Amber",V(6*d+i*d,1.2f,-15.528f),V(.66f,.054f,.04f));
            Lamp(s.root,V(6*d,2.81f,-21),d<0?"4BC6FA":"FFC889",47,8);
            Lamp(s.root,V(5.3f*d,2.5f,-30.55f),"B7DAFF",52,8);
            s.Box("Carbon",V(d*8.82f,4.54f,-25),V(14.48f,.31f,20.99f),true);
            Rail(s,V(d*16,4.7f,-35),V(d*16,4.7f,-15),false);
            Rail(s,V(d*16,4.7f,-35),V(0,4.7f,-35),false);
            s.Pipe("Night",V(d*14,4.68f,-29),V(d*14,6.45f,-29),1.06f,24);
            s.Pipe("Paint",V(d*14,6.12f,-29),V(d*14,6.34f,-29),1.08f,24);
            Node("Vent",s.root,V(d*14,6.54f,-29));
        }
        s.Box("Night",V(0,4.54f,-25),V(3.2f,.31f,20.99f),true);
        s.Box("Floor",V(0,.012f,-25),V(31.86f,.022f,19.8f));
        s.Box("Night",V(0,3.98f,-35.21f),V(5.47f,.87f,.56f),true);
        s.Text("БЛОК   07",V(0,4.01f,-35.53f),.39f);
        s.Box("White",V(0,3.49f,-35.3f),V(3.6f,.087f,.15f));
        Lamp(s.root,V(0,3.11f,-35.9f),"FFA95B",64,8);
        for(int n=0;n<6;n++){
            float z=-33.1f+n*3.19f;
            s.Box("Graphite",V(0,4.17f,z),V(7.92f,.28f,.37f));
            s.Box("White",V(0,3.93f,z),V(2.61f,.08f,.17f));
            Lamp(s.root,V(0,3.71f,z),n%2==0?"FFD2A1":"9CCFFF",39,7);
        }
        foreach(int d in signs){
            s.Box(d<0?"Petrol":"Paint",V(d*2.65f,.03f,-30),V(5.3f,.013f,.131f));
            for(int i=0;i<4;i++)
                s.Box("Ivory",V(2.71f*d,.036f,-33.41f+1.88f*i),V(.094f,.01f,.96f));
        }
        s.Box("Night",V(0,3.33f,-28.35f),V(5.6f,.74f,.15f));
        s.Box("LED",V(-2.72f,3.33f,-28.35f),V(.09f,.74f,.17f));
        s.Box("Amber",V(2.72f,3.33f,-28.35f),V(.09f,.74f,.17f));
        s.Text("<   АРХИВ     /     НАСОСЫ   >",V(0,3.33f,-28.44f),.276f);
        Lamp(s.root,V(0,3.27f,-11.9f),"FF9853",79,8);
        var door=new Section("Lock 07",station,V(0,0,-9.34f));
        door.Box("Night",up*2.15f,V(6.42f,4.3f,.41f),true);
        for(int i=0;i<10;i++)door.Box("Carbon",V(0,.2f+i*.43f,0),V(6.35f,.041f,.44f));
        door.Box("Beacon",V(0,3.59f,-.26f),V(4.32f,.08f,.16f));
        door.Text("09   /   ПАЛУБА",V(0,2.27f,-.26f),.44f);
        door.Finish();
        Insert(s,V(6,0,6),-11,false);
        Insert(s,V(-9,0,29),16,false);
        Insert(s,V(9,0,45),12,false);
        s.Finish();
        Plant();RescueLaunch();
    }

    static void RescueLaunch(){
        var b=new Section("Lifeboat",station,V(26,-4,82));
        // Ribbed enclosed survival craft, a tapered bow and a bright canopy.
        Vector3 Hull(float a,float z,float w,float h)=>V(Cos(a)*w,Sin(a)*h+.34f,z);
        for(int j=0;j<24;j++){
            float a=j*PI/12,c=a+PI/12;
            foreach(var ring in new[]{(-3.65f,.51f,.42f),(-2.91f,1.29f,.91f),(1.37f,1.33f,.91f),(2.6f,1.02f,.79f),(3.69f,.04f,.46f)}){
                var (z,w,h)=ring;
                float zz=z< -3?-3.87f:z<0?-3.65f:z<2?-2.91f:z<3?1.37f:2.6f;
                float ww=z< -3?.03f:z<0?.51f:z<2?1.29f:z<3?1.33f:1.02f;
                float hh=z< -3?.04f:z<0?.42f:z<3?.91f:.79f;
                b.Face(j<12?"Paint":"Night",Hull(a,zz,ww,hh),Hull(c,zz,ww,hh),Hull(c,z,w,h),Hull(a,z,w,h));
            }
        }
        b.Pipe("Night",V(0,.34f,3.689f),V(0,.34f,3.72f),.061f,10);
        b.Box("Signal",V(0,1.13f,-.3f),V(2.25f,1.47f,3.95f));
        b.Box("Night",V(0,1.57f,-.23f),V(2.31f,.44f,3.91f));
        b.Box("Ivory",V(0,1.95f,-.28f),V(2.34f,.21f,4.1f));
        b.Box("Graphite",V(0,1.55f,1.734f),V(.094f,.61f,.08f));
        b.Box("Paint",V(0,1.2f,1.72f),V(2.26f,.19f,.11f));
        b.Pipe("Rubber",V(0,2.03f,.43f),V(0,2.11f,.43f),.51f,20);
        b.Pipe("Hull",V(0,2.11f,.43f),V(0,2.17f,.43f),.45f,20);
        b.Pipe("Nickel",V(0,2.71f,-1.1f),V(0,3.68f,-1.1f),.023f);
        b.Text("06",V(0,1.06f,1.81f),.19f,180);
        for(int j=0;j<24;j++){
            Vector3 Loop(int k)=>V(1.235f,1.01f+.34f*Sin(PI*k/12),-1.49f+.34f*Cos(PI*k/12));
            b.Pipe(j%6<2?"Ivory":"PaintLine",Loop(j),Loop(j+1),.089f,8);
        }
        foreach(int d in signs){
            b.Pipe("Rubber",V(1.31f*d,.43f,-2.77f),V(1.31f*d,.43f,1.55f),.19f);
            b.Pipe("Rubber",V(1.31f*d,.43f,1.55f),V(1.03f*d,.46f,2.64f),.19f);
            b.Pipe("Rubber",V(1.03f*d,.46f,2.64f),V(0,.49f,3.77f),.19f);
            b.Pipe("Nickel",V(.99f*d,1.14f,1.8f),V(.99f*d,1.56f,1.8f),.039f);
            b.Pipe("Nickel",V(.99f*d,1.56f,1.8f),V(.51f*d,1.35f,2.99f),.04f);
            b.Pipe("Nickel",V(.51f*d,1.35f,2.99f),V(0,1.2f,3.57f),.04f);
            b.Pipe("Nickel",V(.51f*d,.71f,2.99f),V(.51f*d,1.35f,2.99f),.034f);
            b.Box(d==1?"LED":"Beacon",V(d*1.15f,1.98f,1.68f),V(.11f,.12f,.15f));
            for(int j=0;j<4;j++){
                float z=-1.62f+.93f*j;
                b.Box("Glass",V(1.176f*d,1.57f,z),V(.017f,.34f,.76f));
                b.Box("Nickel",V(1.184f*d,1.71f,z),V(.017f,.025f,.74f));
            }
            for(int n=0;n<5;n++)b.Box("Paint",V(1.161f*d,1.51f,-2.1f+n*.94f),V(.08f,.75f,.124f));
            b.Text("SAR     06",V(d*1.162f,.973f,.046f),.32f,-d*90,"FFFFFF");
            b.Box("Warm",V(.83f*d,1.97f,1.89f),V(.45f,.21f,.14f));
            b.Pipe("Alloy",V(.72f*d,2,-1.1f),V(.72f*d,2.72f,-1.1f),.035f);
        }
        b.Box("Graphite",V(0,2.73f,-1.1f),V(1.67f,.1f,.12f));
        b.Pipe("Beacon",V(0,2.74f,-1.1f),V(0,2.97f,-1.1f),.13f);
        Lamp(b.root,V(0,3.14f,-1.1f),"FF6824",25,5);
        b.Finish();
    }
    static void Plant(){
        var s=new Section("Pressure loop",station);
        for(int i=0;i<8;i++){
            var p=V(-14.63f,0,-32.75f+i*2.18f);
            s.Box("Night",p+up*1.54f,V(1.59f,3.08f,1.89f),true);
            for(int j=0;j<12;j++){
                var slot=p+V(.843f,.21f+j*.238f,0);
                s.Box("Graphite",slot,V(.093f,.153f,1.65f));
                s.Box((j+i)%4==0?"Amber":"LED",slot+V(.049f,0,.61f),V(.021f,.031f,.17f));
                for(int k=0;k<4;k++)s.Box("Rubber",slot+V(.05f,0,-.65f+.21f*k),V(.014f,.1f,.14f));
            }
            s.Pipe("Petrol",p+up*3,p+up*4,.115f);
        }
        foreach(float z in new[]{-32,-19}){
            var p=V(-7.42f,0,z);
            s.Box("Night",p+up*.56f,V(3.7f,1.12f,.93f),true);
            s.Box("Alloy",p+up*1.15f,V(3.88f,.12f,1.18f));
            for(int j=-1;j<=1;j++){
                var q=p+V(j*1.21f,1.68f,0);
                s.Box("Rubber",q,V(1.12f,.72f,.1f));
                s.Box("Tint",q-ahead*.052f,V(1.06f,.65f,.035f));
                s.Box("Steel",q-up*.26f,V(.084f,.54f,.08f));
                for(int k=0;k<9;k++)s.Box(k%3==1?"LED":"Hull",q+V(-.23f,k*.06f-.24f,-.079f),V(.08f+.36f*Abs(Sin(k+j)),.017f,.014f));
            }
        }
        foreach(float z in new[]{-31,-25,-19}){
            var p=V(13.96f,0,z);
            s.Box("Night",p+up*.39f,V(2.71f,.78f,3.5f),true);
            s.Box("Graphite",p+up*1.54f,V(2,2.04f,2.26f),true);
            s.Pipe("Petrol",p+up*1.68f-right*1.38f,p+up*1.68f+right,1.14f,28);
            for(int j=0;j<6;j++){
                var a=p+up*1.68f-right*(1.42f-.46f*j);
                s.Pipe(j==0?"Paint":"Nickel",a,a+right*.092f,1.21f,28);
            }
            var face=p+up*1.68f-right*1.45f;
            s.Pipe("Night",face,face-right*.089f,.98f,32);
            for(int k=0;k<18;k++){
                var q=Quaternion.Euler(20*k,0,0);
                s.Box("Graphite",face-right*.12f+q*up*.52f,V(.08f,.86f,.064f),false,q);
            }
            s.Pipe("Amber",face-right*.13f,face-right*.17f,.23f,16);
            s.Pipe("Steel",p+up*2.36f,p+up*4.37f,.47f,20);
            s.Pipe("PaintLine",p+up*3.2f,p+up*3.49f,.49f,20);
            Node("Vent",s.root,p+V(-1.59f,1.2f,.87f));
            var b=V(7.3f,0,z+1);
            if(z!=-25)Place(station,"portable_generator",b,22,1.57f,true);
        }
        for(int j=0;j<4;j++){
            s.Pipe(j%2==0?"Paint":"Steel",V(14.83f,3.68f-j*.34f,-34.94f),V(14.83f,3.68f-j*.34f,-15),.14f);
            s.Wire(V(-15,3.78f,-23.3f-.18f*j),V(-10.8f,3.85f,-23-.23f*j),.54f,.04f);
        }
        foreach(int d in signs){
            var p=V(10.45f*d,0,-23.5f);
            var t=new Section(d<0?"Recorder":"Ballast",station,p);
            t.Box("Night",up*1.17f,V(2.36f,2.34f,1.12f),true);
            t.Box(d<0?"Petrol":"Paint",V(0,1.18f,-.56f),V(2.27f,2.2f,.084f));
            t.Box("Rubber",V(0,1.43f,-.65f),V(1.98f,1.41f,.1f));
            t.Text(d<0?"D   /   ЖУРНАЛ":"P   /   РЕЗЕРВ",V(0,1.91f,-.72f),.211f);
            var state=new Section(d<0?"Flight case":"Pump wheel",t.root,V(0,1.32f,-.79f));
            if(d<0){
                t.Box("Tint",V(0,1.31f,-.716f),V(1.69f,.75f,.024f));
                for(int k=0;k<46;k++){
                    float peak=.032f+.36f*Abs(Sin(.41f*k)*Sin(1.46f*k+.19f));
                    t.Box(k<14?"Amber":"LED",V(-.73f+.032f*k,1.38f,-.74f),V(.018f,peak,.012f));
                }
                t.Text("SOS    /    06      +     19:41",V(0,1.06f,-.749f),.071f,0,"A1FDFB",true);
                state.Box("PaintLine",Vector3.zero,V(1.24f,.66f,.19f));
                for(int j=-1;j<=1;j+=2)state.Box("Graphite",right*.49f*j,V(.091f,.69f,.24f));
                state.Text("KESTREL   /   06",V(0,0,-.104f),.082f,0,"202223",true);
                state.Box("LED",V(0,-.17f,-.106f),V(.49f,.044f,.018f));
            }else{
                state.Pipe("Nickel",ahead*.13f,-ahead*.23f,.113f);
                for(int i=0;i<28;i++){
                    Vector3 Wheel(int k)=>V(Sin(PI*k/14),Cos(PI*k/14),0)*.392f-ahead*.16f;
                    state.Pipe("Paint",Wheel(i),Wheel(i+1),.048f,8);
                    if(i%7==0)state.Beam("PaintLine",Wheel(i),-ahead*.16f,.055f);
                }
                state.Pipe("Nickel",up*.39f-ahead*.14f,up*.39f-ahead*.38f,.052f);
            }
            state.Finish();
            for(int i=-3;i<=3;i++)t.Box("Graphite",V(.22f*i,.37f,-.623f),V(.132f,.36f,.061f));
            t.Box("Warm",up*2.36f,V(1.96f,.07f,.38f));
            Lamp(t.root,V(0,2.73f,-1.34f),"FFBB72",29,5);
            t.Finish();
            Place(station,"old_military_crate",V(7*d,0,-21.4f),16,1,true);
        }
        s.Finish();
    }
}
