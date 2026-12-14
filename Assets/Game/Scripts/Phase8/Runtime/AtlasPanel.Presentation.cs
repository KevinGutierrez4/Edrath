using UnityEngine;
using Edrath.UI;
using Edrath.Exploration;
namespace Edrath.Atlas
{
    public sealed partial class AtlasPanel
    {
        UnityEngine.UI.Text atlasSection,atlasState;
        void BuildPresentation()
        {
            GetComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Ink;EdrathBotanicalOrnament.Attach(transform,true);EdrathBotanicalOrnament.Attach(Detail);
            mapArea.GetComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Hex(0x121F24);
            Detail.GetComponent<UnityEngine.UI.Image>().color=EdrathUiTheme.Hex(0x141C20);
            EdrathPageTexture.Attach(Detail,true);EdrathEngraving.Create(Detail,"CartographerSeal",5,12,12,60,60);
            var rose=EdrathEngraving.Create(mapArea,"CompassRose",5,0,0,72,72);var compass=rose.rectTransform;compass.anchorMin=compass.anchorMax=Vector2.one;compass.pivot=Vector2.one;compass.anchoredPosition=new Vector2(-18,-35);
            var north=mapArea.Find("North").GetComponentInChildren<UnityEngine.UI.Text>();north.text="N";north.rectTransform.parent.GetComponent<RectTransform>().offsetMin=new Vector2(-74,-35);north.rectTransform.parent.GetComponent<RectTransform>().offsetMax=new Vector2(-34,-10);
            atlasSection=Label(Rect("DetailHeading",Detail,new Vector2(0,1),Vector2.one,new Vector2(80,-39),new Vector2(-18,-12)),"Text","EXPLORACIÓN",18,Gold);
            atlasState=Label(Rect("DetailState",Detail,new Vector2(0,1),Vector2.one,new Vector2(80,-79),new Vector2(-18,-40)),"Text","",13,Paper);
            foreach(var b in links)EdrathPanelStyle.Button(b);
            foreach(var m in markers)if(m.label!=null){EdrathPanelStyle.Text(m.label,14);}
            status.fontSize=13;status.color=EdrathUiTheme.Muted;
            foreach(var text in GetComponentsInChildren<UnityEngine.UI.Text>(true))EdrathPanelGlyphs.Attach(text);
        }
        void RefreshPresentation()
        {
            if(atlasSection==null)return;bool portrait=DisplayHeight>DisplayWidth;var region=Rig.RegionIndex<0?null:catalogue.regions[Rig.RegionIndex];
            atlasSection.text=SelectedSite==null?"EXPLORACIÓN":"LUGAR SELECCIONADO";
            atlasState.text=SelectedSite!=null?(session.Completed(SelectedSite)?"COMPLETADO":session.Discovered(SelectedSite)?"DESCUBIERTO":"POR EXPLORAR"):region==null?"Selecciona una región en el mapa":session.Available(region.id)?"REGIÓN ACCESIBLE":"REGIÓN BLOQUEADA";
            atlasState.color=SelectedSite!=null&&session.Completed(SelectedSite)?EdrathUiTheme.Hex(0xB5CDA9):EdrathUiTheme.Muted;
            descriptionViewport.anchorMin=Vector2.zero;descriptionViewport.anchorMax=Vector2.one;
            descriptionViewport.offsetMin=new Vector2(18,region==null?18:portrait?116:228);descriptionViewport.offsetMax=new Vector2(-18,-96);
            for(int i=0;i<5;i++)EdrathPanelStyle.Button(toolbar.Find("Tab"+i).GetComponentInChildren<UnityEngine.UI.Button>(),Rig.RegionIndex==i-1);
            for(int i=0;i<4;i++)
            {
                var root=(RectTransform)Detail.Find("DungeonLink"+i);var b=root.GetComponentInChildren<UnityEngine.UI.Button>(true);
                if(portrait){int row=i/2,col=i%2;root.anchorMin=new Vector2(col*.5f,0);root.anchorMax=new Vector2((col+1)*.5f,0);root.offsetMin=new Vector2(12,12+(1-row)*50);root.offsetMax=new Vector2(-12,56+(1-row)*50);}
                else{root.anchorMin=Vector2.zero;root.anchorMax=Vector2.right;root.offsetMin=new Vector2(12,12+(3-i)*52);root.offsetMax=new Vector2(-12,58+(3-i)*52);}
                if(region==null)continue;var site=region.sites[i];var t=b.GetComponentInChildren<UnityEngine.UI.Text>(true);t.fontSize=13;t.text="D"+(i+1)+" · "+site.name+"\n"+(session.Completed(site.id)?"Completada":session.SiteAvailable(site.id)?"Explorar":"Acceso bloqueado");
                EdrathPanelStyle.Button(b,SelectedSite==site.id);
            }
            ReflowDescription();
        }
        void DressMarker(Marker marker)
        {
            if(marker.site==null||marker.label==null)return;
            bool chosen=SelectedSite==marker.site.id;
            marker.label.gameObject.SetActive(Rig.RegionIndex>=0||marker.site.kind==AtlasSiteKind.City);
            marker.label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,chosen?260:100);
            if(chosen)marker.label.text=marker.site.name;
            else marker.label.text=marker.site.kind==AtlasSiteKind.Dungeon?"D"+(System.Array.IndexOf(catalogue.regions[marker.region].sites,marker.site)+1):marker.site.kind==AtlasSiteKind.City?marker.site.name:"";
            marker.rect.sizeDelta=Vector2.one*(chosen?34:marker.site.kind==AtlasSiteKind.City?22:26);
        }
    }
}
