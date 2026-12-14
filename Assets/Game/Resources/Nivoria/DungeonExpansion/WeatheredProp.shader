Shader "Edrath/Nivoria/WeatheredProp"
{
    Properties
    {
        _BaseMap("Original albedo",2D)="white"{}
        _BaseColor("Underlying material tint",Color)=(1,1,1,1)
        [Normal] _BumpMap("Original normal",2D)="bump"{}
        _BumpScale("Normal strength",Range(0,2))=1
        _MetallicGlossMap("Original metal/smoothness",2D)="white"{}
        _FrostColor("Local frost",Color)=(.65,.83,.92,1)
        _Frost("Frost exposure",Range(0,1))=.4
        _GroundY("Floor height",Float)=0
        _FrostHeight("Contact frost height",Float)=1
        _MaterialWarmth("Recover wood and bronze",Range(0,1))=.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor,_FrostColor;
            float _GroundY,_FrostHeight;
            half _Frost,_MaterialWarmth,_BumpScale;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 tangentWS:TEXCOORD2; float2 uv:TEXCOORD3; half fog:TEXCOORD4; };
            Varyings Vert(Attributes v) {
                Varyings o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);VertexNormalInputs n=GetVertexNormalInputs(v.normalOS,v.tangentOS);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;o.tangentWS=half4(n.tangentWS,v.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 Frag(Varyings v):SV_Target {
                half3 n=normalize(v.normalWS);half3 tangent=normalize(v.tangentWS.xyz);half3 bitangent=cross(n,tangent)*v.tangentWS.w;
                half3 normalTS=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,v.uv),_BumpScale);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb*_BaseColor.rgb;
                // Keep original texture detail; remove an excessive cyan cast from exposed wood/bronze.
                half luminance=dot(albedo,half3(.2126,.7152,.0722));
                half3 warm=lerp(albedo, luminance*half3(1.22,1.02,.79),_MaterialWarmth);
                float3 p=v.positionWS;
                half noise=.5+.23*sin(p.x*3.1+p.z*2.7+sin(p.y*4.2))+.16*sin(p.z*7.3-p.x*4.8+p.y*3.1);
                half contact=(1-smoothstep(0,max(.1,_FrostHeight),p.y-_GroundY));
                half upward=smoothstep(.15,.8,n.y);
                half frost=saturate((contact*.52+upward*.65+noise*.33)*_Frost);
                frost*=smoothstep(.14,.76,noise+.12);
                half4 metal=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,v.uv);
                SurfaceData s=(SurfaceData)0;s.albedo=lerp(warm,_FrostColor.rgb*(.82+.18*noise),frost);s.alpha=1;
                s.metallic=metal.r*(1-frost);s.smoothness=lerp(metal.a,.24,frost);s.occlusion=1;s.normalTS=normalTS;
                InputData input=(InputData)0;input.positionWS=p;input.positionCS=v.positionCS;input.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(normalTS,half3x3(tangent,bitangent,n)));
                input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p);input.shadowCoord=TransformWorldToShadowCoord(p);input.bakedGI=SampleSH(input.normalWS);input.vertexLighting=VertexLighting(p,input.normalWS);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.positionCS);input.shadowMask=half4(1,1,1,1);
                half4 result=UniversalFragmentPBR(input,s);result.rgb=MixFog(result.rgb,v.fog);return result;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection,_LightPosition;
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            float4 ShadowVert(A v):SV_POSITION {
                float3 p=TransformObjectToWorld(v.p.xyz);float3 n=TransformObjectToWorldNormal(v.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 light=normalize(_LightPosition-p);
                #else
                    float3 light=_LightDirection;
                #endif
                float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,light));
                #if UNITY_REVERSED_Z
                    clip.z=min(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
                #else
                    clip.z=max(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 ShadowFrag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 DepthFrag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
