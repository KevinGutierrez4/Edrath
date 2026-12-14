Shader "Edrath/Xalkora/Water"
{
    Properties{_Falling("Falling water",Float)=0 _BaseColor("Water",Color)=(.035,.27,.22,.87) _Accent("Reflection",Color)=(.24,.58,.43,1)}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_Accent;float _Falling;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
            V vert(A v){V o;v.positionOS.y+=sin(v.positionOS.z*1.6+_Time.y*.9)*.035;o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 c=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(c),hash(c+float2(1,0)),f.x),lerp(hash(c+float2(0,1)),hash(c+1),f.x),f.y);}
            half4 frag(V i):SV_Target
            {
                if(_Falling>.5){float n=noise(float2(i.uv.x*16,i.uv.y*3-_Time.y*2));float small=noise(float2(i.uv.x*38,i.uv.y*9-_Time.y*5));float edge=smoothstep(0,.1,i.uv.x)*(1-smoothstep(.9,1,i.uv.x));float splash=smoothstep(.7,1,i.uv.y);return half4(MixFog(lerp(half3(.31,.51,.46),half3(.85,.94,.88),n*.55+small*.25+splash*.2),i.fog),edge*(.7+n*.25));}
                float2 p=i.world.xz-float2(5000,0);float n=noise(p*1.6+float2(_Time.y*.18,-_Time.y*.3));float fine=noise(p*5-float2(0,_Time.y*.45));float sheen=pow(saturate(n*.8+fine*.4),9)*(1-smoothstep(.12,1.4,max(length(ddx(p)),length(ddy(p)))));half3 col=lerp(_BaseColor.rgb,_Accent.rgb,n*.55)+half3(.25,.34,.25)*sheen;return half4(MixFog(col,i.fog),_BaseColor.a);
            }
            ENDHLSL
        }
    }
}
