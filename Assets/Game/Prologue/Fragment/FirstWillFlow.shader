Shader "Edrath/Prologue/FirstWillFlow"
{
    Properties
    {
        [HDR] _BaseColor("Energy",Color)=(1.4,0.12,2.7,1)
        _Intensity("Intensity",Range(0,4))=1
        _FlowTime("Scene time",Float)=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Name "LocalizedEnergy"
            Tags {"LightMode"="UniversalForward"}
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Intensity;
                float _FlowTime;
            CBUFFER_END
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            Varyings Vert(Attributes v)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float front=frac(i.uv.x*.9-_FlowTime*.18);
                half streak=pow(saturate(1-abs(front-.5)*2),5);
                half edge=saturate(1-abs(i.uv.y*2-1));
                half alpha=(.18+streak*.82)*edge*i.color.a;
                return half4(_BaseColor.rgb*i.color.rgb*_Intensity,alpha*_BaseColor.a);
            }
            ENDHLSL
        }
    }
}
