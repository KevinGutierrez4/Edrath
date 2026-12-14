using System;
using System.Collections;
using System.IO;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Mandate;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Phase5
{
    [DefaultExecutionOrder(750)] public sealed class MandateDemoHost : MonoBehaviour
    {
        public static string TrialPersistenceRootOverride { get; set; }
        MandateRules rules;
        Canvas controls;
        UnityEngine.UI.Text status;
        bool cursedSources = true;
        public ArenaDirector Arena { get; private set; }
        public MandateActorBinding Actor { get; private set; }
        public SaveStore TrialSaves { get; private set; }
        public bool Ready => Arena != null && Actor != null && TrialSaves != null;
        public string LastResult { get; private set; } = "Ensayo aislado · valores provisionales P0";
        IEnumerator Start()
        {
            Arena = FindAnyObjectByType<ArenaDirector>(); float deadline = Time.realtimeSinceStartup + 15;
            while (Arena == null || Arena.PlayerVitals == null || Arena.PlayerCombat == null)
            { if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Mandate demo readiness: arena/vitals/weapons"); yield return null; }
            rules = MandateRules.Load(); Actor = Arena.Player.gameObject.AddComponent<MandateActorBinding>(); Actor.Configure(new MandateSession(rules), true);
            string directory = TrialPersistenceRootOverride;
            if (string.IsNullOrEmpty(directory)) directory = Path.Combine(GameIdentity.PersistentRoot, "Phase5Trial");
            TrialSaves = new SaveStore(Path.Combine(directory,"mandate-trial.json"));
            var oldHud = Arena.GetComponent<ArenaHud>();
            if (oldHud != null && oldHud.Canvas != null)
            {
                foreach (string name in new[] { "Equipment", "EncounterActions" })
                { var p = oldHud.Canvas.transform.Find(name); if (p != null) p.gameObject.SetActive(false); }
                var help = oldHud.Canvas.transform.Find("Controls");
                if (help != null) { var t=help.GetComponentInChildren<UnityEngine.UI.Text>(); if(t!=null)t.text=t.text.Replace("FASE 4", "MANDATO"); }
            }
            BuildControls();
        }
        public static string EventId(string purpose) => "trial:" + purpose + ":" + Guid.NewGuid().ToString("N");
        public bool AcquireFragment() => Actor.ReceiveFragment(EventId("fragment"));
        public bool Cause(CurseEffect effect) => Actor.Apply(EventId("effect"), 0, effect);
        public bool Order(bool mandatory)
        {
            return Actor.Issue(new MandateOrder {
                Id=EventId(mandatory?"mandatory":"explorer"), Mandatory=mandatory,
                Prompt=mandatory ? "Orden ineludible: resistir causa dolor; obedecer permite resolverla." : "Explorador (ensayo): obedecer pierde información; resistir la obtiene con Manos Entumecidas.",
                ResistEffects=mandatory ? new[]{CurseEffect.ObediencePain} : new[]{CurseEffect.NumbHands},
                ObeyConsequence=mandatory?"test-order-accepted":"explorer-information-missed",
                ResistConsequence=mandatory?"test-order-still-required":"explorer-information-obtained",
                ObeyFeedback=mandatory?"ENSAYO · orden aceptada":"ENSAYO · sin castigo inmediato; información perdida",
                ResistFeedback=mandatory?"ENSAYO · castigo de desobediencia aplicado":"ENSAYO · información obtenida; Manos Entumecidas"
            });
        }
        public bool SaveTrial()
        {
            if (!Ready || Time.timeScale <= 0) return false;
            var saved = SaveData.AtRestPoint("phase5-mandate-demo", "isolated-trial");
            saved.mandate = Actor.Session.Capture(); saved.mandateResources = Arena.PlayerVitals.CaptureResources(Time.time);
            TrialSaves.Save(saved); LastResult="Ensayo guardado sin tocar la partida."; return true;
        }
        public bool LoadTrial()
        {
            if (!Ready || Time.timeScale <= 0) return false; var saved=TrialSaves.Load();
            if (!saved.Success || saved.Data.sceneId!="phase5-mandate-demo" || saved.Data.mandate==null || saved.Data.mandateResources==null)
            { LastResult="No hay un ensayo válido para cargar."; return false; }
            Actor.Session.Restore(saved.Data.mandate); Arena.HostileWorld.ClearTransients();
            Arena.PlayerVitals.RestoreResources(saved.Data.mandateResources,Time.time);
            LastResult="Ensayo cargado; consecuencias no repetidas."; return true;
        }
        public void Recover()
        {
            if(!Ready||Time.timeScale<=0)return;
            if(Arena.State==ArenaState.Defeated)Arena.Restart();else Arena.PlayerVitals.RestoreAtRest();
            LastResult="Recursos restaurados; maldición conservada.";
        }
        void BuildControls()
        {
            controls=PrototypeUiFactory.Overlay("MandateTrialControls",105);SceneManager.MoveGameObjectToScene(controls.gameObject,gameObject.scene);
            var panel=PrototypeUiFactory.Rect("TrialPanel",controls.transform,Vector2.zero,Vector2.zero,new Vector2(12,163),new Vector2(252,579));
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(26,15,34,240);
            var title=PrototypeUiFactory.Label(Row(panel,0),"Title","FASE 5 · ENSAYO P0",18);
            Split(Row(panel,1),"ReceiveFragment","Fragmento",AcquireFragment,"MandateWarning","Aviso",()=>Actor.Notify(EventId("voice"),"ENSAYO · advertencia provisional del Mandato",8));
            Split(Row(panel,2),"RequiredOrder","Orden",()=>Order(true),"CursedSources","Fuentes malditas",()=>{SetCursedAttackers(!cursedSources);return true;});
            Split(Row(panel,3),"ExplorerOrder","Explorador",()=>Order(false),"Encounter","Encuentro",()=>Arena.StartNextWave());
            for(int i=0;i<6;i++)
            {
                var effect=(CurseEffect)i;Button(Row(panel,4+i),"Effect"+effect,MandateRules.Label(effect),()=>Cause(effect));
            }
            Split(Row(panel,10),"IncreaseCurse","+15 maldición",()=>Actor.Apply(EventId("increase"),15),"Purify","Frasco (ensayo)",()=>Actor.Purify(EventId("purify")));
            Split(Row(panel,11),"Mitigation","Mitigar 30%",()=>Actor.Mitigate(EventId("mitigation"),.3f),"Recovery","Recuperar",()=>{Recover();return true;});
            Split(Row(panel,12),"SaveTrial","Guardar ensayo",SaveTrial,"LoadTrial","Cargar ensayo",LoadTrial);
            var arsenal=Row(panel,13);var labels=new[]{"Bastón","Hacha","Estoque","Arco"};
            for(int i=0;i<4;i++){var kind=(WeaponKind)i;Button(PrototypeUiFactory.Rect("Weapon"+i,arsenal,new Vector2(i*.25f,0),new Vector2((i+1)*.25f,1),new Vector2(1,0),new Vector2(-1,0)),"Equip"+kind,labels[i],()=>Arena.Equip(kind));}
            status=PrototypeUiFactory.Label(Row(panel,14),"TrialStatus",LastResult,12);
            status.fontSize=11;status.rectTransform.offsetMin=new Vector2(0,-10);
        }
        static RectTransform Row(Transform parent,int n)=>PrototypeUiFactory.Rect("Row"+n,parent,new Vector2(0,1),Vector2.one,new Vector2(6,-27*(n+1)+2),new Vector2(-6,-27*n-2));
        void Button(Transform parent,string id,string label,Func<bool> action)
        {
            var button=PrototypeUiFactory.Button(parent,id,label,()=>{try{LastResult=action()?"Aplicado · "+label:"No disponible: fragmento, pausa, muerte u orden pendiente.";}catch(Exception e){LastResult=e.Message;Debug.LogException(e);}});
            var text=button.GetComponentInChildren<UnityEngine.UI.Text>();text.fontSize=13;text.rectTransform.offsetMin=new Vector2(3,0);text.rectTransform.offsetMax=new Vector2(-3,0);
        }
        void Split(RectTransform parent,string a,string al,Func<bool> aa,string b,string bl,Func<bool> ba)
        {Button(PrototypeUiFactory.Rect("Left",parent,Vector2.zero,new Vector2(.5f,1),Vector2.zero,new Vector2(-2,0)),a,al,aa);Button(PrototypeUiFactory.Rect("Right",parent,new Vector2(.5f,0),Vector2.one,new Vector2(2,0),Vector2.zero),b,bl,ba);}
        void Update()
        {
            if(!Ready)return;if(status!=null)status.text=LastResult;
            // Only this isolated scene opts its practice attackers into the curse classification.
            foreach(var enemy in Arena.Actors)
                if(enemy!=null){var marker=enemy.GetComponent<CursedDamageSource>();if(marker==null&&cursedSources)marker=enemy.gameObject.AddComponent<CursedDamageSource>();if(marker!=null)marker.enabled=cursedSources;}
        }
        public void SetCursedAttackers(bool value)=>cursedSources=value;
        void OnDestroy(){if(controls!=null)Destroy(controls.gameObject);if(rules!=null&&rules.hideFlags==HideFlags.HideAndDontSave)Destroy(rules);}
    }
    public static class MandateDemoMenuEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Register(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseOneScenes.MainMenu||UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Phase5MandateDemo.unity")<0)return;
            var canvas=PrototypeUiFactory.Overlay("Phase5MenuEntry",5);SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);
            var row=PrototypeUiFactory.Rect("MandateButton",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-168,120),new Vector2(168,166));
            PrototypeUiFactory.Button(row,"StartMandateDemo","Demostración del Mandato",()=>Bootstrap.Instance?.BeginMandateDemo());
        }
    }
}
