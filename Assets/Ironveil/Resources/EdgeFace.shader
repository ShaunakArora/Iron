Shader "Ironveil/Portrait"
{
 Properties {
  [MainTexture] _BaseMap("Albedo",2D)="white"{}
  _SkinTone("Side tone",Color)=(.7,.5,.4,1)
  _Smoothness("Smoothness",Range(0,1))=.34
  [HideInInspector] _BaseColor("Tint",Color)=(1,1,1,1)
  [HideInInspector] _Cull("Cull",Float)=2
  [HideInInspector] _Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "PortraitForward"
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Back
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST,_BaseColor,_SkinTone;
    float _Cull,_Cutoff,_Smoothness;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half3 tint:TEXCOORD3;};
   V Vert(A a){
    V v;
    v.ws=TransformObjectToWorld(a.pos.xyz);v.pos=TransformWorldToHClip(v.ws);
    v.uv=a.uv;v.normal=TransformObjectToWorldNormal(a.normal);
    v.tint=half3(a.color.rg,ComputeFogFactor(v.pos.z));return v;
   }
   half4 Frag(V i):SV_Target {
    half3 n=normalize(i.normal);half3 eye=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    half3 face=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half3 baseTint=lerp(_SkinTone.rgb,face,i.tint.r)*i.tint.g;
    float2 grain=i.uv*1254;
    float pores=sin(grain.x*2.05+cos(grain.y*1.32))*sin(grain.y*2.6);
    float close=1-saturate(length(fwidth(grain))*.7);
    baseTint*=1+pores*.023*close;
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 coord=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 coord=TransformWorldToShadowCoord(i.ws);
    #endif
    Light key=GetMainLight(coord);
    half3 h=SafeNormalize(eye+key.direction);
    half nl=dot(n,key.direction),nv=saturate(dot(n,eye)),nh=saturate(dot(n,h));
    half shadow=lerp(.22,1.0,key.shadowAttenuation);
    half3 ambient=max(SampleSH(n),half3(.18,.175,.17));
    half diffuse=saturate((nl+.33)/1.33);
    half3 wrap=half3(.22,.046,.019)*saturate(.55-abs(nl))*(1-nv);
    half back=saturate(-nl)*pow(1-nv,2);
    wrap+=half3(.26,.071,.041)*back;
    half3 lit=baseTint*(ambient+.108+(diffuse+wrap)*key.color*shadow*.81);
    half glint=pow(nh,52)*_Smoothness*.085+pow(nh,12)*.014;
    lit+=key.color*glint*shadow*saturate(nl);
    lit+=half3(.072,.055,.042)*pow(1-nv,3);
    return half4(MixFog(lit,i.tint.z),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
 FallBack "Universal Render Pipeline/Lit"
}
