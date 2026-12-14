Shader "Edrath/Combat/ArcaneVolume3D"
{
    Properties{_GlowColor("Energy",Color)=(.3,.8,1,1) _Style("Element style",Float)=0 _Fade("Dissipation",Range(0,1))=1 _Clock("Simulation clock",Float)=0}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15"}
        Pass
        {
            Blend SrcAlpha One ZWrite Off ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _GlowColor;float _Style,_Fade,_Clock;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;float fog:TEXCOORD3;};
            V vert(A v){V o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
            half4 frag(V i):SV_Target
            {
                float2 p=i.uv*float2(13,6);p.y-=_Clock*.7;
                float streak=sin(p.x*3.14159+sin(p.y*2.7)*1.3);
                float cross=sin(p.y*5+sin(p.x*1.8)*2);
                float cracks=smoothstep(.7,.97,max(streak,cross));
                float rim=pow(1-abs(dot(normalize(i.normalWS),GetWorldSpaceNormalizeViewDir(i.positionWS))),2);
                float dissolve=smoothstep(0,.22,_Fade-(sin(p.x*2+p.y)*.5+.5)*.75);
                float envelope=smoothstep(0,.08,i.uv.y)*smoothstep(0,.15,1-i.uv.y);
                float alpha=(cracks*.32+rim*.08)*dissolve*envelope*i.color.a*_Fade;
                float breathing=1+.12*sin(_Clock*3.2+i.uv.y*4);
                return half4(MixFog(_GlowColor.rgb*(.85+cracks*.8)*breathing,i.fog),alpha);
            }
            ENDHLSL
        }
    }
}
