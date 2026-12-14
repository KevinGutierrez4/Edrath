Shader "Edrath/Nivoria/RegionalSprite"
{
    Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} [PerRendererData] _SilhouetteMask("Silhouette IDs",2D)="black"{} [PerRendererData] _SilhouetteId("Silhouette",Float)=0 }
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
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_SilhouetteMask);SAMPLER(sampler_SilhouetteMask);
            float _SilhouetteId;
            struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Output {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            Output Vert(Input i){Output o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv;o.color=i.color;return o;}
            half4 Frag(Output i):SV_Target
            {
                half4 sample=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                clip(sample.a-.04h); // Discard the generated matte, preserve actual sprite colours.
                if(_SilhouetteId>.5){float2 label=SAMPLE_TEXTURE2D(_SilhouetteMask,sampler_SilhouetteMask,i.uv).rg;float id=round(label.r*255)+round(label.g*255)*256;clip(.5-abs(id-_SilhouetteId));}
                return sample*i.color;
            }
            ENDHLSL
        }
    }
}
