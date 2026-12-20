using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections;
using System.IO;

public partial class Operation : MonoBehaviour
{
    public Material flare,trail,smoke,stencils;
    readonly System.Collections.Generic.Dictionary<Font,Material> lettering=new();
    void PrepareLabels(Transform level){
        foreach(var label in level.GetComponentsInChildren<TextMesh>()){
            if(!lettering.TryGetValue(label.font,out var mat)){
                mat=new Material(stencils);lettering[label.font]=mat;
            }
            label.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
    }
    Camera view,mirror;
    bool wasElevated;
    RenderTexture reflection;
    void InitReflection()
    {
        mirror=new GameObject("Deck reflection").AddComponent<Camera>();
        mirror.CopyFrom(view);mirror.depth=view.depth-5;
        mirror.nearClipPlane=.08f;mirror.farClipPlane=220;mirror.cullingMask=~((1<<8)|(1<<9)|(1<<10));
        var data=mirror.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;
        data.requiresColorOption=CameraOverrideOption.Off;
        mirror.enabled=false;
    }
    void LateUpdate(){
        if(!mirror)return;
        if(simulate){mirror.enabled=false;return;}
        PaintHud();
        var pos=mode==Mode.Live?Location:Eye;
        float y=chapter==2?pos.y-2:pos.z-67.5f;
        bool elevated=chapter!=1&&y>0;
        float fade=chapter==1?1:Mathf.SmoothStep(0,1,Mathf.Abs(y)*(chapter==2?.86f:.41f));
        Shader.SetGlobalFloat("_MirrorPlane",elevated?(chapter==2?4:1.75f):0);
        Shader.SetGlobalFloat("_DeckMirror",quality==2?0:fade);
        bool reflect=quality!=2&&Time.timeScale>0&&fade>.001f;
        bool drawMirror=reflect&&(quality==0||Time.frameCount%2==0||elevated!=wasElevated);
        mirror.enabled=drawMirror&&!sampleTarget;
        wasElevated=elevated;
        foreach(var pair in lettering)pair.Value.mainTexture=pair.Key.material.mainTexture;
        var t=view.transform;
        mirror.transform.position=Vector3.Reflect(t.position,Vector3.up)+Vector3.up*(elevated?(chapter==2?8:3.5f):0);
        mirror.transform.rotation=Quaternion.LookRotation(Vector3.Reflect(t.forward,Vector3.up),-Vector3.Reflect(t.up,Vector3.up));
        mirror.fieldOfView=view.fieldOfView;mirror.aspect=view.aspect;
        if(sampleTarget){
            // Presenting to a hidden window may skip drawing. Force both passes
            // to offscreen GPU targets for the benchmark only.
            if(drawMirror)mirror.Render();
            view.Render();
        }
    }
    void OnDestroy(){
        FreeWeather();
        if(mirror)Destroy(mirror.gameObject);
        foreach(var pair in lettering)Destroy(pair.Value);
        if(reflection){if(mirror)mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
    }

}

