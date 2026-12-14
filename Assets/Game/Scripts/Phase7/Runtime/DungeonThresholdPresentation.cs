using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(800)]public sealed class DungeonThresholdPresentation:MonoBehaviour
    {
        [Serializable]public sealed class Entrance
        {
            public int Index;public Transform Root;public Vector3 Portal,Outward,SignPosition;public Quaternion SignRotation;public Vector3[] Approach;
            public GameObject LegacyLandmark,AlignedLandmark;[NonSerialized]public bool LegacyWasActive;
        }
        public Entrance[] Entries=Array.Empty<Entrance>();public Transform CollisionRoot;public int AuthoredTriangles,ReusedTriangles;public Renderer[] ViewProps=Array.Empty<Renderer>();
        public GameObject SanctuaryVeil;public Collider SanctuaryBarrier;public UnityEngine.AI.NavMeshObstacle SanctuaryObstacle;
        public bool Ready{get;private set;}public int BoundNames{get;private set;}
        VeldrathWorldDirector world;
        sealed class SavedName{public TextMesh Text;public string Value;public float Size,AppliedSize;public TextAnchor Anchor;public Vector3 Position;public Quaternion Rotation;public Behaviour Billboard;public bool WasEnabled;public Transform Portal;public Quaternion PortalRotation;}
        SavedName[] saved=Array.Empty<SavedName>();
        IEnumerator Start()
        {
            while(world==null||!world.Ready||world.Canonical==null||!world.Canonical.RegionalEntrancesReady||gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<DungeonExteriorSector>()).Any(s=>!s.Bound))
            {world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            var first=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FirstLamentEntrancePresentation>()).FirstOrDefault(f=>f.Exterior);while(first!=null&&!first.Bound)yield return null;
            var list=new System.Collections.Generic.List<SavedName>();
            foreach(var entry in Entries)
            {
                // Existing landscape road ribbon is 0.055 m above ground; keep the
                // visual threshold stones visible above it, without changing physics.
                var trail=entry.Root.Find("D"+(entry.Index+1)+"_ThresholdTrail");if(trail!=null)trail.localPosition=Vector3.up*.04f;
                var portal=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).First(t=>t.name=="RegionalDungeonEntrance_"+(entry.Index+1));var text=portal.GetComponentInChildren<TextMesh>();
                var billboard=text.GetComponent<CanonicalWorldLabel>();list.Add(new SavedName{Text=text,Value=text.text,Size=text.characterSize,Anchor=text.anchor,Position=text.transform.position,Rotation=text.transform.rotation,Billboard=billboard,WasEnabled=billboard!=null&&billboard.enabled,Portal=portal,PortalRotation=portal.rotation});
                if(entry.Index>0)portal.rotation=entry.Root.rotation;
                if(billboard!=null)billboard.enabled=false;text.anchor=TextAnchor.MiddleCenter;text.transform.SetPositionAndRotation(entry.SignPosition,entry.SignRotation);text.characterSize=.07f;
                text.text=new[]{"Raíces del\nPrimer Lamento","Arboleda de\nlos Susurros","Catacumbas del\nPolen Negro","Santuario de\nlas Raíces"}[entry.Index];BoundNames++;
            }
            saved=list.ToArray();foreach(var e in Entries)if(e.LegacyLandmark!=null){e.LegacyWasActive=e.LegacyLandmark.activeSelf;e.LegacyLandmark.SetActive(false);e.AlignedLandmark.SetActive(true);}yield return null;
            foreach(var s in saved){float width=s.Text.GetComponent<Renderer>().bounds.size.magnitude;if(width>.1f)s.Text.characterSize=Mathf.Clamp(s.Text.characterSize*2.1f/width,.035f,.15f);s.AppliedSize=s.Text.characterSize;}
            Resources.Load<VeldrathApproachCurves>("VeldrathApproachCurves").Apply(this);
            gameObject.AddComponent<VeldrathPortalSkyline>().Build(Entries,world.Host.Actor.transform);
            Ready=true;
        }
        void LateUpdate()
        {
            if(!Ready||world==null||world.Host==null)return;bool locked=!(world.Canonical.Facts.sliceSanctuaryAccess||world.Canonical.Facts.PreviousDungeonsCompleted==3);if(SanctuaryVeil!=null)SanctuaryVeil.SetActive(locked);if(SanctuaryBarrier!=null)SanctuaryBarrier.enabled=locked;if(SanctuaryObstacle!=null)SanctuaryObstacle.enabled=locked;var camera=world.Host.Arena.Binding.CameraRig.Output;var d=world.Host.Actor.transform.position+Vector3.up*.95f-camera.transform.position;var ray=new Ray(camera.transform.position,d.normalized);
            foreach(var r in ViewProps)if(r!=null)
            {
                // A gateway's bounds include its empty opening: treating the entire
                // bounds as solid would erase the arch on the final approach.
                if(Entries.Any(e=>e.AlignedLandmark!=null&&r.transform.IsChildOf(e.AlignedLandmark.transform))){r.forceRenderingOff=false;continue;}
                var b=r.bounds;b.Expand(.12f);r.forceRenderingOff=b.Contains(camera.transform.position)||(b.IntersectRay(ray,out float at)&&at<d.magnitude-.3f);
            }
        }
        void OnDisable()
        {
            foreach(var e in Entries)if(e.LegacyLandmark!=null){e.LegacyLandmark.SetActive(e.LegacyWasActive);if(e.AlignedLandmark!=null)e.AlignedLandmark.SetActive(false);}
            foreach(var r in ViewProps)if(r!=null)r.forceRenderingOff=false;
            foreach(var s in saved)if(s.Text!=null){if(s.Portal!=null)s.Portal.rotation=s.PortalRotation;s.Text.text=s.Value;s.Text.characterSize=s.Size;s.Text.anchor=s.Anchor;s.Text.transform.SetPositionAndRotation(s.Position,s.Rotation);if(s.Billboard!=null)s.Billboard.enabled=s.WasEnabled;}
        }
        void OnEnable()
        {
            if(!Ready)return;
            foreach(var e in Entries)if(e.LegacyLandmark!=null){e.LegacyLandmark.SetActive(false);e.AlignedLandmark.SetActive(true);}
            for(int i=0;i<saved.Length;i++){var s=saved[i];var e=Entries[i];if(s.Text==null)continue;if(e.Index>0)s.Portal.rotation=e.Root.rotation;if(s.Billboard!=null)s.Billboard.enabled=false;s.Text.anchor=TextAnchor.MiddleCenter;s.Text.characterSize=s.AppliedSize;s.Text.transform.SetPositionAndRotation(e.SignPosition,e.SignRotation);s.Text.text=new[]{"Raíces del\nPrimer Lamento","Arboleda de\nlos Susurros","Catacumbas del\nPolen Negro","Santuario de\nlas Raíces"}[i];}
        }
    }
}
