using UnityEditor;
using UnityEngine;

// Import conventions for the source scans. Normal maps are OpenGL (+Y).
public sealed class SurfaceImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Art/")) return;
        var t=(TextureImporter)assetImporter;
        t.anisoLevel=8;
        if(assetPath.EndsWith("_nor_gl.jpg")) t.textureType=TextureImporterType.NormalMap;
        if(assetPath.EndsWith("_arm.jpg")||assetPath.EndsWith("_mask.png")||assetPath.EndsWith("SeaSlopes.png"))
            t.sRGBTexture=false;
        if(assetPath.EndsWith(".hdr")) { t.maxTextureSize=4096; t.wrapModeV=TextureWrapMode.Clamp; }
    }
}
