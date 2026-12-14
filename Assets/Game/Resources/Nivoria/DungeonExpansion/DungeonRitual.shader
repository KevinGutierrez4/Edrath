Shader "Edrath/Nivoria/DungeonRitual"
{
 Properties{_Tint("Radiance",Color)=(.3,.7,1,.22) _Clock("Campaign clock",Float)=0 _Progress("Restored",Float)=0 _Flow("Flow",Float)=1}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Tint;float _Clock,_Progress,_Flow;
   CBUFFER_END
   struct A{float3 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 positionOS:TEXCOORD2;};
   V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS);o.positionWS=TransformObjectToWorld(a.positionOS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.positionOS=a.positionOS;return o;}
   half4 Frag(V i):SV_Target
   {
    float rim=pow(saturate(1-abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS)))),1.6);
    float flow=.5+.5*sin(i.positionOS.y*9+i.positionOS.x*4-_Clock*_Flow*2);
    float grain=.5+.5*sin(dot(i.positionOS,float3(17.3,21.7,19.1))+sin(i.positionOS.z*15+_Clock)*2);
    float alpha=_Tint.a*(.18+rim*.75)*(.3+flow*.7)*(.6+grain*.4);
    return half4(lerp(_Tint.rgb,_Tint.rgb*float3(.5,1.7,1.1),_Progress)*(1.5+rim*2),alpha);
   }
   ENDHLSL
  }
 }
}
