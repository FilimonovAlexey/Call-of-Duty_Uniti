using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static Transform station;
    static Light Lamp(Transform parent,Vector3 pos,string tint,float power,float range,Vector3 aim=default,float cone=84){
        var obj=Node("Lamp",parent,pos);
        var l=obj.gameObject.AddComponent<Light>();l.type=aim==default?LightType.Point:LightType.Spot;
        if(aim!=default)obj.localRotation=Quaternion.LookRotation(aim);
        l.color=C(tint);l.range=range;l.intensity=power;l.spotAngle=cone;l.innerSpotAngle=cone*.53f;
        l.bounceIntensity=0;return l;
    }
    static void Rail(Section s,Vector3 a,Vector3 b,bool block=true){
        int n=CeilToInt(Vector3.Distance(a,b)/2.5f);
        for(int i=0;i<=n;i++){
            var p=Vector3.Lerp(a,b,i/(float)n);
            s.Beam("Graphite",p,p+up*1.16f,.07f);
            s.Box("Paint",p+up*.13f,V(.16f,.26f,.16f));
        }
        s.Beam("PaintLine",a+up*1.16f,b+up*1.16f,.06f);
        s.Beam("Alloy",a+up*.61f,b+up*.61f,.038f);
        s.Beam("Steel",a+up*.08f,b+up*.08f,.1f,.16f);
        if(block)s.Hit((a+b)*.5f+up*1.7f,V(.14f,3.4f,(a-b).magnitude),Quaternion.LookRotation(b-a));
    }
    static void SurfaceDeck(string name,Vector3 p,float width,float length,float y){
        var s=new Section(name,station,p+up*y,0,9);
        s.Box("Tarmac",V(0,-.4f,0),V(width,.8f,length),true);
        s.Box("Steel",V(0,-1.2f,0),V(width-.05f,.87f,length-.05f));
        s.Box("Paint",V(0,-1.47f,0),V(width+.03f,.32f,length+.03f));
        float x=width/2,z=length/2;
        for(float i=-x+3.8f;i<x;i+=3.8f)
            s.Box("Floor",V(i,.001f,0),V(.018f,.002f,length));
        for(float j=-z+4;j<z;j+=4){
            s.Box("Floor",V(0,.0012f,j),V(width,.002f,.016f));
            foreach(int d in signs){
                var a=V(d*(x-.9f),0,j);
                s.Pipe("Steel",a-up*6.9f,a-up*.9f,.51f);
                s.Pipe("Paint",a-up*3.8f,a-up*2.9f,.54f);
                s.Beam("Carbon",a-up*4,a+ahead*3-up*1.1f,.32f);
            }
        }
        s.Face("Film",V(-x,.006f,z),V(x,.006f,z),V(x,.006f,-z),V(-x,.006f,-z));
        s.Finish();
    }
    static void World()
    {
        station=Node("Kestrel 09  |  North Sea",null);
        var ocean=new Section("Sea surface",station,V(0,-4.15f,35),0,9);
        const int segments=256;
        float Point(int n){float f=(n-segments*.5f)/(segments*.5f);return f*83+f*f*f*f*f*448;}
        for(int x=0;x<segments;x++)for(int z=0;z<segments;z++){
            float x0=Point(x),x1=Point(x+1),z0=Point(z),z1=Point(z+1);
            ocean.Face("Sea",V(x0,0,z1),V(x1,0,z1),V(x1,0,z0),V(x0,0,z0));
        }
        ocean.Finish();ocean.root.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        SurfaceDeck("Quay",V(0,0,22.5f),44,63,0);
        SurfaceDeck("Hangar",V(0,0,59),20,10,0);
        SurfaceDeck("Pad",V(0,0,83),25,24,1.75f);
        var s=new Section("Deck fittings",station);
        Rail(s,V(-22,0,-9),V(-18,0,-9));
        Rail(s,V(18,0,-9),V(22,0,-9));
        foreach(int d in signs){
            Rail(s,V(d*22,0,-9),V(d*22,0,54));
            Rail(s,V(d*22,0,54),V(d*9.9f,0,54));
            Rail(s,V(d*10,0,54),V(d*10,0,64));
            Rail(s,V(d*10,0,64),V(d*5.5f,0,64));
            Rail(s,V(d*5.5f,0,64),V(d*5.5f,1.75f,71));
            Rail(s,V(d*12.5f,1.75f,71),V(d*5.5f,1.75f,71));
            Rail(s,V(d*12.5f,1.75f,71),V(d*12.5f,1.75f,95));
            s.Box("PaintLine",V(d*20.9f,.009f,22),V(.102f,.009f,61));
            s.Box("Ivory",V(d*3,.009f,22),V(.066f,.009f,58));
            for(int j=-8;j<52;j+=3){
                s.Box("PaintLine",V(d*3.25f,.01f,j),V(.18f,.01f,1.95f));
                s.Box("Steel",V(d*20.26f,.006f,j),V(.42f,.009f,2.98f));
                for(int k=0;k<17;k++)
                    s.Box("Rubber",V(d*20.26f,.015f,j-1.38f+.165f*k),V(.34f,.01f,.048f));
                if((j+8)%9==0) {
                    s.Box("Graphite",V(d*21.6f,.47f,j),V(.28f,.94f,.28f));
                    s.Box("Warm",V(d*21.6f,.98f,j),V(.23f,.08f,.23f));
                }
            }
        }
        Rail(s,V(-12.5f,1.75f,95),V(12.5f,1.75f,95));
        var ramp=Quaternion.Euler(-Atan(.25f)*Rad2Deg,0,0);
        s.Box("Steel",V(0,.67f,67.55f),V(11,.42f,7.24f),true,ramp);
        for(int i=0;i<28;i++)s.Box(i%6==0?"PaintLine":"Carbon",V(0,i*.0625f+.009f,64+i*.25f),V(10.85f,.025f,.058f),false,ramp);
        for(int i=0;i<72;i++){
            float a=2*PI*i/72;
            s.Box("Ivory",V(8*Sin(a),1.766f,83+8*Cos(a)),V(.71f,.012f,.32f),false,Quaternion.Euler(0,a*Rad2Deg,0));
            if(i%6==0){
                var p=V(9*Sin(a),1.81f,83+9*Cos(a));
                s.Box("Steel",p,V(.41f,.08f,.41f));s.Box("LED",p+up*.06f,V(.23f,.06f,.23f));
            }
        }
        s.Box("PaintLine",V(0,1.772f,83),V(4.6f,.02f,.94f));
        foreach(int d in signs)s.Box("PaintLine",V(2.3f*d,1.77f,83),V(1,.02f,7));
        s.Finish();
        Cargo(); Control(); Services(); Skyline();StationOutfit();
    }
    static void Container(string name,float x,float z,float rot,string paint,int code,float y=0){
        var s=new Section("Cargo "+name,station,V(x,y,z),rot);
        s.Box(paint,V(0,1.33f,0),V(6.06f,2.61f,2.39f),true);
        foreach(int d in signs){
            for(int i=-13;i<=13;i++){
                s.Box(paint,V(i*.211f,1.34f,d*1.208f),V(.108f,2.42f,.052f));
            }
            s.Box("Steel",V(0,.069f,d*1.2f),V(6.08f,.138f,.1f));
            s.Box(paint,V(0,2.611f,d*1.2f),V(6.08f,.123f,.12f));
            s.Box(paint,V(d*3.04f,1.32f,0),V(.07f,2.58f,2.38f));
            foreach(float l in new[]{-.93f,-.36f,.36f,.93f}){
                s.Pipe("Nickel",V(d*3.1f,.14f,l),V(d*3.1f,2.53f,l),.024f,8);
                s.Box("Alloy",V(d*3.135f,1.17f,l+.088f),V(.065f,.05f,.26f));
                foreach(float yy in new[]{.28f,1.33f,2.39f})s.Box("Carbon",V(d*3.1f,yy,l),V(.093f,.09f,.11f));
            }
            foreach(int c in signs){
                s.Box(paint,V(c*2.96f,1.323f,d*1.196f),V(.184f,2.63f,.14f));
                for(int k=0;k<=1;k++)s.Box("Alloy",V(c*2.959f,k*2.51f+.076f,d*1.196f),V(.188f,.15f,.165f));
            }
            string ink=paint=="Hull"?"293739":"DDD9B9";
            s.Text("NORD  /  "+code,V(d*1.24f,1.47f,d*1.24f),.41f,d<0?0:180,ink);
            s.Text("KSRU  637"+code+" 2\n      22 G1",V(-d*2.11f,2.13f,d*1.245f),.105f,d<0?0:180,ink,true);
            s.Box("PaintLine",V(-d*2.23f,.93f,d*1.249f),V(.24f,.24f,.017f),false,Quaternion.Euler(0,0,45));
        }
        s.Finish();
    }
    static void Flood(int i,float x,float z,float yaw){
        var s=new Section("Mast "+i,station,V(x,0,z),yaw);
        s.Pipe("Steel",V(0,0,0),V(0,6.95f,0),.113f,12,true,.057f);
        s.Box("Paint",V(0,.39f,0),V(.38f,.78f,.38f),true);
        s.Box("Steel",V(0,6.54f,0),V(1.79f,.11f,.15f));
        foreach(int d in signs){
            s.Box("Graphite",V(d*.48f,6.7f,.12f),V(.8f,.55f,.25f),false,Quaternion.Euler(27,0,0));
            for(int j=0;j<3;j++)s.Box(i%2==0?"White":"Warm",V(d*.48f,6.49f+j*.13f,.21f+j*.063f),V(.67f,.08f,.055f));
        }
        Lamp(s.root,V(0,6.53f,.56f),i%2==0?"ABD9FF":"FF9C51",420,19,V(0,-.76f,1),87);
        s.Finish();
    }
    static void Cargo(){
        var s=new Section("Utility runs",station);
        Container("01",7.7f,1,5,"Blue",302);
        Container("02",7.7f,1,5,"Paint",456,2.69f);
        Container("03",-8.7f,8,-12,"Paint",512);
        Container("04",-10.3f,13.3f,90,"Blue",183);
        Container("05",10.3f,12.8f,90,"Hull",972);
        Container("06",10.3f,12.8f,90,"Blue",663,2.69f);
        Container("07",5.3f,21.6f,0,"RedSheet",108);
        Container("08",-5.5f,32.9f,90,"Blue",167);
        Container("09",11.6f,32,5,"Paint",439);
        Container("10",-13.6f,42.8f,0,"Hull",066);
        Container("11",-13.6f,42.8f,0,"RedSheet",179,2.69f);
        Container("12",0,42,0,"Blue",988);
        Container("13",7.9f,48.4f,0,"Hull",370);
        Container("14",16.1f,10,90,"RedSheet",923);
        int i=0;
        foreach(var p in new[]{V(-14,63,-5),V(12,-58,6),V(20,-104,24),V(-9,75,19),V(-20,123,38),V(18,-55,49),V(-9,86,46),V(-11,59,74),V(11,-114,92)})
            Flood(i++,p.x,p.z,p.y);
        foreach(var p in new[]{V(-2,0,9),V(2,17,16),V(-10,90,24),V(-8,0,37),V(6,-6,31),V(16,40,35),V(-1,4,49),V(-6,36,76),V(7,0,88)}){
            float y=p.z>70?1.75f:0;
            var a=V(p.x,y,p.z);
            for(int k=0;k<2;k++)Place(station,"concrete_road_barrier_02",a+Quaternion.Euler(0,p.y,0)*right*(1.57f*k-.78f),p.y,1,true);
        }
        int id=0;
        foreach(var p in new[]{V(-4,0,-2),V(4,0,5),V(-17,0,4),V(-5,0,17),V(14,0,18),V(-17,0,32),V(1.5f,0,28),V(6,0,39),V(-11,0,51),V(-7,0,61),V(6,0,57),V(8,1.75f,76),V(-9,1.75f,88)}){
            float yaw=(id++*77)%180;
            Place(station,"old_military_crate",p+up*.61f,yaw,1);
            var turn=Quaternion.Euler(0,yaw,0);
            s.Box("Bronze",p+up*.31f,V(1.78f,.61f,.94f),false,turn);
            foreach(int a in signs){
                s.Box("Carbon",p+up*.306f+turn*V(.65f*a,0,0),V(.065f,.613f,.96f),false,turn);
                s.Box("Steel",p+up*(.31f+.256f*a),V(1.79f,.078f,.96f),false,turn);
            }
            s.Hit(p+V(0,.45f,0),V(1.79f,.9f,.95f),Quaternion.Euler(0,yaw,0));
            Place(station,"barrel_03",p+right*1.62f,yaw,1,true);
            if(id%2==0)Place(station,"industrial_pastic_container",p+up*.915f,yaw,1,true);
        }
        foreach(var p in new[]{V(3.7f,0,-1.2f),V(-12,0,18),V(10,0,27),V(-5,0,40),V(12,0,44),V(4,0,62)}){
            Place(station,"portable_generator",p,21,1.32f,true);
            Place(station,"barrel_03",p+ahead*1.32f,30,1,true);
            for(int j=0;j<2;j++){
                var a=p;
                for(int k=1;k<=28;k++){
                    var b=p+V(Sin(k*.211f+j*.13f)*2.9f,.026f,Cos(k*.272f)*.94f+.17f*j-1);
                    s.Pipe(j==0?"Rubber":"Paint",a,b,.022f,7,false);a=b;
                }
            }
        }
        foreach(var p in new[]{V(-17,0,12),V(17,0,27),V(-11,0,34),V(15.5f,0,50)}){
            s.Pipe("Hull",p,p+up*5.23f,2.32f,40);
            s.Hit(p+up*2.6f,V(4,5.2f,4));
            for(int k=0;k<5;k++)s.Pipe(k==3?"Paint":"Alloy",p+up*(1.1f*k+.35f),p+up*(1.1f*k+(k==3?1.05f:.416f)),2.37f,40,false);
            for(int j=0;j<24;j++){
                var a=p+V(Sin(j*PI/12)*2.02f,5.22f,Cos(j*PI/12)*2.02f);
                var b=p+V(Sin((j+1)*PI/12)*2.02f,5.22f,Cos((j+1)*PI/12)*2.02f);
                s.Beam("Carbon",a,a+up,.04f);s.Beam("PaintLine",a+up,b+up,.047f);
            }
            s.Text("F  /  09",p+V(0,2.23f,-2.355f),.43f,0,"363D47");
        }
        // Overhead pipe bridges. Each has a protected side lane.
        foreach(float z in new[]{-6.8f,17.8f,37.6f}){
            for(int j=0;j<3;j++){
                var a=V(-21,5.08f+j*.02f,z+j*.66f);
                s.Pipe(j==1?"Paint":"Steel",a,a+right*42,.25f,16);
                for(int k=0;k<11;k++)s.Pipe("Graphite",a+right*(1+k*4),a+right*(1.106f+k*4),.282f,12);
            }
            foreach(int d in signs){
                foreach(float x in new[]{5.6f,19.6f}){
                    var a=V(x*d,0,z+.63f);
                    s.Box("Steel",a+up*2.35f,V(.31f,4.71f,.54f),true);
                    s.Box("Paint",a+up*.78f,V(.36f,1.56f,.59f));
                    s.Beam("Steel",a+up*3.2f,a+up*4.6f-right*d*1.4f,.24f);
                    for(int k=0;k<4;k++)s.Box("Rubber",a+up*(k*.34f+.28f),V(.37f,.17f,.6f));
                }
                s.Box("Steel",V(0,4.66f,z+.67f+d*.75f),V(42,.22f,.17f));
            }
            for(int j=-20;j<21;j+=2)s.Box("Alloy",V(j,4.75f,z+.7f),V(.14f,.14f,1.65f));
            s.Box("White",V(0,4.5f,z+.68f),V(2,.07f,.19f));
            Lamp(s.root,V(0,4.25f,z+.7f),"A3D9FF",52,7);
        }
        foreach(var p in new[]{V(-20,0,4),V(18,0,22),V(17,0,26),V(-17,0,48)}){
            s.Pipe("Carbon",p,p+up*10.56f,.12f,10);
            s.Pipe("Beacon",p+up*10.56f,p+up*10.82f,.125f);
        }
        for(int j=0;j<4;j++){
            s.Wire(V(-20,8.2f+j*.29f,4),V(18,7+j*.52f,22),1.54f+.3f*j);
            s.Wire(V(17,7.4f+j*.13f,26),V(-17,9+j*.45f,48),2+j*.06f);
        }
        s.Finish();
        ConsoleUnit("A",V(-17,0,26),-52);
        ConsoleUnit("B",V(16,0,41),49);
        ConsoleUnit("Relay",V(3.2f,0,59),70);
        foreach(var a in new[]{V(-17,0,21),V(18.5f,0,36.5f),V(-6,0,57),V(8,1.75f,81.5f)}){
            var cache=Place(station,"old_military_crate",a,0,1,true);
            cache.name="Supply";
            var b=new Section("Stores",cache);
            b.Box("Carbon",V(0,.55f,.08f),V(1.38f,.56f,.83f),true);
            b.Box("LED",V(0,.73f,-.355f),V(1.29f,.045f,.021f));
            b.Text("+   AMMO   +",V(0,.497f,-.356f),.165f,0,"A6FFFF",true);
            b.Finish("Supply box");
        }
        foreach(var a in new[]{V(-4.5f,0,9.7f),V(6,0,16),V(-12,0,27.2f),V(8,0,33.9f),V(-2.5f,0,43.5f),V(2.8f,0,52),V(-5,1.75f,85),V(6,1.75f,77.4f)}){
            var tank=Place(station,"propane_tank",a,17,1.72f,true);tank.name="Fuel";
            var b=new Section("Danger",tank);
            b.Pipe("Beacon",V(0,.275f,0),V(0,.31f,0),.173f,24,false);
            b.Finish("Warning band");
        }
    }
}

