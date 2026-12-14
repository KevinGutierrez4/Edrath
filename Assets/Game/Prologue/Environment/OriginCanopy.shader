Shader "Edrath/Prologue/LivingCanopy"
{
 Properties{_BaseColor("Foliage",Color)=(.25,.4,.12,1) _WindStrength("Wind",Float)=.09}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  CBUFFER_START(UnityPerMaterial)
  half4 _BaseColor;float _WindStrength;
  CBUFFER_END
  struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
  float3 Position(A a){float3 p=TransformObjectToWorld(a.positionOS.xyz);float sway=sin(_Time.y*1.15+p.x*.57+p.z*.41);p.x+=sway*_WindStrength;p.z+=sin(_Time.y*.8+p.x*.31-p.z*.63)*_WindStrength*.6;return p;}
  ENDHLSL
  Pass
  {
   Tags{"LightMode"="UniversalForward"} Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A a){V o;o.world=Position(a);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 Frag(V i):SV_Target{Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));half ndl=.25+.75*abs(dot(normalize(i.normal),sun.direction));half3 color=_BaseColor.rgb*(SampleSH(float3(0,1,0))*.9+sun.color*ndl*lerp(.35,1,sun.shadowAttenuation));return half4(MixFog(color,i.fog),1);}
   ENDHLSL
  }
  Pass
  {
   Tags{"LightMode"="ShadowCaster"} ZWrite On ColorMask 0 Cull Off
   HLSLPROGRAM
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   float3 _LightDirection;
   float4 ShadowVert(A a):SV_POSITION{float3 p=ApplyShadowBias(Position(a),TransformObjectToWorldNormal(a.normalOS),_LightDirection);float4 clip=TransformWorldToHClip(p);
   #if UNITY_REVERSED_Z
   clip.z=min(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
   #else
   clip.z=max(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
   #endif
   return clip;}
   half4 ShadowFrag():SV_Target{return 0;}
   ENDHLSL
  }
  Pass
  {
   Tags{"LightMode"="DepthOnly"} ZWrite On ColorMask R Cull Off
   HLSLPROGRAM
   #pragma vertex DepthVert
   #pragma fragment DepthFrag
   float4 DepthVert(A a):SV_POSITION{return TransformWorldToHClip(Position(a));}
   half4 DepthFrag():SV_Target{return 0;}
   ENDHLSL
  }
 }
}
