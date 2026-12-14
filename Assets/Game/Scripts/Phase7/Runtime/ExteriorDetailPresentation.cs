using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using Edrath.UI;
namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(960)]public sealed class ExteriorDetailPresentation:MonoBehaviour
    {
        [Serializable]public sealed class Site
        {
            public int Index,Triangles;public Transform Visual;public MeshFilter Forecourt;public Mesh BeforeMesh,AfterMesh;public Material BeforeGround,AfterGround,RestMaterial;public Light Key,RestLamp;public Vector3 RestPosition,LabelPosition;public Quaternion LabelRotation;
            [NonSerialized]public Renderer Stone;[NonSerialized]public Material[] StoneBefore;[NonSerialized]public Material LabelMaterial,LabelMaterialBefore;[NonSerialized]public TextMesh Label;[NonSerialized]public Vector3 LabelBefore;[NonSerialized]public Quaternion RotationBefore;[NonSerialized]public float SizeBefore;[NonSerialized]public string TextBefore;[NonSerialized]public Color ColorBefore;[NonSerialized]public CanonicalWorldLabel Billboard;[NonSerialized]public bool BillboardBefore;
            [NonSerialized]public Vector3 KeyPosition;[NonSerialized]public Quaternion KeyRotation;[NonSerialized]public float KeyIntensity,KeyRange,KeySpot;[NonSerialized]public Color KeyColor;[NonSerialized]public LightType KeyType;[NonSerialized]public bool Visible;[NonSerialized]public Renderer[] Wind;
        }
        public Site[] Sites=Array.Empty<Site>();public Material TextMaterial;public bool Detailed=true;public bool Ready{get;private set;}public int ActiveSites{get;private set;}
        ExteriorIntegrationPresentation integration;VeldrathWorldDirector world;MaterialPropertyBlock block;bool lastReduced;
        IEnumerator Start()
        {
            block=new MaterialPropertyBlock();
            while(integration==null||!integration.Ready||world==null||world.Canonical==null||!world.Canonical.RegionalEntrancesReady){integration=FindAnyObjectByType<ExteriorIntegrationPresentation>();world=FindAnyObjectByType<VeldrathWorldDirector>();yield return null;}
            var all=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach(var s in Sites)
            {
                s.Stone=all.Single(t=>t.name=="RegionalRestStone_"+(s.Index+1)).GetComponentInChildren<Renderer>();s.StoneBefore=s.Stone.sharedMaterials;
                s.Label=all.Single(t=>t.name=="RegionalEntranceRest_"+(s.Index+1)).GetComponentInChildren<TextMesh>();s.LabelBefore=s.Label.transform.position;s.RotationBefore=s.Label.transform.rotation;s.SizeBefore=s.Label.characterSize;s.TextBefore=s.Label.text;s.ColorBefore=s.Label.color;s.Billboard=s.Label.GetComponent<CanonicalWorldLabel>();s.BillboardBefore=s.Billboard.enabled;
                s.LabelMaterialBefore=s.Label.GetComponent<Renderer>().sharedMaterial;s.LabelMaterial=new Material(TextMaterial){name="RestInscription_"+(s.Index+1),mainTexture=s.LabelMaterialBefore.mainTexture};
                s.Wind=s.Visual.GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterial!=null&&r.sharedMaterial.HasProperty("_Wind")&&r.sharedMaterial.GetFloat("_Wind")>0).ToArray();s.KeyPosition=s.Key.transform.position;s.KeyRotation=s.Key.transform.rotation;s.KeyIntensity=s.Key.intensity;s.KeyRange=s.Key.range;s.KeyColor=s.Key.color;s.KeyType=s.Key.type;s.KeySpot=s.Key.spotAngle;
            }
            Font.textureRebuilt+=RefreshTextAtlases;Ready=true;Refresh();
        }
        void Update(){if(Ready)Refresh();}
        public void SetDetailed(bool value){Detailed=value;if(Ready)Refresh();}
        void Refresh()
        {
            if(world==null||world.Host==null||world.Host.Actor==null)return;ActiveSites=0;
            foreach(var s in Sites)
            {
                if(s.Forecourt==null||s.Stone==null||s.Label==null||s.Key==null)continue;var prior=integration.Sites[s.Index];float d=(world.Host.Actor.transform.position-prior.Portal).sqrMagnitude;bool visible=Detailed&&integration.Detailed&&isActiveAndEnabled&&d<130*130;
                if(visible)ActiveSites++;
                bool changed=s.Visible!=visible;if(changed)
                {
                    s.Visual.gameObject.SetActive(visible);s.Forecourt.sharedMesh=visible?s.AfterMesh:s.BeforeMesh;s.Forecourt.GetComponent<Renderer>().sharedMaterial=visible?s.AfterGround:s.BeforeGround;s.Stone.sharedMaterials=visible?new[]{s.RestMaterial}:s.StoneBefore;
                    s.Billboard.enabled=visible?false:s.BillboardBefore;s.Label.GetComponent<Renderer>().sharedMaterial=visible?s.LabelMaterial:s.LabelMaterialBefore;s.Label.text=visible?"Descansar":s.TextBefore;s.Label.characterSize=visible?.024f:s.SizeBefore;s.Label.color=visible?new Color(.79f,.75f,.57f):s.ColorBefore;
                    if(!visible){s.Label.transform.SetPositionAndRotation(s.LabelBefore,s.RotationBefore);RestoreLight(s);}s.Visible=visible;
                }
                if(visible&&(changed||lastReduced!=EdrathUiTheme.ReducedMotion))
                {
                    s.Label.transform.SetPositionAndRotation(s.LabelPosition,s.LabelRotation);
                    s.Key.type=LightType.Spot;s.Key.transform.SetPositionAndRotation(prior.Portal+prior.Outward*7+Vector3.up*4,Quaternion.LookRotation(-prior.Outward*5-Vector3.up*3));s.Key.range=9;s.Key.spotAngle=105;s.Key.intensity=2.7f;s.Key.color=new Color(.93f,.84f,.64f);
                    block.Clear();block.SetFloat("_MotionScale",EdrathUiTheme.ReducedMotion?0:1);foreach(var r in s.Wind)r.SetPropertyBlock(block);
                }
                s.RestLamp.enabled=visible&&d<28*28&&Time.timeScale>0;
            }lastReduced=EdrathUiTheme.ReducedMotion;
        }
        static void RestoreLight(Site s){s.Key.type=s.KeyType;s.Key.transform.SetPositionAndRotation(s.KeyPosition,s.KeyRotation);s.Key.intensity=s.KeyIntensity;s.Key.range=s.KeyRange;s.Key.color=s.KeyColor;s.Key.spotAngle=s.KeySpot;}
        void OnDisable(){if(Ready)Refresh();}
        void OnEnable(){if(Ready)Refresh();}
        void RefreshTextAtlases(Font font){foreach(var s in Sites)if(s.LabelMaterial!=null&&s.LabelMaterialBefore!=null)s.LabelMaterial.mainTexture=s.LabelMaterialBefore.mainTexture;}
        void OnDestroy(){Font.textureRebuilt-=RefreshTextAtlases;foreach(var s in Sites)if(s.LabelMaterial!=null)Destroy(s.LabelMaterial);}
    }
}
