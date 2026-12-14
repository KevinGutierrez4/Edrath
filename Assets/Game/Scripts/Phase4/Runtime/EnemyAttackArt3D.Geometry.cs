using UnityEngine;
namespace Edrath.Enemies
{
    public sealed partial class EnemyAttackArt3D
    {
        bool Reduced=>Edrath.UI.EdrathUiTheme.ReducedMotion;
        static Color Alpha(Color c,float a){c.a=a;return c;}
        bool Physical=>profile.gesture==AttackVfxGesture.Bite||profile.gesture==AttackVfxGesture.Sweep||profile.gesture==AttackVfxGesture.Pierce||profile.gesture==AttackVfxGesture.Slam||profile.gesture==AttackVfxGesture.Charge;
        Vector3 Forward=>actor.Attack.LockedDirection.sqrMagnitude>.1f?actor.Attack.LockedDirection:transform.forward;
        void Prepare(float p)
        {
            var center=actor.Muzzle;float scale=Mathf.Clamp(actor.Definition.Height*.32f,.4f,1.25f);int count=Reduced?3:Physical?7:14;
            for(int i=0;i<count;i++)
            {
                float a=i*2.399963f+(profile.seed%83)*.03f;float t=Mathf.Repeat(actor.Attack.Elapsed*(Physical?.6f:1.1f)+i*.153f,1);
                var side=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var at=center+side*(1-t)*scale+Vector3.up*(t-.5f)*scale;
                var color=Alpha(profile.color,Mathf.Sin(t*Mathf.PI)*p*(Physical?.3f:.65f));
                if(Physical)geo.Crystal(at,Forward+Vector3.up*.35f,.08f+p*.11f,.025f,a,color);
                else if(profile.substance==AttackVfxSubstance.Pollen||profile.substance==AttackVfxSubstance.Acid)geo.Dome(at,.04f+.045f*p,.06f, color,1,6,3);
                else {geo.Segment(at,Vector3.Lerp(at,center,.25f),.014f,.003f,color,5,1);geo.Crystal(at,side+Vector3.up,.1f,.02f,a,color);}
            }
            if (p > .24f)
            {
                float tension=Mathf.SmoothStep(0,1,(p-.24f)/.76f);
                // Open the silhouette outside the body, in the committed direction.
                var emitter=center+Forward*(actor.Definition.Radius*.83f);
                CombatMotifArt.Draw(geo,profile.relief.Launch,emitter,Forward,scale*(.30f+.52f*tension),
                    tension,Alpha(profile.color,.68f*tension),Alpha(profile.core,.79f*tension));
            }
            // Readiness stays on the attacker. Existing floor forecasts own all safe gaps.
            if(!Physical&&p>.6f)for(int i=0;i<(Reduced?2:4);i++)
            {float a=i*Mathf.PI*.5f+actor.Attack.Elapsed;var from=center+new Vector3(Mathf.Cos(a),Mathf.Sin(a*2)*.3f,Mathf.Sin(a))*scale*.45f;geo.Segment(from,center,.018f*p,.003f,Alpha(profile.core,p*.45f),5,1);}
        }
        void Active()
        {
            var a=actor.Attack;var r=a.Repertoire;
            if(a.Current.Delivery==EnemyDelivery.Choreography&&r!=null)
            {
                int available=r.VisualContactCount,count=Mathf.Min(Reduced?3:ContactSlots,available);bool sample=Time.time-sampled>=.027f;
                for(int i=0;i<count;i++)
                {
                    int index=Mathf.Min(available-1,i*available/count);var point=r.VisualContact(index);float radius=r.VisualContactRadius(index);
                    if(i==0)
                    {
                        var tangent=trailCount[i]>0?point-trails[i,0]:Forward;
                        if(tangent.sqrMagnitude<.0004f)tangent=Forward;
                        CombatMotifArt.Draw(geo,profile.relief.Launch,point,tangent.normalized,
                            Mathf.Clamp(radius*.73f,.18f,1.25f),.76f,Alpha(profile.color,.72f),Alpha(profile.core,.86f));
                    }
                    if(sample){if(trailCount[i]>0&&Vector3.SqrMagnitude(point-trails[i,0])>4)trailCount[i]=0;for(int j=History-1;j>0;j--)trails[i,j]=trails[i,j-1];trails[i,0]=point;trailCount[i]=Mathf.Min(History,trailCount[i]+1);}
                    lastContact[i]=Time.time;traceWidth[i]=Mathf.Clamp(radius*.12f,.02f,.105f);
                    if(profile.gesture==AttackVfxGesture.Bite)
                    {var side=Vector3.Cross(Forward,Vector3.up);for(int tooth=-1;tooth<=1;tooth+=2)geo.Crystal(point+side*radius*.28f*tooth,-Forward+Vector3.up*tooth*.15f,Mathf.Min(.38f,radius*.45f),.045f,Time.time,Alpha(profile.core,.5f));}
                    if(!Physical)MicroField(point,radius,i);
                }
                if(sample)sampled=Time.time;
                if(count>0&&Time.time>=nextGround&&(profile.gesture==AttackVfxGesture.Slam||profile.gesture==AttackVfxGesture.Bloom||profile.gesture==AttackVfxGesture.Charge))
                {nextGround=Time.time+.28f;var at=r.VisualContact(0);if(at.y<=transform.position.y+.85f){SpawnBurst(at,Vector3.up,profile,Mathf.Clamp(r.VisualContactRadius(0)*.55f,.25f,.85f),a.AttackId,false,true);}}
            }
            else if(a.Current.Delivery==EnemyDelivery.Melee)
            {
                var at=actor.Muzzle+Forward*Mathf.Min(a.Current.Range*.55f,1.5f);
                float p=Mathf.Clamp01((a.Elapsed-a.Current.Windup)/a.Current.ActiveSeconds);var side=Vector3.Cross(Vector3.up,Forward);
                if(profile.gesture==AttackVfxGesture.Bite)
                {
                    float close=Mathf.Sin(p*Mathf.PI);var jaw=Vector3.Lerp(actor.Muzzle,at,.3f+.7f*close);
                    if(actor.Definition.Id=="veldrath:lobo-corrupto")
                        CombatRelief.Jaw(geo,jaw-Forward*.44f,Forward,.9f,.08f+.29f*(1-close),Alpha(profile.color,.85f),Alpha(profile.core,.85f));
                    else for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j++)
                    {
                        var basePoint=jaw+side*(.18f*j)+Vector3.up*k*(.12f+(1-close)*.18f);
                        geo.Crystal(basePoint,Forward*.45f-Vector3.up*k,.21f,.053f,j,Alpha(profile.core,.45f+close*.5f));
                        var cheek=Vector3.Lerp(actor.Muzzle,basePoint,.42f)+side*(j*.08f);
                        geo.Segment(cheek,basePoint,.024f,.012f,Alpha(profile.color,.65f),5,1);
                    }
                }
                else if(profile.gesture==AttackVfxGesture.Slam||profile.gesture==AttackVfxGesture.Bloom||profile.gesture==AttackVfxGesture.Weave)
                    CombatMotifArt.Draw(geo,profile.relief.Launch,at,Forward,Mathf.Min(a.Current.Range*.42f,1.35f),
                        p,Alpha(profile.color,.8f),Alpha(profile.core,.83f));
                else if(profile.gesture==AttackVfxGesture.Pierce){geo.Segment(at-Forward*.35f,at+Forward*.15f,.06f,.002f,Alpha(profile.core,Mathf.Sin(p*Mathf.PI)*.8f),7,1);}
                else for(int i=0;i<2;i++){var c=at+Vector3.up*(i-.5f)*.15f;Curve(c,Forward,side,.5f,-80+140*p,70,profile.core,.06f,Mathf.Sin(p*Mathf.PI)*.65f);}
            }
            else if(a.Current.Delivery==EnemyDelivery.StatusPulse||a.Current.Delivery==EnemyDelivery.HealAllies)
            {
                float t=Mathf.Clamp01((a.Elapsed-a.Current.Windup)/a.Current.ActiveSeconds);float radius=Mathf.Min(a.Current.Range,3.5f)*t;
                Curve(actor.Muzzle,Vector3.Cross(Forward,Vector3.up),Vector3.up,Mathf.Max(.1f,radius),-70,140,profile.core,.045f,(1-t)*.6f);
            }
            // Projectile geometry follows WeaponWorld below, never an invented flight timer.
        }
        void DrawTrace(int i,float width,float opacity)
        {
            int length=trailCount[i];for(int j=1;j<length;j++)
            {if(geo.VertexCount>8000)break;float fade=(1-j/(float)History)*opacity;var from=trails[i,j];var to=trails[i,j-1];if(Vector3.SqrMagnitude(from-to)<.0004f)continue;geo.Segment(from,to,width*fade,width*fade*.75f,Alpha(profile.color,fade*.6f),5,1);geo.Segment(from,to,width*.25f*fade,width*.18f*fade,Alpha(profile.core,fade*.8f),4,1);}
        }
        void MicroField(Vector3 point,float radius,int seed)
        {
            int count=Reduced?1:3;for(int i=0;i<count;i++)
            {float phase=Mathf.Repeat(Time.time*.7f+i*.37f+seed*.13f,1);float a=i*2.399963f+Time.time+seed;var p=point+new Vector3(Mathf.Cos(a),phase-.25f,Mathf.Sin(a))*Mathf.Min(.3f,radius*.4f);var c=Alpha(profile.core,Mathf.Sin(phase*Mathf.PI)*.5f);
                if(profile.substance==AttackVfxSubstance.Silk)geo.Segment(point,p,.008f,.002f,c,4,1);
                else if(profile.substance==AttackVfxSubstance.Pollen||profile.substance==AttackVfxSubstance.Acid)geo.Dome(p,.055f,.075f,c,1,6,2);
                else geo.Crystal(p,Vector3.up,.13f,.025f,a,c);}
        }
        void DrawShot(Shot s)
        {
            if(geo.VertexCount>8500)return;
            bool live=s.view!=null&&s.view.activeInHierarchy;
            float opacity=live?1:1-(Time.time-s.ended)/.18f;
            if(opacity<=0){s.view=null;s.count=0;return;}
            var head=live?s.view.transform.position:s.head;
            if(live&&Time.time-s.sampled>=.022f){if(s.count>0&&Vector3.SqrMagnitude(head-s.path[0])>9)s.count=0;for(int j=History-1;j>0;j--)s.path[j]=s.path[j-1];s.path[0]=head;s.count=Mathf.Min(History,s.count+1);s.sampled=Time.time;}
            for(int j=1;j<s.count;j++){float fade=opacity*(1-j/(float)History);geo.Segment(s.path[j],s.path[j-1],.09f*fade,.06f*fade,Alpha(s.profile.color,.4f*fade),6,1);geo.Segment(s.path[j],s.path[j-1],.015f*fade,.012f*fade,Alpha(s.profile.core,.8f*fade),4,1);}
            if(!live)return;var direction=(head-s.head).normalized;if(direction.sqrMagnitude<.1f)direction=Forward;s.head=head;
            CombatMotifArt.Draw(geo,s.profile.relief.Launch,head,direction,.29f,.8f,Alpha(s.profile.color,.68f),Alpha(s.profile.core,.87f));
            if(s.profile.substance==AttackVfxSubstance.Silk){for(int i=0;i<3;i++)geo.Segment(head,head-direction*(.3f+i*.1f)+Vector3.up*(i-1)*.1f,.012f,.003f,Alpha(s.profile.core,.6f),5,1);}
            else geo.Crystal(head,direction,.3f,.06f,Time.time,Alpha(s.profile.core,.65f));
        }
        void Curve(Vector3 at,Vector3 x,Vector3 y,float radius,float start,float span,Color color,float width,float alpha)
        {
            int n=Reduced?10:20;for(int i=0;i<n;i++)
            {float a=(start+span*i/n)*Mathf.Deg2Rad,b=(start+span*(i+1)/n)*Mathf.Deg2Rad;float taper=Mathf.Sin((i+.5f)*Mathf.PI/n);geo.Segment(at+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radius,at+(x*Mathf.Cos(b)+y*Mathf.Sin(b))*radius,width*taper,width*taper,Alpha(color,alpha*taper),5,1);}
        }
        void DrawBurst(Burst b,float age)
        {
            // Keep enough room for the complete pulse and ground fracture. A dense volley
            // sheds old secondary debris before any hero shape is truncated.
            if(!b.guard && age<.36f)
            {
                float beat=Mathf.Clamp01(age/.36f);
                CombatMotifArt.Draw(geo,b.profile.relief.Contact,b.point,b.normal,b.scale*(.32f+.81f*Mathf.Sin(beat*Mathf.PI*.65f)),
                    beat,Alpha(b.profile.color,.85f*(1-beat)),Alpha(b.profile.core,.96f*(1-beat)));
            }
            int available=EnemyAbilityGeometry3D.VertexLimit-geo.VertexCount;
            const int finishingVertices=800, maxVerticesPerFragment=96;
            if(available<finishingVertices+maxVerticesPerFragment)return;
            float life=age/1.15f,fade=(1-life)*(1-life);var p=b.profile;float scale=b.scale;var normal=b.normal;var x=Vector3.Cross(normal,Mathf.Abs(normal.y)>.85f?Vector3.forward:Vector3.up).normalized;var y=Vector3.Cross(normal,x);
            var color=b.guard?new Color(.55f,.62f,.67f):p.color;var hot=b.guard?new Color(.9f,.9f,.8f):p.core;
            int count=Mathf.Min(Reduced?5:p.ultimate?24:16,(available-finishingVertices)/maxVerticesPerFragment);
            for(int i=0;i<count;i++)
            {
                float angle=i*2.399963f+(p.seed%101)*.07f;var radial=x*Mathf.Cos(angle)+y*Mathf.Sin(angle);var direction=(radial+normal*(.25f+i%4*.17f)).normalized;
                bool heavy=p.gesture==AttackVfxGesture.Slam||p.gesture==AttackVfxGesture.Charge;
                float travel=heavy?age*3.8f:1-Mathf.Exp(-age*4);
                if(heavy)direction=(radial*.62f+normal*.85f+Vector3.up*.38f).normalized;
                float distance=travel*(.45f+i%5*.18f)*scale;var at=b.point+direction*distance;at.y-=age*age*(p.substance==AttackVfxSubstance.Pollen?-.45f:heavy?3.3f:1.45f);
                var c=Alpha(i%4==0?hot:color,fade*.85f);float chip=(.10f+i%3*.045f)*scale*(1-life*.5f);
                if(p.substance==AttackVfxSubstance.Pollen||p.substance==AttackVfxSubstance.Acid)
                {geo.Dome(at,chip*.48f,chip*.7f,c,1,6,3);if(i%3==0)geo.Segment(at-direction*.1f,at,.012f,.003f,c,4,1);}
                else if(p.substance==AttackVfxSubstance.Spectral)
                {
                    var tangent=Vector3.Cross(normal,direction);
                    var bend=at-direction*chip+tangent*chip*Mathf.Sin(age*7+angle);
                    geo.Segment(at-direction*chip*2,bend,.005f,chip*.19f,c,5,1);
                    geo.Segment(bend,at,chip*.19f,.004f,c,5,1);
                }
                else if(p.substance==AttackVfxSubstance.Resin)
                {geo.Dome(at,chip*.55f,chip*(.8f+age),c,1,6,3);geo.Segment(at,at+Vector3.up*chip*(1+age),chip*.32f,.004f,c,5,1);}
                else if(p.substance==AttackVfxSubstance.Silk){geo.Segment(b.point+direction*.12f,at,.009f*fade,.002f,c,5,1);}
                else {geo.Crystal(at,Quaternion.AngleAxis(age*(90+i*11),normal)*direction,chip*(p.substance==AttackVfxSubstance.Ice?2.5f:1.5f),chip*.22f,angle+age,c);}
            }
            if(b.guard&&age<.3f)
            {float pulse=1-age/.3f;for(int i=0;i<(Reduced?3:6);i++){float a=i*Mathf.PI/3;var d=x*Mathf.Cos(a)+y*Mathf.Sin(a);geo.Segment(b.point-d*.08f,b.point+d*(.18f+age*1.4f)*scale,.024f*pulse,.002f,Alpha(hot,pulse*.75f),5,1);}}
            if(!b.guard&&(p.gesture==AttackVfxGesture.Slam||p.gesture==AttackVfxGesture.Charge||p.gesture==AttackVfxGesture.Bloom))
            {
                if(!b.hasGround)return;var foot=b.ground;float spread=(1-Mathf.Exp(-age*5))*scale;
                for(int i=0;i<(Reduced?3:7);i++){float a=i*2.39996f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var mid=foot+d*spread*.6f;geo.Segment(foot+d*.1f,mid,.018f*fade,.01f*fade,Alpha(color,fade*.35f),4,1);geo.Segment(mid,mid+Quaternion.Euler(0,25,0)*d*spread*.3f,.01f*fade,.001f,Alpha(hot,fade*.3f),4,1);}
                if(age<.55f)Curve(foot,Vector3.right,Vector3.forward,spread,10,315,color,.035f,fade*.45f);
            }
        }
    }
}
