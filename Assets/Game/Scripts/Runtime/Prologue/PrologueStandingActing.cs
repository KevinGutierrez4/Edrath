using Edrath.ArtTests;
using UnityEngine;
namespace Edrath.Prologue
{
    public sealed class PrologueStandingActing:MonoBehaviour,IPixelActionPresenter
    {
        [SerializeField] PrologueContent content;
        [SerializeField] PrologueOpeningPerformance opening;
        PixelMotionAvatar avatar;float until;
        public void Configure(PrologueContent data,PrologueOpeningPerformance cinematic=null){content=data;opening=cinematic;}
        void Start(){avatar=GetComponent<PixelMotionAvatar>();avatar.ConfigureAdditionalController(content.actingController);avatar.ActionPresenter=this;}
        public void Observe(){until=Time.time+1.5f;}
        public bool TryPresent(int direction,out PixelActionPresentation presentation)
        {
            float frame=0;bool active=false;
            if(opening!=null)
            {
                float t=(float)opening.Timeline.time;
                if(t>=17.3f&&t<18.8f){active=true;frame=Mathf.Lerp(0,4,(t-17.3f)/1.5f);}
                if(t>=25.3f&&t<27.4f){active=true;frame=Mathf.Lerp(5,12,(t-25.3f)/2.1f);}
            }
            else if(Time.time<until){active=true;frame=Mathf.Lerp(5,11,1-(until-Time.time)/1.5f);}
            presentation=new PixelActionPresentation(direction==7?"PrologueStanding_FrontRight":"PrologueStanding_FrontLeft",Mathf.Clamp01(frame/16));
            return active&&(direction==1||direction==7);
        }
        void OnDestroy(){if(avatar!=null&&ReferenceEquals(avatar.ActionPresenter,this))avatar.ActionPresenter=null;}
    }
}
