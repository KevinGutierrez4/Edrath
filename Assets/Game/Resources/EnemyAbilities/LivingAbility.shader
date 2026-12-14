Shader "Edrath/Combat/LivingAbility"
{
    Properties { _Tint("Element",Color)=(1,1,1,1) _Clock("Simulation clock",Float)=0 _Style("Organic / crystal",Float)=0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12"}
        Pass
        {
            Name "Ability"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;float fog:TEXCOORD1;};
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;float _Clock;float _Style;
            CBUFFER_END
            Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 frag(Varyings i):SV_Target
            {
                float ridges=sin(i.uv.x*45+sin(i.uv.y*13+_Clock*1.2)*2-_Clock*2);
                float crystal=pow(saturate(1-abs(frac(i.uv.x*7+i.uv.y*3)-.5)*2),8);
                float vein=lerp(smoothstep(.45,.95,ridges),crystal,step(2.5,_Style));
                float edge=smoothstep(0,.12,i.uv.y)*smoothstep(0,.12,1-i.uv.y);
                half3 col=_Tint.rgb*i.color.rgb*(.55+vein*.65);
                // Organic volumes have bark in the shadow and sap in the fissures, rather than a uniform neon silhouette.
                if(i.color.r<.99)edge=1;
                if(_Style<.5&&i.color.r<.99)col=lerp(half3(.27,.15,.065)*i.color.rgb,_Tint.rgb*.8,pow(vein,5)*.18);
                if(_Style>2.5&&i.color.r<.99)col=lerp(half3(.11,.25,.34),_Tint.rgb,vein*.6)*i.color.rgb;
                return half4(MixFog(col,i.fog),saturate(i.color.a*_Tint.a*edge));
            }
            ENDHLSL
        }
    }
}
