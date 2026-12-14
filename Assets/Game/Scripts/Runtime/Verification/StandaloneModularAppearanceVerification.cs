using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        private IEnumerator ClickAppearanceButton(UnityEngine.UI.Button button)
        {
            if(button==null||!button.isActiveAndEnabled||!button.interactable)throw new InvalidOperationException("Appearance button unavailable.");
            var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return null;yield return new WaitForEndOfFrame();
        }
        private UnityEngine.UI.Button AppearanceButton(string name)=>FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name==name);
        private IEnumerator AppearanceTab(CharacterCreatorView creator,string name)
        {
            yield return ClickAppearanceButton(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Tab"&&b.transform.parent.name==name));
        }
        private IEnumerator AppearanceChoice(CharacterCreatorView creator,string label,Func<int> get,int target,int maximum)
        {
            int attempts=0;while(get()!=target){if(++attempts>maximum)throw new InvalidOperationException("Appearance selector failed: "+label);yield return ClickAppearanceButton(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Select"&&b.transform.parent.name==label));}
        }
        private IEnumerator OpenAppearance()
        {
            yield return ClickAppearanceButton(FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.GetComponentInChildren<UnityEngine.UI.Text>()?.text=="Personalizar"));
            float deadline=Time.realtimeSinceStartup+5;while(FindAnyObjectByType<CharacterCreatorView>()==null){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Creator did not open");yield return null;}
        }
        private IEnumerator CreatorAttachmentInspection(CharacterCreatorView creator)
        {
            var trace=new System.Collections.Generic.List<string>();var grips=Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");bool wasEnabled=creator.enabled;creator.enabled=false;
            try{
                var cycle=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChoosePreviewWeapon");
                int checks=0;float maximumError=0;bool valid=true;
                for(int d=0;d<8;d++)for(int weapon=0;weapon<4;weapon++){
                    foreach(int mode in new[]{0,1,2,3,4,5,6}){
                        creator.SetPreviewDirection(d);creator.SetPreviewMode(mode);Canvas.ForceUpdateCanvases();
                        if(mode==3||mode==6){
                            // Observe the real preview animation reach its raised-hand pose;
                            // a frame-zero-only native check could miss bad action sockets.
                            creator.enabled=true;string suffix=mode==3?"_3":"_6";float deadline=Time.realtimeSinceStartup+5;
                            while(!creator.PreviewSprite.name.EndsWith(suffix)){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Native creator action pose "+suffix);yield return null;}
                            creator.enabled=false;
                        }
                        // Presentation still runs while the inspection animation is frozen.
                        creator.SendMessage("LateUpdate");yield return new WaitForEndOfFrame();
                        var portrait=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="Sprite");var held=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="HeldWeaponPreview");
                        bool found=grips.TryFrame(creator.PreviewSprite,out var frame);var binding=grips.Binding(creator.StartingWeapon,d);float ratio=portrait.rectTransform.rect.width/portrait.sprite.rect.width;
                        float error=found?Vector3.Distance(held.rectTransform.TransformPoint((binding.Grip-held.sprite.pivot)*ratio*binding.Scale),portrait.rectTransform.TransformPoint((frame.Right-portrait.sprite.rect.size*.5f)*ratio)):float.PositiveInfinity;
                        maximumError=Mathf.Max(maximumError,error);bool single=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i=>i.name=="HeldWeaponPreview")==1;
                        valid&=found&&!frame.Embedded&&held.enabled&&single&&error<.02f;checks++;
                        trace.Add("weapon="+creator.StartingWeapon+" view="+d+" mode="+mode+" source="+creator.PreviewSprite.name+" rightGripError="+error.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" single="+single+" actualScreen="+Screen.width+"x"+Screen.height);
                        if((mode==0||mode==3||mode==5)&&(d==0||d==2||d==4||d==6))CaptureScreen("64-creator-right-"+creator.StartingWeapon+"-view"+d+"-mode"+mode);
                    }
                    cycle.onClick.Invoke();
                }
                File.WriteAllLines(Path.Combine(directory,"creator-attachment-trace.txt"),trace);
                Add("Native creator right-hand attachment across 224 presented states",valid&&checks==224,"4 weapons x8 views x7 modes; one detachable prop; maximum Canvas grip error="+maximumError+". Existing unarmed inspection actions, not combat activations.");
            }finally{creator.SetPreviewMode(0);creator.SetPreviewDirection(0);creator.enabled=wasEnabled;}
        }
        private IEnumerator ModularAppearanceJourney(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat)
        {
            var appearance=actor.GetComponent<CharacterAppearance>();var avatar=actor.GetComponent<PixelMotionAvatar>();var hud=FindAnyObjectByType<WeaponPrototypeHud>();var vitals=actor.GetComponent<CharacterVitals>();
            var brain=rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>();bool oldRig=rig.enabled,oldBrain=brain.enabled;rig.enabled=false;brain.enabled=false;
            var definitions=combat.Catalogue.Weapons.Select(JsonUtility.ToJson).ToArray();
            Action camera=()=>{rig.Output.transform.position=actor.transform.position+Vector3.back*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);};
            for(int look=0;look<6;look++){
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());hud.Arena.Enter(true);vitals.RestoreAtRest();combat.World.ClearTransients();
                var id=new CharacterIdentity{HairStyle=3+look,HairColor=look,Upper=1+look%5,Lower=1+look%4,Footwear=1+look%3,Cape=look%4,Scarf=look%4,Belt=1+look%3,Gloves=1+look%3,Shoulders=1+look%3,HeadShape=look%2};appearance.Apply(id);if(!combat.TryEquip((WeaponKind)(look%4)))throw new InvalidOperationException(combat.LastMessage);actor.BindInput(reader,null);
                foreach(float magnitude in new[]{.5f,1f}){
                    var views=new System.Collections.Generic.HashSet<int>();bool valid=true;
                    for(int d=0;d<8;d++){
                        var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(direction.x,direction.z)*magnitude});float until=Time.time+.27f;while(Time.time<until){camera();yield return new WaitForEndOfFrame();}
                        views.Add(avatar.DirectionIndex);valid&=avatar.Gait==(magnitude<1?PixelGait.Walk:PixelGait.Run)&&appearance.LayerRenderer(AppearanceLayer.Hair).enabled&&CorrectHeldGrip(actor)&&actor.GetComponent<CharacterActions>().Action==CharacterAction.None&&!FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy);
                        CaptureScreen("60-look"+look+"-"+avatar.Gait+"-heading"+d+"-"+combat.Equipped);
                    }
                    Add("Modular look "+look+" "+(magnitude<1?"Walk":"Run")+" eight views",valid&&views.Count==8,"Actual virtual pad -> reader -> motor -> original Animator -> independent appearance layers and one held weapon.");
                }
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());float stop=Time.time+.4f;while(Time.time<stop){camera();yield return new WaitForEndOfFrame();}
                Add("Modular look "+look+" release idle",avatar.Gait==PixelGait.Idle,"Original controls and idle transition.");
            }
            Add("Cosmetics preserve base weapon definitions",combat.Catalogue.Weapons.Select(JsonUtility.ToJson).SequenceEqual(definitions),"No mechanical asset or stat changed by six complete appearances.");
            actor.BindInput(reader,rig.Output.transform);rig.enabled=oldRig;brain.enabled=oldBrain;rig.SnapToTarget();
            string before=JsonUtility.ToJson(appearance.Identity),profileBefore=JsonUtility.ToJson(AppearanceProfileStore.Load());
            yield return OpenAppearance();var creator=FindAnyObjectByType<CharacterCreatorView>();yield return AppearanceTab(creator,"Cabello");yield return ClickAppearanceButton(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Select"&&b.transform.parent.name=="Peinado"));CaptureScreen("61-creator-draft-cancel");
            yield return ClickAppearanceButton(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Cancel"));
            Add("Native appearance cancel preserves live state and profile",FindAnyObjectByType<CharacterCreatorView>()==null&&!actor.InputSuspended&&JsonUtility.ToJson(appearance.Identity)==before&&JsonUtility.ToJson(AppearanceProfileStore.Load())==profileBefore,"Real mouse category, selection and cancel; no silent save.");
            yield return OpenAppearance();creator=FindAnyObjectByType<CharacterCreatorView>();yield return AppearanceTab(creator,"Cabello");yield return AppearanceChoice(creator,"Peinado",()=>creator.Draft.HairStyle,6,9);yield return AppearanceChoice(creator,"Color",()=>creator.Draft.HairColor,2,6);
            yield return AppearanceTab(creator,"Ropa");yield return AppearanceChoice(creator,"Superior",()=>creator.Draft.Upper,4,6);yield return AppearanceChoice(creator,"Inferior",()=>creator.Draft.Lower,3,5);yield return AppearanceChoice(creator,"Calzado",()=>creator.Draft.Footwear,2,4);
            yield return AppearanceTab(creator,"Accesorios");yield return AppearanceChoice(creator,"Capa",()=>creator.Draft.Cape,2,4);yield return AppearanceChoice(creator,"Bufanda",()=>creator.Draft.Scarf,2,4);yield return AppearanceChoice(creator,"Cinturón",()=>creator.Draft.Belt,2,4);yield return AppearanceChoice(creator,"Guantes",()=>creator.Draft.Gloves,2,4);yield return AppearanceChoice(creator,"Hombreras",()=>creator.Draft.Shoulders,2,4);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-verify-accessories")>=0){
                yield return AccessoryCreatorInspection(creator);
                yield return AppearanceChoice(creator,"Detalle clásico",()=>creator.Draft.Accessory,2,3);
            }
            foreach(int mode in new[]{0,2}){
                while(creator.PreviewMode!=mode)yield return ClickAppearanceButton(AppearanceButton("CyclePreview"));
                for(int d=0;d<8;d++){CaptureScreen("62-creator-"+(mode==0?"Idle":"Run")+"-direction"+creator.PreviewDirection);yield return ClickAppearanceButton(AppearanceButton("Turn"));}
            }
            yield return CreatorAttachmentInspection(creator);
            string selected=JsonUtility.ToJson(creator.Draft);yield return ClickAppearanceButton(creator.ConfirmButton);
            Add("Native creator confirms and persists independent pieces",!actor.InputSuspended&&JsonUtility.ToJson(appearance.Identity)==selected&&JsonUtility.ToJson(AppearanceProfileStore.Load())==selected,"Real mouse hair, color, top, lower, boots, cloak, scarf, belt, gloves and shoulders selectors.");
            CaptureScreen("63-modular-confirmed");
            capturePrefix="wardrobe-";
            yield return WeaponJourney(actor,rig,reader,combat,true);
            capturePrefix="";
            Add("Native wardrobe combat preserves definitions",combat.Catalogue.Weapons.Select(JsonUtility.ToJson).SequenceEqual(definitions),"Basic, strong, charged, special and real parry/counter repeated with modular appearance; no stat tuning.");
            var savedCharacter=Bootstrap.Instance.Saves.Load().Data.character;
            Add("Native rest saves the selected wardrobe",savedCharacter!=null&&JsonUtility.ToJson(savedCharacter)==selected,"Progress save retains additive appearance fields.");
            yield return OpenAppearance();creator=FindAnyObjectByType<CharacterCreatorView>();yield return AppearanceTab(creator,"Cabello");yield return AppearanceChoice(creator,"Peinado",()=>creator.Draft.HairStyle,8,9);string latest=JsonUtility.ToJson(creator.Draft);yield return ClickAppearanceButton(creator.ConfirmButton);
            Add("Native profile changes without another rest",JsonUtility.ToJson(AppearanceProfileStore.Load())==latest&&JsonUtility.ToJson(Bootstrap.Instance.Saves.Load().Data.character)==selected,"Latest appearance and older checkpoint remain separate.");
            if(!Bootstrap.Instance.Scenes.TryLoadMenu())throw new InvalidOperationException("Menu did not start loading");float deadlineMenu=Time.realtimeSinceStartup+30;while(Bootstrap.Instance.State.Phase!=GamePhase.MainMenu){if(Time.realtimeSinceStartup>deadlineMenu)throw new TimeoutException("Native menu");yield return null;}yield return null;
            yield return ClickAppearanceButton(FindAnyObjectByType<MainMenuView>().ContinueButton);float deadlineRoom=Time.realtimeSinceStartup+30;while(Bootstrap.Instance.State.Phase!=GamePhase.PrototypeRoom){if(Time.realtimeSinceStartup>deadlineRoom)throw new TimeoutException("Native continue");yield return null;}yield return null;yield return new WaitForEndOfFrame();
            SelectPreviousCameraRegression();actor=FindAnyObjectByType<ProtagonistController>();appearance=actor.GetComponent<CharacterAppearance>();avatar=actor.GetComponent<PixelMotionAvatar>();rig=FindAnyObjectByType<ThirdPersonCameraRig>();
            Add("Native continue restores latest confirmed appearance",JsonUtility.ToJson(appearance.Identity)==latest&&appearance.LayerRenderer(AppearanceLayer.Hair).enabled,"Real scene unload/reload and disk-backed profile; old progress checkpoint does not undo the later cosmetic choice.");CaptureScreen("67-modular-continue-profile");
            File.WriteAllText(Path.Combine(Bootstrap.PersistenceRootOverride,"appearance-expected.json"),latest);
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){CaptureWorld(rig,avatar,size,"modular-world");yield return null;}
        }
    }
}
