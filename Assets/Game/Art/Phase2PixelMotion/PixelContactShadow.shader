Shader "Edrath/Diagnostic/PixelContactShadow"
{
    Properties { _Color("Ink and opacity", Color) = (0.0667, 0.0824, 0.1137, 0.38) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.uv=v.uv; return o; }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=(floor(i.uv*float2(48,32))+.5)/float2(48,32)*2-1;
                float radius=dot(p,p);
                clip(.98-radius);
                half band=radius<.45?1:radius<.73?.65:.3;
                return half4(_Color.rgb,_Color.a*band);
            }
            ENDHLSL
        }
    }
}
