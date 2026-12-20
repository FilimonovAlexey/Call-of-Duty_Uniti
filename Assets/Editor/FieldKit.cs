using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    static void FieldKit(Transform templates){
        var visor=new Section("Optical bridge",templates,default,0,12);
        visor.Box("Rubber",V(0,.191f,.146f),V(.146f,.046f,.05f));
        foreach(int d in signs){
            var a=V(.043f*d,.171f,.136f);
            visor.Pipe("Gunmetal",a,a+ahead*.135f,.035f,12);
            visor.Pipe("Graphite",a+ahead*.091f,a+ahead*.124f,.041f,12);
            visor.Pipe("Glass",a+ahead*.135f,a+ahead*.14f,.029f,12);
            visor.Pipe("LED",a+ahead*.141f,a+ahead*.142f,.012f,8);
            visor.Box("Nickel",a+up*.044f,V(.018f,.019f,.079f));
        }
        visor.Finish();
        var pack=new Section("Bedroll",templates,default,0,12);
        pack.Box("Cordura",V(0,.11f,-.173f),V(.291f,.29f,.154f));
        pack.Pipe("Fatigue",V(-.215f,.296f,-.212f),V(.215f,.296f,-.212f),.091f);
        foreach(int d in signs){
            var p=V(.133f*d,.296f,-.212f);
            pack.Pipe("Rubber",p,p+.032f*right*d,.096f);
            pack.Box("Gunmetal",V(.102f*d,.143f,-.254f),V(.038f,.246f,.015f));
            pack.Box("Nickel",V(.102f*d,.15f,-.265f),V(.047f,.036f,.011f));
        }
        pack.Finish();
        var radio=new Section("Field radio",templates,default,0,12);
        radio.Box("Gunmetal",V(-.143f,.218f,.154f),V(.112f,.145f,.079f));
        radio.Pipe("Rubber",V(-.158f,.26f,.156f),V(-.192f,.495f,.156f),.009f,8);
        radio.Box("Stripe",V(-.144f,.247f,.196f),V(.086f,.021f,.011f));
        for(int j=0;j<5;j++)radio.Box("Graphite",V(-.144f,.17f+.011f*j,.196f),V(.074f,.007f,.011f));
        radio.Finish();
    }
}
