Shader "Edrath/ForestGates" {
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
 if(c.a>5.5){p.x+=.56*sin(_Clock*1.65+p.y);p.y+=.25*cos(_Clock*1.4+p.z*2);c.a=1.1;}
 else if(c.a>4){p.y+=.28*sin(_Clock*1.2+p.x*2+p.z)+.25*_Wake;p.x+=.12*cos(_Clock+p.z);c.a=2;}
 o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.pos.z);o.c=c;return o;
}
float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
half4 frag(V i):SV_Target{
 float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
 float3 cell=floor(i.w*float3(14,6,14));
 float grain=hash(cell)*.24+hash(floor(i.w*3))*.23;
 float light=.26+.48*saturate(dot(n,float3(-.47,.73,-.49)))+grain;
 float glow=(.75+.24*sin(_Clock*1.9+i.w.y*1.6+i.w.x)+_Wake*.85)*i.c.a;
 
 float3 rgb=i.c.rgb;
 if(i.c.a<.01){
    float2 surface=float2(abs(n.x)>.68?i.w.z:i.w.x,i.w.y);
    float2 p=floor(surface*24)/24;
    float damp=hash(floor(i.w*1.35))*.22+hash(cell)*.32+.31*sin(p.x*2.16+p.y+.6*sin(p.y*2))+.23*cos(p.y*1.43);
    if(rgb.r>0.095&&rgb.b>0.06&&abs(n.y)<.45){
        float2 brick=p*float2(.82,1.74);
        brick.x+=.5*fmod(floor(brick.y),2);
        float2 edge=min(frac(brick),1-frac(brick));
        light*=.47+.53*smoothstep(.008,.073,min(edge.x,edge.y));
        light*=.71+.39*hash(float3(floor(brick),0));
    }else if(rgb.r>.017&&rgb.g>.013){
        float stripe=sin(p.x*23+sin(3*p.y+p.x*2)*1.3+sin(7*p.x));
        light*=.74+.2*stripe+.16*hash(cell*4);
    }
    rgb=lerp(rgb,float3(.051,.071,.016),smoothstep(.47,.81,damp)*.58);
 }
 return half4(MixFog(rgb*(light+glow),i.fog),1);
}
ENDHLSL
}
}
}