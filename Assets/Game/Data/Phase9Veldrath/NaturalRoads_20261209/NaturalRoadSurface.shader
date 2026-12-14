Shader "Edrath/Veldrath/NaturalRoadSurface"
{
 Properties{
  [MainTexture]_BaseMap("Weathered surface",2D)="white"{}
  _NormalMap("Subtle stone relief",2D)="bump"{}
  [MainColor]_BaseColor("Tint",Color)=(1,1,1,1)
  _WorldScale("World texture scale",Float)=.25
  _NormalStrength("Relief",Range(0,1))=.35
  _Smoothness("Roughness response",Range(0,1))=.12
  _Opacity("Opacity",Range(0,1))=1
  [HideInInspector]_RegionalRibbon("Regional ribbon",Float)=0
  [HideInInspector]_OriginalMap("Original soil",2D)="white"{}
  [HideInInspector]_OriginalTint("Original tint",Color)=(1,1,1,1)
  [HideInInspector]_OriginalMapST("Original UV scale and offset",Vector)=(1,1,0,0)
  [HideInInspector]_LocalRegion("Town transition",Vector)=(249.6,21.6,82,110)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-200"}
  Pass{
   Name "NaturalRoadForward" Tags{"LightMode"="UniversalForward"}
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Back Offset -1,-1
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);TEXTURE2D(_OriginalMap);SAMPLER(sampler_OriginalMap);
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor,_OriginalTint;float4 _OriginalMapST,_LocalRegion;float _WorldScale,_NormalStrength,_Smoothness,_Opacity,_RegionalRibbon;
   CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;float2 uv:TEXCOORD0;float2 crossDistance:TEXCOORD1;};
   struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half fog:TEXCOORD2;half4 color:COLOR;float2 uv:TEXCOORD3;float crossDistance:TEXCOORD4;};
   V Vert(A a){V o;o.world=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.n);o.color=a.color;o.fog=ComputeFogFactor(o.p.z);o.uv=a.uv;o.crossDistance=a.crossDistance.x;return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y);}
   half4 Frag(V i):SV_Target{
    float2 uv=i.world.xz*_WorldScale;
    half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv);
    half2 relief=SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,uv).rg*2-1;
    float local=1-smoothstep(_LocalRegion.z,_LocalRegion.w,distance(i.world.xz,_LocalRegion.xy));
    half influence=lerp(1,local,_RegionalRibbon);
    half3 n=normalize(i.normal+half3(relief.x,0,relief.y)*_NormalStrength*influence);
    half edge=lerp(saturate(i.color.a),1-smoothstep(.63,1,abs(i.crossDistance)),_RegionalRibbon);float breakup=Noise(i.world.xz*3.7+Noise(i.world.xz*.81));
    half alpha=edge*lerp(smoothstep(.13,.7,breakup),1,smoothstep(.65,.95,edge))*lerp(.65,1,tex.a)*_Opacity;
    alpha=lerp(alpha,lerp(1,alpha,local),_RegionalRibbon);clip(alpha-.002);
    half3 albedo=tex.rgb*_BaseColor.rgb*i.color.rgb*lerp(.86,1.08,Noise(i.world.xz*.19));
    half3 original=SAMPLE_TEXTURE2D(_OriginalMap,sampler_OriginalMap,i.uv*_OriginalMapST.xy+_OriginalMapST.zw).rgb*_OriginalTint.rgb;
    albedo=lerp(albedo,lerp(original,albedo,local),_RegionalRibbon);
    InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);input.shadowCoord=TransformWorldToShadowCoord(i.world);input.bakedGI=SampleSH(n);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);input.shadowMask=half4(1,1,1,1);
    SurfaceData surface=(SurfaceData)0;surface.albedo=albedo;surface.alpha=1;surface.normalTS=half3(0,0,1);surface.occlusion=1;surface.smoothness=_Smoothness*lerp(.7,1.15,Noise(i.world.xz*.45));
    half4 result=UniversalFragmentPBR(input,surface);result.rgb=MixFog(result.rgb,i.fog);return half4(result.rgb,alpha);
   }
   ENDHLSL
  }
 }
}
