Shader "Edrath/Xalkora/Water"
{
    Properties{_BaseColor("Water",Color)=(.035,.27,.22,.87) _Accent("Reflection",Color)=(.24,.58,.43,1)}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_Accent;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float fog:TEXCOORD2;};
            V vert(A v){V o;v.positionOS.y+=sin(v.positionOS.z*1.6+_Time.y*.9)*.035;o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 frag(V i):SV_Target{float2 p=i.world.xz-float2(5000,0);float ripple=sin(p.y*2.1+p.x*.8+i.world.y*5-_Time.y*1.5+sin(p.x*.6+_Time.y*.2)*.7);float glint=pow(saturate(ripple),32);float foam=pow(saturate(sin(p.y*1.3-p.x*2+i.world.y*3-_Time.y*.7)),30);half3 col=lerp(_BaseColor.rgb,_Accent.rgb,.18+glint*.15)+foam*.025;return half4(MixFog(col,i.fog),_BaseColor.a);}
            ENDHLSL
        }
    }
}
