Shader "Edrath/PilgrimMasonry" {
Properties { _Region("Region",Float)=1 }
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
float _Region;
CBUFFER_END
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float fog:TEXCOORD1;};
V vert(float3 p:POSITION){V o;o.w=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.pos.z);return o;}
float h(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y);}
half4 frag(V i):SV_Target{
 float3 n=abs(normalize(cross(ddy(i.w),ddx(i.w))));
 bool floorPlane=n.y>.7;
 float2 uv=floorPlane?i.w.xz:float2(n.x>.6?i.w.z:i.w.x,i.w.y);
 float2 q=floor(uv*27)/27;
 float moss=noise(q*.37)*.6+noise(q*1.5)*.24+noise(q*5)*.16;
 float2 tile=q*(floorPlane?float2(.76,1.14):float2(.7,1.65))+.064*noise(q*3);
 tile.x+=.5*fmod(floor(tile.y),2);
 float2 edge=min(frac(tile),1-frac(tile));
 float joint=min(edge.x,edge.y);
 float grain=h(q)*.19+noise(q*9)*.25;
 float3 rock=_Region==3?float3(.067,.057,.078):_Region==4?float3(.062,.087,.088):float3(.1,.078,.052);
 float3 lichen=_Region==3?float3(.105,.045,.117):float3(.046,.082,.021);
 float3 albedo=lerp(rock,lichen,smoothstep(.47,.72,moss));
 float lamp=.57+.24*cos(i.w.x*.84)*cos(i.w.z*.71)+.19*noise(q*.56);
 float3 col=albedo*(.48+grain+h(floor(tile))*.34)*(.18+.82*smoothstep(.006,.055,joint));
 if(_Region==2)col=lerp(float3(.104,.064,.033),float3(.028,.069,.024),smoothstep(.3,.7,moss))*(.36+grain+noise(q*3)*.48);

 if(!floorPlane && _Region!=2){
    float strata=frac((i.w.y+.12)*.31);
    lamp*=.68+.32*smoothstep(.015,.11,strata);
    col+=float3(.024,.017,.011)*(1-smoothstep(.04,.052,strata));
 }
 if(_Region==2){
    float3 fern=float3(.021,.070,.012);
    col=lerp(col,fern,.56*smoothstep(.12,1.55,i.w.y));
    col*=.75+.42*noise(q*12)+.19*sin(4*q.x+noise(q)*10);
 }
 if(_Region==3){
    float vein=abs(noise(i.w.xz*.58+noise(q*3)*.12)-.5);
    col+=float3(.103,.031,.125)*(1-smoothstep(.001,.022,vein))*smoothstep(.44,.73,moss);
 }
 if(_Region==4&&floorPlane){
   float path=abs(abs(i.w.x-320)-2.8);
   col+=float3(.066,.172,.165)*(1-smoothstep(.021,.065,path))*step(.26,moss);
   float r=length(float2(i.w.x-320,i.w.z-76));
   col+=float3(.08,.182,.15)*step(.966,cos(r*2.1))*(1-smoothstep(8,15,r));
 }
 return half4(MixFog(col*lamp*(floorPlane?1:.73)*(.76+.4*moss),i.fog),1);
}
ENDHLSL
}
}
}