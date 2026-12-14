#ifndef EDRATH_XALKORA_VISIBILITY_INCLUDED
#define EDRATH_XALKORA_VISIBILITY_INCLUDED
float4 _XalkoraPlayer;
float _XalkoraVisibility;
void XalkoraVisibilityClip(float3 world)
{
    if(_XalkoraVisibility<.5||world.y<_XalkoraPlayer.y+.3)return;
    float3 target=_XalkoraPlayer.xyz+float3(0,1.1,0),axis=target-_WorldSpaceCameraPos;
    float t=dot(world-_WorldSpaceCameraPos,axis)/max(.01,dot(axis,axis));
    if(t<.02||t>1.02)return;
    float distanceToSight=length(world-(_WorldSpaceCameraPos+axis*t));
    float radius=lerp(3.2,.85,saturate(t));
    float cover=(1-smoothstep(radius*.7,radius,distanceToSight))*smoothstep(.02,.07,t)*(1-smoothstep(.96,1.02,t));
    float threshold=frac(sin(dot(floor(world*45),float3(17.13,51.79,33.37)))*43758.5453);
    clip(1-cover*.94-threshold);
}
#endif
