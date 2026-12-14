Shader "Edrath/VeldrathAtmosphere"
{
    Properties { _BaseColor("Color",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes input){Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.uv=input.uv;output.color=input.color*_BaseColor;return output;}
            half4 Frag(Varyings input):SV_Target{float2 q=2*input.uv-1;float a=saturate(1-dot(q,q));a*=a*(0.76+0.16*sin(8*q.x+3*q.y+_Time.y)+0.08*cos(q.x*16-q.y*7));return half4(input.color.rgb,input.color.a*a);}
            ENDHLSL
        }
    }
}

