Shader "Edrath/Combat/SpellAtlas"
{
    Properties { _MainTex("Original four-element effect atlas",2D)="white"{} _ElementRow("Element row",Float)=0 _Frame("Animation frame",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+13" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;float4 _MainTex_TexelSize;float _ElementRow;float _Frame;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;float fog:TEXCOORD1;};
            V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 SampleCell(float2 uv,float frame)
            {
                float2 origin=float2(frame,3-_ElementRow)*.25;
                float2 inset=_MainTex_TexelSize.xy*1.5;
                return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,origin+inset+uv*(.25-2*inset));
            }
            half4 frag(V i):SV_Target
            {
                float f=clamp(_Frame,0,3);half4 a=SampleCell(i.uv,floor(f)),b=SampleCell(i.uv,min(3,floor(f)+1));
                float blend=frac(f),alpha=lerp(a.a,b.a,blend);
                // Crossfade premultiplied samples, then return straight alpha to avoid dark halos.
                half3 rgb=lerp(a.rgb*a.a,b.rgb*b.a,blend)/max(alpha,.001);
                return half4(MixFog(rgb*.92,i.fog),alpha*i.color.a);
            }
            ENDHLSL
        }
    }
}
