Shader "Edrath/Diagnostics/VeldrathProjectedAlphaLayers"
{
    Properties{[PerRendererData]_MainTex("Alpha mask",2D)="white"{} _GpuBillboard("GPU Y billboard",Float)=0 _WindStrength("Wind",Float)=.025 _WindRate("Rate",Float)=.8 _WindHeight("Height",Float)=1}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            Cull Off ZWrite Off ZTest Always Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _GpuBillboard,_WindStrength,_WindRate,_WindHeight;
            CBUFFER_END
            float4 _VeldrathViewPosition;
            struct A{float4 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
            V Vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v);V o;float3 anchor=TransformObjectToWorld(float3(0,0,0));float phase=anchor.x*1.37+anchor.z*.81;float w=saturate(v.p.y/max(.1,_WindHeight));w*=w;
                v.p.x+=(sin(_Time.y*_WindRate+phase)+.35*sin(_Time.y*_WindRate*1.83+phase*2.1))*_WindStrength*w;
                float3 p=TransformObjectToWorld(v.p.xyz);
                if(_GpuBillboard>.5){float3 toward=_VeldrathViewPosition.xyz-anchor;toward.y=0;toward=dot(toward,toward)>.0001?normalize(toward):float3(0,0,1);float3 right=normalize(cross(float3(0,1,0),toward));float sx=length(TransformObjectToWorldDir(float3(1,0,0),false)),sy=length(TransformObjectToWorldDir(float3(0,1,0),false));p=anchor+right*v.p.x*sx+float3(0,v.p.y*sy,0);}
                o.p=TransformWorldToHClip(p);o.uv=v.uv;return o;
            }
            half4 Frag(V i):SV_Target{clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-.5);return half4(.0625,0,0,0);}
            ENDHLSL
        }
    }
}
