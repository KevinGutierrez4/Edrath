using System;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        public const string ApothecaryQuest="campaign:f9:last-apothecary",ApothecaryReward="campaign:f9:last-apothecary:delivery";
        public static string ApothecarySourceId(int index)=>"campaign:f9:apothecary:ingredient:"+(index+1);
        public Vector3 ApothecaryPosition{get;private set;}
        public bool ApothecaryTalking=>apothecaryPanel!=null&&apothecaryPanel.gameObject.activeSelf;
        public Vector3 ApothecaryIngredientPosition(int index)
        {var p=VeldrathRegionalLocations.ApothecaryIngredientXZ(index);return At(p.x,p.y);}
        string ApothecaryObjectiveLine()
        {
            if(apothecary==null)return "";var s=Host.Actor.Session;
            if(s.QuestComplete(ApothecaryQuest))return "\nBoticario: encargo entregado";
            if(!s.QuestAccepted(ApothecaryQuest))return "\nBoticario: encargo disponible · M Atlas";
            int count=0;foreach(string id in apothecary.IngredientItems)if(s.Count(id)>0)count++;
            return count==3?"\nBoticario: vuelve para entregar · M Atlas":"\nBoticario: ingredientes "+count+"/3 · M Atlas";
        }
        VeldrathApothecaryDefinition apothecary;RectTransform apothecaryPanel;UnityEngine.UI.Text apothecaryText;
        UnityEngine.UI.Button apothecaryAccept,apothecaryDeliver;InventorySession apothecarySession;
        void InitializeApothecary()
        {
            if(!RegionalEntrancesReady)return;
            apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");if(apothecary==null)throw new InvalidOperationException("Authored F9 apothecary configuration is missing.");apothecary.Validate();
            var npcXZ=VeldrathRegionalLocations.ApothecaryXZ;ApothecaryPosition=At(npcXZ.x,npcXZ.y);var npc=new GameObject("Boticario de Veldrath");SceneManager.MoveGameObjectToScene(npc,gameObject.scene);npc.transform.SetPositionAndRotation(ApothecaryPosition,Quaternion.Euler(0,180,0));
            var collider=npc.AddComponent<CapsuleCollider>();collider.height=1.75f;collider.radius=.35f;collider.center=Vector3.up*.875f;
            var obstacle=npc.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Capsule;obstacle.height=1.75f;obstacle.radius=.35f;obstacle.center=collider.center;obstacle.carving=true;
            var plane=new GameObject("ApothecaryBillboardY");plane.transform.SetParent(npc.transform,false);plane.transform.localScale=Vector3.one*apothecary.VisualScale;var body=plane.AddComponent<SpriteRenderer>();
            body.sharedMaterial=Host.Arena.SpriteMaterial;body.sprite=apothecary.Art.Frame(0,0);plane.AddComponent<Edrath.ArtTests.SpriteYBillboard>().Bind(Host.Arena.Binding.CameraRig.Output);
            var view=npc.AddComponent<VeldrathApothecaryView>();view.World=this;view.Art=apothecary.Art;view.Body=body;view.Camera=Host.Arena.Binding.CameraRig.Output;
            npc.AddComponent<HumanoidVisualGrounding>().Bind(body,apothecary.Art.Frame(0,0),npc.transform);
            var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);shadow.name="ApothecaryContactShadow";shadow.transform.SetParent(npc.transform,false);shadow.GetComponent<Collider>().enabled=false;Destroy(shadow.GetComponent<Collider>());shadow.transform.localPosition=Vector3.up*.014f;shadow.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,Vector3.up);shadow.transform.localScale=new Vector3(.8f,.5f,1);shadow.GetComponent<Renderer>().sharedMaterial=Host.Arena.ShadowMaterial;
            for(int i=0;i<3;i++)
            {
                Host.AddWorldSource(ApothecarySourceId(i),ItemCatalogue.Get(apothecary.IngredientItems[i]).Name,ResourceSourceKind.Plant,ApothecaryIngredientPosition(i));
                var source=Host.Sources.Single(s=>s.PersistentId==ApothecarySourceId(i));source.Grants=new[]{new ItemStack(apothecary.IngredientItems[i],1)};source.Experience=0;source.OneTime=true;source.RequiredQuest=ApothecaryQuest;
            }
            apothecaryPanel=PrototypeUiFactory.Rect("ApothecaryDialogue",canvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-310,-215),new Vector2(310,215));apothecaryPanel.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(15,24,26,255);
            apothecaryText=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Speech",apothecaryPanel,Vector2.zero,Vector2.one,new Vector2(24,136),new Vector2(-24,-24)),"Text","",19);apothecaryText.alignment=TextAnchor.UpperLeft;
            var action=PrototypeUiFactory.Rect("Accept",apothecaryPanel,Vector2.zero,Vector2.zero,new Vector2(24,74),new Vector2(596,120));apothecaryAccept=PrototypeUiFactory.Button(action,"AcceptApothecaryQuest","Aceptar: El último boticario",()=>AcceptApothecaryQuest());
            apothecaryDeliver=PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Delivery",apothecaryPanel,Vector2.zero,Vector2.zero,new Vector2(24,74),new Vector2(596,120)),"DeliverApothecaryIngredients","Entregar los tres ingredientes",()=>DeliverApothecaryIngredients());
            PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Close",apothecaryPanel,Vector2.zero,Vector2.zero,new Vector2(24,24),new Vector2(596,68)),"CloseApothecary","Volver",()=>Host.Panel.Close());apothecaryPanel.gameObject.SetActive(false);
            apothecarySession=Host.Actor.Session;apothecarySession.Changed+=RefreshApothecaryPanel;
        }
        public bool TalkToApothecary()
        {
            if(apothecary==null||!Usable||Host.Arena.State==Edrath.Enemies.ArenaState.Fighting||!Near(ApothecaryPosition)||!Host.Panel.BeginContext("Boticario"))return false;
            apothecaryPanel.gameObject.SetActive(true);RefreshApothecaryPanel();
            Edrath.Audio.NpcConversationAudio.For(Host.gameObject).Speak(1,apothecaryText.text,ApothecaryPosition,()=>ApothecaryTalking&&Host!=null&&Host.Arena.PlayerVitals.Alive);return true;
        }
        public bool AcceptApothecaryQuest()
        {
            if(!ApothecaryTalking||!Near(ApothecaryPosition)||!Host.Panel.IsOpen)return false;
            bool ok=Host.Actor.Session.AcceptQuest(ApothecaryQuest);if(ok)World.SetNotice("El último boticario · busca ingredientes junto a D1, D2 y D3.");RefreshApothecaryPanel();return ok;
        }
        public bool DeliverApothecaryIngredients()
        {
            if(!ApothecaryTalking||!Near(ApothecaryPosition)||!Host.Panel.IsOpen)return false;
            var costs=apothecary.IngredientItems.Select(id=>new ItemStack(id,1)).ToArray();
            bool ok=Host.Actor.Session.CompleteItemDeliveryQuest(ApothecaryQuest,ApothecaryReward,costs,apothecary.Experience,apothecary.Reward);
            World.SetNotice(ok?"El último boticario · ingredientes entregados.":"Revisa los tres ingredientes y el espacio de la mochila. La entrega no consumió objetos.");RefreshApothecaryPanel();return ok;
        }
        void RefreshApothecaryPanel()
        {
            if(apothecary==null||apothecaryText==null)return;var session=Host.Actor.Session;bool accepted=session.QuestAccepted(ApothecaryQuest),done=session.QuestComplete(ApothecaryQuest);
            string text="EL ÚLTIMO BOTICARIO\n\n"+(done?"Ya recibí los tres ingredientes.":"Busco tres ingredientes para una cura olvidada.\nLos encontrarás junto a las entradas D1, D2 y D3.");
            if(!done){text+="\n\n";foreach(string id in apothecary.IngredientItems)text+=ItemCatalogue.Get(id).Name+": "+Mathf.Min(1,session.Count(id))+"/1\n";text+="\nRecompensa: "+apothecary.Experience+" EXP y pociones.";}
            apothecaryText.text=text;apothecaryAccept.gameObject.SetActive(!accepted&&!done);apothecaryDeliver.gameObject.SetActive(accepted&&!done);apothecaryDeliver.interactable=apothecary.IngredientItems.All(id=>session.Count(id)>0);
        }
        void TickApothecary()
        {
            if(!ApothecaryTalking)return;if(!Near(ApothecaryPosition)||!Host.Arena.PlayerVitals.Alive){Host.Panel.Close();return;}
            var size=((RectTransform)canvas.transform).rect.size;apothecaryPanel.localScale=Vector3.one*Mathf.Min(1,(size.x-24)/620,(size.y-24)/430);
        }
        void SyncApothecaryFacts()
        {
            if(apothecarySession==null)return;int mask=0;for(int i=0;i<3;i++)if(apothecarySession.HasClaimed(ApothecarySourceId(i)))mask|=1<<i;
            if(mask>0||Facts.Regional!=null){Facts.EnableRegionalCampaign();Facts.Regional.ingredientSourceMask=mask;}
        }
        void CloseApothecary(){if(apothecaryPanel!=null)apothecaryPanel.gameObject.SetActive(false);}
        void DisposeApothecary(){if(apothecarySession!=null)apothecarySession.Changed-=RefreshApothecaryPanel;}
    }
}
