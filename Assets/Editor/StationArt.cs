using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] public static partial class StationBuilder
{
    const string Gen="Assets/Station/";
    const string ScenePath="Assets/Scenes/Breakwater.unity";
    static Dictionary<string,Material> mats=new();
    static Dictionary<string,(Mesh mesh,Material[] surfaces)> models=new();
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static readonly Vector3 up=Vector3.up, right=Vector3.right, ahead=Vector3.forward;
    static readonly int[] signs={-1,1};
    static Color C(string html) { ColorUtility.TryParseHtmlString("#"+html,out var v); return v; }
    static T Save<T>(T src,string path) where T:UnityEngine.Object
    {
        var dst=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!dst) {AssetDatabase.CreateAsset(src,path); return src;}
        EditorUtility.CopySerialized(src,dst);
        UnityEngine.Object.DestroyImmediate(src); EditorUtility.SetDirty(dst);return dst;
    }
    static Texture2D Map(string id,string kind="diff")=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/"+id+"_"+kind+".jpg");
    static Material Store(Material m,string name)
    {
        m.name=name;
        return mats[name]=Save(m,Gen+name+".mat");
    }
    static Material Surface(string name,string tint,float metal=.1f,float gloss=.48f,string tex=null,float scale=1,float bump=1,float emission=0)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",C(tint));
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Smoothness",gloss);
        if(tex!=null)
        {
            m.SetTexture("_BaseMap",Map(tex));
            m.SetTextureScale("_BaseMap",Vector2.one*scale);
            m.SetTexture("_BumpMap",Map(tex,"nor_gl"));m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale",bump);
            m.SetTexture("_OcclusionMap",Map(tex,"arm"));m.EnableKeyword("_OCCLUSIONMAP");
            m.SetFloat("_OcclusionStrength",.62f);
            LitMaps(m,tex,gloss);
        }
        if(emission>0) {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",C(tint).linear*emission);
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
        return Store(m,name);
    }
    static void Art()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Station"))AssetDatabase.CreateFolder("Assets","Station");
        mats.Clear();models.Clear();
        BakeMarineMaps();
        Enamel("Gunmetal","474E55",.86f,.48f);
        Enamel("Cerakote","987752",.92f,.29f);
        Surface("Cordura","635D55",.07f,.23f,"leather_white",1.1f,.4f,.11f);
        Surface("Fatigue","ABB4A2",.01f,.16f,"denim_fabric_05",1.78f,.85f,.047f);
        Surface("Carrier","82715F",.03f,.39f,"leather_white",1.7f,.55f,.103f);
        Surface("Stripe","FF6319",.13f,.4f,null,1,1,.58f);
        Surface("Rubber","303641",.06f,.27f,"leather_white",2,.22f);
        Surface("Alloy","C1CBCC",.53f,.65f,"metal_plate_02",.45f,.18f);
        Surface("Graphite","737C88",.38f,.49f,"metal_plate_02",.8f,.18f);
        Enamel("Bronze","D5B897",1,.43f);
        Surface("Sand","DED0B2",.26f,.48f);
        Surface("Nickel","9EA7A8",.7f,.62f);
        Surface("Signal","FF581D",.29f,.52f);
        Surface("Cloth","878F83",.01f,.15f,"denim_fabric_05",1.3f,.72f);
        Surface("Glove","868A89",.02f,.31f,"leather_white",2.35f,1.08f,.046f);
        Surface("Glass","1B3D4D",.69f,.91f);
        Surface("Eye","FF290C",0,.65f,null,1,1,9);
        Surface("LED","65FFF4",.1f,.6f,null,1,1,5);
        Surface("Ivory","CAD1CD",.33f,.51f);
        Surface("Gold","F2AD4B",.54f,.57f);
        Surface("Piers","D0D8DE",.05f,.29f,"concrete_wall_008",.22f);
        Surface("Tarmac","9BA8BA",.03f,.48f,"concrete_floor_worn_02",.126f,.88f);
        Surface("Floor","FFFFFF",.07f,.56f,"hangar_concrete_floor",.18f);
        Surface("Carbon","8B9EAA",.3f,.47f,"metal_plate_02",.49f);
        Enamel("Hull","B6C9CF",.32f,.39f);
        Surface("Sheet","E0F2FF",.45f,.41f,"corrugated_iron_02",.32f);
        Surface("RedSheet","FFFFFF",.23f,.36f,"box_profile_metal_sheet",.27f);
        Surface("Steel","B5C3D4",.35f,.54f,"metal_plate_02",.21f,.36f);
        Surface("Rust","F89A60",.25f,.37f,"rusty_metal_04",.24f);
        Enamel("Paint","FF6329",.43f,.42f);
        Surface("Blue","D6ECFF",.1f,.41f,"blue_metal_plate",.39f,.77f);
        Surface("Weathering","F8DBBE",.09f,.4f,"rusty_painted_metal",.37f,.75f);
        Surface("PaintLine","F5B63D",.04f,.46f);
        Surface("Warm","FF9949",.04f,.64f,null,1,1,6);
        Surface("White","C0E6FF",.01f,.5f,null,1,1,6);
        Surface("Beacon","FF4615",.1f,.5f,null,1,1,6);
        Surface("Amber","FFBE54",.1f,.31f,null,1,1,1.4f);
        Surface("Tint","21405A",.42f,.72f,null,1,1,.3f);
        Enamel("Petrol","0B767D",.51f,.46f);
        Surface("Night","243544",.35f,.37f,"metal_plate_02",.31f,.27f);
        foreach(string file in Directory.GetFiles("Tools/Meshes","*.meshdata").OrderBy(x=>x))
        {
            string id=Path.GetFileNameWithoutExtension(file);
            if(Map(id))Surface(id,"FFFFFF",.13f,.42f,id);
            using var r=new BinaryReader(File.OpenRead(file));
            int count=r.ReadInt32(),sub=r.ReadInt32();
            Vector3[] v=new Vector3[count],norm=new Vector3[count]; Vector2[] u=new Vector2[count];
            for(int j=0;j<count;j++){
                v[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                norm[j]=V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                u[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            Mesh mesh=new Mesh{name=id,indexFormat=count>=65535?IndexFormat.UInt32:IndexFormat.UInt16,vertices=v,normals=norm,uv=u,subMeshCount=sub};
            var surfaces=new Material[sub];
            for(int k=0;k<sub;k++){
                surfaces[k]=mats[r.ReadString()];
                int[] idx=new int[r.ReadInt32()];for(int j=0;j<idx.Length;j++)idx[j]=r.ReadInt32();
                mesh.SetTriangles(idx,k,false);
            }
            mesh.RecalculateBounds();mesh.RecalculateTangents();
            models[id]=(Save(mesh,Gen+id+".asset"),surfaces);
        }
        Store(new Material(Shader.Find("Breakwater/Stencil lettering")),"Stencils");
        var pane=new Material(Shader.Find("Breakwater/Laminated"));
        pane.SetTexture("_Grain",Map("concrete_wall_008"));Store(pane,"Laminated");
        Surface("Resin","DCA270",.05f,.25f,"rusty_metal_04",.42f,.31f);
        var sky=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/SeaSky.hdr");
        var skymat=new Material(Shader.Find("Breakwater/Horizon"));skymat.SetTexture("_Sky",sky);Store(skymat,"Horizon");
        var sea=new Material(Shader.Find("Breakwater/Whitecaps"));sea.SetTexture("_Sky",sky);
        sea.SetTexture("_Ripples",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/SeaSlopes.png"));Store(sea,"Sea");
        var film=new Material(Shader.Find("Breakwater/Rain film"));
        film.SetTexture("_Grain",Map("concrete_floor_worn_02"));
        film.SetTexture("_Pits",Map("hangar_concrete_floor","nor_gl"));Store(film,"Film");
        foreach(var pair in new[]{("Flare",1),("Smoke",2),("Line",3)})
        {
            var fx=new Material(Shader.Find("Breakwater/Signal"));
            fx.SetTexture("_Grain",Map("concrete_wall_008"));
            fx.SetFloat("_Type",pair.Item2);
            Store(fx,pair.Item1);
        }
    }
    static Transform Node(string name,Transform parent,Vector3 p=default,int layer=0)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;t.gameObject.layer=layer;return t;
    }
    static void Render(Transform obj,Mesh mesh,Material[] palette)
    {
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.gameObject.AddComponent<MeshRenderer>().sharedMaterials=palette;
    }
    static Transform Place(Transform parent,string name,Vector3 p,float yaw=0,float scale=1,bool collider=false)
    {
        var o=Node(name,parent,p);o.localEulerAngles=up*yaw;o.localScale=Vector3.one*scale;
        var (mesh,surfaces)=models[name];Render(o,mesh,surfaces);
        if(collider) {
            var c=o.gameObject.AddComponent<BoxCollider>();c.center=mesh.bounds.center;c.size=mesh.bounds.size;
        }
        return o;
    }
    // Batch architectural geometry per section. UVs follow dimensions in metres.
    sealed class Section
    {
        public Transform root;
        readonly List<Vector3> verts=new(),norms=new();
        readonly List<Vector2> uv=new();
        readonly Dictionary<string,List<int>> tris=new();
        public Section(string name, Transform parent, Vector3 p=default,float rot=0,int layer=0){
            root=Node(name,parent,p,layer);root.localEulerAngles=up*rot;
        }
        public void Face(string m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float w=0,float h=0){
            var normal=Vector3.Cross(b-a,d-a).normalized;
            int j=verts.Count;
            if(!tris.TryGetValue(m,out var ix))tris[m]=ix=new List<int>();
            ix.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
            verts.AddRange(new[]{a,b,c,d});
            norms.AddRange(new[]{normal,normal,normal,normal});
            if(m=="Cliff"||m=="Tidal rock"){
                Vector2 Project(Vector3 v)=>Abs(normal.y)>.68f?new Vector2(v.x,v.z):
                    new Vector2(Abs(normal.x)>Abs(normal.z)?v.z:v.x,v.y);
                uv.Add(Project(a));uv.Add(Project(b));uv.Add(Project(c));uv.Add(Project(d));return;
            }
            if(w==0)w=(b-a).magnitude;if(h==0)h=(d-a).magnitude;
            uv.AddRange(new[]{Vector2.zero,new Vector2(w,0),new Vector2(w,h),new Vector2(0,h)});
        }
        public void Hit(Vector3 p,Vector3 s,Quaternion q=default){
            var t=root;
            if(q!=default){t=Node("Collision",root,p);t.localRotation=q;p=Vector3.zero;}
            var c=t.gameObject.AddComponent<BoxCollider>();c.size=s;c.center=p;
        }
        public void Box(string m,Vector3 p,Vector3 size,bool solid=false,Quaternion rot=default){
            if(solid) Hit(p,size,rot);
            if(rot==default)rot=Quaternion.identity;
            var x=rot*right*size.x*.5f;var y=rot*up*size.y*.5f;var z=rot*ahead*size.z*.5f;
            foreach(int s in signs){
                Vector3 f=p+s*z;
                Face(m,f-s*x-y,f+s*x-y,f+s*x+y,f-s*x+y);
                f=p+s*x;
                Face(m,f+s*z-y,f-s*z-y,f-s*z+y,f+s*z+y);
                f=p+s*y;
                Face(m,f-x+s*z,f+x+s*z,f+x-s*z,f-x-s*z);
            }
        }
        public void Beam(string m,Vector3 a,Vector3 b,float w,float h=0){
            Box(m,(a+b)*.5f,V(w,h>0?h:w,(a-b).magnitude),false,Quaternion.LookRotation(b-a,Abs((b-a).normalized.y)>.98f?ahead:up));
        }
        public void Pipe(string m,Vector3 a,Vector3 b,float r,int count=12,bool caps=true,float end=-1){
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,Abs(axis.y)>.91f?ahead:up).normalized;
            var y=Vector3.Cross(axis,x);
            if(end<0)end=r;
            Vector3 prev=x;
            for(int i=1;i<=count;i++){
                float angle=2*PI*i/count;var next=Cos(angle)*x+Sin(angle)*y;
                Face(m,a+r*prev,a+r*next,b+end*next,b+end*prev);
                if(caps){
                    Face(m,b,b+prev*end,b+next*end,b+next*end);
                    Face(m,a,a+next*r,a+prev*r,a+prev*r);
                }
                prev=next;
            }
        }
        public void Wire(Vector3 a,Vector3 b,float drop,float thick=.03f,string m="Rubber"){
            var p=a;
            for(int i=1;i<=16;i++){
                float t=i/16f;var q=Vector3.Lerp(a,b,t)-4*t*(1-t)*drop*up;
                Pipe(m,p,q,thick,6,false);p=q;
            }
        }
        public void Text(string label,Vector3 p,float size,float yaw=0,string tint="EAE4D4",bool mono=false){
            var o=Node("Marking "+label,root,p);
            o.localRotation=Quaternion.Euler(0,yaw,0);
            var t=o.gameObject.AddComponent<TextMesh>();
            t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/"+(mono?"Mono":"Heading")+".ttf");
            t.fontSize=86;t.characterSize=size*.132f;t.anchor=TextAnchor.MiddleCenter;
            t.alignment=TextAlignment.Center;t.color=C(tint);t.text=label;
            var mr=t.GetComponent<MeshRenderer>();mr.sharedMaterial=t.font.material;mr.shadowCastingMode=ShadowCastingMode.Off;
        }
        public void Finish(string meshName=null){
            if(verts.Count==0)return;
            string name=meshName??root.name;
            var mesh=new Mesh{name=name,indexFormat=verts.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetNormals(norms);mesh.subMeshCount=tris.Count;
            int i=0;foreach(var idx in tris.Values)mesh.SetTriangles(idx,i++,false);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            mesh=Save(mesh,Gen+name+".asset");
            Render(root,mesh,tris.Keys.Select(k=>mats[k]).ToArray());
        }
    }
}



