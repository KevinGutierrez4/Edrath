Shader "Edrath/Nivoria/NaufragosSurface"
{
 Properties{[MainColor]_BaseColor("Color",Color)=(.75,.9,.98,1) _Atlas("Arctic stone and ice",2D)="white"{} _Surface("Ice 0 Water 1",Float)=0 _Clock("Scaled clock",Float)=0 _Danger("Flood danger",Float)=0 _WaterLevel("Water",Float)=0}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Tags{"LightMode"="UniversalForward"} Cull Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float _Surface,_Clock,_Danger,_WaterLevel;
   CBUFFER_END
   TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
   struct A{float4 position:POSITION;float3 normal:NORMAL;};
   struct V{float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A a){V v;v.world=TransformObjectToWorld(a.position.xyz);v.position=TransformWorldToHClip(v.world);v.normal=TransformObjectToWorldNormal(a.normal);v.fog=ComputeFogFactor(v.position.z);return v;}
   float Hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
   float Noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+1),f.x),f.y),f.z);}
   half3 IceTile(float2 uv){return SAMPLE_TEXTURE2D_GRAD(_Atlas,sampler_Atlas,float2(.01,.51)+frac(uv)*.48,ddx(uv)*.48,ddy(uv)*.48).rgb;}
   half4 Frag(V v):SV_Target
   {
    half3 n=normalize(v.normal);float3 p=v.world;float t=_Clock;
    float3 weight=pow(abs(n),5);weight/=max(.001,weight.x+weight.y+weight.z);
    half3 frost=IceTile(p.zy*.19)*weight.x+IceTile(p.xz*.19)*weight.y+IceTile(p.xy*.19)*weight.z;
    float grain=Noise(p*2.3),deep=Noise(p*.33+Noise(p*.6));
    float veins=pow(saturate(1-abs(sin(p.x*2.3+p.z*.7+p.y*1.4+deep*12))),36)*Noise(p*1.1);
    float flow=Noise(float3(p.x*.7+t*.13,p.z*.9-t*.22,t*.07));
    float waves=sin(p.x*2.2+p.z*.8+t*1.4+flow*4)*.55+sin(p.z*1.3-p.x*.2-t+flow*3)*.25;
    float foam=smoothstep(.6,.83,flow)*(.08+_WaterLevel*.3);
    float rim=pow(1-saturate(abs(dot(n,GetWorldSpaceNormalizeViewDir(p)))),3);
    half3 ice=frost*_BaseColor.rgb*(.65+deep*.45+grain*.12)+half3(.02,.06,.08)*veins+half3(.035,.08,.11)*rim;
    half3 foamColor=lerp(half3(.35,.7,.75),half3(1,.47,.1),_Danger);
    half3 water=lerp(half3(.018,.10,.14),half3(.055,.22,.26),waves*.5+.5)+foam*foamColor+rim*.15;
    n=normalize(n+_Surface*float3(cos(p.x*2.2+p.z*.8+t*1.4+flow*4)*.09,0,cos(p.z*1.3-t)*.08));
    half3 albedo=lerp(ice,water,saturate(_Surface));Light key=GetMainLight(TransformWorldToShadowCoord(p));
    half3 light=SampleSH(n)*.5+key.color*saturate(dot(n,key.direction))*lerp(.2,1,key.shadowAttenuation);
    #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
    InputData inputData=(InputData)0;inputData.positionWS=p;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.position);
    uint count=GetAdditionalLightsCount();LIGHT_LOOP_BEGIN(count)
    Light lamp=GetAdditionalLight(lightIndex,p);light+=lamp.color*saturate(dot(n,lamp.direction))*lamp.distanceAttenuation;
    LIGHT_LOOP_END
    #endif
    half3 danger=_Surface*_Danger*(.035+.025*sin(t*4))*half3(.9,.32,.07);
    half3 radiance=lerp(veins*.015+rim*.015,foam*.1,_Surface)*half3(.25,.7,1);
    half glint=pow(saturate(dot(reflect(-key.direction,n),GetWorldSpaceNormalizeViewDir(p))),48)*_Surface*.35;
    return half4(MixFog(albedo*max(light,half3(.24,.28,.33))+radiance+danger+glint,v.fog),1);
   }
   ENDHLSL
  }
 }
}
