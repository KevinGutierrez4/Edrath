Shader "Edrath/Veldrath/ExteriorWeatheredSurface"
{
 Properties
 {
  [MainTexture] _BaseMap("Worn stone albedo",2D)="white"{}
  [MainColor] _BaseColor("Tint",Color)=(.6,.6,.55,1)
  _LitterMap("Bark and litter",2D)="white"{}
  _GroveGround("Forest ground",Float)=0
  _Wet("Rain pool",Float)=0
  _Moss("Moss accumulation",Range(0,1))=.45
  _EdgeFade("Ground edge blend",Float)=0
  [HideInInspector] _SrcBlend("Source blend",Float)=1
  [HideInInspector] _DstBlend("Destination blend",Float)=0
  [HideInInspector] _ZWrite("Depth write",Float)=1
  _MotionScale("Motion amount",Float)=1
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
   Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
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
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_LitterMap);SAMPLER(sampler_LitterMap);
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float4 _BaseMap_ST;float _WorldScale,_TextureStrength,_TextureSaturation,_Visibility,_Wind,_Cull,_GroveGround,_Wet,_Moss,_MotionScale,_EdgeFade;
   CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;};
   struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;half fog:TEXCOORD2;half4 color:COLOR;};
   V Vert(A a){V o;float3 p=TransformObjectToWorld(a.p.xyz);p.x+=sin(_Time.y*.65+p.x*.23+p.z*.19)*_Wind*_MotionScale*a.color.a;VertexPositionInputs v=GetVertexPositionInputs(a.p.xyz);o.p=TransformWorldToHClip(p);o.world=p;o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);o.color=a.color;return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y);}
   half4 Frag(V i):SV_Target
   {
    if(_Wet>.5&&_EdgeFade<.5)clip(i.color.a-frac(dot(floor(i.p.xy),float2(.754877666,.569840296))));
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
    float wet=_Wet;
    if(_GroveGround>.5)
    {
     float z=i.world.z;float cx=z<45?0:z<78?24:z<111?0:16;float cz=z<45?27:z<78?62:z<111?94:129;
     float edge=smoothstep(3.8,10,length(i.world.xz-float2(cx,cz)));
     float variation=Noise(i.world.xz*.22+Noise(i.world.xz*.7));
     float litter=edge*smoothstep(.32,.70,variation);
     half3 bark=SAMPLE_TEXTURE2D(_LitterMap,sampler_LitterMap,i.world.xz*.72).rgb;
     half3 leaves=lerp(half3(.20,.23,.09),half3(.38,.29,.12),Noise(i.world.xz*1.7));
     albedo=lerp(albedo,leaves*(.6+bark*.7),litter*.80);
     float path=1-smoothstep(1.4,3.5,abs(i.world.x-cx-sin(z*.19)*1.4));
     albedo=lerp(albedo,albedo*half3(1.12,1.04,.88),path*.4);
     wet=smoothstep(.52,.85,variation)*(z>45&&z<78?.8:.28);
     albedo*=lerp(1,.72,wet);
    }
    if(_Wet>.5)
    {
     float ripple=sin(length(i.world.xz-float2(24,62))*19-_Time.y*2.1)*.008+sin(i.world.x*11+i.world.z*9-_Time.y)*.006;
     n=normalize(n+half3(ripple,0,ripple*.7));albedo=lerp(albedo,half3(.045,.055,.035),.40);
    }
    float weather=Noise(i.world.xz*.31+float2(Noise(i.world.xy*.17),Noise(i.world.zy*.21)));float upward=saturate(n.y*.65+.4);float moss=smoothstep(.33,.75,weather)*upward*_Moss;
    half3 mossTint=lerp(half3(.17,.23,.075),half3(.31,.38,.15),Noise(i.world.xz*1.7));albedo=lerp(albedo,mossTint,moss*.65);albedo*=lerp(.82,1.08,Noise(i.world.xy*.19+i.world.z*.08));wet=max(wet,smoothstep(.57,.9,weather)*.45);
    InputData input=(InputData)0;input.positionWS=i.world;input.normalWS=n;input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);input.shadowCoord=TransformWorldToShadowCoord(i.world);input.bakedGI=SampleSH(n);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);input.shadowMask=half4(1,1,1,1);
    SurfaceData surface=(SurfaceData)0;surface.albedo=albedo;surface.alpha=1;surface.metallic=0;surface.smoothness=lerp(.16,.38,wet);surface.normalTS=half3(0,0,1);surface.occlusion=1;
    half4 result=UniversalFragmentPBR(input,surface);result.rgb=MixFog(result.rgb,i.fog);result.a=_EdgeFade>.5?saturate(i.color.a):1;return result;
   }
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float4 _BaseMap_ST;float _WorldScale,_TextureStrength,_TextureSaturation,_Visibility,_Wind,_Cull,_GroveGround,_Wet,_Moss,_MotionScale,_EdgeFade;
   CBUFFER_END
   float3 _LightDirection;float3 _LightPosition;
   struct SA{float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;};
   float4 ShadowVert(SA a):SV_POSITION
   {
    float3 p=TransformObjectToWorld(a.p.xyz);p.x+=sin(_Time.y*.65+p.x*.23+p.z*.19)*_Wind*_MotionScale*a.color.a;
    float3 n=TransformObjectToWorldNormal(a.n);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 light=normalize(_LightPosition-p);
    #else
    float3 light=_LightDirection;
    #endif
    float4 result=TransformWorldToHClip(ApplyShadowBias(p,n,light));
    #if UNITY_REVERSED_Z
    result.z=min(result.z,UNITY_NEAR_CLIP_VALUE*result.w);
    #else
    result.z=max(result.z,UNITY_NEAR_CLIP_VALUE*result.w);
    #endif
    return result;
   }
   half4 ShadowFrag():SV_Target{clip(_Visibility-.02);return 0;}
   ENDHLSL
  }

 }
}
