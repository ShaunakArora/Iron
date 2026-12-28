Shader "Ironveil/Open sea" {
 Properties {
  _BaseColor ("Deep water",Color)=(.055,.16,.15,1)
  _ShallowColor ("Bank water",Color)=(.13,.27,.21,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "RiverForward"
   Tags {"LightMode"="UniversalForwardOnly"}
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_ShallowColor;
   CBUFFER_END
   float4 _ValleySky; float4 _ValleySun;
   struct A {float4 p:POSITION;};
   struct V {float4 clip:SV_POSITION; float3 ws:TEXCOORD0;half fog:TEXCOORD1;};
   V Vert(A i){V o;o.ws=TransformObjectToWorld(i.p.xyz);o.clip=TransformWorldToHClip(o.ws);o.fog=ComputeFogFactor(o.clip.z);return o;}
   half4 Frag(V i):SV_Target {
    float2 p=i.ws.xz;float t=_Time.y;
    float phase=dot(p,float2(.23,.41))-.65*t;
    float flow=sin(p.x*.13+p.y*.18)+.6*sin(p.y*.09-p.x*.21);
    float warp=sin(dot(p,float2(.113,.17))+.32*t);
    float a=dot(p,float2(1.73,.62))-.87*t+warp+flow;
    float b=dot(p,float2(-.9,3.1))-1.27*t+sin(phase);
    float c=dot(p,float2(4.7,-1.66))-.46*t+.4*cos(b);
    float d=dot(p,float2(-7.1,4.2))-1.13*t+.8*sin(phase);
    float e=dot(p,float2(10.8,8.1))-.91*t+flow;
    float3 n=normalize(float3(.031*cos(a)+.027*cos(b)+.014*cos(c)+.009*cos(d),1,.030*sin(a)+.018*sin(b)-.014*sin(c)+.006*cos(e)));
    float3 eye=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    float fresnel=.025+.975*pow(1-saturate(dot(n,eye)),5);
    if(p.x>=-166 && p.x<=190 && p.y>=-104 && p.y<=124)clip(-1);
    float bank=0;
    float3 water=lerp(_BaseColor.rgb,_ShallowColor.rgb,bank);
    water*=.94+.05*sin(phase)+.025*cos(b)+.025*sin(flow);
    float3 mirror=reflect(-eye,n);
    float3 sky=max(_ValleySky.rgb,float3(.10,.14,.17));
    float3 reflection=sky*lerp(.83,.53,saturate(mirror.y));
    float sunGlint=pow(saturate(dot(mirror,normalize(_ValleySun.xyz+float3(0,.0001,0)))),140);
    reflection+=float3(1,.62,.30)*sunGlint*_ValleySun.w*.65;
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 shadow=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 shadow=TransformWorldToShadowCoord(i.ws);
    #endif
    Light sun=GetMainLight(shadow);
    float spec=pow(saturate(dot(n,SafeNormalize(sun.direction+eye))),115)*.48;
    float foam=smoothstep(.84,.995,bank)*smoothstep(.70,.94,.50+.25*sin(a+b*.16)+.25*sin(c+d*.12))*.19;
    float3 color=lerp(water*(.65+.35*sun.shadowAttenuation),reflection,fresnel)+spec*sun.color*sun.shadowAttenuation+foam*sky;
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
 }
}
