Shader "Ironveil/Cliff surface" {
 Properties {
  [MainTexture] _BaseMap("Forest floor",2D)="white"{}
  _GrassMap("Grass",2D)="white"{}
  _StoneMap("Rock",2D)="white"{}
  [Normal] _BumpMap("Forest normal",2D)="bump"{}
  [MainColor] _BaseColor("Tint",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "GroundForward"
   Tags {"LightMode"="UniversalForwardOnly"}
   Cull Back ZWrite On
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_GrassMap);SAMPLER(sampler_GrassMap);
   TEXTURE2D(_StoneMap);SAMPLER(sampler_StoneMap);
   TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   float _ValleyWet;
   struct A {float4 p:POSITION;float3 n:NORMAL;};
   struct V {float4 clip:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A i){V o;o.ws=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.clip=TransformWorldToHClip(o.ws);o.fog=ComputeFogFactor(o.clip.z);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 f=frac(p);p=floor(p);f=f*f*(3-2*f);return lerp(lerp(Hash(p),Hash(p+float2(1,0)),f.x),lerp(Hash(p+float2(0,1)),Hash(p+1),f.x),f.y);}
   half4 Frag(V i):SV_Target {
    float3 n=normalize(i.n);float2 p=i.ws.xz;
    float3 blend=pow(abs(n),4);blend/=max(.001,blend.x+blend.y+blend.z);
    float3 q=i.ws*.19;
    float3 a=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,q.zy).rgb;
    float3 b=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,q.xz).rgb;
    float3 c=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,q.xy).rgb;
    float3 col=(a*blend.x+b*blend.y+c*blend.z)*lerp(.77,1.13,Noise(p*.04))*_BaseColor.rgb;
    float moss=smoothstep(.24,.75,n.y)*smoothstep(.34,.70,Noise(p*.1));
    col=lerp(col,SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,p*.21).rgb,moss*.6);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 shadow=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 shadow=TransformWorldToShadowCoord(i.ws);
    #endif
    Light sun=GetMainLight(shadow);
    float3 ambient=max(float3(.095,.09,.085),SampleSH(n));
    float3 color=col*(ambient+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation);
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
