Shader "Edrath/RelicCanopy" {
Properties { _Wake("Wake",Float)=0 _Clock("Clock",Float)=0 }
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
float _Wake, _Clock;
CBUFFER_END
struct V { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float4 c:COLOR; float fog:TEXCOORD1; };
V vert(float3 p:POSITION,float4 c:COLOR){
 V o;
 if(c.a>4){p.y+=.28*sin(_Clock*1.2+p.x*2+p.z)+.25*_Wake;p.x+=.12*cos(_Clock+p.z);c.a=2;}
 o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.pos.z);o.c=c;return o;
}
float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
half4 frag(V i):SV_Target{
 float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
 float3 cell=floor(i.w*float3(14,6,14));
 float grain=hash(cell)*.24+hash(floor(i.w*3))*.23;
 float light=.26+.48*saturate(dot(n,float3(-.47,.73,-.49)))+grain;
 float glow=(.75+.24*sin(_Clock*1.9+i.w.y*1.6+i.w.x)+_Wake*.85)*i.c.a;
 return half4(MixFog(i.c.rgb*(light+glow),i.fog),1);
}
ENDHLSL
}
}
}