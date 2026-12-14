Shader "Edrath/Xalkora/Sky"
{
    Properties{_Top("Upper canopy sky",Color)=(.12,.26,.24,1) _Horizon("Humid horizon",Color)=(.34,.46,.34,1)}
    SubShader
    {
        Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Top,_Horizon;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
            V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.direction=i.positionOS.xyz;return o;}
            half4 frag(V i):SV_Target{float3 d=normalize(i.direction);float height=saturate(d.y*.8+.2);float cloud=pow(saturate(.5+.5*sin(d.x*15+sin(d.z*18)*1.4)),5)*smoothstep(.1,.5,d.y);return half4(lerp(_Horizon.rgb,_Top.rgb,sqrt(height))+cloud*.055,1);}
            ENDHLSL
        }
    }
}
