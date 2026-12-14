Shader "Edrath/VeldrathRiverWater"
{
    Properties
    {
        _DeepColor("Dark river",Color)=(.035,.115,.12,1)
        _FoamColor("Muted foam",Color)=(.28,.39,.37,1)
        _FlowSpeed("Flow metres per second",Float)=.65
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
        Pass
        {
            Name "RiverForward" Tags{"LightMode"="UniversalForward"}
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor,_FoamColor;float _FlowSpeed;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
            V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.uv=a.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 Frag(V i):SV_Target
            {
                // UV.x follows each drainage arm; UV.y crosses the 8m channel.
                float t=_Time.y*_FlowSpeed;
                float2 p=floor(float2(i.uv.x-t,i.uv.y*8)*12)/12;
                float ripple=sin(p.x*7+p.y*2)*sin(p.x*1.3-p.y*8);
                float edge=smoothstep(.34,.49,abs(i.uv.y-.5));
                float streak=step(.84,sin((p.x-t*.15)*2+p.y*9))*(.06+edge*.28);
                half3 color=lerp(_DeepColor.rgb,_FoamColor.rgb,saturate(edge*.42+streak+ripple*.045));
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
