Shader "Edrath/Nivoria/FrozenSurface"
{
    Properties
    {
        [MainColor] _BaseColor("Base",Color)=(.7,.8,.85,1)
        _SurfaceKind("Snow / ice / stone / timber",Float)=0
        _AtlasCell("Atlas cell",Float)=0
        _PaintBlend("Texture blend",Float)=.72
        _TerrainTracks("Atlas terrain tracks",Float)=0
        _BaseMap("Shadow texture",2D)="white"{}
        _Cutoff("Cutoff",Float)=.5
        _Cull("Cull",Float)=2
        _SurfaceAtlas("Regional atlas",2D)="white"{}
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;float _SurfaceKind;float _AtlasCell;float _PaintBlend;float _TerrainTracks;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_SurfaceAtlas);SAMPLER(sampler_SurfaceAtlas);
            struct Input {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
            struct Output {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half fog:TEXCOORD2;half track:TEXCOORD3;};
            Output Vert(Input i){Output o;VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(i.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);o.track=i.color.r;return o;}
            float Hash(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x*p.y);}
            float Grain(float2 p){float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);}
            half3 Atlas(float2 plane,float cell){float2 scale=float2(.23/4,.23/2);float2 uv=(float2(fmod(cell,4),1-floor(cell/4))+lerp(float2(.04,.04),float2(.96,.96),frac(plane*.25)))/float2(4,2);return SAMPLE_TEXTURE2D_GRAD(_SurfaceAtlas,sampler_SurfaceAtlas,uv,ddx(plane)*scale,ddy(plane)*scale).rgb;}
            half4 Frag(Output i):SV_Target
            {
                float3 p=i.positionWS;half3 n=normalize(i.normalWS);half grain=Grain((p.xz-float2(1500,0)+p.yy*.31)*5);
                half variation=.95+grain*.07;half3 color=_BaseColor.rgb;
                float3 weights=pow(abs(n),4);weights/=max(.001,weights.x+weights.y+weights.z);
                float cell=clamp(floor(_AtlasCell),0,7);
                float broad=Grain(p.xz*.027);half3 painted=(Atlas(p.zy,cell)*weights.x+Atlas(p.xz,cell)*weights.y+Atlas(p.xy,cell)*weights.z);
                half3 rotated=(Atlas(float2(-p.z,p.y)+13.7,cell)*weights.x+Atlas(float2(-p.z,p.x)+13.7,cell)*weights.y+Atlas(float2(-p.y,p.x)+13.7,cell)*weights.z);
                painted=lerp(painted,rotated,smoothstep(.25,.75,broad)*.45);
                color=lerp(color,painted*.88,_SurfaceKind<.5?min(_PaintBlend,.16):_PaintBlend);
                if(_SurfaceKind<.5&&_TerrainTracks>.5){color*=1-saturate(i.track)*saturate(n.y)*.32;}
                if(_SurfaceKind<.5){float dune=sin(p.x*3.2+sin(p.z*.37)*2+p.z*.25);variation+=dune*.035;}
                else if(_SurfaceKind<1.5){float seam=abs(sin(p.y*3.5+p.x*.15+sin(p.z*.19)));variation*=.82+.18*smoothstep(.03,.16,seam);color=lerp(color,half3(.52,.72,.81),pow(saturate(n.y),4)*.16);}
                else if(_SurfaceKind<2.5){float layer=sin(p.y*9+sin(p.x*.9+p.z*.5));variation*=.88+.12*smoothstep(-.85,-.45,layer);}
                else{float grainLine=sin(p.y*34+sin(p.x*2+p.z)*2);variation*=.83+.17*smoothstep(-.8,-.25,grainLine);}
                Light main=GetMainLight(TransformWorldToShadowCoord(p));half3 lighting=SampleSH(n)*.6+main.color*(.25+.75*saturate(dot(n,main.direction)))*lerp(.4,1,main.shadowAttenuation);
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData=(InputData)0;inputData.positionWS=p;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                uint count=GetAdditionalLightsCount();LIGHT_LOOP_BEGIN(count)
                Light sceneLight=GetAdditionalLight(lightIndex,p);lighting+=sceneLight.color*saturate(dot(n,sceneLight.direction))*sceneLight.distanceAttenuation;
                LIGHT_LOOP_END
                #endif
                half3 result=color*variation*max(lighting,half3(.3,.32,.35));
                if(_SurfaceKind>.5&&_SurfaceKind<1.5){half3 h=normalize(main.direction+GetWorldSpaceNormalizeViewDir(p));result+=pow(saturate(dot(n,h)),64)*.12*main.color*main.shadowAttenuation;}
                return half4(MixFog(result,i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "NivoriaShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;float3 _LightPosition;
            float4 ShadowVert(float4 positionOS:POSITION,float3 normalOS:NORMAL):SV_POSITION
            {
                float3 p=TransformObjectToWorld(positionOS.xyz),n=TransformObjectToWorldNormal(normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDir=normalize(_LightPosition-p);
                #else
                float3 lightDir=_LightDirection;
                #endif
                float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,lightDir));
                #if UNITY_REVERSED_Z
                clip.z=min(clip.z,UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z=max(clip.z,UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 ShadowFrag():SV_TARGET{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "NivoriaDepthOnly"
            Tags {"LightMode"="DepthOnly"}
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float4 positionOS:POSITION):SV_POSITION{return TransformObjectToHClip(positionOS.xyz);}
            half4 DepthFrag():SV_TARGET{return 0;}
            ENDHLSL
        }
    }
}
