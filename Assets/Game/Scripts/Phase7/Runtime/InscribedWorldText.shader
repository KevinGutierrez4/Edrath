Shader "Edrath/Veldrath/InscribedWorldText"
{
 Properties{[MainTexture]_MainTex("Font atlas",2D)="white"{} [MainColor]_Color("Tint",Color)=(1,1,1,1)}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent"}
  Pass
  {
   Tags{"LightMode"="SRPDefaultUnlit"} ZTest LEqual ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _MainTex_ST;half4 _Color;
   CBUFFER_END
   struct A{float4 p:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   V Vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.uv=TRANSFORM_TEX(a.uv,_MainTex);o.color=a.color*_Color;return o;}
   half4 Frag(V i):SV_Target{half alpha=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;return half4(i.color.rgb,i.color.a*alpha);}
   ENDHLSL
  }
 }
}
