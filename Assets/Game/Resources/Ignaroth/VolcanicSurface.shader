Shader "Edrath/Ignaroth/VolcanicSurface"
{
 Properties{_WallStyle("Dungeon wall atlas quadrant",Float)=-1 _WallAtlas("Dungeon wall albedo",2D)="white"{} _Interior("Interior mineral detail",Float)=0 _Sea("Offshore water",Float)=0 _River("Flowing lava channel",Float)=0 _BasaltDetail("Volcanic mineral detail",2D)="gray"{} _Scoria("Stratified scoria",2D)="white"{} _BaseColor("Basalt / ash",Color)=(.15,.12,.1,1) _Heat("Molten fraction",Range(0,1))=0 _Clock("Owned clock",Float)=0 _Terrain("Terrain road blend",Float)=0}
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass{
 Name "ForwardLit" Tags{"LightMode"="UniversalForwardOnly"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
 TEXTURE2D(_Scoria); SAMPLER(sampler_Scoria);
 TEXTURE2D(_BasaltDetail); SAMPLER(sampler_BasaltDetail);
 TEXTURE2D(_WallAtlas); SAMPLER(sampler_WallAtlas);
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;float _Heat,_Clock,_Terrain,_Sea,_River,_Interior,_WallStyle;
 CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;float4 color:COLOR;};struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half fog:TEXCOORD2;half road:TEXCOORD3;half channel:TEXCOORD4;half river:TEXCOORD5;};
 V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);o.p=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(p.positionCS.z);o.road=a.color.r*_Terrain;o.channel=a.color.g*_Terrain;o.river=a.color.b;return o;}
 float Hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
 float Noise(float3 p){float3 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(Hash(a),Hash(a+float3(1,0,0)),f.x),lerp(Hash(a+float3(0,1,0)),Hash(a+float3(1,1,0)),f.x),f.y),lerp(lerp(Hash(a+float3(0,0,1)),Hash(a+float3(1,0,1)),f.x),lerp(Hash(a+float3(0,1,1)),Hash(a+1),f.x),f.y),f.z);}
 half3 Wall(float2 uv){float2 quadrant=float2(fmod(_WallStyle,2),1-floor(_WallStyle*.5))*.5;return SAMPLE_TEXTURE2D(_WallAtlas,sampler_WallAtlas,quadrant+(.003+frac(uv)*.494)).rgb;}
 half4 Frag(V v):SV_Target{
 float3 world=v.world;float3 p=world-float3(10000,0,0);half3 n=NormalizeNormalPerPixel(v.normal);
 float grain=Noise(p*3.2),broad=Noise(p*.21);
 float plates=abs(Noise(p*.8+Noise(p*.3)*2)-.48);
 float seam=1-smoothstep(.035,.14,plates);float flow=.7+.3*sin(p.x*.4+p.z*.3-_Clock*.8);
 SurfaceData s=(SurfaceData)0;s.albedo=_BaseColor.rgb*(.65+.45*grain+.4*broad);s.albedo=lerp(s.albedo,half3(.20,.16,.13)*(.75+grain*.45),v.road);s.alpha=1;s.metallic=.12;s.smoothness=lerp(.22,.65,_Heat);s.occlusion=1;s.normalTS=half3(0,0,1);
 float3 weight=pow(abs(n),4);weight/=max(.001,weight.x+weight.y+weight.z);
 float layer=dot(weight,float3(SAMPLE_TEXTURE2D(_Scoria,sampler_Scoria,p.zy*.18).r,SAMPLE_TEXTURE2D(_Scoria,sampler_Scoria,p.xz*.13).r,SAMPLE_TEXTURE2D(_Scoria,sampler_Scoria,p.xy*.18).r));
 s.albedo*=.62+layer*1.35;s.smoothness=saturate(s.smoothness+layer*.12);
 // Iron-rich western scree, violet glass near the eastern ramparts and a dark caldera rim.
 float east=smoothstep(-55,90,p.x);
 float rim=smoothstep(245,360,p.z);
 half3 minerals=lerp(half3(.61,.46,.40),half3(.43,.40,.57),east);
 minerals=lerp(minerals,half3(.39,.32,.35),rim);
 s.albedo*=lerp(half3(1,1,1),minerals,_Terrain*(1-.68*v.road));
 if(_Terrain>.5){
     float slope=1-saturate(n.y);
     float dust=smoothstep(.36,.73,Noise(p*.047)+.14*grain-slope*.8);
     float stratum=sin(p.y*4.1+p.z*.07+Noise(p*.12)*3);
     float fractured=smoothstep(.02,.13,abs(Noise(p*1.35)-.49));
     half3 exposed=lerp(half3(.065,.056,.057),half3(.17,.13,.115),layer);
     exposed*=.63+.37*fractured+.08*stratum;
     half3 ashCoat=half3(.16,.133,.114)*(.62+.63*grain);
     s.albedo=lerp(lerp(exposed,ashCoat,dust),s.albedo*.78+.035,v.road*.82);
     s.smoothness=lerp(.30,.12,dust);
     // Mineral deposits spread across each exterior, fading into the common ash.
     float patch=(Noise(p*.065)-.5)*14;
     float coal=1-smoothstep(22,66,length(p.xz-float2(-148,72))+patch);
     float glass=1-smoothstep(22,62,length(p.xz-float2(140,182.4))+patch);
     float oxide=1-smoothstep(24,70,length(p.xz-float2(-124,307.2))+patch);
     float cinder=1-smoothstep(22,64,length(p.xz-float2(116,360))+patch);
     s.albedo*=lerp(half3(1,1,1),half3(.39,.40,.43),coal);
     s.albedo*=lerp(half3(1,1,1),half3(.56,.46,.80),glass);
     s.albedo*=lerp(half3(1,1,1),half3(1.35,.63,.35),oxide);
     s.albedo*=lerp(half3(1,1,1),half3(.50,.36,.32),cinder);
     s.smoothness=lerp(s.smoothness,.46,glass*(1-dust*.6));
 }
 half3 basalt= SAMPLE_TEXTURE2D(_BasaltDetail,sampler_BasaltDetail,p.xz*.27).rgb;
 half3 strata= SAMPLE_TEXTURE2D(_BasaltDetail,sampler_BasaltDetail,p.zy*.19).rgb;
 half3 mineral=lerp(basalt,strata,saturate(1-n.y));
 s.albedo*=lerp(half3(1,1,1),.32+mineral*3.6,saturate(_Terrain+_River+_Interior));
 if(_WallStyle>=0){half3 masonry=Wall(p.zy*.23)*weight.x+Wall(p.xz*.23)*weight.y+Wall(p.xy*.23)*weight.z;s.albedo=lerp(s.albedo,masonry*.8,.82);}
 // Fine normal variation follows the same world-space texture at every mesh join.
 float micro=dot(mineral,half3(.3,.59,.11));
 n=normalize(n+float3(-ddx(micro),0,-ddy(micro))*.32*saturate(_Terrain+_River));
 if(_River>.5){
     float2 current=p.xz*float2(.32,.18)+float2(sin(p.z*.05)*.8,_Clock*.14);
     float skin=Noise(float3(current,2));
     float fissure=1-smoothstep(.035,.16,abs(skin-.49));
     float heat=v.river*smoothstep(.03,.22,v.river);
     s.albedo=lerp(half3(.025,.018,.017)*(.7+micro),half3(.24,.035,.004),heat*.6);
     float clinker=Noise(float3(current*7,5));
     float raft=smoothstep(.48,.68,clinker)*smoothstep(.20,.46,skin);
     s.albedo=lerp(s.albedo,basalt*.15,raft*.85);
     s.emission=lerp(half3(.6,.035,.002),half3(3.6,.66,.025),fissure)*heat*(1-raft*.94);
     s.smoothness=lerp(.24,.68,heat);
 }
 else {
 s.albedo=lerp(s.albedo,half3(.2,.025,.006),_Heat*(1-seam)*.6);
 s.emission=s.albedo*.38+half3(3,.24,.008)*_Heat*(.15+seam*.85)*flow;
 float crust=Noise(float3(p.x*.48,p.z*.18+_Clock*.24,0)+broad);
 float molten=smoothstep(.19,.8,v.channel+.18*(grain-.5))*smoothstep(.45,.85,n.y);
 s.albedo=lerp(s.albedo,half3(.14,.033,.012)*(.6+crust),molten);
 s.emission+=molten*lerp(half3(.25,.018,.002),half3(4.2,.78,.035),smoothstep(.33,.63,crust));
 }
 if (_Sea > .5) {
     float swell = sin(p.x*.19 + p.z*.12 - _Clock*.85);
     float ripple = sin(p.z*.62 - p.x*.07 + swell*1.4 - _Clock*1.6);
     n = normalize(n + float3(.09*swell,0,.13*ripple));
     s.albedo = _BaseColor.rgb * (.83 + .17*swell);
     s.smoothness = .84;
     s.emission = half3(.025,.09,.10)*smoothstep(.73,1,swell*ripple);
 }
 InputData i=(InputData)0;i.positionWS=world;i.positionCS=v.p;i.normalWS=n;i.viewDirectionWS=GetWorldSpaceNormalizeViewDir(world);i.shadowCoord=TransformWorldToShadowCoord(world);i.bakedGI=SampleSH(n);i.vertexLighting=VertexLighting(world,n);i.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.p);i.shadowMask=1;
 half4 c=UniversalFragmentPBR(i,s);c.rgb=MixFog(c.rgb,v.fog);return c;
 }
 ENDHLSL
 }
 UsePass "Edrath/Nivoria/WeatheredProp/ShadowCaster"
 UsePass "Edrath/Nivoria/WeatheredProp/DepthOnly"
 }
}
