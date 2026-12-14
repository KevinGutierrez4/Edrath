using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Edrath.Learning
{
    [DefaultExecutionOrder(980)]public sealed class PlayerLearningBinding:MonoBehaviour,ISaveSnapshotContributor
    {
        public ProtagonistController Player{get;private set;}
        public PlayerLearningDirector Director{get;private set;}
        public GameplayInputReader Reader{get;private set;}
        public Edrath.CameraSystem.ThirdPersonOrbitControl Orbit{get;private set;}
        public Camera View{get;private set;}
        public string CurrentLesson=>current?.Id;
        public bool ToastVisible=>toast!=null&&toast.gameObject.activeSelf;
        public bool QuietWorldHud{get;set;}
        public bool ProtectedEncounter{get;set;}
        bool reviewing;
        public bool CombatAllowed=>Bootstrap.Instance?.IsWorldCampaign==true;
        InventoryRuntimeBinding inventory;InventoryPanel panel;CharacterActions actions;WeaponCombat combat;CharacterVitals vitals;
        UnityEngine.UI.Text closeHint;Canvas canvas;RectTransform toast;UnityEngine.UI.Text heading,message;LearningLesson current;
        readonly Queue<LearningLesson> queue=new Queue<LearningLesson>();readonly HashSet<string> queued=new HashSet<string>();
        string context;
        float age,distance,scan;Vector3 prior;InputActionMap observed;float lastStamina;int attacks,dodges,interactions,uses;
        public void Bind(PlayerLearningDirector owner)
        {
            if(Director!=null)return;Director=owner;Player=GetComponent<ProtagonistController>();Reader=Player.InputSource as GameplayInputReader;
            foreach(var composition in FindObjectsByType<ProtagonistSceneBinding>())if(composition.Player==Player){Orbit=composition.OrbitControl;View=composition.CameraRig.Output;break;}
            if(View==null){var exploration=FindAnyObjectByType<PrologueExplorationBinding>();if(exploration!=null&&exploration.Player==Player){View=exploration.View;Orbit=exploration.OrbitControl;}}
            actions=GetComponent<CharacterActions>();combat=GetComponent<WeaponCombat>();vitals=GetComponent<CharacterVitals>();prior=transform.position;
            canvas=PrototypeUiFactory.Overlay("PlayerLearningHints",140);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            toast=PrototypeUiFactory.Rect("SingleLearningHint",canvas.transform,Vector2.one,Vector2.one,new Vector2(-500,-168),new Vector2(-16,-32));
            toast.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(15,23,25,240);toast.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            heading=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Title",toast,new Vector2(0,1),Vector2.one,new Vector2(18,-36),new Vector2(-127,-10)),"Text","",19);heading.raycastTarget=false;
            message=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Instruction",toast,Vector2.zero,Vector2.one,new Vector2(18,8),new Vector2(-18,-43)),"Text","",16);message.alignment=TextAnchor.UpperLeft;message.raycastTarget=false;
            closeHint=PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Dismiss",toast,Vector2.one,Vector2.one,new Vector2(-122,-36),new Vector2(-8,-7)),"DismissLearning","H / L3  ×",Dismiss).GetComponentInChildren<UnityEngine.UI.Text>();closeHint.fontSize=15;
            toast.gameObject.SetActive(false);Offer("welcome");Offer("move");Offer("camera");Offer("interact");
        }
        public void Offer(string id)
        {
            var lesson=LearningCatalogue.Find(id);if(lesson==null||Director==null||Director.Progress.Shown(id)||Director.Progress.Learned(id)||!queued.Add(id))return;
            queue.Enqueue(lesson);
        }
        public void Dismiss(){current=null;age=0;reviewing=false;if(toast!=null)toast.gameObject.SetActive(false);}
        public void SetContext(string value)
        {
            if(context==value)return;context=value;var retained=new List<LearningLesson>();foreach(var lesson in queue)if(!lesson.Contextual)retained.Add(lesson);queue.Clear();queued.Clear();foreach(var lesson in retained){queue.Enqueue(lesson);queued.Add(lesson.Id);}if(current?.Contextual==true)Dismiss();
        }
        public void Review(string id)
        {var lesson=LearningCatalogue.Find(id);if(lesson==null)return;current=lesson;age=0;reviewing=true;Director.Progress.MarkShown(id);}
        void ObserveActions()
        {
            if(Reader==null)return;
            var actual=Reader.RuntimeActions?.FindActionMap(GameplayInputReader.MapName);if(observed!=actual){if(observed!=null)observed.actionTriggered-=Observed;observed=actual;if(observed!=null)observed.actionTriggered+=Observed;}
        }
        void Observed(InputAction.CallbackContext context)
        {
            if(!context.performed||Director==null||Player.InputSuspended||Reader.GameplayBlocked||Time.timeScale<=0)return;
            if(context.action.name=="CameraLookDelta"||context.action.name=="CameraLookStick")
            {if(context.ReadValue<Vector2>().sqrMagnitude>.1f)Director.Progress.Learn("camera");}
        }
        void LateUpdate()
        {
            if(Director==null||Player==null)return;ObserveActions();
            bool alive=vitals==null||vitals.Alive;bool playable=Player.isActiveAndEnabled&&!Player.InputSuspended&&!Reader.GameplayBlocked&&Time.timeScale>0&&alive;
            if(playable)
            {
                float step=Vector3.ProjectOnPlane(transform.position-prior,Vector3.up).magnitude;if(step<1)distance+=step;if(distance>2)Director.Progress.Learn("move");
                if(!Reader.CameraLookEnabled&&current?.Id=="camera"&&age>6)Director.Progress.Learn("camera");
            }
            prior=transform.position;
            if(playable&&Orbit==null&&Reader.ConsumeCameraMenuPressed())PlayerGuideView.Open();
            if(Time.unscaledTime>=scan){scan=Time.unscaledTime+.3f;ObserveContext(playable);}
            bool show=playable&&!ProtectedEncounter&&(!QuietWorldHud||reviewing)&&!LearningPreferences.SkipTutorials&&PlayerGuideView.FindOpen()==null;
            if(current==null&&show)while(queue.Count>0)
            {
                var next=queue.Dequeue();queued.Remove(next.Id);if(Director.Progress.Shown(next.Id)||Director.Progress.Learned(next.Id))continue;
                current=next;Director.Progress.MarkShown(next.Id);age=0;break;
            }
            if(toast==null)return;
            if(show&&current!=null){
                bool Free(string path)=>Reader.RuntimeActions==null||!EdrathControlPreferences.HasConflict(Reader.RuntimeActions,null,-1,path);
                bool l3=Free("<Gamepad>/leftStickPress")&&Free("<Gamepad>/leftStickButton");
                bool h=Free("<Keyboard>/h");
                closeHint.text=l3?(h?"H / L3  ×":"L3  ×"):(h?"H  ×":"×");
                if(ToastVisible&&((h&&Keyboard.current?.hKey.wasPressedThisFrame==true)||(l3&&Gamepad.current?.leftStickButton.wasPressedThisFrame==true))){Dismiss();return;}
            }
            toast.gameObject.SetActive(show&&current!=null);
            if(show&&current!=null)
            {
                age+=Time.unscaledDeltaTime;heading.text=current.Title;message.text=current.Text+(current.Action!=null?"\n"+GuideControls.Display(Reader,current.Action,GuideControls.GamepadActive(Reader)):"");
                if(age>(reviewing?14:7)||age>3&&Director.Progress.Learned(current.Id))Dismiss();
            }
        }
        void ObserveContext(bool playable)
        {
            var progress=Director.Progress;var prologue=FindAnyObjectByType<PrologueInteractionDirector>();
            if(!CombatAllowed)
            {
                if(prologue!=null){if(prologue.Interactions>interactions){progress.Learn("interact");interactions=prologue.Interactions;}if(prologue.MechanismActivated)progress.Learn("mechanism");else if(interactions>0)Offer("mechanism");}
                return;
            }
            inventory=GetComponent<InventoryRuntimeBinding>();if(inventory?.Session==null)return;
            panel=FindAnyObjectByType<InventoryPanel>();
            if(combat==null)combat=GetComponent<WeaponCombat>();if(actions==null)actions=GetComponent<CharacterActions>();
            Offer("basic");if(combat!=null)
            {
                if(combat.Activations>attacks){attacks=combat.Activations;if(combat.Move==WeaponMove.Basic)progress.Learn("basic");if(combat.Move==WeaponMove.Strong)progress.Learn("strong");if(combat.Move==WeaponMove.Special)progress.Learn("special");}
                if(combat.Blocking)progress.Learn("block");
                if(combat.Equipped==WeaponKind.Bow&&combat.Ammunition!=null&&combat.Ammunition.Count<10)Offer("arrows");
            }
            if(progress.Learned("basic")){Offer("dodge");Offer("strong");Offer("stamina");Offer("block");Offer("special");}
            if(actions!=null&&actions.DodgeCount>dodges){dodges=actions.DodgeCount;progress.Learn("dodge");}
            if(vitals?.Stamina!=null){if(lastStamina>0&&vitals.Stamina.Value>lastStamina+1&&vitals.Stamina.Value<vitals.Stamina.Maximum)progress.Learn("stamina");lastStamina=vitals.Stamina.Value;}
            if(panel!=null&&panel.InventoryVisible){progress.Learn("inventory");progress.Learn("attributes");}
            if(!string.IsNullOrEmpty(inventory.Session.EquippedArmor))progress.Learn("equipment");
            if(FindAnyObjectByType<WeaponArsenalView>()!=null)progress.Learn("weapons");
            if(inventory.Use.Uses>uses){uses=inventory.Use.Uses;progress.Learn("items");}
            if(progress.Learned("move")){Offer("inventory");Offer("map");Offer("missions");Offer("save");}
            if(progress.Learned("inventory")){Offer("attributes");Offer("equipment");Offer("items");Offer("weapons");}
            if(inventory.Session.Level>1)Offer("level");
            foreach(var item in ItemCatalogue.All)if((item.Category==ItemCategory.Quest||item.Category==ItemCategory.Relic)&&inventory.Session.Count(item.Id)>0)progress.Discover("item:"+item.Id,"Objetos",item.Name,item.Description);
            if(Bootstrap.Instance.Mandate.FragmentReceived){Offer("mandate");progress.Discover("world.mandate","Mandato y sellos","El Mandato","La marca puede emitir órdenes. Las elecciones registran obediencia o resistencia y sus consecuencias. Consulta sólo las experiencias que hayas descubierto en tu diario.");}
        }
        public void CaptureInto(SaveData data){if(Director!=null)data.learning=Director.Progress.Capture();}
        public void ValidateRestore(SaveData data){data.learning?.Validate();}
        public void RestoreFrom(SaveData data){Director?.Progress.RestoreKeepingLessons(data.learning);Dismiss();queue.Clear();queued.Clear();distance=0;prior=transform.position;attacks=combat!=null?combat.Activations:0;dodges=actions!=null?actions.DodgeCount:0;uses=inventory?.Use!=null?inventory.Use.Uses:0;}
        void OnDestroy(){if(observed!=null)observed.actionTriggered-=Observed;if(canvas!=null)Destroy(canvas.gameObject);}
    }
}
