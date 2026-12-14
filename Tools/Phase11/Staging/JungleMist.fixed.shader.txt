Shader "Edrath/Xalkora/Mist"
{
    Properties{_BaseColor("Mist",Color)=(.32,.48,.3,.13)}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;};V vert(A v){V o;o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;return o;}
            half4 frag(V i):SV_Target{float noise=.5+.2*sin(i.world.x*.7+_Time.y*.19)+.2*sin(i.world.z*.5-i.world.x*.2-_Time.y*.12);float edge=sin(i.uv.y*3.14159)*sin(i.uv.x*3.14159);return half4(_BaseColor.rgb,_BaseColor.a*saturate(noise)*edge);}
            ENDHLSL
        }
    }
}

