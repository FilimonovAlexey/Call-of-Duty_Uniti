using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Operation
{
    // Draw the HUD in logical coordinates. Pooled controls keep the Canvas hierarchy stable.
    Canvas canvas;
    sealed class Layer
    {
        public RectTransform parent;
        public RawImage image;
        public Text text;
        public Shadow shadow;
    }
    readonly List<Layer> layers=new();
    int index,previous;
    Transform Child(string name,Transform p){
        var obj=new GameObject(name,typeof(RectTransform)){layer=8};
        obj.transform.SetParent(p,false);return obj.transform;
    }
    Layer Region(bool lettering,float x,float y,float w,float h,float angle=0){
        if(index==layers.Count){
            var rect=(RectTransform)Child("Item "+index,canvas.transform);
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);
            layers.Add(new Layer{parent=rect});
        }
        var item=layers[index++];
        var root=item.parent;
        if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
        root.anchoredPosition=new Vector2((x+w/2)*uiScale,-(y+h/2)*uiScale);
        root.sizeDelta=new Vector2(w,h)*uiScale;
        root.localRotation=angle==0?Quaternion.identity:Quaternion.Euler(0,0,-angle);
        if(lettering&&!item.text){
            item.text=Child("Legend",root).gameObject.AddComponent<Text>();
            item.shadow=item.text.gameObject.AddComponent<Shadow>();
            item.shadow.effectColor=new Color(0,0,0,.72f);
            item.shadow.effectDistance=new Vector2(1,-1);
            item.text.raycastTarget=false;item.text.maskable=false;
            item.text.horizontalOverflow=HorizontalWrapMode.Overflow;
            item.text.verticalOverflow=VerticalWrapMode.Overflow;
            item.text.supportRichText=false;
            Stretch(item.text.rectTransform);
        }
        if(!lettering&&!item.image){
            item.image=Child("Shape",root).gameObject.AddComponent<RawImage>();
            item.image.raycastTarget=false;item.image.maskable=false;Stretch(item.image.rectTransform);
        }
        if(item.text&&item.text.enabled!=lettering)item.text.enabled=lettering;
        if(item.image&&item.image.enabled==lettering)item.image.enabled=!lettering;
        return item;
    }
    void Stretch(RectTransform r){
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
    }
    void RectFill(float x,float y,float w,float h,Color color,Texture texture=null){
        if(w<=0||h<=0)return;
        var i=Region(false,x,y,w,h).image;i.color=color;i.texture=texture?texture:Texture2D.whiteTexture;
    }
    void Stroke(float x,float y,float length,float thickness,float deg,Color c){
        var i=Region(false,x-length/2,y-thickness/2,length,thickness,deg).image;
        i.color=c;i.texture=Texture2D.whiteTexture;
    }
    void Label(string text,float x,float y,int size,Color c,Font face=null,int alignment=0,bool shadow=true){
        if(string.IsNullOrEmpty(text))return;
        var item=Region(true,x-alignment*600,y-size,1200,size*2);
        var t=item.text;
        t.font=face?face:body;t.fontSize=Max(9,RoundToInt(size*uiScale));
        t.alignment=alignment==0?TextAnchor.MiddleLeft:alignment==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
        t.color=c;t.text=text;item.shadow.enabled=shadow;
    }
    void PaintHud(){
        if(!view||!fade)return;
        if(!canvas){
            canvas=Child("Tactical display",null).gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=view;canvas.planeDistance=.021f;
            canvas.sortingOrder=300;canvas.pixelPerfect=false;
        }
        index=0;
        uiScale=Min(Screen.width/1440f,Screen.height/900f);W=Screen.width/uiScale;H=Screen.height/uiScale;X=W/2;Y=H/2;
        pointer=mouse!=null?mouse.position.ReadValue()/uiScale:Vector2.zero;pointer.y=H-pointer.y;
        tapped=!automatic&&mouse!=null&&mouse.leftButton.wasPressedThisFrame;
        if(mode==Mode.Film)FilmHud();
        else if(mode==Mode.Brief)Cover();
        else if(mode==Mode.Live)Hud();
        else if(mode==Mode.Map)Chart();
        else Panel();
        if(stats)Label($"{displayFPS:F0} FPS   /   {presets[quality]}",W-16,14,14,blue,mono,2);
        for(int j=index;j<previous;j++)layers[j].parent.gameObject.SetActive(false);
        previous=index;
    }
}
