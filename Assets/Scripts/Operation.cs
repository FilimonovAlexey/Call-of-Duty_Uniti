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
    RenderTexture reflection;
    void InitReflection()
    {
        mirror=new GameObject("Deck reflection").AddComponent<Camera>();
        mirror.CopyFrom(view);mirror.depth=view.depth-5;
        mirror.nearClipPlane=.08f;mirror.farClipPlane=220;mirror.cullingMask=~((1<<8)|(1<<9)|(1<<10));
        var data=mirror.GetUniversalAdditionalCameraData();data.renderPostProcessing=false;data.renderShadows=false;
        data.requiresColorOption=CameraOverrideOption.Off;
        reflection=new RenderTexture(960,540,24,RenderTextureFormat.DefaultHDR);
        mirror.targetTexture=reflection;Shader.SetGlobalTexture("_Mirror",reflection);
    }
    void LateUpdate(){
        if(!mirror)return;
        PaintHud();
        foreach(var pair in lettering)pair.Value.mainTexture=pair.Key.material.mainTexture;
        var t=view.transform;
        mirror.transform.position=Vector3.Reflect(t.position,Vector3.up)+Vector3.up*(t.position.z>69?3.5f:0);
        mirror.transform.rotation=Quaternion.LookRotation(Vector3.Reflect(t.forward,Vector3.up),-Vector3.Reflect(t.up,Vector3.up));
        mirror.fieldOfView=view.fieldOfView;mirror.aspect=view.aspect;
    }
    void OnDestroy(){
        foreach(var pair in lettering)Destroy(pair.Value);
        if(reflection){if(mirror)mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
    }

}

