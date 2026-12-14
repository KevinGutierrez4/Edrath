using System;
using System.Collections.Generic;
using System.Text;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.UI
{
    // Presentation adapter over existing inventory and SaveStore commits. No second
    // inventory, reward ledger, save file, tutorial store or combat authority.
    public sealed class PlayerExperienceNotices:MonoBehaviour
    {
        sealed class Notice{public string key,title,text;public bool chime;}
        readonly List<Notice> queue=new List<Notice>();InventoryRuntimeBinding binding;InventorySaveState prior;long revision;
        bool appearanceNotice;
        TMPro.TMP_Text xpText;
        float xpUntil;
        long xpTotal;
        Canvas canvas;RectTransform card;UnityEngine.UI.Text title,body;CanvasGroup group;float age;bool visible;string saveSignature;InventorySession observed;Edrath.Weapons.WeaponCombat observedWeapon;
        public string CurrentTitle=>visible?title.text:null;
        public string CurrentText=>visible?body.text:null;
        public int Presented{get;private set;}
        public void Bind(InventoryRuntimeBinding owner)
        {
            Release();binding=owner;observed=binding.Session;observedWeapon=owner.GetComponent<Edrath.Weapons.WeaponCombat>();prior=observed.Capture();revision=observed.RestoreRevision;observed.Changed+=Committed;observed.LevelIncreased+=Growth;if(observedWeapon!=null)observedWeapon.EquippedChanged+=Equipped;SaveStore.Saved+=Saved;
            if(canvas!=null)return;canvas=PrototypeUiFactory.Overlay("PlayerExperienceNotices",142);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            var corner=PrototypeUiFactory.Rect("Experiencia",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(34,-183),new Vector2(265,-149));
            xpText=EdrathUiTheme.Text(corner,"EXP","",17,new Color32(214,233,190,255));
            xpText.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            card=PrototypeUiFactory.Rect("Notice",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-270,104),new Vector2(270,223));
            EdrathUiTheme.Frame(card,EdrathUiTheme.Hex(0x111C1D,.97f),EdrathUiTheme.Hex(0xB49B68,.65f));group=card.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=group.interactable=false;
            title=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Heading",card,Vector2.zero,Vector2.one,new Vector2(18,78),new Vector2(-18,-10)),"Text","",20);title.color=EdrathUiTheme.Brass;
            body=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Detail",card,Vector2.zero,Vector2.one,new Vector2(18,10),new Vector2(-18,-40)),"Text","",15);
            EdrathPanelGlyphs.Attach(title);EdrathPanelGlyphs.Attach(body);card.gameObject.SetActive(false);
        }
        void Push(string key,string heading,string text,bool sound=false)
        {
            var old=queue.Find(n=>n.key==key);if(old!=null){old.title=heading;old.text=text;old.chime|=sound;return;}
            if(queue.Count>=12)queue.RemoveAt(0);queue.Add(new Notice{key=key,title=heading,text=text,chime=sound});
        }
        void Growth(int oldLevel,int level,int[] growth)
        {
            var b=new StringBuilder();string[] labels={"Vitalidad","Resistencia","Fuerza","Arcano"};for(int i=0;i<4;i++)if(growth[i]>0)b.Append(labels[i]).Append(" +").Append(growth[i]).Append("   ");
            b.Append("\nVida +").Append(3*growth[0]).Append(" · resistencia +").Append(2*growth[1]).Append(" · maná +").Append(2*growth[3]);
            Push("level","NIVEL "+level+" · CRECIMIENTO AUTOMÁTICO",b.ToString(),true);
        }
        void Equipped(){if(observedWeapon!=null)Push("equipment","ARMA EQUIPADA",observedWeapon.Definition.DisplayName);}
        void Committed()
        {
            var next=binding.Session.Capture();if(revision!=binding.Session.RestoreRevision){revision=binding.Session.RestoreRevision;prior=next;queue.Clear();visible=false;return;}
            if(next.level>prior.level)
            {
                var text=new StringBuilder();string[] labels={"Vitalidad","Resistencia","Fuerza","Arcano"};for(int i=0;i<4;i++){int d=next.attributes[i]-prior.attributes[i];if(d>0)text.Append(labels[i]).Append(" +").Append(d).Append("   ");}
                int hp=3*(next.attributes[0]-prior.attributes[0]),st=2*(next.attributes[1]-prior.attributes[1]),mp=2*(next.attributes[3]-prior.attributes[3]);
                text.Append("\nMáximos: vida +").Append(hp).Append(" · resistencia +").Append(st).Append(" · maná +").Append(mp);
                Push("level","NIVEL "+next.level+" · CRECIMIENTO AUTOMÁTICO",text.ToString(),true);
            }
            var items=new StringBuilder();int found=0;foreach(var row in next.items){int old=Array.Find(prior.items,x=>x.id==row.id)?.count??0;if(row.count<=old)continue;if(found++<3)items.AppendLine("+"+(row.count-old)+" × "+ItemCatalogue.Get(row.id).Name);}
            if(found>0)Push("items","NUEVOS OBJETOS",items.ToString().TrimEnd()+(found>3?"\nY "+(found-3)+" objetos más en la mochila.":""));
            if(next.equippedArmor!=prior.equippedArmor)Push("equipment","EQUIPO ACTUALIZADO",string.IsNullOrEmpty(next.equippedArmor)?"Protección retirada.":ItemCatalogue.Get(next.equippedArmor).Name);
            var known=new HashSet<string>(prior.questFlags);var catalogue=VeldrathQuestCatalogue.Load();foreach(string id in next.questFlags)if(!known.Contains(id)){var q=catalogue?.Find(id);if(q!=null)Push("quest:"+id,"MISIÓN COMPLETADA",q.name+"\nRecompensa: "+q.experience+" EXP",true);}
            if(next.experience>prior.experience&&xpText!=null){
                xpTotal=(Time.unscaledTime<xpUntil?xpTotal:0)+next.experience-prior.experience;
                xpUntil=Time.unscaledTime+2.5f;
                xpText.text="+"+xpTotal+" EXP";
            }
            prior=next;
        }
        void Saved(SaveStore store,SaveData data)
        {
            var boot=Bootstrap.Instance;if(boot==null||store.FilePath!=boot.CampaignSaves.FilePath)return;
            // Learning-only writes keep the same checkpoint; do not notify repeatedly.
            var clone=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));clone.learning=null;string signature=JsonUtility.ToJson(clone);if(signature==saveSignature)return;saveSignature=signature;
            Push("save","PARTIDA GUARDADA","Tu descanso y progreso quedaron registrados.");
        }
        void Update()
        {
            if(card==null||binding==null)return;var player=binding.GetComponent<Edrath.Player.ProtagonistController>();var learning=binding.GetComponent<Edrath.Learning.PlayerLearningBinding>();
            xpText.alpha=Time.timeScale<=0||player.InputSuspended?0:.8f*Mathf.Clamp01((xpUntil-Time.unscaledTime)*2);
            bool quiet=Time.timeScale<=0||player.InputSuspended||binding.Use?.InCombat?.Invoke()==true||learning?.ProtectedEncounter==true||learning?.ToastVisible==true;
            if(visible){age+=Time.unscaledDeltaTime;if(age>=3.5f)visible=false;}
            card.gameObject.SetActive(visible&&!quiet);if(quiet)return;
            var appearance=binding.GetComponent<Edrath.Character.CharacterAppearance>();if(appearance!=null&&!appearance.Compatibility.Exact&&!appearanceNotice){appearanceNotice=true;Push("appearance","APARIENCIA HISTÓRICA",appearance.Compatibility.Notice);}
            if(!visible&&queue.Count>0){var notice=queue[0];queue.RemoveAt(0);title.text=notice.title;body.text=notice.text;age=0;visible=true;Presented++;if(notice.chime)binding.GetComponent<Edrath.Weapons.WeaponCombat>()?.World.PlayFeedback(Edrath.Audio.GameAudioBank.Approved("parry"),binding.transform.position,.16f,1.15f);}
            if(!visible)return;group.alpha=.83f*(EdrathUiTheme.ReducedMotion?1:Mathf.Min(age/.2f,(3.5f-age)/.35f));
        }
        void Release(){if(observed!=null){observed.Changed-=Committed;observed.LevelIncreased-=Growth;}if(observedWeapon!=null)observedWeapon.EquippedChanged-=Equipped;SaveStore.Saved-=Saved;}
        void OnDestroy(){Release();if(canvas!=null)Destroy(canvas.gameObject);}
    }
}
