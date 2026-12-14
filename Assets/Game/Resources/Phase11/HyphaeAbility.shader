Shader "Edrath/Xalkora/HyphaeAbility"
{
 Properties { _Clock("Scaled time",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Clock;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
   struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;};
   V Vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;return o;}
   half4 Frag(V i):SV_Target
   {
    float3 n=normalize(i.normal+float3(.00001,0,0)),v=GetWorldSpaceNormalizeViewDir(i.world);
    float grain=sin(dot(i.world,float3(8,3,7))+sin(dot(i.world,float3(2,8,-3)))*2);
    float veins=pow(saturate(.5+.5*sin(i.world.y*19+i.world.x*4+grain*3)),14);
    float sap=.7+.3*sin(_Clock*2.1-i.world.y*3+grain);
    float rim=pow(saturate(1-abs(dot(n,v))),2.4);
    float key=.42+.58*abs(dot(n,normalize(float3(.4,.8,-.3))));
    float3 c=i.color.rgb*(key*(.85+grain*.1)+veins*.4*sap)+i.color.rgb*rim*.5;
    return half4(c,i.color.a);
   }
   ENDHLSL
  }
 }
}
