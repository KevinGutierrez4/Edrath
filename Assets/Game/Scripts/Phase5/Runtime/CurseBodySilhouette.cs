using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Phase5
{
    // Reads the composed pose only to distribute separate moving particles over the body.
    // No rendered mask, outline or replacement character sprite is created.
    [DefaultExecutionOrder(520)]
    public sealed class CurseBodySilhouette:MonoBehaviour
    {
        // Retained for old serialized candidates/authoring recipes; always disabled.
        [HideInInspector] public SpriteRenderer Veil,Rim;
        public ParticleSystem Motes;
        readonly ParticleSystem.Particle[] particles=new ParticleSystem.Particle[50];
        readonly System.Diagnostics.Stopwatch timer=new System.Diagnostics.Stopwatch();
        readonly Vector2Int[] samples=new Vector2Int[50];
        readonly Dictionary<uint,int> anchors=new Dictionary<uint,int>(50);
        int sampleCount;
        CharacterAppearance appearance;SpriteRenderer portrait;ParticleSystemRenderer moteRenderer;
        Sprite source;Vector2 pivot;float pixelsPerUnit;
        public bool Bound=>portrait!=null;
        public int OpaquePixels {get;private set;}
        public int MaskRefreshes {get;private set;}
        public float VerticalCoverage {get;private set;}
        public double LastCpuMs {get;private set;}
        public void Bind(GameObject owner)
        {
            if(Bound||owner==null||Motes==null)return;
            DisableLegacyOverlays();
            var avatar=owner.GetComponent<PixelMotionAvatar>();appearance=owner.GetComponent<CharacterAppearance>();
            if(avatar==null||avatar.Portrait==null)return;
            portrait=avatar.Portrait;source=null;anchors.Clear();sampleCount=Mathf.Clamp(Motes.main.maxParticles,1,samples.Length);
            moteRenderer=Motes.GetComponent<ParticleSystemRenderer>();Refresh();
        }
        void LateUpdate()
        {
            if(!Bound||Time.timeScale<=0)return;
            timer.Restart();Refresh();
            if(moteRenderer!=null)moteRenderer.enabled=portrait.enabled&&OpaquePixels>0;
            if(source==null||OpaquePixels==0)return;
            int count=Motes.GetParticles(particles);
            for(int i=0;i<count;i++)
            {
                int anchor;
                if(!anchors.TryGetValue(particles[i].randomSeed,out anchor))
                {anchor=anchors.Count%sampleCount;anchors.Add(particles[i].randomSeed,anchor);}
                var pixel=samples[anchor];var local=new Vector3((pixel.x+.5f-pivot.x)/pixelsPerUnit,(pixel.y+.5f-pivot.y)/pixelsPerUnit,0);
                float elapsed=Mathf.Max(0,particles[i].startLifetime-particles[i].remainingLifetime),phase=anchor*2.3999632f;
                local.x+=Mathf.Sin(phase+elapsed*5)*(.03f+elapsed*.075f)+Mathf.Cos(phase)*elapsed*.04f;
                local.y+=elapsed*(.14f+.08f*((anchor*7)%11)/10f);
                if(portrait.flipX)local.x=-local.x;if(portrait.flipY)local.y=-local.y;
                particles[i].position=portrait.transform.TransformPoint(local)-portrait.transform.forward*.015f;particles[i].velocity=Vector3.zero;
            }
            Motes.SetParticles(particles,count);
            if(moteRenderer!=null){moteRenderer.sortingLayerID=portrait.sortingLayerID;moteRenderer.sortingOrder=portrait.sortingOrder+22;}
            timer.Stop();LastCpuMs=timer.Elapsed.TotalMilliseconds;
        }
        void Refresh()
        {
            var next=appearance!=null&&appearance.CompositeSprite!=null?appearance.CompositeSprite:portrait.sprite;
            if(next==source)return;
            source=next;OpaquePixels=0;if(next==null||!next.texture.isReadable)return;
            int width=(int)next.rect.width,height=(int)next.rect.height;var raw=next.texture.GetPixels32();int stride=next.texture.width;
            pivot=next.pivot;pixelsPerUnit=next.pixelsPerUnit;
            int ox=(int)next.rect.x,oy=(int)next.rect.y,minY=height,maxY=0;OpaquePixels=0;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {if(raw[(oy+y)*stride+ox+x].a>32){OpaquePixels++;minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}}
            if(OpaquePixels==0)return;
            int lowest=height,highest=0;
            for(int i=0;i<sampleCount;i++)
            {
                int row=Mathf.RoundToInt(Mathf.Lerp(minY,maxY,(i+.5f)/sampleCount)),chosen=row,total=0;
                for(int radius=0;radius<height&&total==0;radius++)for(int sign=0;sign<(radius==0?1:2)&&total==0;sign++)
                {int y=row+(sign==0?radius:-radius);if(y<0||y>=height)continue;for(int x=0;x<width;x++)if(raw[(oy+y)*stride+ox+x].a>32)total++;if(total>0)chosen=y;}
                int wanted=total==0?0:(i*7)%total,index=0,pick=width/2;
                for(int x=0;x<width;x++)if(raw[(oy+chosen)*stride+ox+x].a>32){if(index++==wanted){pick=x;break;}}
                samples[i]=new Vector2Int(pick,chosen);lowest=Mathf.Min(lowest,chosen);highest=Mathf.Max(highest,chosen);
            }
            VerticalCoverage=maxY>minY?(highest-lowest)/(float)(maxY-minY):0;
            MaskRefreshes++;
        }
        void DisableLegacyOverlays(){if(Veil!=null)Veil.enabled=false;if(Rim!=null)Rim.enabled=false;}
        void OnDisable(){DisableLegacyOverlays();appearance=null;portrait=null;source=null;moteRenderer=null;anchors.Clear();OpaquePixels=0;}
    }
}
