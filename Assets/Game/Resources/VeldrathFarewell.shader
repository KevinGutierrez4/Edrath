Shader "Edrath/VeldrathFarewell" {
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _Glow("Glow",Color)=(1,1,1,1) _Burn("Ash",Float)=0 _Form("Form",Float)=0 _Silk("Threads",Float)=0 }
 SubShader {
 Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" "DisableBatching"="True"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float _Burn,_Form,_Silk;float4 _Glow;
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 col:COLOR;float3 local:TEXCOORD1;};
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR){V o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.col=c;o.local=p;return o;}
 half4 frag(V i):SV_Target{
 if(_Silk>.5)return half4(i.col.rgb*1.03,i.col.a);
 half4 al=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
 float2 q=floor(i.local.xy*35);
 float noise=frac(sin(dot(q,float2(65.4,91.7)))*314.21);
 float flow=_Form<.5?abs(i.local.x):_Form<1.5?1-saturate(length(i.local.xy)*.6):_Form<2.5?saturate(i.local.y*.55):1-saturate(i.local.y*.45);
 float edge=saturate(flow)*.56+noise*.44+.09-1.16*_Burn;
 clip(edge);
 return half4(lerp(al.rgb,_Glow.rgb*2,1-smoothstep(0,.145,edge)),al.a);
 }
 ENDHLSL
 }
 }
}
