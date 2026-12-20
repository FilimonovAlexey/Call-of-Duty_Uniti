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
float _Squall,_DeckMirror,_MirrorPlane,_Waters,_Wetness;
float canopy(float3 p){
 float2 q=float2(abs(p.x),p.z);
 if(_Waters<.5)return (q.x<16&&q.y>=-35&&q.y<=-15)||(q.x<10&&q.y>=54&&q.y<=64);
 if(_Waters<1.5)return p.x< -7&&p.z>-20&&p.z<16;
 return (p.y<1&&p.z>-14&&p.z<32)||(q.x<13&&p.z>48&&p.z<65);
}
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
 float roof=canopy(i.w);
 float drainage=1-smoothstep(.08,1.24,abs(abs(i.w.x)-(_Waters>1.5?3.7:14.6)));
 float damp=lerp(_Wetness,.22+.49*drainage+.24*smoothstep(.37,.61,b.g),roof);
 water*=damp;
 float2 ripple=ring(i.w.xz*2.4)*(1-roof)*smoothstep(.02,.28,_Squall);
 offset+=ripple*.081*water*saturate(1-distance(_WorldSpaceCameraPos,i.w)*.066);
 float plane=1-smoothstep(.02,.28,abs(i.w.y-_MirrorPlane));
 float3 refl=lerp(float3(.11,.17,.23)*(1-.77*roof)+.11*n.y,tex2D(_Mirror,screen+offset).rgb,_DeckMirror*plane);
 refl+=length(ripple)*water*.52;
 float k=pow(1-saturate(normalize(_WorldSpaceCameraPos-i.w).y),4);
 return half4(min(6,refl)*float3(.61,.69,.76),((.048+.27*k)*damp+water*(.34+.32*k))*step(.05,_WorldSpaceCameraPos.y));
}
ENDHLSL
}
}
}

