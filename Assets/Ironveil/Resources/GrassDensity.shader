Shader "Ironveil/Instanced meadow" {
 Properties { _BaseColor("Grass color",Color)=(.38,.48,.19,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Tags {"LightMode"="UniversalForwardOnly"} Cull Off ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 CBUFFER_END
 struct A {float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 normal:TEXCOORD1;half2 uv:TEXCOORD2;half fog:TEXCOORD3;};
 V Vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o;o.ws=TransformObjectToWorld(a.pos.xyz);o.ws.xz+=float2(sin(o.ws.z*.72+_Time.y*1.2),cos(o.ws.x*.83+_Time.y*.91))*.017*a.uv.y*a.uv.y;o.pos=TransformWorldToHClip(o.ws);o.normal=TransformObjectToWorldNormal(a.normal);o.uv=a.uv;o.fog=ComputeFogFactor(o.pos.z);return o;}
 half4 Frag(V i):SV_Target {
  float shade=frac(sin(dot(floor(i.ws.xz*1.7),float2(12.9898,78.233)))*43758.5453);
  half3 n=normalize(i.normal+float3(0,.65,0));
  #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
  float4 sh=ComputeScreenPos(TransformWorldToHClip(i.ws));
  #else
  float4 sh=TransformWorldToShadowCoord(i.ws);
  #endif
  Light sun=GetMainLight(sh);
  half3 col=_BaseColor.rgb*lerp(.69,1.28,i.uv.y)*lerp(.81,1.25,shade);
  col*=max(half3(.17,.18,.13),SampleSH(n))+sun.color*(.25+.65*abs(dot(n,sun.direction)))*sun.shadowAttenuation;
  return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }
 }
}