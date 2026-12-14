using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class HybridWardrobeAcceptance
    {
        public static IEnumerator Run(string folder,Action<bool,string> check)
        {
            Directory.CreateDirectory(folder);var boot=Bootstrap.Instance;bool entered=false;
            var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();
            if(world==null){var menu=Object.FindAnyObjectByType<MainMenuView>();if(menu==null||!menu.ContinueButton.interactable)throw new InvalidOperationException("Wardrobe needs normal campaign checkpoint");menu.ContinueButton.onClick.Invoke();entered=true;float end=Time.realtimeSinceStartup+90;while(world==null||!world.Ready||boot.Scenes.IsLoading){if(Time.realtimeSinceStartup>end)throw new TimeoutException("Wardrobe campaign ready");yield return null;world=Object.FindAnyObjectByType<VeldrathWorldDirector>();}}
            check(world.gameObject.scene.path=="Assets/Scenes/VeldrathReference.unity","Wardrobe actual cumulative campaign scene");
            var actor=world.Host.Arena.Player;var appearance=actor.GetComponent<CharacterAppearance>();var avatar=actor.GetComponent<PixelMotionAvatar>();var hands=actor.GetComponent<WeaponHandSockets>();var combat=actor.GetComponent<WeaponCombat>();
            var prior=appearance.Identity.Copy();var originalCharacter=boot.Character.Copy();var previousWeapon=combat.Equipped;bool avatarEnabled=avatar.enabled;float scale=Time.timeScale;bool actorEnabled=actor.enabled;var actorPosition=actor.transform.position;var actorRotation=actor.transform.rotation;
            var camera=avatar.View;var cameraPosition=camera.transform.position;var cameraRotation=camera.transform.rotation;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;bool brainEnabled=brain!=null&&brain.enabled;
            var orbit=world.Host.Arena.Binding.OrbitControl;bool orbitEnabled=orbit.enabled;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            CharacterCreatorView view=null;
            try{
                // Resume schedules the previous pause canvas for end-of-frame destruction.
                yield return null;
                orbit.PauseWorld();Object.FindObjectsByType<Button>().Single(b=>b.name=="CustomizeCharacter").onClick.Invoke();yield return null;view=Object.FindAnyObjectByType<CharacterCreatorView>();
                check(view!=null&&Time.timeScale==0,"Wardrobe opens from actual cumulative pause menu");if(view==null)throw new InvalidOperationException("Pause menu did not open wardrobe");
                for(int mode=1;mode<=10;mode++){view.transform.Find("CreatorPanel/PreviewMode/CyclePreview").GetComponent<Button>().onClick.Invoke();check(view.PreviewMode==mode%10&&view.PreviewSprite!=null,"Real preview cycle reaches all10 animation modes");}string draftBefore=JsonUtility.ToJson(view.Draft);var compare=view.transform.Find("CreatorPanel/AppearancePreview/CompareAppearance/Compare").GetComponent<Button>();compare.onClick.Invoke();check(JsonUtility.ToJson(view.Draft)==draftBefore,"Comparing appearance never mutates draft");compare.onClick.Invoke();view.transform.Find("CreatorPanel/AppearancePreview/ResetAppearance/Reset").GetComponent<Button>().onClick.Invoke();check(view.Draft.IsDefault,"Original appearance restores in preview before confirmation");
                var panel=view.transform.Find("CreatorPanel/AppearanceCategories");var clothes=panel.Find("Ropa").GetComponentInChildren<Button>();clothes.onClick.Invoke();yield return null;
                var upper=view.transform.Find("CreatorPanel/AppearanceOptions/Superior/Next/NextChoice").GetComponent<Button>();upper.onClick.Invoke();
                check(view.Draft.HasWardrobe&&view.Draft.Wardrobe[0].Selection(GarmentSlot.Upper).id=="upper.1","Wardrobe visible shirt control migrates legacy selection");
                view.transform.Find("CreatorPanel/AppearanceOptions/Exterior/Next/NextChoice").GetComponent<Button>().onClick.Invoke();
                check(view.Draft.Wardrobe[0].Selection(GarmentSlot.Outerwear).id=="outerwear.1","Wardrobe actual exterior control selects jacket separately");
                var saved=view.Draft.Wardrobe[0].Selection(GarmentSlot.Outerwear).id;view.SetGarmentDye(GarmentSlot.Upper,"cloth","slate");view.SetGarmentDye(GarmentSlot.Outerwear,"leather","earth");
                check(view.Draft.Wardrobe[0].Selection(GarmentSlot.Upper).cloth=="slate"&&view.Draft.Wardrobe[0].Selection(GarmentSlot.Outerwear).id==saved,"Wardrobe independent shirt dye preserves exterior selection");
                string before=JsonUtility.ToJson(view.Draft);check(view.SelectGarment(GarmentSlot.Upper,"upper.4",out _)&&view.Draft.Wardrobe[0].Selection(GarmentSlot.Outerwear).id=="","Wardrobe incompatible long garment replaces jacket");view.SelectGarment(GarmentSlot.Upper,"upper.1",out _);view.SelectGarment(GarmentSlot.Outerwear,"outerwear.1",out _);
                panel.Find("Tintes").GetComponentInChildren<Button>().onClick.Invoke();yield return null;
                check(view.transform.Find("CreatorPanel/AppearanceOptions/Tela/Select")!=null&&view.transform.Find("CreatorPanel/AppearanceOptions/Cuero/Select")!=null,"Wardrobe real tint page has independent material controls");
                var canvases=Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();try{VeldrathCapture.Render(camera,folder+"/Creator.png",1920,1080);}finally{foreach(var c in canvases)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}}
                view.ConfirmButton.onClick.Invoke();yield return null;
                var stored=AppearanceProfileStore.Load();check(stored.HasWardrobe&&stored.Wardrobe[0].Selection(GarmentSlot.Upper).cloth=="slate"&&appearance.Identity.HasWardrobe,"Wardrobe Confirm persists profile and applies to actual campaign player");
                avatar.enabled=false;actor.enabled=false;actor.Teleport(new Vector3(300,0,300),Quaternion.identity);if(brain!=null)brain.enabled=false;
                void Pose(AppearanceSource source){camera.transform.position=actor.transform.position+Quaternion.AngleAxis(-45*source.Direction,Vector3.up)*Vector3.forward*3.5f+Vector3.up*1.5f;camera.transform.LookAt(actor.transform.position+Vector3.up*.95f);avatar.Present(0);if(avatar.DirectionIndex!=source.Direction)throw new InvalidOperationException("Requested wardrobe view was not rendered");avatar.Portrait.sprite=source.Sprite;}
                int samples=0;var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){combat.UnlockForTraining(kind);check(combat.TryEquip(kind),"Wardrobe equip "+kind);
                    foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Idle_")||s.Sprite.name.StartsWith("Walk_")||s.Sprite.name.StartsWith("Run_"))){
                        Pose(source);appearance.Present();hands.Present();
                        bool valid=appearance.CompositeSprite.name==source.Sprite.name&&appearance.CompositeSprite.rect==source.Sprite.rect&&appearance.CompositeSprite.pivot==source.Sprite.pivot;
                        if(!valid)throw new InvalidOperationException("Wardrobe registration changed: "+source.Sprite.name);
                        if(!hands.Embedded){var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;float error=avatar.Portrait.transform.InverseTransformVector(hands.GripWorldPosition()-hand.position).magnitude*source.Sprite.pixelsPerUnit;if(error>.05f)throw new InvalidOperationException("Wardrobe grip error "+source.Sprite.name+": "+error);}
                        samples++;if(samples%16==0)yield return null;
                    }
                }
                check(samples==768,"Wardrobe 4 weapons x192 locomotion poses preserve exact registered grips");
                foreach(var source in library.Sources.Where(s=>s.EmbeddedWeapon)){Pose(source);appearance.Present();hands.Present();if(hands.WeaponRenderer.enabled)throw new InvalidOperationException("Duplicate baked weapon: "+source.Sprite.name);}
                check(true,"Wardrobe embedded attacks retain single weapon presentation");
                Time.timeScale=0;float phase=avatar.Phase;var position=actor.transform.position;appearance.Present();hands.Present();yield return null;check(avatar.Phase==phase&&actor.transform.position==position,"Wardrobe presentation respects paused actor and gait");Time.timeScale=scale;
                var contact=new Texture2D(8*160,3*160,TextureFormat.RGBA32,false);var sheet=new Color32[contact.width*contact.height];
                for(int look=0;look<3;look++){
                    var state=WardrobeState.FromLegacy(new CharacterIdentity());state.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.1",cloth=look==1?"slate":"forest"});if(look==2)state.Put(new GarmentSelection{slot=GarmentSlot.Outerwear,id="outerwear.1",leather="earth"});appearance.Apply(new CharacterIdentity{Wardrobe=new[]{state}});
                    for(int d=0;d<8;d++){var source=library.Sources.Single(s=>s.Sprite.name=="Walk_"+PixelMotionSet.Views[d]+"_2");Pose(source);appearance.Present();var pixels=appearance.CompositeSprite.texture.GetPixels32();for(int y=0;y<160;y++)Array.Copy(pixels,y*160,sheet,((2-look)*160+y)*contact.width+d*160,160);}
                }
                contact.SetPixels32(sheet);contact.Apply();File.WriteAllBytes(folder+"/Wardrobe-8-directions.png",contact.EncodeToPNG());Object.Destroy(contact);check(true,"Wardrobe captured three independent outfits in eight directions");
            }finally{if(view!=null)Object.Destroy(view.gameObject);Time.timeScale=scale;avatar.enabled=avatarEnabled;actor.Teleport(actorPosition,actorRotation);actor.enabled=actorEnabled;appearance.Apply(prior);boot.SetCharacter(originalCharacter);AppearanceProfileStore.Save(originalCharacter);combat.TryEquip(previousWeapon);camera.transform.SetPositionAndRotation(cameraPosition,cameraRotation);if(brain!=null)brain.enabled=brainEnabled;orbit.ResumeWorld();orbit.enabled=orbitEnabled;Time.timeScale=scale;}
            if(entered){boot.Scenes.TryLoadMenu();float end=Time.realtimeSinceStartup+90;while(boot.Scenes.IsLoading){if(Time.realtimeSinceStartup>end)throw new TimeoutException("Wardrobe cleanup menu");yield return null;}}
        }
    }
}
