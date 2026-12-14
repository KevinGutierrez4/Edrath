Shader "Edrath/Ignaroth/ThermalPlume"
{
    Properties { _Clock("Regional time", Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Clock;
            CBUFFER_END
            struct Vertex { float4 position:POSITION; };
            struct Fragment { float4 clip:SV_POSITION; float3 local:TEXCOORD0; };
            Fragment vert(Vertex input)
            {
                Fragment o;
                o.local=input.position.xyz;
                o.clip=TransformObjectToHClip(input.position.xyz);
                return o;
            }
            half4 frag(Fragment input):SV_Target
            {
                float y=input.local.y;
                float plume=saturate(1-length(input.local.xz)/(1.0+y*.15))*saturate(y*2)*saturate(1-y/4);
                float wave=sin(y*5-_Clock*3+sin(input.local.x*3+_Clock));
                float2 uv=GetNormalizedScreenSpaceUV(input.clip);
                half3 col=SampleSceneColor(saturate(uv+float2(wave,.25*cos(y*4-_Clock))*plume*.004));
                // A warm wisp remains visible on quality tiers without an opaque texture.
                return half4(col+half3(.18,.065,.012),plume*.32);
            }
            ENDHLSL
        }
    }
}
