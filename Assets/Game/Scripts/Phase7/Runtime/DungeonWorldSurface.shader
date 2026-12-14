Shader "Edrath/Veldrath/DungeonWorldSurface"
{
 Properties
 {
  [MainTexture] _BaseMap("Worn stone albedo",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(.6,.6,.55,1)
  _WorldScale("World scale",Float)=.23
  _TextureStrength("Texture blend",Range(0,1))=1
  _TextureSaturation("Texture saturation",Range(0,1))=1
  _Visibility("Cutaway visibility",Range(0,1))=1
  _Wind("Decorative wind",Float)=0
  _Cull("Cull",Float)=2
 }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Tags{"LightMode"="UniversalForward"} Cull [_Cull]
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
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float4 _BaseMap_ST;float _WorldScale,_TextureStrength,_TextureSaturation,_Visibility,_Wind,_Cull;
   CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;};
   struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;half fog:TEXCOORD2;half4 color:COLOR;};
   V Vert(A a){V o;float3 p=TransformObjectToWorld(a.p.xyz);p.x+=sin(_Time.y*.65+p.x*.23+p.z*.19)*_Wind*a.color.a;VertexPositionInputs v=GetVertexPositionInputs(a.p.xyz);o.p=TransformWorldToHClip(p);o.world=p;o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);o.color=a.color;return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y);}
   half4 Frag(V i):SV_Target
   {
    // Ordered screen-space dissolve is limited to newly authored occluding decoration.
    float screenNoise=frac(dot(floor(i.p.xy),float2(.754877666,.569840296)));if(_Visibility<.9999)clip(_Visibility-screenNoise);
    half3 n=normalize(i.n);float3 weights=pow(abs(n),6);weights/=max(.0001,weights.x+weights.y+weights.z);
    half3 tx=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.world.zy*_WorldScale).rgb;
    half3 ty=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.world.xz*_WorldScale).rgb;
    half3 tz=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.world.xy*_WorldScale).rgb;
    half3 painted=tx*weights.x+ty*weights.y+tz*weights.z;
    if(weights.y>.98){float2 uv=i.world.xz*_WorldScale;float2 rotated=float2(uv.x*.7071-uv.y*.7071,uv.x*.7071+uv.y*.7071)*.83+float2(.27,.41);half3 alternate=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,rotated).rgb;painted=lerp(painted,alternate,.32);}
    painted=lerp(dot(painted,half3(.2126,.7152,.0722)).xxx,painted,_TextureSaturation);
    half3 albedo=lerp(half3(.52,.55,.46),painted,_TextureStrength)*_BaseColor.rgb*i.color.rgb;
    float damp=Noise(i.world.xz*.43);albedo*=.83+.17*damp;
    InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);input.shadowCoord=TransformWorldToShadowCoord(i.world);input.bakedGI=SampleSH(n);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);input.shadowMask=half4(1,1,1,1);
    SurfaceData surface=(SurfaceData)0;surface.albedo=albedo;surface.alpha=1;surface.metallic=0;surface.smoothness=.16;surface.normalTS=half3(0,0,1);surface.occlusion=1;
    half4 result=UniversalFragmentPBR(input,surface);result.rgb=MixFog(result.rgb,i.fog);return result;
   }
   ENDHLSL
  }
 }
}
