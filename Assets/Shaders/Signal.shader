Shader "Breakwater/Signal" {
Properties { [HDR]_Tint("Color",Color)=(1,1,1,1) _Type("Shape",Float)=0 _Grain("Grain",2D)="white"{} }
SubShader { Tags {"Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent"}
Blend SrcAlpha One
ZWrite Off Cull Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _Tint;float _Type;
sampler2D _Grain;
struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
V vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float4 col:COLOR){V o;o.pos=TransformObjectToHClip(pos.xyz);o.uv=uv;o.c=col*_Tint;return o;}
half4 frag(V i):SV_Target {
 float2 d=2*i.uv-1; float a=1;
 if(_Type>.5) a=pow(saturate(1-dot(d,d)),4);
 if(_Type>1.5) a*=tex2D(_Grain,i.uv*.57).r*1.9;
 if(_Type>2.5) a=pow(saturate(1-abs(d.y)),2);
 return half4(i.c.rgb,i.c.a*a);
}
ENDHLSL
}
}
}
