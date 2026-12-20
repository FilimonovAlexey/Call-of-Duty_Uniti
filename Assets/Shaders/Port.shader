Shader "Breakwater/Laminated" {
Properties { _Grain("Salt",2D)="gray"{} }
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 sampler2D _Grain;
 struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
 V vert(float4 pos:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o; o.w=TransformObjectToWorld(pos.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target {
    float f=pow(1-saturate(abs(dot(i.n,normalize(_WorldSpaceCameraPos-i.w)))),3);
    float salt=tex2D(_Grain,i.uv*.47).g;
    float tape=step(abs(i.w.y-1.19),.032)+step(abs(i.w.y-1.27),.009);
    float stripe=step(frac((i.uv.x-i.uv.y)*1.8),.32);
    return half4(lerp(float3(.11,.36,.43)+salt*.36+f*.49,float3(.8,.98,1),tape),.14+salt*.38+.45*f+tape*(.42+.2*stripe));
 }
 ENDHLSL
 }
}
}
