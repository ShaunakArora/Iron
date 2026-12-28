Shader "Ironveil/Forest ground" {
 Properties {
  [MainTexture] _BaseMap("Forest floor",2D)="white"{}
  _GrassMap("Grass",2D)="white"{}
  _StoneMap("Rock",2D)="white"{}
  [Normal] _BumpMap("Forest normal",2D)="bump"{}
  [Normal] _GrassNormal("Grass normal",2D)="bump"{}
  [Normal] _StoneNormal("Rock normal",2D)="bump"{}
  _SnowMap("Snow",2D)="white"{}
  [Normal] _SnowNormal("Snow normal",2D)="bump"{}
  _OcclusionMap("Forest AO",2D)="white"{}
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
   TEXTURE2D(_GrassNormal);SAMPLER(sampler_GrassNormal);
   TEXTURE2D(_StoneNormal);SAMPLER(sampler_StoneNormal);
   TEXTURE2D(_SnowMap);SAMPLER(sampler_SnowMap);
   TEXTURE2D(_SnowNormal);SAMPLER(sampler_SnowNormal);
   TEXTURE2D(_OcclusionMap);SAMPLER(sampler_OcclusionMap);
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
    float noise=.62*Noise(p*.075)+.38*Noise(p*.24);
    float grassWeight=smoothstep(.24,.72,noise);
    float rockWeight=smoothstep(.13,.43,1-n.y+(noise-.5)*.12);
    float snowWeight=smoothstep(650,1000,i.ws.y+(noise-.5)*45)*(1-rockWeight);
    float2 uv=p*.24;
    float3 forest=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    float3 grass=SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,mul(float2x2(.82,-.57,.57,.82),p)*.18).rgb;
    float3 axis=pow(abs(n),4);axis/=max(.001,axis.x+axis.y+axis.z);
    float3 stone=SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,i.ws.zy*.16).rgb*axis.x+
       SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,i.ws.xz*.16).rgb*axis.y+
       SAMPLE_TEXTURE2D(_StoneMap,sampler_StoneMap,i.ws.xy*.16).rgb*axis.z;
    float3 snow=SAMPLE_TEXTURE2D(_SnowMap,sampler_SnowMap,p*.18).rgb;
    float3 col=lerp(lerp(lerp(forest,grass,grassWeight),stone,rockWeight),snow,snowWeight);
    col*=lerp(.82,1.14,Noise(p*.043))*_BaseColor.rgb*lerp(1,.72,_ValleyWet);
    float3 detail=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,uv));
    detail=lerp(detail,UnpackNormal(SAMPLE_TEXTURE2D(_GrassNormal,sampler_GrassNormal,p*.18)),grassWeight);
    detail=lerp(detail,UnpackNormal(SAMPLE_TEXTURE2D(_StoneNormal,sampler_StoneNormal,p*.16)),rockWeight*.65);
    detail=lerp(detail,UnpackNormal(SAMPLE_TEXTURE2D(_SnowNormal,sampler_SnowNormal,p*.18)),snowWeight);
    float3 tangent=normalize(float3(1,0,0)-n*n.x+float3(0,0,.001));
    float3 bitangent=cross(n,tangent);
    n=normalize(n+(.36*detail.x*tangent+.36*detail.y*bitangent));
    float ao=lerp(SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,uv).r,1,grassWeight);
    float roughness=lerp(lerp(.83,.69,snowWeight),.48,_ValleyWet);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     float4 shadow=ComputeScreenPos(TransformWorldToHClip(i.ws));
    #else
     float4 shadow=TransformWorldToShadowCoord(i.ws);
    #endif
    Light sun=GetMainLight(shadow);
    float3 ambient=max(float3(.095,.09,.085),SampleSH(n));
    float3 view=SafeNormalize(GetWorldSpaceViewDir(i.ws));
    float3 halfvector=SafeNormalize(view+sun.direction);
    float a=roughness*roughness;float nh=saturate(dot(n,halfvector));float nl=saturate(dot(n,sun.direction));
    float denom=nh*nh*(a*a-1)+1;float ggx=a*a/max(.001,3.14159*denom*denom);
    float spec=min(.45,ggx*.04*nl);
    float3 color=col*(ambient*lerp(.65,1,ao)+sun.color*nl*sun.shadowAttenuation)+spec*sun.color*sun.shadowAttenuation;
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
