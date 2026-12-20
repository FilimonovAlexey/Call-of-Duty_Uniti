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
        bool elevated=chapter==2&&view.transform.position.y>4||chapter==0&&view.transform.position.z>69;
        bool reflect=quality!=2&&Time.timeScale>0;
        mirror.enabled=reflect&&(quality==0||Time.frameCount%2==0||elevated!=wasElevated);
        wasElevated=elevated;
        foreach(var pair in lettering)pair.Value.mainTexture=pair.Key.material.mainTexture;
        var t=view.transform;
        mirror.transform.position=Vector3.Reflect(t.position,Vector3.up)+Vector3.up*(chapter==2&&t.position.y>4?8:chapter==0&&t.position.z>69?3.5f:0);
        mirror.transform.rotation=Quaternion.LookRotation(Vector3.Reflect(t.forward,Vector3.up),-Vector3.Reflect(t.up,Vector3.up));
        mirror.fieldOfView=view.fieldOfView;mirror.aspect=view.aspect;
    }
    void OnDestroy(){
        FreeWeather();
        if(mirror)Destroy(mirror.gameObject);
        foreach(var pair in lettering)Destroy(pair.Value);
        if(reflection){if(mirror)mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
    }

}

