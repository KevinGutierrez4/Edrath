Shader "Edrath/Xalkora/JungleCreature"
{
    Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} _TintColor("Tint",Color)=(1,1,1,1) _ZWrite("Depth write",Float)=1 _ClarityFocus("Player clarity",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _TintColor;float4 _ClarityFocus;
            CBUFFER_END
            struct Input {float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Output {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float3 world:TEXCOORD1;};
            Output Vert(Input i){Output o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.world=TransformObjectToWorld(i.positionOS.xyz);o.uv=i.uv;o.color=i.color;return o;}
            half4 Frag(Output i):SV_Target {half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);clip(c.a-.5h);
                float3 sight=_ClarityFocus.xyz-_WorldSpaceCameraPos;
                float len=max(length(sight),.001);
                float3 ray=sight/len;
                float along=dot(i.world-_WorldSpaceCameraPos,ray);
                float across=length(i.world-_WorldSpaceCameraPos-ray*along);
                float window=(1-smoothstep(.32,.83,across))*step(0,along)*step(along,len+.15)*_ClarityFocus.w;
                uint2 pixel=(uint2)i.positionCS.xy;
                float bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                float threshold=(bayer[(pixel.y%4)*4+pixel.x%4]+.5)/16;
                clip(threshold-window*.8);
                return c*i.color*_TintColor;}
            ENDHLSL
        }
    }
}
