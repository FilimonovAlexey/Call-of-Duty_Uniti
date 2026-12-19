Shader "Breakwater/Rain film" {
Properties { _Grain("Damp patches",2D)="gray"{} _Pits("Surface",2D)="bump"{} }
SubShader { Tags {"Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
Blend SrcAlpha OneMinusSrcAlpha
ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Grain, _Pits, _Mirror;
struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;};
V vert(float4 p:POSITION){V o;o.w=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.w);return o;}
half4 frag(V i):SV_Target {
 float2 uv=i.w.xz*.126;
 float3 a=tex2D(_Grain,uv).rgb;
 float3 b=tex2D(_Grain,uv*1.86+.32).rgb;
 float3 n=UnpackNormal(tex2D(_Pits,uv*1.24));
 float water=1-smoothstep(.112,.19,.66*a.g+.34*b.g);
 float2 screen=GetNormalizedScreenSpaceUV(i.pos);
 screen.y=1-screen.y;
 float2 offset=(n.xy*.029+float2(a.b-b.b,a.r-b.r)*.013)*(1.1-.77*water);
 float3 refl=tex2D(_Mirror,screen+offset).rgb;
 float k=pow(1-saturate(normalize(_WorldSpaceCameraPos-i.w).y),4);
 return half4(min(6,refl)*float3(.61,.69,.76),(.06+.21*k+water*(.24+.29*k))*step(.05,_WorldSpaceCameraPos.y));
}
ENDHLSL
}
}
}

