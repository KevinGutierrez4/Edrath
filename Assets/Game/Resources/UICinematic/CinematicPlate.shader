Shader "UI/Edrath/CinematicPlate"
{
    Properties
    {
        [PerRendererData] _MainTex("Normal",2D)="white"{}
        _RuinTex("Registered ruined state",2D)="white"{}
        _NormalMask("Normal motion mask",2D)="black"{}
        _NormalFlow("Normal flow",2D)="gray"{}
        _RuinMask("Mandato motion mask",2D)="black"{}
        _RuinFlow("Mandato flow",2D)="gray"{}
        _Vision("Vision",Range(0,1))=0
        _Clock("Unscaled clock",Float)=0
        _Motion("Motion",Float)=1
        _Curtain("Regional transition",Float)=0
        _Region("Region",Float)=0
        _Water("Water rectangle",Vector)=(0,0,0,0)
        _FogColor("Atmosphere",Color)=(.5,.5,.5,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ImportedPaintingMotion.cginc"
            sampler2D _NormalMask,_NormalFlow,_RuinMask,_RuinFlow;
            struct a2v {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            sampler2D _MainTex,_RuinTex;float _Vision,_Clock,_Motion,_Curtain,_Region;float4 _Water,_FogColor;
            v2f vert(a2v v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
            float oval(float2 uv,float2 center,float2 radius){return 1-smoothstep(.65,1,length((uv-center)/radius));}
            float stripe(float v,float center,float width){return 1-smoothstep(width*.6,width,abs(v-center));}
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;float t=_Clock*_Motion;
                float3 normal=tex2D(_MainTex,p).rgb,ruin=tex2D(_RuinTex,p).rgb;
                if(_Motion>.5){
                    if(_Vision<.9999)normal=AnimatePainting(_MainTex,_NormalMask,_NormalFlow,p,t);
                    if(_Vision>.0001)ruin=AnimatePainting(_RuinTex,_RuinMask,_RuinFlow,p,t);
                }
                float3 rgb=lerp(normal,ruin,_Vision);
                rgb*=saturate(1-dot(p-.5,p-.5)*.32)*(1-_Curtain);
                return float4(rgb,1)*i.color;
            }
            ENDCG
        }
    }
}
