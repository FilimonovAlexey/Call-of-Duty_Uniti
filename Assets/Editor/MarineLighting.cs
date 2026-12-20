using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class StationBuilder
{
    // The maps share world space. Never include another chapter, the view model or
    // the planar film in a room capture. Cubemaps are part of the offline build.
    static void CaptureRooms(Operation game){
        var worlds=new[]{station,game.cape,game.ship};
        var sun=RenderSettings.sun;
        Color oldFog=RenderSettings.fogColor,oldSky=RenderSettings.ambientSkyColor;
        var rotation=sun.transform.rotation;
        try{
            for(int i=0;i<worlds.Length;i++){
                for(int n=0;n<worlds.Length;n++)worlds[n].gameObject.SetActive(n==i);
                foreach(var mesh in worlds[i].GetComponentsInChildren<MeshRenderer>())
                    GameObjectUtility.SetStaticEditorFlags(mesh.gameObject,StaticEditorFlags.ReflectionProbeStatic);
                Shader.SetGlobalFloat("_Night",i==1?1:0);
                Shader.SetGlobalFloat("_Dawn",i==2?1:0);
                Shader.SetGlobalFloat("_Waters",i);
                sun.intensity=i==1?.84f:3.1f;
                sun.transform.rotation=i==2?Quaternion.Euler(12,-124,0):rotation;
                RenderSettings.ambientSkyColor=i==1?C("557AA8"):oldSky;
                RenderSettings.fogColor=i==1?C("142D44"):oldFog;
                Shader.SetGlobalVector("_SolarDir",-sun.transform.forward);
                Shader.SetGlobalColor("_HazeTint",RenderSettings.fogColor.linear);
                Physics.SyncTransforms();
                void Room(string id,Vector3 p,Vector3 size,string bounce,float power){
                    // Broad, low-energy secondary light for the bounce from the deck.
                    var l=Lamp(worlds[i],p-up*.88f,bounce,power,Mathf.Min(10f,size.x*.85f));
                    l.name="Bounce "+id;
                    var r=Node("Reflection "+id,worlds[i],p).gameObject.AddComponent<ReflectionProbe>();
                    r.mode=ReflectionProbeMode.Custom;r.resolution=128;r.hdr=true;
                    r.cullingMask=(1<<0)|(1<<9);r.renderDynamicObjects=true;
                    r.size=size;r.boxProjection=true;r.blendDistance=1.1f;
                    r.intensity=i==1?.69f:.82f;r.farClipPlane=74;
                    string path=Gen+"Room "+id+".exr";
                    if(!Lightmapping.BakeReflectionProbe(r,path))throw new System.Exception("Failed to capture "+id);
                    r.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                    if(!r.customBakedTexture)throw new System.Exception("Missing cubemap "+id);
                }
                if(i==0){
                    Room("Intake",V(0,2,-25),V(9,5,21),"CEDFE8",3.4f);
                    Room("Pumps",V(9.8f,2,-26),V(12,5,20),"FFA675",4.1f);
                    Room("Control",V(0,2,59),V(20,5,11),"91B8E6",4.3f);
                }else if(i==1){
                    Room("Skarv",V(-11.64f,1.56f,-9),V(9,3.6f,22),"56CDF6",3.2f);
                    Room("Port",V(-11.64f,1.56f,8),V(9,3.6f,19),"70B5ED",3.2f);
                }else{
                    Room("Diesel",V(0,1.73f,-2),V(10,4,25),"60B4D6",4.1f);
                    Room("Turbine",V(0,1.73f,21),V(10,4,25),"E48B58",4.1f);
                    Room("Bridge",V(0,6.1f,56),V(26,5,17),"88D4FF",5.8f);
                }
            }
        }finally{
            for(int n=0;n<worlds.Length;n++)worlds[n].gameObject.SetActive(n==0);
            sun.intensity=3.1f;sun.transform.rotation=rotation;
            RenderSettings.fogColor=oldFog;RenderSettings.ambientSkyColor=oldSky;
            Shader.SetGlobalFloat("_Night",0);Shader.SetGlobalFloat("_Dawn",0);Shader.SetGlobalFloat("_Waters",0);
            foreach(var m in mats.Values){
                if(!m.HasProperty("_EmissionColor")||m.GetColor("_EmissionColor").maxColorComponent<=.001f)continue;
                m.EnableKeyword("_EMISSION");EditorUtility.SetDirty(m);
            }
        }
    }
}
