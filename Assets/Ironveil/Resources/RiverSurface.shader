Shader "Ironveil/Flowing river" {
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
   float4 _ValleySky;
   struct A {float4 p:POSITION;};
   struct V {float4 clip:SV_POSITION; float3 ws:TEXCOORD0;half fog:TEXCOORD1;};
   V Vert(A i){V o;o.ws=TransformObjectToWorld(i.p.xyz);o.clip=TransformWorldToHClip(o.ws);o.fog=ComputeFogFactor(o.clip.z);return o;}
   half4 Frag(V i):SV_Target {
    float2 p=i.ws.xz;float t=_Time.y;
    float phase=dot(p,float2(.64,.39))-.85*t;
    float warp=sin(dot(p,float2(.113,.17))+.32*t);
    float a=dot(p,float2(1.73,.62))-.87*t+warp;
    float b=dot(p,float2(-.9,3.1))-1.27*t+sin(phase);
    float c=dot(p,float2(4.7,-1.66))-.46*t+.4*cos(b);
    float3 n=normalize(float3(.036*cos(a)+.029*cos(b)+.014*cos(c),1,.032*sin(a)+.022*sin(b)-.014*sin(c)));
    float3 eye=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    float fresnel=.025+.975*pow(1-saturate(dot(n,eye)),5);
    float bank=smoothstep(5.5,9.1,abs(p.x-37)+.27*sin(p.y*.39));
    float3 water=lerp(_BaseColor.rgb,_ShallowColor.rgb,bank);
    water*=.91+.09*sin(phase)+.04*cos(b);
    float3 mirror=reflect(-eye,n);
    float3 sky=max(_ValleySky.rgb,float3(.10,.14,.17));
    float3 reflection=sky*lerp(.60,.83,saturate(mirror.y));
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 shadow=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 shadow=TransformWorldToShadowCoord(i.ws);
    #endif
    Light sun=GetMainLight(shadow);
    float spec=pow(saturate(dot(n,SafeNormalize(sun.direction+eye))),115)*.48;
    float foam=smoothstep(.89,.995,bank)*smoothstep(.64,.97,.5+.5*sin(a+b*.16))*.18;
    float3 color=lerp(water*(.65+.35*sun.shadowAttenuation),reflection,fresnel)+spec*sun.color*sun.shadowAttenuation+foam*sky;
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
 }
}
