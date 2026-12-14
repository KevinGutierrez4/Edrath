Shader "Edrath/VeldrathRootContactV2"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite",2D)="white"{}
        _Color("Tint",Color)=(1,1,1,1)
        _Cutoff("Alpha threshold",Range(0,1))=.5
        _WindStrength("Wind displacement metres",Float)=.025
        _WindRate("Wind rate",Float)=.8
        _WindHeight("Sprite height",Float)=1
        _GroundHeights("Physical terrain height samples",2D)="black"{}
        _GroundInfo("Origin XZ and spacing",Vector)=(0,0,4,0)
        _GroundSize("Height sample dimensions",Vector)=(1,1,0,0)
        _GpuBillboard("GPU Y billboard",Float)=0
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" "CanUseSpriteAtlas"="True"}
        Cull Off ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
        TEXTURE2D(_GroundHeights);SAMPLER(sampler_GroundHeights);
        CBUFFER_START(UnityPerMaterial)
        float4 _GroundInfo,_GroundSize;half4 _Color;float _Cutoff,_WindStrength,_WindRate,_WindHeight,_GpuBillboard;
        CBUFFER_END
        float4 _VeldrathViewPosition;
        struct Attributes{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 contact:TEXCOORD1;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 positionWS:TEXCOORD1;float3 normalWS:TEXCOORD2;half4 color:COLOR;half fog:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
        float GroundSample(float2 cell){return SAMPLE_TEXTURE2D_LOD(_GroundHeights,sampler_GroundHeights,(cell+.5)/_GroundSize.xy,0).r;}
        float PhysicalHeight(float2 xz)
        {
            float2 at=(xz-_GroundInfo.xy)/_GroundInfo.z,cell=floor(at),f=frac(at);
            float a=GroundSample(cell),b=GroundSample(cell+float2(0,1)),c=GroundSample(cell+1),d=GroundSample(cell+float2(1,0));
            return f.y>=f.x?(1-f.y)*a+(f.y-f.x)*b+f.x*c:(1-f.x)*a+f.y*c+(f.x-f.y)*d;
        }
        Varyings Vert(Attributes v)
        {
            Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 anchor=TransformObjectToWorld(float3(0,0,0));
            float phase=anchor.x*1.37+anchor.z*.81;
            float weight=saturate(v.positionOS.y/max(.1,_WindHeight));weight*=weight;
            float sway=(sin(_Time.y*_WindRate+phase)+.35*sin(_Time.y*_WindRate*1.83+phase*2.1))*_WindStrength*weight;
            v.positionOS.x+=sway;
            o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.normalWS=TransformObjectToWorldNormal(v.normalOS);
            if(_GpuBillboard>.5)
            {
                float3 toward=_VeldrathViewPosition.xyz-anchor;toward.y=0;toward=dot(toward,toward)>.0001?normalize(toward):float3(0,0,1);
                float3 right=normalize(cross(float3(0,1,0),toward));
                float sx=length(TransformObjectToWorldDir(float3(1,0,0),false)),sy=length(TransformObjectToWorldDir(float3(0,1,0),false));
                o.positionWS=anchor+right*v.positionOS.x*sx+float3(0,v.positionOS.y*sy,0);o.normalWS=toward;
            }
            if(_GpuBillboard>.5)
            {
                // Root contour comes from the original opaque pixels. The terrain lookup uses
                // the same diagonal and samples as the physical continent, in every view.
                float contour=v.contact.x;
                float weight=1-smoothstep(max(.35,contour+.08),2.0,max(0,v.positionOS.y));
                o.positionWS.y+=(PhysicalHeight(o.positionWS.xz)-anchor.y-contour)*weight;
            }
            o.positionCS=TransformWorldToHClip(o.positionWS);
            o.uv=v.uv;o.color=v.color*_Color;o.fog=ComputeFogFactor(o.positionCS.z);return o;
        }
        half4 Cutout(Varyings i){half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;clip(c.a-_Cutoff);return c;}
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Frag(Varyings i):SV_Target
            {
                half4 c=Cutout(i);float3 n=normalize(i.normalWS+float3(0,.6,0));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half diffuse=.25+.75*abs(dot(n,sun.direction));
                half3 light=SampleSH(n)+sun.color*diffuse*sun.distanceAttenuation*sun.shadowAttenuation;
                return half4(MixFog(c.rgb*light,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            half4 FragDepth(Varyings i):SV_Target{Cutout(i);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            half4 FragDepth(Varyings i):SV_Target{Cutout(i);return 0;}
            ENDHLSL
        }
    }
}
