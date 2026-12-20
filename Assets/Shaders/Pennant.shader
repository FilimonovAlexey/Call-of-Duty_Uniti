Shader "Breakwater/Signal pennant" {
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
  Cull Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fog
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  float _WindPhase,_Gust,_Night;
  struct V {float4 pos:SV_POSITION;float3 uv:TEXCOORD0;float light:TEXCOORD1;};
  V vert(float4 a:POSITION){
    V o;float u=saturate(-a.x/2.6),v=a.y*.85+.5;
    float phase=10*u-12*_WindPhase+TransformObjectToWorld(float3(0,0,0)).z;
    a.z+=u*(.21*sin(phase)+.075*sin(1.73*phase+3*v))*(1+.32*_Gust);
    a.y+=.12*u*cos(phase*.78)-.24*u*(1-.4*_Gust);
    o.pos=TransformObjectToHClip(a.xyz);
    o.uv=float3(u,v,ComputeFogFactor(o.pos.z));
    o.light=.71+.25*cos(phase)+.14*cos(3*v+1.73*phase);return o;
  }
  half4 frag(V i):SV_Target{
    float stripe=step(abs(i.uv.x-.34),.084)+step(abs(i.uv.y-.5),.086);
    half3 color=lerp(half3(.84,.078,.028),half3(.94,.84,.59),saturate(stripe));
    return half4(MixFog(color*i.light*(1-.8*_Night),i.uv.z),1);
  }
  ENDHLSL
 }
}
}
