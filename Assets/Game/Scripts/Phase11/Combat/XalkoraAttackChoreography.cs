using UnityEngine;
namespace Edrath.Enemies
{
    // Local-space geometry is also the source of collision volumes. The committed frame is
    // fixed by EnemyRepertoireDriver: no following the player after a tell, no VFX damage.
    public sealed partial class EnemyRepertoireChoreography
    {
        readonly Color xkWood=new Color(.28f,.39f,.10f),xkVenom=new Color(.60f,.94f,.16f),xkSpore=new Color(.74f,.35f,.96f),xkCrystal=new Color(.24f,.92f,.72f);
        void XkTube(Vector3 from,Vector3 to,float radius,Color color,bool harmful)
        {
            Segment(from,to,radius,color);
            if(harmful){int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,to)/((radius+.18f)*1.6f)));for(int i=0;i<=n;i++)Contact(Vector3.Lerp(from,to,i/(float)n),radius+.18f);}
        }
        void XkBud(Vector3 at,float size,Color tint,bool harmful)
        {
            Put(PrimitiveType.Sphere,at,new Vector3(size*1.6f,size,size*1.6f),tint);
            Segment(at-Vector3.up*size,at,size*.20f,xkWood);
            for(int i=0;i<3;i++)Spike(at+Quaternion.Euler(0,i*120,0)*Vector3.right*size*.45f,Vector3.up,size*.45f,size*.14f,tint);
            if(harmful)Contact(at,size*.8f+.18f);
        }
        void XkCurve(Vector3 center,float radius,float angle,float span,float height,Color color,bool harmful,float thickness=.11f)
        {
            Vector3 last=default;for(int i=0;i<=16;i++){float a=(angle+span*i/16f)*Mathf.Deg2Rad;var at=center+new Vector3(Mathf.Cos(a)*radius,height,Mathf.Sin(a)*radius);if(i>0){Segment(last,at,thickness,color);if(harmful)Contact((last+at)*.5f,thickness+.18f+Vector3.Distance(last,at)*.1f);}last=at;}
        }
        bool DrawXalkora(RepertoireMove move,int stage,float progress)
        {
            bool active=stage==1;float t=stage==0?0:stage==1?progress:1;float pulse=Mathf.Sin(progress*Mathf.PI);string id=move.pattern.Substring("new_auto_xk_".Length);
            // Colored, low ground filaments are predictions; raised solid forms alone deal damage.
            Color tell=new Color(1,.74f,.22f,.75f),ghost=new Color(.67f,.34f,.92f,.18f);var target=aim;float d=target.x-start.x;
            if(DrawXalkoraBeast(id,stage,t,tell))return true;
            body.transform.position=start;body.color=Color.white;
            switch(id)
            {
                case "acid_rill":
                    for(int j=0;j<22;j++){float u=j/21f;var at=Vector3.Lerp(start,target+Vector3.right*.3f,u)+new Vector3(0,.18f,Mathf.Sin(u*Mathf.PI*2)*1.2f);if(stage==0)Guide(at,at+Vector3.right*.14f,tell);
                        if(active&&u<t&&u>t-.23f){Put(PrimitiveType.Sphere,at,new Vector3(.62f,.20f,.55f),xkVenom);Contact(at,.38f);}}
                    break;
                case "acid_veil":
                    for(int j=0;j<10;j++){float z=(j-4.5f)*.43f;var top=target+new Vector3(Mathf.Sin(j*.7f)*.2f,1.9f,z);var bottom=top-Vector3.up*(1.6f*Step(t,.15f,.62f));if(stage==0)Guide(top-Vector3.up*1.85f,top-Vector3.up*1.85f+Vector3.forward*.25f,tell);
                        if(active&&t>.15f&&t<.85f)XkTube(top,bottom,.10f,xkVenom,t>.35f);}
                    break;
                case "gill_comb":
                    for(int j=0;j<5;j++){float z=(j-2)*.85f;var a=start+new Vector3(1,.32f,z);var b=target+new Vector3(.4f,.32f,z);if(stage==0)Guide(a,b,tell);bool open=(j%2==0)==(t<.5f);if(active&&open&&t>.1f&&t<.9f){XkTube(a,b,.085f,xkSpore,true);for(int n=0;n<4;n++)XkBud(Vector3.Lerp(a,b,(n+.5f)/4),.18f,xkSpore,false);}}
                    break;
                case "lantern":
                    {float r=1.3f;XkCurve(target,r,0,360,.1f,stage==0?tell:xkSpore,false,.04f);var at=target+Vector3.up*Mathf.Lerp(2.7f,.45f,Step(t,.2f,.7f));if(active){XkBud(at,.65f,xkSpore,t>.55f&&t<.8f);for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var foot=target+new Vector3(Mathf.Cos(a)*r,.12f,Mathf.Sin(a)*r);XkTube(at,foot,.035f,ghost,false);}}break;}
                case "petal_trap":
                    for(int i=0;i<5;i++){float a=(60+i*60)*Mathf.Deg2Rad;var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var foot=target+outwards*1.8f;var tip=target+outwards*Mathf.Lerp(1.8f,.35f,Step(t,.24f,.72f))+Vector3.up*Mathf.Sin(Step(t,.24f,.72f)*Mathf.PI)*1.5f;if(stage==0)Guide(foot,foot-outwards*.8f,tell);if(active)XkTube(foot,tip,.19f,xkWood,t>.28f&&t<.78f);}
                    break;
                case "root_staple":
                    {float q=Step(t,.2f,.72f);for(int side=-1;side<=1;side+=2){var a=target+new Vector3(-1.5f,.15f,side*1.15f);var b=target+new Vector3(1.4f,.15f,side*1.15f);if(stage==0)Guide(a,b,tell);if(active)XkTube(a,Vector3.Lerp(a,b,q),.16f,xkWood,t>.2f&&t<.8f);}if(active&&t>.55f&&t<.8f)XkTube(target+new Vector3(-1.5f,.3f,-1.15f),target+new Vector3(-1.5f,.3f,1.15f),.18f,xkWood,true);break;}
                case "procession":
                    for(int i=0;i<4;i++){var c=Vector3.Lerp(start,target,(i+1)/4f);if(i==3)c+=Vector3.forward*.9f;float q=Mathf.Clamp01((t-i*.15f)/.35f);float gapAngle=i%2==0?0:180;if(stage==0)XkCurve(c,1.3f,gapAngle+45,270,.08f,tell,false,.03f);if(active&&q>0&&q<1){XkCurve(c,1.3f,gapAngle+45,270,.3f+Mathf.Sin(q*Mathf.PI)*.8f,xkSpore,true,.13f);for(int j=0;j<4;j++)XkBud(c+new Vector3(0,.7f,(j-1.5f)*.5f),.17f,xkSpore,false);}}
                    break;
                case "cap_undertow":
                    for(int i=0;i<4;i++){var c=target+Vector3.right*(1.8f-i*.9f);float q=Step(t,i*.12f,.35f+i*.12f);if(stage==0)Guide(c-Vector3.forward*1.9f,c+Vector3.forward*1.9f,tell);if(active&&q>0&&q<1){for(int j=0;j<7;j++){var at=c+new Vector3(-q*.55f,.2f+Mathf.Sin(q*Mathf.PI)*.7f,(j-3)*.50f);XkBud(at,.24f,xkSpore,true);}}}
                    break;
                case "resin_shuttle":
                    {var a=target+new Vector3(-1.5f,.6f,-2.2f);var b=target+new Vector3(1.5f,.6f,2.2f);if(stage==0)Guide(a,b,tell);if(active){float q=Step(t,.12f,.85f);var at=Vector3.Lerp(a,b,q)+Vector3.right*Mathf.Sin(q*Mathf.PI*2)*.7f;XkBud(at,.55f,xkCrystal,q>0&&q<1);XkTube(a,at,.055f,new Color(.5f,.85f,.3f,.5f),false);}break;}
                case "crystal_loom":
                    for(int i=0;i<6;i++){float z=(i-2.5f)*.85f;float q=Step(t,.15f,.8f);var a=start+new Vector3(1,.45f,z);var b=target+new Vector3(.6f,.45f,z);if(stage==0)Guide(a,b,tell);if(active){bool solid=(i%3)!=(int)(t*3)%3;XkTube(a,b,.09f,solid?xkCrystal:ghost,solid&&q>0&&q<1);XkBud(Vector3.Lerp(a,b,q),.28f,xkCrystal,false);}}
                    break;
                case "shell_rose":
                    target+=Vector3.forward*1.4f;
                    for(int i=1;i<7;i++){float a=i*Mathf.PI/4;var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var center=target+u*1.6f;if(stage==0)Guide(target+u*3,center,tell);if(active&&t>.15f&&t<.9f){float r=Mathf.Lerp(1.8f,.9f,Step(t,.15f,.75f));XkCurve(target,r,i*45-15,30,.8f,xkCrystal,true,.22f);Spike(target+u*r+Vector3.up*.5f,Vector3.up+u*.4f,1.3f,.32f,xkCrystal);}}
                    break;
                case "memory_stitch":
                    for(int side=-1;side<=1;side+=2)for(int j=0;j<16;j++){float u=j/15f;var at=Vector3.Lerp(start,target,u)+new Vector3(0,.65f,side*Mathf.Sin(u*Mathf.PI)*1.6f);bool solid=side<0;if(stage==0)Guide(at,at+Vector3.right*.16f,solid?tell:ghost);if(active&&Mathf.Abs(u-t)<.18f){XkBud(at,.32f,solid?xkCrystal:ghost,solid);}}
                    break;
                case "false_spiral":
                    for(int j=0;j<30;j++){float u=j/29f,a=u*Mathf.PI*3,r=.6f+u*2;var at=target+new Vector3(Mathf.Cos(a)*r,.45f,Mathf.Sin(a)*r);var fake=target+new Vector3(-Mathf.Cos(a)*r,.45f,-Mathf.Sin(a)*r);if(stage==0){Guide(at,at+Vector3.right*.1f,tell);Guide(fake,fake+Vector3.right*.1f,ghost);}if(active&&Mathf.Abs(u-t)<.15f){XkBud(at,.28f,xkCrystal,true);XkBud(fake,.28f,ghost,false);}}
                    break;
                case "dream_gates":
                    target+=Vector3.right*1.4f;
                    for(int gate=0;gate<3;gate++){var c=target+Vector3.right*(gate-1)*1.4f;bool solid=gate!=1;float q=Step(t,.12f+gate*.13f,.4f+gate*.13f);if(stage==0)Guide(c-Vector3.forward*1.8f,c+Vector3.forward*1.8f,solid?tell:ghost);if(active&&q>0&&q<1)for(int j=0;j<9;j++){var at=c+new Vector3(0,.28f+Mathf.Sin(j*Mathf.PI/8)*1.3f,(j-4)*.4f);XkBud(at,.26f,solid?xkCrystal:ghost,solid);}}
                    break;
                case "rhizome":
                    target+=Vector3.forward*1.8f;
                    for(int j=1;j<=28;j++){float u=j/28f,a=u*Mathf.PI*2.8f,r=.75f+u*2.1f;var at=target+new Vector3(Mathf.Cos(a)*r,.35f,Mathf.Sin(a)*r);if(stage==0)Guide(at,at+Vector3.right*.15f,tell);if(active&&u<t&&u>t-.2f){XkBud(at,.36f,xkWood,true);Spike(at,Vector3.up,.8f,.22f,xkVenom);}}
                    break;
                case "graft":
                    for(int side=-1;side<=1;side+=2){var a=start+Vector3.right*.8f;var b=target+Vector3.forward*side*.65f;float q=Step(t,.1f,.5f);if(stage==0)Guide(a,b,tell);if(active){XkTube(a+Vector3.up*.25f,Vector3.Lerp(a,b,q)+Vector3.up*.25f,.12f,xkWood,false);for(int i=1;i<5;i++){float begin=.22f+i*.1f;var at=Vector3.Lerp(a,b,i/4f)+Vector3.up*.55f;float bloom=Mathf.Sin(Mathf.Clamp01((t-begin)/.25f)*Mathf.PI);if(bloom>.01f)XkBud(at,.55f*bloom,xkSpore,t>begin&&t<begin+.22f);}}}
                    break;
                case "calyx":
                    target+=Vector3.forward*1.4f;
                    for(int i=1;i<8;i++){float a=i*Mathf.PI/4;var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var a0=target+u*3.8f;var b=target+u*(3.8f-2.8f*Step(t,.18f,.78f))+Vector3.up*Mathf.Sin(Step(t,.18f,.78f)*Mathf.PI)*1.8f;if(stage==0)Guide(a0,target+u,tell);if(active&&t>.18f&&t<.9f){XkTube(a0,b,.27f,xkWood,true);XkBud(b,.48f,xkSpore,false);for(int j=0;j<3;j++)Spike(b+Vector3.forward*(j-1)*.22f,-u+Vector3.up*.4f,.9f,.18f,xkVenom);}}
                    break;
                default:return false;
            }
            // Floating mesh spores follow the form, never carry a hidden hitbox.
            if(active)for(int i=0;i<12;i++){float a=i*2.39996f+t*2;var at=target+new Vector3(Mathf.Cos(a)*(1+i%3*.45f),.3f+Mathf.Repeat(t*1.7f+i*.17f,1.6f),Mathf.Sin(a)*(1+i%3*.45f));Put(PrimitiveType.Sphere,at,Vector3.one*(.07f+(i%3)*.025f),new Color(.6f,.82f,.3f,.55f));}
            body.transform.position+=Vector3.up*(active?pulse*.06f:0);return true;
        }

        // All coordinates are measured from the creature, never from the committed target.
        // The telegraph is the footprint of a limb, not a magical attack across the room.
        bool DrawXalkoraBeast(string id,int stage,float t,Color tell)
        {
            bool active=stage==1;Color bark=new Color(.39f,.30f,.12f),edge=new Color(.85f,.72f,.38f);
            switch(id)
            {
                case "hunter_hook": case "hunter_cross":
                {
                    bool cross=id=="hunter_cross";int beats=cross?2:1;
                    for(int hit=0;hit<beats;hit++)
                    {
                        float begin=cross?(hit==0?.12f:.56f):.20f,end=cross?(hit==0?.36f:.82f):.68f;
                        float q=Step(t,begin,end),a=Mathf.Lerp(hit==0?-65:65,hit==0?65:-65,q)*Mathf.Deg2Rad,r=cross?1.85f:1.6f;
                        if(stage==0)XkCurve(start,r,hit==0?-65:0,65,.08f,tell,false,.025f);
                        if(active&&t>begin&&t<end)for(int claw=0;claw<3;claw++)
                        {
                            var tip=start+new Vector3(Mathf.Cos(a)*r,.65f+claw*.19f,Mathf.Sin(a)*r);
                            var heel=tip-new Vector3(.4f,0,0);XkTube(heel,tip,.055f,edge,false);Contact(tip,.30f);
                            Segment(start+new Vector3(.25f,1,hit==0?-.4f:.4f),heel,.075f,bark);
                        }
                    }
                    break;
                }
                case "chimera_tail":
                {
                    if(stage==0)XkCurve(start,2.3f,-100,200,.07f,tell,false,.025f);
                    float a=Mathf.Lerp(-100,100,Step(t,.14f,.8f))*Mathf.Deg2Rad;
                    if(active&&t>.14f&&t<.8f){var tip=start+new Vector3(Mathf.Cos(a)*2.3f,.6f,Mathf.Sin(a)*2.3f);var bend=start+(tip-start)*.55f+Vector3.up*.45f;XkTube(start+Vector3.up*.6f,bend,.16f,bark,false);XkTube(bend,tip,.21f,bark,true);for(int j=0;j<3;j++)Spike(tip+Vector3.up*j*.15f,Vector3.up,.4f,.11f,edge);}
                    break;
                }
                case "chimera_bite":
                {
                    if(stage==0){Guide(start+new Vector3(.8f,0,-.55f),start+new Vector3(2.6f,0,-.55f),tell);Guide(start+new Vector3(.8f,0,.55f),start+new Vector3(2.6f,0,.55f),tell);}
                    if(active&&t>.18f&&t<.68f)for(int side=-1;side<=1;side+=2){float opening=Mathf.Lerp(.7f,.05f,Step(t,.18f,.56f));var jaw=start+new Vector3(2.25f,.65f,side*opening);XkTube(start+new Vector3(.8f,.85f,side*.4f),jaw,.13f,bark,false);for(int tooth=0;tooth<4;tooth++)Spike(jaw+Vector3.left*tooth*.22f,-Vector3.forward*side,.24f,.08f,edge);if(t>.4f)Contact(jaw,.42f);}
                    break;
                }
                case "devo_hammer":
                {
                    if(stage==0)XkCurve(start+Vector3.right*2.6f,1,0,360,.07f,tell,false,.025f);
                    if(active&&t>.16f&&t<.7f)for(int side=-1;side<=1;side+=2){float h=Mathf.Lerp(2.8f,.35f,Step(t,.16f,.48f));var fist=start+new Vector3(2.6f,h,side*.48f);XkTube(start+new Vector3(.3f,2.3f,side*.65f),fist,.24f,bark,false);XkBud(fist,.55f,bark,false);if(t>.43f&&t<.65f)Contact(fist,.68f);}
                    break;
                }
                case "devo_shoulder":
                {
                    if(stage==0)XkCurve(start,2.65f,-70,140,.07f,tell,false,.03f);
                    if(active&&t>.2f&&t<.7f){float a=Mathf.Lerp(-70,70,Step(t,.2f,.7f))*Mathf.Deg2Rad;var c=start+new Vector3(Mathf.Cos(a)*2.25f,1,Mathf.Sin(a)*2.25f);XkTube(start+Vector3.up*1.2f,c,.37f,bark,false);XkBud(c,.7f,bark,false);Contact(c,.85f);}
                    break;
                }
                case "devo_trample":
                {
                    for(int hit=0;hit<3;hit++)
                    {
                        var c=start+new Vector3(2.1f,0,hit==0?-.8f:hit==1?.8f:0);float begin=.10f+hit*.28f,end=begin+.18f,q=Step(t,begin,end);
                        if(stage==0)XkCurve(c,1.15f,0,360,.07f,tell,false,.025f);
                        if(active&&t>begin&&t<end){var foot=c+Vector3.up*Mathf.Lerp(1.2f,.15f,q);XkBud(foot,.65f,bark,false);if(q>.65f){Contact(c+Vector3.up*.2f,1.15f);for(int j=0;j<6;j++){float a=j*Mathf.PI/3;var chip=c+new Vector3(Mathf.Cos(a)*q,.18f+Mathf.Sin(q*Mathf.PI)*.5f,Mathf.Sin(a)*q);Spike(chip,Vector3.up,.2f,.09f,edge);}}}
                    }
                    break;
                }
                default:return false;
            }
            return true;
        }
    }
}
