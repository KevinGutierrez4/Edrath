Shader "Edrath/Nivoria/FrostSprite"
{
    Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} }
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
            struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Output {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            Output Vert(Input i){Output o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv;o.color=i.color;return o;}
            half4 Frag(Output i):SV_Target
            {
                half4 sample=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);half luminance=dot(sample.rgb,half3(.299,.587,.114));
                return half4(lerp(half3(.06,.13,.20),half3(.86,.96,1),saturate(luminance*1.8)),sample.a)*i.color;
            }
            ENDHLSL
        }
    }
}
