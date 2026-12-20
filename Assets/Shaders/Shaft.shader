Shader "Breakwater/Light shaft" {
SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
  Cull Back ZWrite Off Blend One One
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
  float _WindPhase;
  struct V {float4 pos:SV_POSITION;float3 local:TEXCOORD0;float3 eye:TEXCOORD1;};
  V vert(float4 vertex:POSITION){
     V o;
     o.pos=TransformObjectToHClip(vertex.xyz);o.local=vertex.xyz;
     o.eye=TransformWorldToObject(_WorldSpaceCameraPos)-vertex.xyz;return o;
  }
  half4 frag(V i):SV_Target {
     float3 dir=normalize(i.eye);
     float side=abs(dot(normalize(i.local.xy),dir.xy));
     float scene=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)),_ZBufferParams);
     float edge=smoothstep(0,1.8,scene-rcp(i.pos.w));
     float vapor=.87+.09*sin(2*i.local.z+_WindPhase)+.04*cos(8*i.local.y-2*_WindPhase);
     float density=pow(side,1.21)*exp(-.041*i.local.z)*.21*edge*vapor;
     return half4(half3(1,.71,.38)*density,1);
  }
  ENDHLSL
 }
}
}
