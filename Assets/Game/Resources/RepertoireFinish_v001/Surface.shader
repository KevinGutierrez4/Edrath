Shader "Edrath/Combat/TexturedSpatialEffects"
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
    float3 flow=float3(sin(_Clock*.47),_Clock*.025,cos(_Clock*.31))*.09;
    float4 coarse=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,v.world*.28+flow);
    float3 warped=v.world*.65+(coarse.rgb-.5)*.32;
    float4 grain=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,warped);
    float4 fine=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,v.world*3.1-flow*2);
    float4 middle=SAMPLE_TEXTURE3D(_DensityVolume,sampler_DensityVolume,v.world*1.35+(grain.brg-.5)*.12);
    float detail=fine.b*.65+middle.r*.35;
    float3 microNormal=normalize(n+(fine.rgb-.5)*.22);
    float3 key=normalize(float3(.45,.8,-.32)),halfway=normalize(key+eye);
    float rim=pow(1-saturate(abs(dot(n,eye))),2.1);
    float light=.28+.72*abs(dot(microNormal,key));
    float ice=step(9.5,_Pattern),sap=1-step(.4,abs(_Pattern-5));
    float organic=(1-ice)*(1-sap);
    float ridges=abs(sin(v.world.y*10+grain.r*7+v.world.z*3));
    float veins=1-smoothstep(.015,.065,abs(grain.g+middle.b*.15-.57));
    float innerVeins=1-smoothstep(.01,.035,abs(middle.g-.48));
    float pulse=.78+.22*sin(_Clock*2.4-grain.r*8);
    float sparks=smoothstep(.67,.85,detail)*pulse;
    float surfaceGrain=.38+coarse.r*.48+detail*.3+organic*ridges*.22;
    float3 deep=lerp(v.color.rgb*.32,v.color.rgb*float3(.22,.53,.85),ice);
    float3 body=lerp(deep,v.color.rgb,saturate(surfaceGrain));
    float3 edge=lerp(lerp(v.color.rgb,float3(.48,.85,1),ice*.6),float3(1,.56,.12),sap*.65);
    float specular=pow(saturate(abs(dot(microNormal,halfway))),lerp(20,70,ice));
    float glow=veins*(.32+ice*.85+sap*.55)*pulse+innerVeins*.15+rim*(.5+ice*.7)+sparks*.32;
    float3 color=body*light+edge*glow+float3(.72,.91,1)*specular*(.12+ice*.75+sap*.2);
    // Opaque cores retain their silhouettes; only fading fragments erode into grain.
    float dissolve=smoothstep((1-v.color.a)*.8-.12,(1-v.color.a)*.8+.12,grain.a);
    float opacity=v.color.a*lerp(dissolve,1,step(.98,v.color.a));
    return half4(color,saturate(opacity));
   }
   ENDHLSL
  }
 }
}
