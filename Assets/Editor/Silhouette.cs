using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static void Dish(Section s,Vector3 p,float radius,float yaw,float elevation)
    {
        var q=Quaternion.Euler(-elevation,yaw,0);
        Vector3 Rim(float a,float r)=>p+q*V(Cos(a)*r*radius,Sin(a)*r*radius,.32f*r*r*radius);
        for(int i=0;i<36;i++){
            float a=PI*i/18,b=PI*(i+1)/18;
            for(int j=0;j<5;j++){
                float r=(j+.003f)/5f,t=(j+1)/5f;
                s.Face("Hull",Rim(a,r),Rim(a,t),Rim(b,t),Rim(b,r));
                s.Face("Alloy",Rim(a,r),Rim(b,r),Rim(b,t),Rim(a,t));
            }
            s.Beam("Nickel",Rim(a,1),Rim(b,1),radius*.027f);
            if(i%3==0)s.Beam("Steel",p-q*ahead*.07f,Rim(a,1),radius*.018f);
            if(i%9==0)s.Beam("Steel",Rim(a,.91f),p+q*ahead*radius*.79f,.03f);
        }
        s.Pipe("Paint",p+q*ahead*radius*.74f,p+q*ahead*radius*.88f,.095f*radius);
    }
    static void ConsoleUnit(string key,Vector3 p,float yaw){
        var s=new Section("Terminal "+key,station,p,yaw);
        s.Box("Steel",V(0,1,0),V(1.45f,2,.8f),true);
        s.Box("Bronze",V(0,1.38f,-.4f),V(1.24f,.86f,.15f));
        s.Box("Rubber",V(0,1.38f,-.5f),V(1.13f,.74f,.12f));
        s.Box("Tint",V(0,1.38f,-.56f),V(1,.62f,.04f));
        s.Text(key=="Relay"?"UPLINK":"JAM   "+key,V(0,1.45f,-.59f),.205f,0,"FFBC45",true);
        for(int j=0;j<11;j++)s.Box(j%4==0?"White":"Amber",V(-.37f+j*.074f,1.22f,-.589f),V(.045f,.03f+.047f*Sin(j*1.36f)*Sin(j*1.36f),.01f));
        for(int j=0;j<6;j++)s.Box("Graphite",V(0,.24f+j*.084f,-.427f),V(.82f,.046f,.069f));
        foreach(int d in signs){
            s.Box("Paint",V(d*.69f,1,0),V(.13f,2.01f,.91f));
            s.Box("PaintLine",V(d*.69f,1.8f,0),V(.14f,.12f,.93f));
        }
        if(key!="Relay"){
            s.Pipe("Steel",V(0,0,.8f),V(0,4.85f,.8f),.26f,16);
            s.Pipe("PaintLine",V(0,3.86f,.8f),V(0,4.33f,.8f),.283f);
            Dish(s,V(0,4.72f,.86f),2.08f,142,38);
            Place(s.root,"utility_box_02",V(1.59f,0,.24f),0,1.5f,true);
            s.Box("Carbon",V(-1.5f,1.31f,.05f),V(1.1f,2.61f,1.04f),true);
            s.Text(key,V(-1.5f,1.6f,-.48f),1.02f);
        }
        s.Finish();
        var lamp=new Section("Online",s.root);
        lamp.Box("Beacon",V(0,2.08f,-.21f),V(1.37f,.137f,.24f));
        Lamp(lamp.root,V(0,2.23f,-.8f),"FF581E",20,5);
        lamp.Finish("Terminal strip");
    }
    static void Control(){
        var s=new Section("Control station",station);
        foreach(int d in signs){
            s.Box("Piers",V(6.62f*d,2.1f,54.18f),V(6.83f,4.2f,.38f),true);
            s.Box("Sheet",V(9.8f*d,2.3f,59),V(.37f,4.6f,10),true);
            s.Box("Steel",V(6.57f*d,2.22f,63.8f),V(6.7f,4.44f,.4f),true);
            s.Box("Paint",V(d*3.34f,2.15f,53.94f),V(.27f,4.31f,.33f));
            for(int j=0;j<9;j++)s.Box("Rubber",V(d*3.34f,.2f+j*.43f,53.75f),V(.28f,.23f,.062f));
            s.Box("Blue",V(d*6.82f,2.12f,53.95f),V(6.39f,.81f,.061f));
            s.Text(d<0?"09":"COMMS",V(d*6.8f,2.1f,53.872f),.62f);
            Rail(s,V(d*9.7f,4.71f,54),V(d*9.7f,4.71f,64),false);
            for(int i=0;i<3;i++){
                s.Box("Carbon",V(d*8.92f,1.6f,55.65f+2*i),V(1.33f,3.2f,1.9f),true);
                for(int j=0;j<10;j++){
                    s.Box("Alloy",V(d*8.2f,j*.29f+.31f,55.65f+2*i),V(.14f,.21f,1.79f));
                    s.Box(j%4==0?"Warm":"LED",V(d*8.118f,j*.29f+.3f,55.15f+2*i),V(.04f,.04f,.27f));
                }
            }
            for(int k=0;k<4;k++){
                float z=55.7f+k*2.31f;
                s.Box("Carbon",V(d*4,4.11f,z),V(6,.26f,.48f));
                s.Box("White",V(d*4,3.96f,z),V(3,.065f,.12f));
                s.Pipe("Paint",V(d*7.2f,4.02f,z),V(d*7.2f,4.02f,z+2.35f),.11f);
            }
            Lamp(s.root,V(d*4,3.63f,59),"A8D7FF",108,9);
            Lamp(s.root,V(d*3,3.7f,53),"FF9355",80,9);
            Place(s.root,"power_box_01",V(d*4.51f,1,53.86f),0,1.37f);
        }
        s.Box("Floor",V(0,.01f,59),V(20,.023f,10));
        s.Box("Steel",V(0,4.48f,59),V(20.6f,.46f,10.4f),true);
        s.Box("Paint",V(0,4.48f,53.73f),V(20.71f,.42f,.22f));
        s.Box("White",V(0,4.13f,53.61f),V(4,.12f,.2f));
        var gate=new Section("Bulkhead",station,V(0,0,54));
        gate.Box("Steel",V(0,2.2f,0),V(6.44f,4.4f,.26f),true);
        for(int i=0;i<15;i++)gate.Box("Carbon",V(0,.14f+i*.29f,-.15f),V(6.39f,.049f,.072f));
        gate.Text("SECURE   /   09",V(0,2.46f,-.213f),.45f);
        gate.Box("Beacon",V(0,3.65f,-.199f),V(1.76f,.07f,.06f));gate.Finish();
        Rail(s,V(-10,4.71f,54),V(10,4.71f,54),false);
        s.Box("Hull",V(-1,6.83f,60),V(14,4.25f,7));
        s.Box("Paint",V(-1,5.84f,56.45f),V(14,.68f,.24f));
        s.Box("Steel",V(-1,8.86f,60),V(15,.46f,8.4f));
        for(int i=0;i<9;i++){
            s.Box("Tint",V(-7.05f+i*1.52f,7.37f,56.24f),V(1.41f,1.62f,.78f),false,Quaternion.Euler(-9,0,0));
            s.Box(i%3==0?"Amber":"White",V(-7.05f+i*1.52f,7.959f,55.684f),V(1.3f,.043f,.068f));
        }
        for(int j=0;j<3;j++){
            float x=4-j*1.41f;
            s.Pipe("Steel",V(x,8.98f,57),V(x,13+j*1.54f,57),.072f);
            s.Pipe("Eye",V(x,13+j*1.54f,57),V(x,13.32f+j*1.54f,57),.1f);
        }
        s.Pipe("Steel",V(-4,8,60),V(-4,12,60),1.24f);
        Dish(s,V(-4,12.35f,60),5.46f,126,43);
        s.Finish();
    }
    static void Derrick(Section s,Vector3 o,float height,float width,bool hot=false){
        int n=CeilToInt(height/3);
        for(int k=0;k<n;k++){
            string m=k%4<2?"Paint":"Hull";
            float y=k*height/n,h=height/n;
            float w=width*(1-.75f*k/n),e=width*(1-.75f*(k+1)/n);
            foreach(int a in signs)foreach(int b in signs){
                var p=o+V(a*w,y,b*w);
                var q=o+V(a*e,y+h,b*e);
                s.Beam(m,p,q,width*.086f);
                s.Beam(m,p,a==b?o+V(-a*e,y+h,b*e):o+V(a*e,y+h,-b*e),width*.048f);
                s.Beam("Carbon",p,a==b?o+V(-a*w,y,b*w):o+V(a*w,y,-b*w),width*.056f);
            }
            if(k%4==3)s.Box("Graphite",o+up*y,V(w*2.64f,.2f,w*2.64f));
        }
        var top=o+up*height;
        s.Pipe("Graphite",o,top+up*2,width*.125f);
        s.Pipe("Eye",top+up*2,top+up*2.47f,.17f);
        if(hot){Node("Flame",s.root,top+up*2.27f);Lamp(s.root,top+up*3,"FF833F",520,16);}
        else {
            Dish(s,top-up*4,2.62f,-113,17);Dish(s,top-up*9,1.86f,24,13);
            for(int j=-1;j<=1;j++)s.Wire(top-up*4,o+V(j*12,2,Abs(j)*6-8),1);
        }
    }
    static void Crane(int n,Vector3 o,float yaw){
        var s=new Section("Gantry "+n,station,o,yaw);
        s.Pipe("Steel",V(0,-6,0),V(0,11,0),1.66f,20);
        s.Pipe("Paint",V(0,3,0),V(0,8,0),1.72f,20);
        s.Box("PaintLine",V(0,12,0),V(5.34f,2.6f,8.2f));
        s.Box("Steel",V(0,13.6f,-2.4f),V(4.6f,1.02f,3.6f));
        s.Box("Glass",V(2.24f,14,2.4f),V(2,2.5f,2.98f));
        s.Box("PaintLine",V(2.24f,15.31f,2.4f),V(2.32f,.21f,3.12f));
        Vector3 tip=V(0,23,27);
        foreach(int d in signs){
            s.Beam("Rust",V(d*1.73f,13,-2.7f),V(d*1.14f,21,-1.34f),.44f);
            s.Beam("PaintLine",V(d*1.73f,13,2.7f),V(d*1.14f,21,-1.34f),.44f);
            s.Wire(V(d*1.14f,21,-1.34f),tip+right*d,.39f,.077f);
            s.Wire(V(d*1.14f,21,-1.34f),V(d,19,14),.19f,.066f);
            for(int j=0;j<13;j++){
                var a=Vector3.Lerp(V(d,13,2),tip+right*d,j/13f);
                var b=Vector3.Lerp(V(d,13,2),tip+right*d,(j+1)/13f);
                s.Beam("PaintLine",a,b,.19f);
                s.Beam("PaintLine",a+up*1.8f,b+up*1.8f,.2f);
                s.Beam("PaintLine",a+up*(j%2==0?0:1.8f),b+up*(j%2==0?1.8f:0),.117f);
                s.Beam("Rust",a,a-right*d*2,.113f);
            }
            s.Beam("Rubber",tip+right*d*.6f,tip+V(.16f*d,-9,0),.048f);
        }
        s.Box("Signal",tip-up*9,V(.68f,.95f,.56f));
        s.Pipe("Carbon",tip-up*9,tip-up*9.84f,.093f);
        s.Box("Eye",tip+up*1.92f,V(.32f,.32f,.32f));
        s.Finish();
    }
    static void Skyline(){
        Crane(1,V(-27,0,17),66);Crane(2,V(29,0,47),-42);Crane(3,V(-42,0,91),92);
        var s=new Section("Satellite platforms",station);
        Derrick(s,V(-22.8f,-5,48),36,2.86f);
        Derrick(s,V(25,-5,20),32,2.37f,true);
        Derrick(s,V(22,-5,61),32,2.76f);
        Derrick(s,V(-47,-5,-7),29,2.6f,true);
        foreach(int d in signs){
            for(int k=0;k<4;k++){
                float x=d*(47+28*Sin(k*2+1.3f)+21),z=113-k*49;
                var p=V(x,0,z);
                s.Box("Steel",p,V(26,2.45f,21));
                s.Box("Paint",p+up*4,V(14,6,13));
                s.Box("Carbon",p+up*7,V(16,.43f,15));
                for(int i=0;i<4;i++){
                    var q=p+V(-9+6*i,0,-8);
                    s.Pipe("Steel",q-up*6,q+up*4,1);
                    s.Box("Warm",q+up*3,V(.85f,.22f,1.9f));
                    for(int j=0;j<3;j++)s.Box("Amber",p+V(d*7.06f,2+j*1.76f,i*3-4),V(.15f,.38f,1.7f));
                }
                if(k%2==0)Derrick(s,p+up*6,29,2.26f,true);
                else{
                    for(int j=0;j<3;j++){
                        var q=p+V(-5+4*j,0,1);
                        s.Pipe("Hull",q+up*5,q+up*(14+j),1.4f);
                        s.Pipe("Paint",q+up*12,q+up*13,1.427f);
                    }
                }
            }
        }
        s.Finish();
        for(int j=0;j<13;j++){
            float angle=j*2*PI/13;
            var p=V(156*Cos(angle),-6,42+169*Sin(angle));
            var b=new Section("Turbine "+j,station,p,-26);
            b.Pipe("Ivory",V(0,0,0),V(0,37,0),1,12,true,.44f);
            b.Box("Hull",V(0,37,0),V(1.31f,1.35f,3.65f));
            b.Box("Eye",V(0,37.83f,1.21f),V(.31f,.28f,.29f));
            var r=new Section("Blades",b.root,V(0,37,-1.9f));
            for(int k=0;k<3;k++){
                float a=2*PI*k/3;
                var q=V(Sin(a),Cos(a),0);
                r.Pipe("Ivory",Vector3.zero,q*16,.68f,6,true,.12f);
                r.Pipe("Paint",q*16,q*17,.13f,6);
            }
            r.Finish("Turbine rotor");r.root.localEulerAngles=ahead*j*13;
            b.Finish("Turbine body");
        }
    }
}
