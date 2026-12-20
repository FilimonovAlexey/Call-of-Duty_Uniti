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
float _Squall,_DeckMirror;
float2 ring(float2 p) {
 float2 cell=floor(p);
 float key=frac(dot(cell,float2(.443,.771))+sin(dot(cell,float2(.071,.04)))*71.41);
 float t=frac(_Time.y*1.71+key);
 float2 dir=frac(p)-.5;
 float len=length(dir);
 float wave=len-t*.45;
 return dir*cos(102*wave)*saturate(1-abs(wave)*10)*(1-t)*step(key,.12+.84*_Squall);
}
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
 float2 ripple=ring(i.w.xz*2.4);
 offset+=ripple*.081*water*saturate(1-distance(_WorldSpaceCameraPos,i.w)*.066);
 float3 refl=lerp(float3(.19,.26,.36)+.27*n.y,tex2D(_Mirror,screen+offset).rgb,_DeckMirror);
 refl+=length(ripple)*water*.52;
 float k=pow(1-saturate(normalize(_WorldSpaceCameraPos-i.w).y),4);
 return half4(min(6,refl)*float3(.61,.69,.76),(.06+.21*k+water*(.24+.29*k))*step(.05,_WorldSpaceCameraPos.y));
}
ENDHLSL
}
}
}

