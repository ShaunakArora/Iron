Shader "Ironveil/Valley Rain" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A {float4 pos:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct V {float4 pos:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   V vert(A a){V o;o.pos=TransformObjectToHClip(a.pos.xyz);o.color=a.color;o.uv=a.uv;return o;}
   half4 frag(V i):SV_Target {float a=saturate(1-abs(i.uv.x*2-1))*sin(saturate(i.uv.y)*3.14159);return half4(i.color.rgb,i.color.a*a*.65);}
   ENDHLSL
  }
 }
}
