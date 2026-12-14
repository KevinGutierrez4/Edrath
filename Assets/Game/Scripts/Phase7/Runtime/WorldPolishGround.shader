Shader "Edrath/WorldPolishGroundBlend"
{
    Properties{_BaseMap("Existing ground texture",2D)="white"{} _BaseColor("Ground colour",Color)=(1,1,1,1) _UVScale("World texture scale",Float)=2.8}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent"}
        Pass
        {
            Name "GroundBlend" Tags{"LightMode"="UniversalForward"}
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;float _UVScale;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;half4 color:COLOR;float fog:TEXCOORD2;};
            V Vert(A a){V o;o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 Frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.positionWS.xz/_UVScale)*_BaseColor*i.color;
                float grain=frac(sin(dot(floor(i.positionWS.xz*3),float2(12.9898,78.233)))*43758.5);c.rgb*=.94+grain*.12;
                InputData d=(InputData)0;d.positionWS=i.positionWS;d.normalWS=normalize(i.normalWS);d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.positionWS);d.shadowCoord=TransformWorldToShadowCoord(i.positionWS);d.bakedGI=SampleSH(d.normalWS);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);d.shadowMask=half4(1,1,1,1);
                SurfaceData s=(SurfaceData)0;s.albedo=c.rgb;s.alpha=c.a;s.occlusion=1;s.smoothness=.04;s.normalTS=half3(0,0,1);
                half4 lit=UniversalFragmentPBR(d,s);return half4(MixFog(lit.rgb,i.fog),c.a);
            }
            ENDHLSL
        }
    }
}
