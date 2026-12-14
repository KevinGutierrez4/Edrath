using System;
using System.Globalization;
using System.IO;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using TMPro;
using UnityEngine;

namespace Edrath.UI
{
    public sealed class CampaignResumeSummary
    {
        public bool Available {get;private set;}
        public string Name {get;private set;}="";
        public string Location {get;private set;}="";
        public string FileDate {get;private set;}="Fecha del archivo no disponible";
        public bool Recovered {get;private set;}
        public static CampaignResumeSummary Read(SaveLoadResult result,SaveStore store)
        {
            var view=new CampaignResumeSummary();if(!Bootstrap.CanResumeCampaign(result))return view;
            view.Available=true;view.Recovered=result.Status==SaveLoadStatus.BackupRecovered;
            view.Name=string.IsNullOrWhiteSpace(result.Data.character?.Name)?"Errante":result.Data.character.Name.Trim();
            string id=result.Data.sceneId;int dungeon=PhaseSevenScenes.LocalDungeonIndex(id);
            if(id==PhaseSevenScenes.SanctuaryId)dungeon=3;
            if(dungeon<0)dungeon=VeldrathRegionalLocations.EntranceRestIndex(result.Data.restPointId);
            view.Location=dungeon>=0?"Veldrath · "+VeldrathRegionalLocations.DungeonName(dungeon):"Veldrath · Bosque Marchito";
            if(Bootstrap.IsPrologueSnapshot(result.Data))view.Location="Prólogo · Ruinas prohibidas";
            // Read file metadata, never rewrite/migrate a checkpoint to decorate the menu.
            string file=store==null?null:view.Recovered?store.BackupPath:store.FilePath;
            try
            {
                if(file!=null&&File.Exists(file))view.FileDate="Archivo · "+File.GetLastWriteTimeUtc(file).ToLocalTime().ToString("dd MMM yyyy · HH:mm",CultureInfo.GetCultureInfo("es-ES"));
            }
            catch(IOException){}catch(UnauthorizedAccessException){}
            return view;
        }
    }
    public sealed class EdrathContinueCard : MonoBehaviour
    {
        public CampaignResumeSummary Summary {get;private set;}
        public RectTransform Rect => (RectTransform)transform;
        public void Initialize(CampaignResumeSummary summary)
        {
            Summary=summary;gameObject.SetActive(summary.Available);if(!summary.Available)return;
            EdrathUiTheme.Frame(Rect,EdrathUiTheme.Hex(0x10201D,.94f),EdrathUiTheme.Hex(0xB69B63,.58f));
            Label("Eyebrow",summary.Recovered?"CONTINUAR · COPIA RECUPERADA":"TU ÚLTIMO DESCANSO",14,EdrathUiTheme.Brass,28,32);
            Label("SavedCharacter",summary.Name,32,EdrathUiTheme.Ivory,58,50,true);
            Label("SavedLocation",summary.Location,20,EdrathUiTheme.Ivory,113,63);
            Label("SavedFileDate",summary.FileDate,16,EdrathUiTheme.Muted,185,31);
        }
        void Label(string name,string value,float size,Color color,float top,float height,bool serif=false)
        {
            var rect=EdrathUiTheme.Rect(transform,name,new Vector2(0,1),Vector2.one,new Vector2(26,-top-height),new Vector2(-26,-top));
            var text=EdrathUiTheme.Text(rect,"Text",value,size,color,serif);text.richText=false;
            text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Ellipsis;
            if(serif){text.enableAutoSizing=true;text.fontSizeMin=18;text.fontSizeMax=size;}
        }
    }
}
