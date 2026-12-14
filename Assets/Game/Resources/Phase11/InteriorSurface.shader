Shader "Edrath/Xalkora/Interior"
{
 Properties{_BaseMap("Surface",2D)="white"{} _BaseColor("Base",Color)=(.12,.16,.1,1) _Accent("Accent",Color)=(.25,.65,.3,1) _Kind("Bark resin mycelium stone",Float)=0 _Glow("Bioluminescence",Float)=0 _Wetness("Wet sheen",Range(0,1))=.3}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass{Tags{"LightMode"="UniversalForward"} Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Assets/Game/Resources/Phase11/VisibilityClip.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor,_Accent;float _Kind,_Glow,_Wetness;
 CBUFFER_END
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
 struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float fog:TEXCOORD3;};
 float h(float3 p){return frac(sin(dot(p,float3(17.13,51.79,33.37)))*43758.5453);}
 float noise(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(h(i),h(i+float3(1,0,0)),f.x),lerp(h(i+float3(0,1,0)),h(i+float3(1,1,0)),f.x),f.y),lerp(lerp(h(i+float3(0,0,1)),h(i+float3(1,0,1)),f.x),lerp(h(i+float3(0,1,1)),h(i+1),f.x),f.y),f.z);}
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.uv=a.uv;o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V v):SV_Target{
 XalkoraVisibilityClip(v.w);
 float3 p=v.w-float3(5000,0,0),n=normalize(v.n),weights=pow(abs(n),4);weights/=max(.001,weights.x+weights.y+weights.z);
 half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.yz*.28).rgb*weights.x+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz*.28).rgb*weights.y+SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xy*.28).rgb*weights.z;
 float patch=noise(p*.7),fine=noise(p*7),pulse=.76+.24*sin(_Time.y*.8+p.y*.6+p.x*.17);float vein=0;
 half3 base=lerp(_BaseColor.rgb,tex*_BaseColor.rgb*3,.6)*(.72+patch*.4);
 if(_Kind<.5){vein=pow(saturate(sin(p.y*1.8+noise(p*.4)*8+p.x*4)),18);base*=.6+.4*noise(p*float3(9,.7,9));}
 else if(_Kind<1.5){vein=pow(saturate(1-abs(noise(p*1.4)-.5)*9),4);base=lerp(base,_Accent.rgb,vein*.12);}
 else if(_Kind<2.5){vein=pow(saturate(sin(p.x*4+noise(p*.8)*9)*sin(p.z*3+p.y)),14);base=lerp(base,_Accent.rgb,vein*.2);}
 else{float2 block=p.xz*.5;float seam=min(min(frac(block.x),1-frac(block.x)),min(frac(block.y),1-frac(block.y)));base*=lerp(.45,1,smoothstep(.015,.07,seam));vein=pow(saturate(1-abs(noise(p*.9)-.45)*16),5);}
 Light sun=GetMainLight(TransformWorldToShadowCoord(v.w));half3 light=half3(.16,.19,.17)+SampleSH(n)*.5+sun.color*saturate(dot(n,sun.direction))*sun.shadowAttenuation;
 #if defined(_ADDITIONAL_LIGHTS)
 InputData inputData=(InputData)0;inputData.positionWS=v.w;inputData.normalWS=n;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.p);uint pixelLightCount=GetAdditionalLightsCount();
 LIGHT_LOOP_BEGIN(pixelLightCount)
 Light lamp=GetAdditionalLight(lightIndex,v.w);light+=lamp.color*lamp.distanceAttenuation*(.18+.82*saturate(dot(n,lamp.direction)));
 LIGHT_LOOP_END
 #endif
 float fresnel=pow(1-saturate(dot(n,normalize(_WorldSpaceCameraPos-v.w))),4);
 half3 col=base*light+_Accent.rgb*_Glow*(.04+vein*.9)*pulse+_Accent.rgb*fresnel*_Wetness*.11;
 return half4(MixFog(col,v.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
