Shader "Edrath/Combat/AbilitySurface3D"
{
    Properties{_BaseColor("Surface",Color)=(.22,.12,.06,1) _GlowColor("Element",Color)=(.3,.7,.1,1) _Style("Element style",Float)=0 _Fade("Dissipation",Range(0,1))=1 _Clock("Simulation clock",Float)=0}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+5"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"}
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_GlowColor;float _Style,_Fade,_Clock;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;float fog:TEXCOORD3;};
            V vert(A v){V o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            float hash(float3 p){return frac(sin(dot(p,float3(12.9898,78.233,37.719)))*43758.5453);}
            half4 frag(V i):SV_Target
            {
                float grain=hash(floor(i.positionWS*17));clip(i.color.a*_Fade-.035-grain*.9);
                half3 n=normalize(i.normalWS),v=GetWorldSpaceNormalizeViewDir(i.positionWS);Light light=GetMainLight();
                float diffuse=saturate(dot(n,light.direction));float rim=pow(1-saturate(dot(n,v)),3);
                float bark=.58+.42*sin(i.uv.x*66+sin(i.uv.y*19)*2.7);
                float veins=pow(saturate(sin(i.uv.x*35+i.uv.y*9)),18);
                half3 base=_BaseColor.rgb*lerp(.72,1.18,bark)*i.color.rgb;
                half3 col=base*(.42+diffuse*light.color*.72)+_GlowColor.rgb*veins*.16;
                float spec=pow(saturate(dot(n,normalize(light.direction+v))),_Style>2.5?64:18);
                col+=light.color*spec*(_Style>2.5?.48:.1)+_GlowColor.rgb*rim*(_Style>2.5?.34:.055);
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
    }
}
