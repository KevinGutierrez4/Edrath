Shader "Edrath/Combat/PreviousTexturedSpatialEffects"
{
 Properties { _Tint("Tint",Color)=(1,1,1,1) _Clock("Scaled clock",Float)=0 _Pattern("Enemy identity",Float)=0 _DensityVolume("Authored 3D grain",3D)="white"{} }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE3D(_DensityVolume);SAMPLER(sampler_DensityVolume);
   CBUFFER_START(UnityPerMaterial)
   float4 _Tint;float _Clock;float _Pattern;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
   struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float4 color:COLOR;};
   V Vert(A a){V v;v.world=TransformObjectToWorld(a.positionOS.xyz);v.positionCS=TransformWorldToHClip(v.world);v.normal=TransformObjectToWorldNormal(a.normalOS);v.color=a.color*_Tint;return v;}
   half4 Frag(V v):SV_Target
   {
    float3 n=normalize(v.normal+float3(.00001,.00001,.00001)),eye=GetWorldSpaceNormalizeViewDir(v.world);
    float4 grain=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,v.world*.42+float3(0,_Clock*.035,0));
    float detail=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,v.world*2.1).b;
    float rim=pow(1-saturate(abs(dot(n,eye))),2.4);
    float light=.34+.66*abs(dot(n,normalize(float3(.45,.8,-.32))));
    float ice=step(9.5,_Pattern),sap=1-step(.4,abs(_Pattern-5));
    float organic=(1-ice)*(1-sap);
    float ridges=abs(sin((v.world.y*7+grain.r*5+v.world.z*2)));
    float cracks=1-smoothstep(.025,.115,abs(grain.g-.51));
    float sparks=smoothstep(.78,.96,detail)*(.55+.45*sin(_Clock*5+grain.r*20));
    float surfaceGrain=lerp(.52+grain.r*.9,.65+ridges*.45,organic*.5);
    float3 base=v.color.rgb*surfaceGrain*light;
    float3 edge=lerp(lerp(v.color.rgb,float3(.75,.93,1),ice*.5),float3(1,.7,.25),sap*.4);
    float glow=cracks*(.38+ice*1.15+sap*.5)+rim*(.45+ice*1.25)+sparks*.5;
    float3 color=base+edge*glow;
    return half4(color,saturate(v.color.a*(.84+grain.a*.16)));
   }
   ENDHLSL
  }
 }
}
