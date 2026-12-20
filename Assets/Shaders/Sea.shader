Shader "Breakwater/Whitecaps" {
Properties { _Sky("Sky",2D)="white"{} _Ripples("Ripples",2D)="black"{} }
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Sky,_Ripples;
float _Squall,_Night,_Dawn,_WindPhase,_Waters,_Gust,_Wake,_SkyFire;
float4 _SolarDir,_HazeTint,_MerchantA,_MerchantB,_MerchantC;
float wash(float2 pos,float4 ship){
 float2 rel=pos-ship.xy, f=ship.zw;
 float aft=-dot(rel,f)-19;
 float beam=abs(dot(rel,float2(f.y,-f.x)));
 float v=abs(beam-(4.2+.24*aft+.48*sin(aft*1.53-_Time.y*2.7)));
 return step(0,aft)*(1-smoothstep(0,5,v))*(1-smoothstep(17,76,aft));
}
float foamLine(float2 p,float crest,float noise){
 float d;
 if(_Waters>1.5){
    float bow=saturate((p.y-74)/13.85);
    d=abs(max(abs(p.x)-16+bow*bow*15.8,max(-44-p.y,p.y-88)));
 } else if(_Waters>.5){
    d=abs(max(abs(p.x)-20,max(-44-p.y,p.y-74)));
 } else{
    float side=p.y< -9?17.1:p.y<54?21.1:p.y<65?9.1:11.6;
    d=length(float2(abs(p.x)-side,frac(p.y*.25)*4-2))-.48;
 }
 float amount=1-smoothstep(.06,1.17+.57*crest+noise*1.65,abs(d));
 if(_Waters>1.5 && _Wake>.01)
    amount+=_Wake*(wash(p,_MerchantA)+wash(p,_MerchantB)+wash(p,_MerchantC));
 return saturate(amount);
}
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
 float2 slope=i.slope.xy+(a.xy+b.xy+c.xy-1.5)*(.155+.076*_Squall);
 float3 n=normalize(float3(-slope.x,1,-slope.y));
 float3 v=normalize(_WorldSpaceCameraPos-i.w);
 float3 r=reflect(-v,n);
 float2 suv=float2(.653+atan2(r.x,r.z)*.159155,.5+asin(clamp(abs(r.y),0,1))*.31831);
 float3 env=min(7,tex2Dlod(_Sky,float4(suv,0,2)).rgb)*float3(.47,.51,.56);
 float far=distance(i.w,_WorldSpaceCameraPos);
 float edge=pow(1-saturate(dot(n,v)),4);
 env=lerp(env,env*float3(1.57,.91,.72)+float3(.16,.053,.021),_Dawn);
 float3 sea=lerp(float3(.009,.048,.059),env,.13+.61*edge);
 sea=lerp(sea,sea*float3(.075,.16,.31),_Night)*(1-.36*_Squall);
 float sun=saturate(dot(r,_SolarDir.xyz));
 float3 highlight=lerp(float3(1,.58,.29),float3(.23,.48,.92),_Night);
 sea+=highlight*(pow(sun,540)*5.2+.28*pow(sun,37))*(1-.76*_Squall);
 float noise=(a.z+b.z+c.z)*.333;
 float contact=foamLine(i.w.xz,i.slope.z,noise);
 float foam=smoothstep(.59,.93,i.slope.z+(noise-.5)*1.6)*.51;
 foam+=smoothstep(.35,.84,noise+.45*contact)*contact;
 float3 white=lerp(float3(.55,.76,.78),float3(.026,.069,.15),_Night);
 sea=lerp(sea,white,saturate(foam)*(1-.61*smoothstep(35,127,far)));
 float mist=1-exp(-(.005+.008*_Squall)*far);
 return half4(lerp(sea,_HazeTint.rgb,mist)+_SkyFire*float3(.14,.23,.33),1);
}
ENDHLSL
}
}
}
