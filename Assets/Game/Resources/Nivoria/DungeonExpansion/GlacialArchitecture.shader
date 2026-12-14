Shader "Edrath/Nivoria/GlacialArchitecture"
{
    Properties
    {
        _BaseColor("Deep ice",Color)=(.06,.18,.25,1)
        _FrostColor("Rime and trapped air",Color)=(.6,.8,.9,1)
        _SubstrateColor("Buried timber or stone",Color)=(.18,.22,.25,1)
        _IceCoverage("Ice coverage",Range(0,1))=.8
        _Substrate("Substrate: ice / timber / slate",Float)=0
        _Smoothness("Ice polish",Range(0,1))=.55
        _VeinScale("Fracture scale",Float)=1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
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
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor,_FrostColor,_SubstrateColor;
                float _IceCoverage,_Substrate,_Smoothness,_VeinScale,_Cull;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; half fog:TEXCOORD2; };
            float Hash(float3 p) { p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z); }
            float Noise(float3 p) {
                float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+1),f.x),f.y),f.z);
            }
            float Fracture(float2 p) {
                float2 cell=floor(p),f=frac(p);float first=8,second=8;
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++) {
                    float2 o=float2(x,y),v=o+float2(Hash(float3(cell+o,7)),Hash(float3(cell+o,19)))-f;
                    float d=dot(v,v);if(d<first){second=first;first=d;}else second=min(second,d);
                }
                float edge=second-first;return 1-smoothstep(.012,.035+fwidth(edge),edge);
            }
            Varyings Vert(Attributes v) {
                Varyings o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 Frag(Varyings v):SV_Target {
                float3 p=v.positionWS;half3 n=NormalizeNormalPerPixel(v.normalWS);half3 absN=abs(n);
                float2 plane=absN.y>absN.x&&absN.y>absN.z?p.xz:absN.x>absN.z?p.zy:p.xy;
                float cloud=Noise(p*.26)+.3*Noise(p*1.6);
                float2 warped=plane*_VeinScale*.42+float2(Noise(p*.37+11),Noise(p*.37+37))*.9;
                float veins=Fracture(warped)*smoothstep(.48,.72,Noise(p*.53+float3(13,7,29)));
                float trapped=Noise(p*5.3);
                float ice=smoothstep(.22,.78,cloud+_IceCoverage-.55);
                if(_Substrate<.5)ice=1;
                float grain=_Substrate<1.5?Noise(float3(plane.x*.65,plane.y*5.5,p.y*.31))*2-1:Noise(p*2.7)*2-1;
                half3 buried=_SubstrateColor.rgb*(.7+.2*grain+.22*cloud);
                half3 blue=lerp(_BaseColor.rgb,_FrostColor.rgb,.15+.38*saturate(cloud-.24));
                // Opaque mineral depth illusion: veins, cloudy inclusions, directional rime and PBR sheen.
                float rime=smoothstep(.62,.95,cloud+.18*saturate(n.y));
                blue=lerp(blue,_FrostColor.rgb,rime*.7+veins*.18);
                blue+=_FrostColor.rgb*smoothstep(.8,.98,trapped)*.09;
                SurfaceData s=(SurfaceData)0;s.albedo=lerp(buried,blue,ice);s.alpha=1;s.metallic=.025;
                s.smoothness=lerp(.18,_Smoothness,ice)*(1-rime*.65);s.occlusion=1;s.normalTS=half3(0,0,1);
                InputData input=(InputData)0;input.positionWS=p;input.positionCS=v.positionCS;input.normalWS=n;
                input.viewDirectionWS=GetWorldSpaceNormalizeViewDir(p);input.shadowCoord=TransformWorldToShadowCoord(p);
                input.bakedGI=SampleSH(n);input.vertexLighting=VertexLighting(p,n);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.positionCS);input.shadowMask=1;
                half4 result=UniversalFragmentPBR(input,s);result.rgb=MixFog(result.rgb,v.fog);return result;
            }
            ENDHLSL
        }
        UsePass "Edrath/Nivoria/WeatheredProp/ShadowCaster"
        UsePass "Edrath/Nivoria/WeatheredProp/DepthOnly"
    }
}
