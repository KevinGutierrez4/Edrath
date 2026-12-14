using System;using System.Collections.Generic;using Edrath.Progression;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.UI;
namespace Edrath.UI {
 public sealed class CampaignDifficultyView:MonoBehaviour {
  readonly Dictionary<Selectable,bool> held=new Dictionary<Selectable,bool>();readonly List<Button> choices=new List<Button>();Action<CampaignDifficulty> selected;Action cancelled;bool closing;Text detail;
  public static CampaignDifficultyView Open(CampaignDifficulty initial,Action<CampaignDifficulty> select,Action cancel){var canvas=PrototypeUiFactory.Overlay("CampaignDifficulty",130);var view=canvas.gameObject.AddComponent<CampaignDifficultyView>();view.selected=select;view.cancelled=cancel;view.Build(initial);return view;}
  void Build(CampaignDifficulty initial){
   foreach(var s in FindObjectsByType<Selectable>())if(!s.transform.IsChildOf(transform)){held[s]=s.interactable;s.interactable=false;}
   TravelCanvas.Mount(transform,"Eclipse");
   var panel=PrototypeUiFactory.Rect("DifficultyPanel",transform,new Vector2(.055f,.5f),new Vector2(.055f,.5f),new Vector2(0,-330),new Vector2(495,330));
   var caption=EdrathUiTheme.Text(Top(panel,"Overline",4,23),"Chapter","NUEVA PARTIDA",13,EdrathUiTheme.Brass);
   caption.characterSpacing=6;caption.alignment=TMPro.TextAlignmentOptions.Center;
   var title=EdrathUiTheme.Text(Top(panel,"Title",25,58),"Text","El peso del viaje",41,EdrathUiTheme.Ivory,true);title.alignment=TMPro.TextAlignmentOptions.Center;
   var order=new[]{CampaignDifficulty.Easy,CampaignDifficulty.Intermediate,CampaignDifficulty.Hard,CampaignDifficulty.Absolute};
   for(int i=0;i<order.Length;i++){var mode=order[i];bool unlocked=mode!=CampaignDifficulty.Absolute||CampaignChallengeProfile.AbsoluteUnlocked;var button=PrototypeUiFactory.Button(Top(panel,"Choice"+mode,98+i*75,59),"Difficulty"+mode,CampaignChallenge.Name(mode)+(unlocked?"":" · Bloqueado"),()=>Choose(mode));button.interactable=unlocked;button.gameObject.AddComponent<EdrathFocusPreview>().Preview=()=>detail.text=CampaignChallenge.Description(mode);choices.Add(button);}
   detail=PrototypeUiFactory.Label(Top(panel,"Description",402,119),"Text",CampaignChallenge.Description(initial),19);detail.alignment=TextAnchor.MiddleCenter;
   var note=PrototypeUiFactory.Label(Top(panel,"Commitment",528,54),"Text","Tu elección se mantiene durante la campaña.\nLos niveles y el contenido se conservan.",16);note.alignment=TextAnchor.MiddleCenter;
   var back=PrototypeUiFactory.Button(Top(panel,"Return",590,46),"Cancel","Volver",Cancel);choices.Add(back);
   var active=choices.FindAll(b=>b.interactable);for(int i=0;i<active.Count;i++){var n=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=active[(i+active.Count-1)%active.Count],selectOnDown=active[(i+1)%active.Count]};active[i].navigation=n;}
   foreach(var t in panel.GetComponentsInChildren<Text>(true))EdrathPanelGlyphs.Attach(t);
   var focus=choices.Find(b=>b.name=="Difficulty"+initial&&b.interactable)??choices[1];EventSystem.current?.SetSelectedGameObject(focus.gameObject);
  }
  static RectTransform Top(Transform parent,string name,float y,float height)=>PrototypeUiFactory.Rect(name,parent,new Vector2(0,1),Vector2.one,new Vector2(36,-y-height),new Vector2(-36,-y));
  void Restore(){foreach(var row in held)if(row.Key!=null)row.Key.interactable=row.Value;held.Clear();}
  void Choose(CampaignDifficulty mode){if(closing||mode==CampaignDifficulty.Absolute&&!CampaignChallengeProfile.AbsoluteUnlocked)return;closing=true;Restore();selected?.Invoke(mode);Destroy(gameObject);}
  void Cancel(){if(closing)return;closing=true;Restore();cancelled?.Invoke();Destroy(gameObject);}
  void OnDestroy(){Restore();}
 }
}
