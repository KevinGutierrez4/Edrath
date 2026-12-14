using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.UI
{
    [DisallowMultipleComponent]
    public sealed class EdrathCanvasPresentation : MonoBehaviour
    {
        IEnumerator Start()
        {
            if(GetComponent<Edrath.Learning.AccessibleCanvasScale>()==null)gameObject.AddComponent<Edrath.Learning.AccessibleCanvasScale>();
            // Start runs after the code-built view has assigned content and layout.
            bool screen=name=="CharacterCreator"||name=="PauseAndCamera"||name=="WeaponArsenal";
            if(screen)
            {
                var rootImage=GetComponent<Image>();if(rootImage!=null)rootImage.color=EdrathUiTheme.Ink;
                if(name=="PauseAndCamera")TravelCanvas.Mount(transform,"Camp");
                else EdrathAmbientStage.Create(transform);
            }
            if(name=="InventoryUI"&&transform.Find("InventoryPanel") is RectTransform bag)
                TravelCanvas.Mount(transform,"Desk",bag);
            if(name=="WorldAtlas"){
                TravelCanvas.Mount(transform,"Desk");
                var foot=transform.Find("AtlasFooter");
                if(foot){
                    var wash=EdrathUiTheme.Fill(foot,"Leather").gameObject.AddComponent<Image>();
                    wash.transform.SetAsFirstSibling();wash.raycastTarget=false;
                    InkboundArt.Paint(wash,"Hide",EdrathUiTheme.Hex(0x091419,.92f));
                    var controls=foot.Find("Legend/Text")?.GetComponent<Text>();
                    if(controls)controls.color=EdrathUiTheme.Ivory;
                }
                var header=transform.Find("AtlasHeader");
                if(header)foreach(var b in header.GetComponentsInChildren<Button>(true)){
                    var wash=EdrathUiTheme.Fill(b.transform,"Charcoal").gameObject.AddComponent<Image>();
                    wash.transform.SetAsFirstSibling();wash.raycastTarget=false;
                    InkboundArt.Paint(wash,"Wash",EdrathUiTheme.Hex(0x101D20,.78f));
                }
                var outer=transform.Find("FrameOuter");var inner=transform.Find("FrameInner");
                if(outer)outer.GetComponent<Image>().enabled=false;
                if(inner)inner.GetComponent<Image>().color=EdrathUiTheme.Hex(0x071115,.55f);
            }
            foreach(var image in GetComponentsInChildren<Image>(true))
            {
                if(image==null||image.GetComponent<Button>()!=null||image.GetComponentInParent<Button>()!=null||image.sprite!=null)continue;
                var r=image.rectTransform;if(r==transform)continue;
                // Explicit panel contracts; resource fills, item icons, sprite previews and targeting remain intact.
                string n=image.name;
                if(n=="PausePanel"){image.color=Color.clear;continue;}
                if(n=="PlayerResources"||n=="Encounter"||n=="Boss"||n=="Rewards"||n=="Equipment"||n=="EncounterActions"||n=="Controls"||n=="PreviousGames"||n=="CreatorPanel"||n=="PausePanel"||n=="Vitals"||n=="WeaponP0"||n=="WeaponControls")
                {
                    image.color=EdrathUiTheme.Hex(0x1B1B22,.95f);image.raycastTarget=false;
                    var frame=EdrathUiTheme.Fill(r,"CarvedPanelBorder");EdrathUiTheme.Frame(frame,Color.clear,EdrathUiTheme.Hex(0xB69B63,.50f));
                }
            }
            foreach(string panelName in new[]{"CreatorPanel","PausePanel"})
            {
                var panel=transform.Find(panelName) as RectTransform;if(panel==null)continue;
                if(panel.GetComponent<EdrathFrame>()==null)EdrathUiTheme.Frame(panel,EdrathUiTheme.Hex(0x16161D,.92f),EdrathUiTheme.Hex(0xB69B63,.8f));
                // Frame is drawn on the parent behind its existing children; no controls moved.
            }
            foreach(var image in GetComponentsInChildren<Image>(true))if(image.name=="CreatorPanel"||image.name=="PausePanel"||image.name=="OptionsPanel")EdrathBotanicalOrnament.Attach(image.transform);
            if(name=="PlayerGuide"||name=="WorldAtlas"||name=="VeldrathCampaignQuests"||name=="InventoryStationUI"||name=="VeldrathRestPanel"||name=="InventoryUI"||name=="PauseAndCamera"||name=="CampaignDifficulty"||name=="WeaponArsenal"||name=="EdrathOptions")
                InkboundArt.Style(GetComponent<Canvas>());
            yield break;
        }
    }
}
