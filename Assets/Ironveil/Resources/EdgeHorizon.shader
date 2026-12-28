Shader "Ironveil/First light" {
 Properties {
   _Sunset ("Evening",2D)="gray"{}
   _Overcast ("Cloud",2D)="gray"{}
   _Snowfield ("Ridge",2D)="gray"{}
   _SnowMix ("Elevation",Range(0,1))=0
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 clip:SV_POSITION; float3 ray:TEXCOORD0; };
   V Vert(float4 p:POSITION){ V o; o.clip=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o;}
   float rnd(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
   float haze(float2 p){
    float2 u=frac(p);u=u*u*(3-2*u);p=floor(p);
    return lerp(lerp(rnd(p),rnd(p+float2(1,0)),u.x),lerp(rnd(p+float2(0,1)),rnd(p+1),u.x),u.y);
   }
   float _ValleyWeatherEnabled,_ValleyMist; float4 _ValleySun,_ValleySky;
   TEXTURE2D(_Sunset); SAMPLER(sampler_Sunset);
   TEXTURE2D(_Overcast); SAMPLER(sampler_Overcast);
   TEXTURE2D(_Snowfield); SAMPLER(sampler_Snowfield);
   float _SnowMix;float _IronveilVisualQuality;
   // Low-cost ray integration of a height-shaped cloud density field.
   float CloudDensity(float3 p){
    float2 q=p.xz*.0018+float2(_Time.y*.003,_Time.y*.001);
    float base=haze(q)*.54+haze(q*2.3+p.y*.002)*.29+haze(q*5.1-p.y*.004)*.17;
    float layer=smoothstep(450,610,p.y)*(1-smoothstep(770,920,p.y));
    return smoothstep(.46-_ValleyMist*.11,.73,base)*layer;
   }
   float4 Clouds(float3 ray,float3 sun){
    float3 acc=0;float trans=1;
    float nearT=450/max(.075,ray.y),farT=920/max(.075,ray.y);
    float delta=(farT-nearT)/24;
    [loop] for(int k=0;k<24;k++){
     float3 p=ray*(nearT+(k+.5)*delta);
     float density=CloudDensity(p);
     float light=saturate(.5+(density-CloudDensity(p+sun*125))*2);
     float extinction=1-exp(-density*min(delta,240)*.009);
     float3 color=lerp(_ValleySky.rgb*.63,lerp(float3(.29,.37,.50),float3(1,.80,.56),_ValleySun.w),light);
     acc+=trans*extinction*color;trans*=1-extinction;
    }
    float fade=smoothstep(.18,.36,ray.y);return float4(acc*fade,(1-trans)*fade);
   }
   half4 Frag(V i):SV_Target {
    float3 d=normalize(i.ray);
    float h=max(d.y,0);float2 p=d.xz/(h+.035)*1.75+_Time.y*.014;
    float mist=haze(p)*.57+haze(2.2*p)*.28+haze(5*p)*.15;
    float sun=saturate(dot(d,normalize(float3(-.5,.43,.8))));
    float3 sky=lerp(float3(.85,.7,.51),float3(.093,.215,.36),pow(h,.46));
    sky=lerp(sky,float3(.96,.86,.74),smoothstep(.45,.8,mist)*.63*saturate(6*h));
    sky+=float3(1,.66,.31)*(.65*pow(sun,16)+2*pow(sun,256)+5*smoothstep(.99968,.99986,sun));
    if(_ValleyWeatherEnabled>.5){
      float day=_ValleySun.w;float disc=saturate(dot(d,normalize(_ValleySun.xyz)));
      sky=lerp(_ValleySky.rgb,_ValleySky.rgb*float3(.48,.72,1.15),pow(h,.55));
      sky=lerp(sky,_ValleySky.rgb*1.2,smoothstep(.38,.78,mist)*(.25+.65*_ValleyMist));
      sky+=lerp(float3(.35,.5,.85),float3(1,.77,.48),day)*(.25*pow(disc,32)+2*smoothstep(.9995,.9998,disc))*(1-_ValleyMist*.85);
    }
    float2 uv=float2(.5-atan2(d.z,d.x)*.159154943,.5+asin(clamp(d.y,-1.0,1.0))*.318309886);
    float3 photo=SAMPLE_TEXTURE2D(_Sunset,sampler_Sunset,uv).rgb;
    if(_ValleyWeatherEnabled>.5){
      float3 northern=SAMPLE_TEXTURE2D(_Snowfield,sampler_Snowfield,uv).rgb;
      float3 cloud=SAMPLE_TEXTURE2D(_Overcast,sampler_Overcast,uv).rgb;
      photo=lerp(lerp(photo,northern,_SnowMix),cloud,saturate(_ValleyMist*1.42));
      photo*=lerp(float3(.024,.042,.09),float3(.91,.94,1),_ValleySun.w);
    }
    sky=lerp(sky,min(photo,8.0),(_ValleyWeatherEnabled>.5?.33:.75)*smoothstep(-.085,.065,d.y));
    if(_ValleyWeatherEnabled>.5 && _IronveilVisualQuality>1.5 && d.y>.18){
     float4 cloud=Clouds(d,normalize(_ValleySun.xyz+float3(0,.0001,0)));
     sky=sky*(1-cloud.a)+cloud.rgb;
    }
    if(_ValleyWeatherEnabled>.5)sky=lerp(_ValleySky.rgb,sky,smoothstep(-.04,.17,d.y));
    return half4(sky,1);
   }
   ENDHLSL
  }
 }
}
