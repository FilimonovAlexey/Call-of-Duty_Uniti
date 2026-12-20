using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class StationBuilder
{
    // URP/Lit reads metal from R, occlusion from G and smoothness from A.
    // Bake the channel conversion once, not once per material or per frame.
    static string PackedPath(string id)=>"Assets/Art/"+id+"_mask.png";
    static void BakeMarineMaps(){
        foreach(string id in new[]{"rock_face_03","rock_07","coast_rocks_02","boulder_01",
            "blue_metal_plate","rusty_painted_metal","metal_plate_02","rusty_metal_04","denim_fabric_05",
            "leather_white","concrete_floor_worn_02","concrete_wall_008","hangar_concrete_floor",
            "tool_cart","lifebuoy","barrel_03","box_profile_metal_sheet","corrugated_iron_02"}){
            string src="Assets/Art/"+id+"_arm.jpg",dest=PackedPath(id);
            if(File.Exists(dest)&&File.GetLastWriteTimeUtc(dest)>=File.GetLastWriteTimeUtc(src))continue;
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            if(!t.LoadImage(File.ReadAllBytes(src)))throw new IOException(src);
            var pixels=t.GetPixels32();
            bool fabric=id=="denim_fabric_05"||id=="leather_white";
            for(int i=0;i<pixels.Length;i++){
                var c=pixels[i];
                byte metal=fabric?(byte)0:id=="metal_plate_02"?(byte)(c.b*.56f):c.b;
                pixels[i]=new Color32(metal,c.r,0,(byte)(42+(255-c.g)*.83f));
            }
            var mask=new Texture2D(t.width,t.height,TextureFormat.RGBA32,false,true);
            mask.SetPixels32(pixels);mask.Apply();
            File.WriteAllBytes(dest,mask.EncodeToPNG());
            Object.DestroyImmediate(t);Object.DestroyImmediate(mask);
        }
        // Neutral marine enamel keeps the surface wear of the blue plate under different paint.
        const string plate="Assets/Art/blue_metal_plate_diff.jpg", enamel="Assets/Art/Enamel.png";
        if(!File.Exists(enamel)||File.GetLastWriteTimeUtc(enamel)<File.GetLastWriteTimeUtc(plate)){
            var p=new Texture2D(2,2);
            p.LoadImage(File.ReadAllBytes(plate));
            var pixels=p.GetPixels32();
            for(int i=0;i<pixels.Length;i++){
                var c=pixels[i];
                byte v=(byte)Clamp(184+(c.g-62)*2,48,249);
                pixels[i]=new Color32(v,v,v,255);
            }
            p.SetPixels32(pixels);p.Apply();File.WriteAllBytes(enamel,p.EncodeToPNG());
            Object.DestroyImmediate(p);
        }
        const string ripples="Assets/Art/SeaSlopes.png";
        if(!File.Exists(ripples)){
            const int n=512;
            var t=new Texture2D(n,n,TextureFormat.RGB24,false,true);
            var px=new Color32[n*n];
            var rng=new System.Random(731);
            Vector2[] directions=new Vector2[38];
            for(int j=0;j<directions.Length;j++){
                int band=3+j;
                directions[j]=new Vector2(rng.Next(band,2*band),rng.Next(-band,band));
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                var slope=Vector2.zero;float crest=0;
                foreach(var k in directions){
                    float phase=(x*k.x+y*k.y)*(PI*2/n)+k.x*.87f;
                    float a=Sin(phase)*.23f;
                    slope+=k.normalized*a;crest+=Cos(phase)*.17f;
                }
                px[x+y*n]=new Color(.5f+slope.x*.24f,.5f+slope.y*.37f,.5f+crest*.25f);
            }
            t.SetPixels32(px);t.Apply();File.WriteAllBytes(ripples,t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }
    static void LitMaps(Material m,string id,float gloss){
        var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(PackedPath(id));
        if(!mask)return;
        m.SetTexture("_MetallicGlossMap",mask);
        m.SetTexture("_OcclusionMap",mask);
        m.SetFloat("_Smoothness",Clamp01(gloss*1.36f+.12f));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
    }
    static void Enamel(string name,string tint,float tile,float gloss){
        var m=Surface(name,tint,.04f,gloss,"blue_metal_plate",tile,.58f);
        m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Enamel.png"));
        EditorUtility.SetDirty(m);
    }
}
