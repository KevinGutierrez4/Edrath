Shader "Edrath/Prologue/OriginGround"
{
 Properties { _DirtTex("Tierra y cantos",2D)="white"{} _ForestTex("Suelo vivo",2D)="white"{} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_DirtTex);SAMPLER(sampler_DirtTex);
   TEXTURE2D(_ForestTex);SAMPLER(sampler_ForestTex);
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y);}
   struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 Frag(V i):SV_Target
   {
    float noise=(Noise(i.world.xz*.31)*.7+Noise(i.world.xz*1.7)*.3)*2-1;
    float east=abs(i.world.z-sin(i.world.x*.12)*2);
    float north=abs(i.world.x-sin(i.world.z*.13)*2);
    float square=length(i.world.xz)*.22;
    float eastRoad=(1-smoothstep(1.5,2.6,east+noise*.22))*(1-smoothstep(28,35,abs(i.world.x)));
    float northRoad=(1-smoothstep(1.35,2.35,north+noise*.22))*(1-smoothstep(41,48,abs(i.world.z)));
    float road=max(max(eastRoad,northRoad),1-smoothstep(1.5,2.6,square+noise*.22));
    half3 dirt=SAMPLE_TEXTURE2D(_DirtTex,sampler_DirtTex,i.world.xz*.18).rgb;
    half3 forest=SAMPLE_TEXTURE2D(_ForestTex,sampler_ForestTex,i.world.xz*.32).rgb;
    half3 forestLarge=SAMPLE_TEXTURE2D(_ForestTex,sampler_ForestTex,i.world.xz*.13+float2(.27,.41)).rgb;
    half3 albedo=lerp(lerp(forest,forestLarge,.28)*1.15,dirt*half3(.68,.56,.36),road);
    Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
    half ndl=saturate(dot(normalize(i.normal),light.direction));
    half3 color=albedo*(SampleSH(i.normal)+light.color*ndl*light.shadowAttenuation);
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
 }
}
