Shader "Edrath/Combat/MaterialContactFilaments"
{
 Properties { _Clock("Scaled presentation clock",Float)=0 _ClarityFocus("Player clarity",Vector)=(0,0,0,0) }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20"}
  Pass
  {
   Blend One OneMinusSrcAlpha
   ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Clock;
   float4 _ClarityFocus;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;};
   V Vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.uv=a.uv;o.color=a.color;return o;}
   float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
   half4 Frag(V i):SV_Target
   {
    float3 normal=normalize(i.normal+float3(.0001,0,0));float rim=pow(1-saturate(abs(dot(normal,GetWorldSpaceNormalizeViewDir(i.world)))),2);
    float groove=smoothstep(.55,.97,sin(i.uv.x*9.42-i.uv.y*3.14-_Clock*2)*.5+.5);
    float facet=saturate(dot(normal,normalize(float3(-.37,.85,.38)))*.5+.5);
    float alpha=saturate(i.color.a*(.58+.24*facet+.18*rim));
    float3 sight=_ClarityFocus.xyz-_WorldSpaceCameraPos;
    float distanceToFocus=max(length(sight),.001);
    float3 ray=sight/distanceToFocus;
    float along=dot(i.world-_WorldSpaceCameraPos,ray);
    float side=length((i.world-_WorldSpaceCameraPos)-ray*along);
    float foreground=step(0,along)*step(along,distanceToFocus+.22);
    float clear=(1-smoothstep(.22,.8,side))*foreground*saturate(_ClarityFocus.w);
    alpha*=lerp(1,.38,clear);
    half3 pigment=i.color.rgb*(.75+.51*facet+.36*rim+.22*groove);
    return half4(pigment*alpha,alpha*.71);
   }
   ENDHLSL
  }
 }
}
