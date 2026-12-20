Shader "Breakwater/Whitecaps" {
Properties { _Sky("Sky",2D)="white"{} _Ripples("Ripples",2D)="black"{} }
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Sky,_Ripples;
float _Squall,_Night;
struct V{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 slope:TEXCOORD1;};
void wave(float2 p,float2 dir,float speed,float amp,float freq,inout float3 s) {
 float q=dot(p,dir)*freq+_Time.y*speed;
 s+=float3(dir*amp*freq*cos(q),amp*sin(q));
}
V vert(float4 p:POSITION){
 V o;float3 w=TransformObjectToWorld(p.xyz);
 float3 s=0;
 wave(w.xz,float2(.8,.6),1.35,.48,.33,s);
 wave(w.xz,float2(-.4,.9),-1.76,.21,.65,s);
 wave(w.xz,float2(.71,-.7),2.5,.13,.94,s);
 wave(w.xz,float2(.65,.73),3.4,.062,1.61,s);
 s*=1+_Squall*.63;
 w.y+=s.z; o.pos=TransformWorldToHClip(w);o.w=w;o.slope=s;return o;
}
half4 frag(V i):SV_Target{
 float2 uv=i.w.xz*.038;float t=_Time.y*.014;
 float3 a=tex2D(_Ripples,uv+float2(t,.4*t)).rgb;
 float3 b=tex2D(_Ripples,uv*3.4-float2(t,t*2)).rgb;
 float3 c=tex2D(_Ripples,uv*.54+float2(.2*t,-.5*t)).rgb;
 float2 slope=i.slope.xy+(a.xy+b.yz+c.zx-1.5)*.17;
 float3 n=normalize(float3(-slope.x,1,-slope.y));
 float3 v=normalize(_WorldSpaceCameraPos-i.w);
 float3 r=reflect(-v,n);
 float2 suv=float2(.653+atan2(r.x,r.z)*.159155,.5+asin(clamp(abs(r.y),0,1))*.31831);
 float3 env=min(7,tex2Dlod(_Sky,float4(suv,0,2)).rgb)*float3(.47,.51,.56);
 float3 sea=lerp(float3(.012,.069,.094),env,.05+.65*pow(1-saturate(dot(n,v)),4));
 sea+=smoothstep(.54,.83,i.slope.z+(c.x+a.z+b.y-1.5)*.55)*float3(.49,.65,.75);
 return half4(lerp(1.,float3(.03,.07,.14),_Night)*lerp(sea*(1-.28*_Squall),lerp(float3(.31,.375,.42),float3(.14,.208,.285),_Squall),1-exp(-(.005+.006*_Squall)*distance(i.w,_WorldSpaceCameraPos))),1);
}
ENDHLSL
}
}
}
