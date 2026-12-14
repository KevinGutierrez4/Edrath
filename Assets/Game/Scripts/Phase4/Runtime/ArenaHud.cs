using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    // One uGUI overlay; decorative graphics never intercept combat pointer input.
    public sealed class ArenaHud:MonoBehaviour
    {
        public bool ExternalRewardsText;
        private sealed class EnemyBar { public RectTransform Root;public UnityEngine.UI.Image Fill;public UnityEngine.UI.Text Name,Damage,Status; }
        private ArenaDirector arena;private Canvas canvas;private UnityEngine.UI.Text resources,staminaText,manaText,stage,rewards,bossText,arrows;private UnityEngine.UI.Image life,stamina,mana,bossLife;
        private UnityEngine.UI.Button next,prepare,restart;private RectTransform bossPanel;private readonly Dictionary<EnemyActor,EnemyBar> bars=new Dictionary<EnemyActor,EnemyBar>();
        private readonly List<EnemyActor> retiredBars=new List<EnemyActor>();
        private UnityEngine.UI.Image crest, rightLife;
        private Color blood;
        private Sprite carving;
        CanvasGroup resourceGroup;
        float revealUntil,previousSum=-1;
        void RemoveCarving()
        {
            if(carving==null)return;
            Destroy(carving.texture);Destroy(carving);carving=null;
        }
        private static void SnapMeter(UnityEngine.UI.Image fill,float amount)
        {
            fill.rectTransform.anchorMax=((RectTransform)fill.transform.parent.GetChild(1)).anchorMax=new Vector2(amount,1);
        }
        private EnemyActor tracked;
        private int lastPhase;
        private float flash;
        private WeaponArsenalView adaptedArsenal;
        public Canvas Canvas=>canvas;
        public void Initialize(ArenaDirector director)
        {
            arena=director; if(GetComponent<EncounterFocus>()==null)gameObject.AddComponent<EncounterFocus>().Arena=director;canvas=PrototypeUiFactory.Overlay("Phase4CombatHud",25);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            var player=Panel("PlayerResources",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-146),new Vector2(238,-16));
            resourceGroup=player.gameObject.AddComponent<CanvasGroup>();
            resources=ResourceLabel(player,"Health",106);staminaText=ResourceLabel(player,"Stamina",66);manaText=ResourceLabel(player,"Mana",26);
            life=Bar(player,"Life",new Vector2(21,89),new Vector2(203,101),new Color32(255,62,84,255));
            stamina=Bar(player,"Stamina",new Vector2(21,49),new Vector2(192,59),new Color32(95,224,161,255));
            mana=Bar(player,"Mana",new Vector2(21,9),new Vector2(182,19),new Color32(82,162,255,255));
            InkboundArt.Paint(player.GetComponent<UnityEngine.UI.Image>(),"Wash",EdrathUiTheme.Hex(0x0C141A,.97f));
            resources.color=EdrathUiTheme.Hex(0xFFD9D4);
            staminaText.color=EdrathUiTheme.Hex(0xC1ECD5);
            manaText.color=EdrathUiTheme.Hex(0xC7E4FF);
            arrows=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("ArrowReserve",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-172),new Vector2(238,-149)),"Text","",13);arrows.raycastTarget=false;arrows.gameObject.SetActive(false);
            var info=Panel("Encounter",canvas.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-205,-100),new Vector2(205,-16));stage=PrototypeUiFactory.Label(info,"Stage","",17);stage.alignment=TextAnchor.MiddleCenter;stage.rectTransform.offsetMin=new Vector2(8,4);stage.rectTransform.offsetMax=new Vector2(-8,-4);
            bossPanel=Panel("Boss",canvas.transform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-264,-134),new Vector2(264,-18));bossText=PrototypeUiFactory.Label(bossPanel,"BossLabel","",17);bossText.alignment=TextAnchor.UpperCenter;bossText.rectTransform.offsetMin=new Vector2(38,70);bossText.rectTransform.offsetMax=new Vector2(-38,-1);
            crest=InkboundArt.Wash(EdrathUiTheme.Fill(bossPanel,"Guardian"),"Totem1",Color.white);
            crest.rectTransform.offsetMax=new Vector2(0,-40);
            bossLife=Bar(bossPanel,"BossLife",new Vector2(54,24),new Vector2(236,36),Color.white);
            rightLife=Bar(bossPanel,"RightLife",new Vector2(292,24),new Vector2(474,36),Color.white);
            bossLife.transform.parent.localScale=new Vector3(-1,1,1);
            crest.transform.SetAsLastSibling();
            bossText.transform.SetAsLastSibling();
            bossText.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance=new Vector2(1,-2);
            bossText.resizeTextForBestFit=true;bossText.resizeTextMinSize=13;bossText.resizeTextMaxSize=17;
            InkboundArt.Paint(info.GetComponent<UnityEngine.UI.Image>(),"Wash",EdrathUiTheme.Hex(0x10171E,.97f));
            InkboundArt.Paint(bossPanel.GetComponent<UnityEngine.UI.Image>(),"Wash",EdrathUiTheme.Hex(0x200F1B));
            InkboundArt.Wash(EdrathUiTheme.Fill(player,"RuneTips"),"Pulse",Color.white);
            TravelOrnament.Add(player,"Vitals");
            var reward=Panel("Rewards",canvas.transform,Vector2.zero,Vector2.zero,new Vector2(16,124),new Vector2(216,208));InkboundArt.Paint(reward.GetComponent<UnityEngine.UI.Image>(),"Wash",EdrathUiTheme.Hex(0x10171E,.95f));rewards=PrototypeUiFactory.Label(reward,"SessionRewards","",15);rewards.rectTransform.offsetMin=new Vector2(20,7);rewards.rectTransform.offsetMax=new Vector2(-15,-7);rewards.resizeTextForBestFit=true;rewards.resizeTextMinSize=12;rewards.resizeTextMaxSize=15;
            var equipment=Panel("Equipment",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-218,16),new Vector2(218,66));
            var names=new[]{"Bastón","Hacha","Estoque","Arco"};for(int i=0;i<4;i++){var kind=(WeaponKind)i;var r=PrototypeUiFactory.Rect(names[i],equipment,new Vector2(i*.25f,0),new Vector2((i+1)*.25f,1),new Vector2(4,5),new Vector2(-4,-5));PrototypeUiFactory.Button(r,"Equip"+kind,names[i],()=>arena.Equip(kind));}
            var actions=Panel("EncounterActions",canvas.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-206,16),new Vector2(-16,164));
            next=PrototypeUiFactory.Button(Row(actions,0),"NextEncounter","Comenzar",()=>arena.StartNextWave());prepare=PrototypeUiFactory.Button(Row(actions,1),"Prepare","Preparar recursos",()=>arena.Prepare());restart=PrototypeUiFactory.Button(Row(actions,2),"Restart","Reiniciar ensayo",()=>arena.Restart());
            var help=Panel("Controls",canvas.transform,Vector2.one,Vector2.one,new Vector2(-182,-232),new Vector2(-16,-16));var label=PrototypeUiFactory.Label(help,"ControlsText","FASE 4 · ENSAYO\nWASD / stick: mover\nClic / RT: básico\nDerecho / LT: fuerte\nQ / RB: especial\nEspacio / B: esquiva\nMayús / LB: parada\nR / Y: trampa\nEsc / Start: pausa",14);label.rectTransform.offsetMin=new Vector2(8,4);label.rectTransform.offsetMax=new Vector2(-8,-4);
        }
        private static UnityEngine.UI.Text ResourceLabel(Transform parent,string name,float y){var row=PrototypeUiFactory.Rect(name+"Label",parent,Vector2.zero,Vector2.zero,new Vector2(22,y),new Vector2(208,y+20));return PrototypeUiFactory.Label(row,name,"",15);}
        private static RectTransform Row(Transform parent,int n)=>PrototypeUiFactory.Rect("Row"+n,parent,new Vector2(0,1),Vector2.one,new Vector2(5,-47*(n+1)+4),new Vector2(-5,-47*n-4));
        private static RectTransform Panel(string name,Transform parent,Vector2 min,Vector2 max,Vector2 a,Vector2 b)
        {var r=PrototypeUiFactory.Rect(name,parent,min,max,a,b);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=new Color32(17,21,29,225);image.raycastTarget=false;return r;}
        private static UnityEngine.UI.Image Bar(Transform parent,string name,Vector2 a,Vector2 b,Color color)
        {
            var back=Panel(name,parent,Vector2.zero,Vector2.zero,a,b);if(name!="Health"){
                var rim=PrototypeUiFactory.Rect("Bezel",back,Vector2.zero,Vector2.one,new Vector2(-2,-2),new Vector2(2,2));
                InkboundArt.Paint(back.GetComponent<UnityEngine.UI.Image>(),"Vein",EdrathUiTheme.Hex(0x504755));
                InkboundArt.Wash(rim,"Wash",EdrathUiTheme.Hex(0x788C9B,.22f));
                InkboundArt.Paint(Panel("Echo",back,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).GetComponent<UnityEngine.UI.Image>(),"Vein",EdrathUiTheme.Hex(0xFFB983));
            }
            var f=PrototypeUiFactory.Rect("Fill",back,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);var image=f.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;
            if(name!="Health")InkboundArt.Paint(image,"Vein",color);
            return image;
        }
        private static void Fill(UnityEngine.UI.Image image,float value){var r=image.rectTransform;
            value=Mathf.Clamp01(value);
            if(r.parent.name!="Health"&&!EdrathUiTheme.ReducedMotion){
                var echo=(RectTransform)r.parent.GetChild(1);
                float dt=Time.deltaTime;
                echo.anchorMax=new Vector2(Mathf.Max(value,echo.anchorMax.x-dt*.68f),1);
                value=Mathf.Min(value,r.anchorMax.x+dt*2.3f);
            }else if(r.parent.name!="Health")((RectTransform)r.parent.GetChild(1)).anchorMax=new Vector2(value,1);
            r.anchorMax=new Vector2(value,1);}
        private EnemyBar MakeBar(EnemyActor actor)
        {
            var root=PrototypeUiFactory.Rect("EnemyBar_"+actor.SpawnId,canvas.transform,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(128,65));root.pivot=new Vector2(.5f,0);
            var fill=Bar(root,"Health",new Vector2(36,26),new Vector2(92,32),new Color32(164,70,66,255));var name=PrototypeUiFactory.Label(root,"Name",actor.Definition.DisplayName+" · Nv. "+actor.Level+" · "+EnemyProgression.CategoryName(actor.Category),13);name.alignment=TextAnchor.UpperCenter;name.rectTransform.offsetMin=new Vector2(-12,35);name.rectTransform.offsetMax=new Vector2(12,0);
            var status=PrototypeUiFactory.Label(root,"Status","",12);status.alignment=TextAnchor.LowerCenter;status.rectTransform.offsetMin=Vector2.zero;status.rectTransform.offsetMax=new Vector2(0,-40);
            var damage=PrototypeUiFactory.Label(root,"Damage","",17);damage.alignment=TextAnchor.UpperCenter;damage.color=new Color32(237,200,160,255);
            return new EnemyBar{Root=root,Fill=fill,Name=name,Damage=damage,Status=status};
        }
        private void LateUpdate()
        {
            if(arena==null||canvas==null||arena.PlayerVitals==null)return;
            var arsenal=Object.FindAnyObjectByType<WeaponArsenalView>();
            if(arsenal!=null&&arsenal!=adaptedArsenal)
            {
                adaptedArsenal=arsenal;
                foreach(var button in arsenal.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    if(button.name=="EnterMelee"||button.name=="EnterRanged"||button.name=="ResetTargets"||button.name=="GrantTrialMaterials")
                    {button.interactable=false;var text=button.GetComponentInChildren<UnityEngine.UI.Text>();if(text!=null)text.text=button.name=="GrantTrialMaterials"?"Materiales: recompensas del encuentro":"Blancos: disponibles en la sala de ensayo";}
            }
            var v=arena.PlayerVitals;var poison=arena.Player.GetComponent<CombatStatusReceiver>();resources.text=$"VIDA {v.Health.Value:0}/{v.Health.Maximum:0}";staminaText.text=$"RESISTENCIA {v.Stamina.Value:0}/{v.Stamina.Maximum:0}";manaText.text=$"MANÁ {v.Mana.Value:0}/{v.Mana.Maximum:0}";
            bool bow=arena.PlayerCombat.Equipped==WeaponKind.Bow;arrows.gameObject.SetActive(bow);if(bow){var reserve=arena.PlayerCombat.Ammunition;arrows.text="Flechas "+reserve.Count+"/"+reserve.Maximum+(reserve.Count<10?" · Reponer":"");arrows.color=reserve.Count<10?new Color32(237,184,115,255):new Color32(232,226,205,255);}
            Fill(life,v.Health.Fraction);Fill(stamina,v.Stamina.Fraction);Fill(mana,v.Mana.Fraction);
            stage.text=(arena.WaveIndex>=0?"ENCUENTRO "+(arena.WaveIndex+1)+" / "+arena.Waves.Length+" · ":"")+arena.Message+"\n"+arena.PlayerCombat.Definition.DisplayName+" · flechas "+arena.PlayerCombat.Ammunition.Count+(poison!=null&&!string.IsNullOrEmpty(poison.Summary)?" · "+poison.Summary:"");
            if(!ExternalRewardsText)rewards.text=$"RECOMPENSAS DE SESIÓN\nMonedas {arena.Rewards.Coins} · material {arena.Rewards.Basic}\nÉlite {arena.Rewards.Elite} · jefe {arena.Rewards.Boss}";
            next.interactable=arena.State==ArenaState.Ready||arena.State==ArenaState.Intermission;prepare.interactable=next.interactable&&v.Alive;restart.interactable=arena.State!=ArenaState.Fighting;
            EnemyActor boss=null,nearest=null;float distance=float.PositiveInfinity;foreach(var enemy in arena.Actors)if(enemy!=null&&enemy.Vitals.Alive){if(enemy.Definition.Role==EnemyRole.Boss||enemy.Category==EnemyCategory.Boss||(boss==null&&enemy.Category==EnemyCategory.Miniboss))boss=enemy;float d=(enemy.transform.position-arena.Player.transform.position).sqrMagnitude;if(d<distance){distance=d;nearest=enemy;}}
            float sum=v.Health.Value+v.Mana.Value+v.Stamina.Value;
            if(sum!=previousSum||boss!=null||distance<144||v.Health.Fraction<.999f||v.Mana.Fraction<.999f||v.Stamina.Fraction<.999f||arena.Player.InputSuspended)
                revealUntil=Time.time+4;
            previousSum=sum;
            float opacity=Time.time<revealUntil||EdrathOptionsSettings.Choice("QuietHUD",2)==1||EdrathUiTheme.ReducedMotion?1:.38f;
            resourceGroup.alpha=Mathf.MoveTowards(resourceGroup.alpha,opacity,Time.unscaledDeltaTime*(opacity==1?9:1));
            var encounterRect=(RectTransform)stage.transform.parent;encounterRect.offsetMin=new Vector2(-205,boss!=null?-208:-100);encounterRect.offsetMax=new Vector2(205,boss!=null?-132:-16);bossPanel.gameObject.SetActive(boss!=null);if(boss!=null){
                bool hunt=boss.Category==EnemyCategory.Miniboss;
                var title=boss.Definition.PrototypeOnly?"CUSTODIO DE ENSAYO · PROTOTIPO":boss.Definition.DisplayName;
                if(tracked!=boss){
                    tracked=boss;lastPhase=0;
                    int motif=hunt?HuntBestiary.Seal(boss.Definition.Id):GuardianHeraldry.Motif(boss.Definition.Id);
                    RemoveCarving();
                    crest.enabled=motif!=0;
                    if(crest.enabled){carving=GuardianHeraldry.Carve(motif);crest.sprite=carving;}
                    blood=GuardianHeraldry.Accent(motif);
                    bossPanel.GetComponent<UnityEngine.UI.Image>().color=Color.Lerp(new Color(.025f,.025f,.045f,.95f),blood,.085f);
                    SnapMeter(bossLife,boss.Vitals.Health.Fraction);
                    SnapMeter(rightLife,boss.Vitals.Health.Fraction);
                }
                if(lastPhase!=boss.Brain.Phase){lastPhase=boss.Brain.Phase;flash=EdrathUiTheme.ReducedMotion?0:1;}
                flash=Mathf.MoveTowards(flash,0,Time.deltaTime*1.6f);
                bossText.color=EdrathUiTheme.Hex(hunt?0xFF9B39u:0xFF7474u);
                bossPanel.localScale=Vector3.one*Mathf.Clamp((canvas.GetComponent<RectTransform>().rect.width-480f)/528f,.68f,1.16f);
                rightLife.color=bossLife.color=Color.Lerp(blood,Color.Lerp(blood,Color.white,.53f),flash);
                var hp=boss.Vitals.Health;
                string cast=hunt&&boss.Attack.Stage==EnemyAttackStage.Windup?boss.Attack.Current.Label:"MINIJEFE";
                bossText.text=hunt?$"{title} · Nv. {boss.Level}\n<size=14><color=#FFE0BE>{cast}    ·    {hp.Value:0} / {hp.Maximum:0}</color></size>":$"{title} · Nv. {boss.Level}\n<size=14><color=#F0DDB5>JEFE   /   Fase {lastPhase} de 2    ·    {hp.Value:0} / {hp.Maximum:0}</color></size>";
                Fill(bossLife,hp.Fraction);Fill(rightLife,hp.Fraction);
            }else tracked=null;
            // An encounter owns these bars. Hiding them retained dead actor keys and
            // UI hierarchies per bar across every wave/restart until scene unload.
            retiredBars.Clear();
            foreach(var pair in bars)
                if(pair.Key==null||!pair.Key.isActiveAndEnabled||!pair.Key.Vitals.Alive)retiredBars.Add(pair.Key);
            foreach(var actor in retiredBars)
            {var bar=bars[actor];if(bar.Root!=null)Destroy(bar.Root.gameObject);bars.Remove(actor);}
            foreach(var enemy in arena.Actors)
            {
                if(enemy==null||!enemy.isActiveAndEnabled||!enemy.Vitals.Alive||enemy==boss)continue;
                if(!bars.TryGetValue(enemy,out var bar)){bar=MakeBar(enemy);bars.Add(enemy,bar);}
                var camera=arena.Binding.CameraRig.Output;var vp=camera.WorldToViewportPoint(enemy.transform.position+Vector3.up*(enemy.Definition.Height+.18f));bool visible=vp.z>0&&vp.x>=0&&vp.x<=1&&vp.y>=0&&vp.y<=1&&(enemy.transform.position-arena.Player.transform.position).sqrMagnitude<=18*18&&WeaponCollisionQueries.ClearOfSolids(arena.Player.transform.position+Vector3.up,enemy.Muzzle,arena.Player.gameObject,arena.Player.Settings.GroundLayers);bar.Root.gameObject.SetActive(visible);if(!visible)continue;
                var presentation=camera.GetComponent<IntegerPixelPresentation>();var viewport=presentation!=null&&presentation.isActiveAndEnabled?presentation.Viewport:new RectInt(0,0,Screen.width,Screen.height);
                var screen=new Vector2(viewport.x+vp.x*viewport.width,viewport.y+vp.y*viewport.height);bar.Root.anchoredPosition=screen/canvas.scaleFactor;
                Fill(bar.Fill,enemy.Vitals.Health.Fraction);bar.Name.gameObject.SetActive(enemy==nearest&&distance<=18*18);bar.Status.text=enemy.Status.Staggered?"ATURDIDO":enemy.Status.Rooted?"INMOVILIZADO":enemy.Status.Poisoned?"VENENO":"";
                bar.Damage.text=Time.time-enemy.LastDamageAt<.7f?"−"+enemy.LastDamage.ToString("0.#")+((enemy.LastHit.Kind&DamageKind.Critical)!=0?" !":""):"";
            }
        }
        private void OnDestroy(){RemoveCarving();if(canvas!=null)Destroy(canvas.gameObject);}
    }
}

