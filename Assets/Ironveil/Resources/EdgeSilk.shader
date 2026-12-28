Shader "Ironveil/Silk and Stone"
{
 Properties {
  [MainTexture] _BaseMap ("Atlas",2D)="white"{}
  [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
  _Tile ("Material",Float)=0
  _Detail ("Frequency",Float)=1
  _Breeze ("Wind",Float)=0
  [HideInInspector] _Drape ("Drape",Vector)=(0,0,0,0)
  _Gloss ("Gloss",Range(0,1))=0.22
  _Royal ("Brocade",Float)=0
  _Relief ("Relief",Float)=0.003
  [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Culling",Float)=2
  [HideInInspector] _Cutoff ("Cutoff",Float)=0.5
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "SilkForward"
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull [_Cull]
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _Drape;
    float _Tile,_Detail,_Breeze,_Gloss,_Royal,_Relief,_Cull,_Cutoff;
   CBUFFER_END
   float _ValleyWet; float4 _TrailWind;
   struct A { float4 p:POSITION; float3 n:NORMAL; float4 data:TEXCOORD1; half4 tint:COLOR; };
   struct V { float4 clip:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; float4 data:TEXCOORD2; half4 tint:COLOR; half fog:TEXCOORD3; };
   V Vert(A v) {
    V o;
    float3 p=TransformObjectToWorld(v.p.xyz);
    if (_Tile>5.5 && _Tile<6.5 && abs(v.data.w)>.0001) {
     float w=abs(v.data.w);
     float freq=(v.data.w<0?6.4:3.6);
     float flutter=sin(_Drape.w*freq+w*4.1+v.data.x*1.2);
     p.xz+=w*(_Drape.xz*.006+float2(.0045*flutter,.003*sin(_Drape.w*2.6+w*3)));
     p.y+=w*max(0,length(_Drape.xz)*.003+.003*flutter);
    }
    if (_Breeze>0) {
     float gust=sin(dot(p.xz,float2(.16,.107))-_Time.y*1.36);
     float phase=dot(p.xz,float2(1.24,.63))-_Time.y*(1.94+.16*sin(p.x*.05))+gust;
     float wind=(.47*gust+.33*sin(phase)+.2*sin(phase*1.31+1.9*p.y))*_Breeze*v.data.w;
     p.xz+=float2(wind,wind*.34)+_TrailWind.xy*_TrailWind.w*_Breeze*v.data.w*(3.5+sin(phase));
    }
    o.ws=p;o.clip=TransformWorldToHClip(p);o.n=TransformObjectToWorldNormal(v.n);
    o.data=v.data;o.tint=v.tint;o.fog=ComputeFogFactor(o.clip.z);return o;
   }
   // Mirrored quadrants keep opposite atlas edges from bleeding into the UV seam.
   half3 fabric(float2 pos,float tile){
    float2 a=float2(fmod(tile,2.0),1-floor(tile*.5));
    float2 uv=a*.5+.009+.482*abs(frac(pos*.5)*2-1);
    return SAMPLE_TEXTURE2D_GRAD(_BaseMap,sampler_BaseMap,uv,ddx(pos)*.482,ddy(pos)*.482).rgb;
   }
   half4 Frag(V i):SV_Target {
    float3 n=normalize(i.n);float3 eye=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    if (_Cull<.5 && dot(n,eye)<0)n=-n;
    half3 col=_BaseColor.rgb;
    float gloss=_Gloss,metal=0;
    float2 uv=i.data.xy;
    float tile=_Tile;
    if(_Tile>5.5) {
     tile=round(i.data.z); col=i.tint.rgb;
     gloss=tile==1 ? .25 : tile==2 ? .33 : .12;
     if(tile==3){gloss=.54;metal=.74;}
    }
    half3 tex=fabric(uv,min(tile,3.0));
    float height=dot(tex,float3(.25,.65,.1));
    if(_Tile>5.5) {
     if(tile==0)col*=.85+height*1.1;
     if(tile==1)col*=.86+height*.39;
     if(_Tile>6.5){
      float strand=sin(uv.y*119+sin(uv.x*47)*1.2);
      float mask=1-saturate(fwidth(uv.y)*92);
      col*=1+mask*.047*strand;
      gloss=.38+.12*(1-saturate(dot(eye,n)));
     }
     if(tile==2)col*=.88+height*1.1;
     if(i.data.w<0){
      float rim=1-saturate(dot(n,eye));
      col+=half3(.012,.010,.008)*rim*rim;
      gloss=.41;
     }
     if(tile==3)col*=.83+.52*height;
     if(_Royal>.5 && tile==0){
      half3 thread=fabric(uv*.63,3);
      float silk=smoothstep(.28,.72,thread.r)*.27;
      col=lerp(col,thread*.65,silk);metal=silk*.65;gloss+=.26*silk;
     }
    }else if(_Tile<3.5){
     float patina=.92+.08*sin(i.ws.x*1.2+i.ws.z*.34+sin(i.ws.z*1.9));
     col*=tex*patina*(_Tile==2 ? 3.6 : _Tile==1 ? 2.7 : 1.54);
    }else if(_Tile<4.5){
     float2 q=i.ws.xz;
     n=normalize(float3(.09*sin(q.x*5+q.y*3+_Time.y),1,.12*cos(q.y*12+q.x*2-_Time.y*2)));
     col=lerp(col,half3(.54,.64,.67),pow(1-saturate(dot(n,eye)),3));
     gloss=.87;
    }else {
     col*=.77+.23*sin(dot(i.ws,float3(2.43,.8,1.25)));
    }
    if(_Tile<3.5){col*=lerp(1,.64,_ValleyWet);gloss=lerp(gloss,.78,_ValleyWet);}
    // Screen derivatives of the sampled height field give the surface gradient.
    float3 dx=ddx(i.ws),dy=ddy(i.ws);
    float3 u=cross(dy,n),v=cross(n,dx);float det=dot(dx,u);
    float3 grad=(ddx(height)*u+ddy(height)*v)*sign(det)/max(abs(det),.0000001);
    n=normalize(n-clamp(grad*_Relief,-.48,.48));
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 sc=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 sc=TransformWorldToShadowCoord(i.ws);
    #endif
    Light sun=GetMainLight(sc);
    float3 l=sun.direction,h=SafeNormalize(l+eye);
    float nl=saturate(dot(n,l)),nv=saturate(dot(n,eye));
    float3 f0=lerp(float3(.035,.035,.035),col,metal);
    float3 F=f0+(1-f0)*pow(1-saturate(dot(h,eye)),5);
    float a2=max(.006,pow(1-gloss,4));
    float d=1+(a2-1)*pow(saturate(dot(n,h)),2);
    float k=pow(2-gloss,2)*.125;
    float vis=.25/((nl*(1-k)+k)*(nv*(1-k)+k));
    float3 spec=F*min(9,a2*vis/(3.14159*d*d));
    float3 ambient=max(float3(.066,.073,.083),SampleSH(n));
    float3 radiance=col*ambient*(1-.5*metal)+((1-metal)*col+spec)*sun.color*nl*sun.shadowAttenuation;
    radiance+=f0*ambient*(.3+metal)+pow(1-nv,4)*gloss*.15;
    return half4(MixFog(radiance,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
 FallBack "Universal Render Pipeline/Lit"
}
