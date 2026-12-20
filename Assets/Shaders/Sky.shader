Shader "Breakwater/Horizon" {
Properties { _Sky("Sky",2D)="white"{} }
SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Sky;
float _Squall,_SkyFire,_Night,_Dawn,_WindPhase;
float4 _SolarDir,_HazeTint;
struct V {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
V vert(float4 p:POSITION) {V o;o.pos=TransformObjectToHClip(p.xyz);o.dir=p.xyz;return o;}
half4 frag(V i):SV_Target{
 float3 d=normalize(i.dir);
 float2 uv=float2(.653+atan2(d.x,d.z)*.159155,.5+asin(clamp(d.y,-1,1))*.31831);
 uv.x+=_WindPhase*.00047;
 float3 s=tex2Dlod(_Sky,float4(uv,0,0)).rgb;
 s=min(18,pow(max(s,0.0001),1.18)*float3(.62,.57,.57));
 s=lerp(float3(.31,.375,.42),s,smoothstep(-.04,.045,d.y));
 float mist=1-smoothstep(-.03,.15,d.y);
 float3 rain=s*float3(.33,.51,.71)+float3(.026,.047,.076);
 rain=lerp(rain,float3(.14,.208,.285),mist*.84);
 float3 sky=lerp(s,rain,_Squall);
 float moon=distance(d,_SolarDir.xyz);
 float3 night=sky*float3(.014,.037,.097)+float3(.001,.004,.011);
 night+=float3(.47,.7,1)*(exp(-moon*16)*.22+1.9*(1-smoothstep(.025,.027,moon)));
 float sun=distance(d,_SolarDir.xyz);
 sky=lerp(sky,sky*float3(1.16,.78,.69)+float3(1,.35,.1)*exp(-sun*5),_Dawn);
 sky+=float3(1,.66,.38)*(6*(1-smoothstep(.014,.017,sun))+.63*exp(-sun*14))*(1-.92*_Squall);
 float3 atmosphere=lerp(sky,night,_Night);
 return half4(lerp(_HazeTint.rgb,atmosphere,smoothstep(-.025,.082,d.y))+_SkyFire*float3(.44,.61,.82),1);
}
ENDHLSL
}
}
}
