Shader "Edrath/AtlasCartography"
{
 Properties{_BaseColor("Tint",Color)=(1,1,1,1)}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
 Cull Back ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
 struct V{float4 p:SV_POSITION;float3 n:TEXCOORD0;float4 c:COLOR;};
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;
 CBUFFER_END
 V vert(A a){V o;o.p=TransformObjectToHClip(a.p.xyz);o.n=TransformObjectToWorldNormal(a.n);o.c=a.c*_BaseColor;return o;}
 half4 frag(V v):SV_Target{half l=.57+.43*saturate(dot(normalize(v.n),normalize(float3(-.5,1,-.35))));return half4(v.c.rgb*l,1);}
 ENDHLSL
 }
 }
}
