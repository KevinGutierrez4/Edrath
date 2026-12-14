Shader "Skybox/VeldrathOvercast"
{
    Properties{_Horizon("Horizon",Color)=(.20,.26,.27,1) _Zenith("Zenith",Color)=(.09,.12,.14,1)}
    SubShader
    {
        Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Horizon,_Zenith;
            CBUFFER_END
            struct Attributes{float4 positionOS:POSITION;};
            struct Varyings{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
            Varyings Vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.direction=v.positionOS.xyz;return o;}
            half4 Frag(Varyings i):SV_Target{float t=pow(saturate(normalize(i.direction).y),.65);return half4(lerp(_Horizon.rgb,_Zenith.rgb,t),1);}
            ENDHLSL
        }
    }
}
