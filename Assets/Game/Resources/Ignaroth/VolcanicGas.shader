Shader "Edrath/Ignaroth/VolcanicGas"
{
    Properties { _Clock("Regional time", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Clock;
            CBUFFER_END
            struct Input { float4 position:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
            struct Varying { float4 clip:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; half4 color:COLOR; };
            Varying Vert(Input v)
            {
                Varying o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.color=v.color;
                return o;
            }
            half4 Frag(Varying i):SV_Target
            {
                float edge=saturate(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
                float waves=sin(i.world.x*1.6+i.world.z*.8+sin(i.world.y*2-_Clock))*.5+.5;
                return half4(i.color.rgb*(.75+.25*waves),i.color.a*edge*(.45+.55*waves));
            }
            ENDHLSL
        }
    }
}
