Shader "Edrath/Nivoria/NaufragosMist"
{
 Properties{_Tint("Color",Color)=(.2,.7,1,.35) _Power("Radiance",Float)=3 _Clock("Scaled clock",Float)=0 _Rise("Rise",Float)=7 _Speed("Speed",Float)=.12 _Spread("Wind",Float)=1.5}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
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
   float4 _Tint;float _Power,_Clock,_Rise,_Speed,_Spread;
   CBUFFER_END
   struct Attributes{float3 positionOS:POSITION;float3 normalOS:NORMAL;float4 centerSeed:TEXCOORD1;};
   struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float fade:TEXCOORD2;};
   Varyings Vert(Attributes v)
   {
    Varyings o;float seed=v.centerSeed.w,t=_Clock*_Speed,phase=frac(t+seed),fade=pow(saturate(sin(phase*3.14159265)),.6);
    float angle=seed*31+_Clock*.3,s=sin(angle),c=cos(angle);float3 q=v.positionOS-v.centerSeed.xyz;
    q.xz=float2(q.x*c-q.z*s,q.x*s+q.z*c);float3 n=v.normalOS;n.xz=float2(n.x*c-n.z*s,n.x*s+n.z*c);
    float3 p=v.centerSeed.xyz+q*max(.18,fade)+float3(sin(seed*21+t*2)*_Spread,(phase-.5)*_Rise,cos(seed*17+t)*_Spread*.6);
    o.positionCS=TransformObjectToHClip(p);o.positionWS=TransformObjectToWorld(p);o.normalWS=TransformObjectToWorldNormal(n);o.fade=fade;return o;
   }
   half4 Frag(Varyings i):SV_Target
   {
    float center=pow(saturate(abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS)))),1.4);
    float3 p=i.positionWS*.9;float cloud=saturate(.55+.2*sin(p.x*4+sin(p.z*2)+_Clock*.4)+.2*sin(p.z*5-p.y*3+_Clock*.5));
    return half4(_Tint.rgb*_Power,_Tint.a*i.fade*center*cloud);
   }
   ENDHLSL
  }
 }
}
