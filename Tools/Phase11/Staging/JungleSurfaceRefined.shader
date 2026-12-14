Shader "Edrath/Xalkora/Surface"
{
    Properties{_BaseColor("Base",Color)=(.12,.3,.1,1) _Accent("Accent",Color)=(.28,.48,.12,1) _Kind("Surface kind",Float)=0 _Emission("Glow",Float)=0}
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags{"LightMode"="UniversalForward"} Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_Accent;float _Kind,_Emission;
            CBUFFER_END
            float4 _XalkoraPlayer;
            struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;float fog:TEXCOORD3;};
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p){float2 tile=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(tile),hash(tile+float2(1,0)),f.x),lerp(hash(tile+float2(0,1)),hash(tile+1),f.x),f.y);}
            V vert(A v)
            {
                V o;if(_Kind>.5&&_Kind<1.5)v.positionOS.x+=sin(_Time.y*1.25+v.positionOS.z*.8+v.positionOS.x*.7)*.07*v.uv.y*v.uv.y;
                o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.color=v.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 ground=i.world.xz-float2(5000,0);float patch=noise(ground*.22)*.55+noise(ground*1.1)*.3+noise(ground*6)*.15;half3 base=lerp(_BaseColor.rgb,_Accent.rgb,patch)*(.88+noise(ground*13)*.14);float emissiveMask=1;
                if(_Kind<.5){float litter=smoothstep(.7,.86,noise(ground*3))*smoothstep(.55,.8,noise(ground*.8));base=lerp(base,half3(.16,.105,.035),litter*.55);base=lerp(base,half3(.22,.16,.075)*(.8+patch*.3),i.color.r*.82);}
                else if(_Kind<1.5)
                {
                    float spine=1-smoothstep(.01,.035,abs(i.uv.x-.5));float veins=pow(saturate(cos((i.uv.y*11+abs(i.uv.x-.5)*5)*6.283)),20);base=lerp(_BaseColor.rgb,_Accent.rgb,i.uv.y*.5+veins*.15+spine*.2);
                    float cut=smoothstep(1.4,2.6,length(i.world.xz-_XalkoraPlayer.xz));if(i.world.y>_XalkoraPlayer.y+3)clip(cut-hash(floor(i.world.xz*25)));
                }
                else if(_Kind<2.5){float2 cells=i.uv*float2(14,5);float spots=1-smoothstep(.1,.2,length(frac(cells)-.5));base=lerp(base,_Accent.rgb,spots*.5);emissiveMask=.18+smoothstep(.7,.98,i.uv.y)*.6+spots*.35;}
                else if(_Kind<3.5){float ridges=pow(saturate(sin(i.world.y*.7+ground.x*12+ground.y*9)),12);base=lerp(_BaseColor.rgb,_Accent.rgb,patch*.38+ridges*.18);}
                Light light=GetMainLight(TransformWorldToShadowCoord(i.world));float diffuse=saturate(dot(normalize(i.normal),light.direction));half3 col=base*(.25+diffuse*light.color*lerp(.1,.92,light.shadowAttenuation));col+=_Accent.rgb*_Emission*emissiveMask*(.85+sin(_Time.y*.7+i.world.x)*.12);
                                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData=(InputData)0;inputData.positionWS=i.world;inputData.normalWS=normalize(i.normal);inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light localLight=GetAdditionalLight(lightIndex,i.world);col+=base*localLight.color*localLight.distanceAttenuation*saturate(dot(inputData.normalWS,localLight.direction))*.8;
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

