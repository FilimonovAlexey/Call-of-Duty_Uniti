Shader "Breakwater/Stencil lettering" {
Properties { _MainTex("Atlas",2D)="white"{} }
SubShader { Tags {"Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout"}
ZWrite On ZTest LEqual Cull Back
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _MainTex;
struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 c:COLOR;float fog:TEXCOORD1;};
V vert(float4 pos:POSITION,float2 uv:TEXCOORD0,float4 col:COLOR){
 V o;o.pos=TransformObjectToHClip(pos.xyz);o.uv=uv;o.c=col.rgb;o.fog=ComputeFogFactor(o.pos.z);return o;
}
half4 frag(V i):SV_Target{
 clip(tex2D(_MainTex,i.uv).a-.47);
 return half4(MixFog(i.c*i.c*.59,i.fog),1);
}
ENDHLSL
}
}
}
