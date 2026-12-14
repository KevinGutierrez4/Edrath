const fs=require('node:fs');const p='Assets/Game/Scripts/Phase7/Runtime/GroveFinishSurface.shader';let s=fs.readFileSync(p,'utf8');if(s.includes('Name "ShadowCaster"'))throw Error('Shadow pass already authored');
const pass=`
  Pass
  {
   Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float4 _BaseMap_ST;float _WorldScale,_TextureStrength,_TextureSaturation,_Visibility,_Wind,_Cull,_GroveGround,_Wet;
   CBUFFER_END
   float3 _LightDirection;float3 _LightPosition;
   struct SA{float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;};
   float4 ShadowVert(SA a):SV_POSITION
   {
    float3 p=TransformObjectToWorld(a.p.xyz);p.x+=sin(_Time.y*.65+p.x*.23+p.z*.19)*_Wind*a.color.a;
    float3 n=TransformObjectToWorldNormal(a.n);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 light=normalize(_LightPosition-p);
    #else
    float3 light=_LightDirection;
    #endif
    float4 result=TransformWorldToHClip(ApplyShadowBias(p,n,light));
    #if UNITY_REVERSED_Z
    result.z=min(result.z,UNITY_NEAR_CLIP_VALUE*result.w);
    #else
    result.z=max(result.z,UNITY_NEAR_CLIP_VALUE*result.w);
    #endif
    return result;
   }
   half4 ShadowFrag():SV_Target{clip(_Visibility-.02);return 0;}
   ENDHLSL
  }
`;
s=s.replace(/\n }\n}\s*$/,pass+'\n }\n}\n');fs.writeFileSync(p,s);
let test=fs.readFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/GroveFinishJourney.cs','utf8').replace('Finish root toggled only; underlying physical geometry unchanged.','Incremental scenic meshes/effects/spotlights toggled only; forest floor material, ambient and replacement-bank state held fixed. Underlying physical geometry unchanged.');fs.writeFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/GroveFinishJourney.cs',test);
console.log('Dedicated main-light shadow pass prepared; no new shadow maps');
