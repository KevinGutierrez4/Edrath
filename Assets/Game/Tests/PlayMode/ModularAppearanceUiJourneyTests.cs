#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using Edrath.Weapons;
using Edrath.Character;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class ModularAppearanceUiJourneyTests:WeaponJourneyFixture
    {
        [UnityTest]public IEnumerator CreatorAttachmentGripUsesTheAnatomicalRightHandForEveryCarriedWeaponAndView()
        {
            var grips=Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");var creator=CharacterCreatorView.Open(new CharacterIdentity(),()=>{},id=>{});creator.enabled=false;
            try{
                var cycle=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChoosePreviewWeapon");
                int checks=0;for(int d=0;d<8;d++)for(int n=0;n<4;n++){
                  for(int mode=0;mode<7;mode++)foreach(int phase in new[]{0,3,6}){
                    creator.SetPreviewDirection(d);FixedPreview(creator,mode,phase);yield return new WaitForEndOfFrame();
                    var portrait=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="Sprite");var held=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="HeldWeaponPreview");
                    Assert.That(grips.TryFrame(creator.PreviewSprite,out var frame),Is.True);var binding=grips.Binding(creator.StartingWeapon,d);float ratio=portrait.rectTransform.rect.width/portrait.sprite.rect.width;
                    Assert.That(frame.Embedded,Is.False,"The inspection panel must use one detachable weapon, never a baked weapon plus a prop.");Assert.That(held.enabled,Is.True);
                    Vector2 local=(binding.Grip-held.sprite.pivot)*ratio*binding.Scale;var actual=held.rectTransform.TransformPoint(local);var expected=portrait.rectTransform.TransformPoint((frame.Right-portrait.sprite.rect.size*.5f)*ratio);
                    Assert.That(Vector3.Distance(actual,expected),Is.LessThan(.02f),creator.StartingWeapon+" view="+d+" must be held in anatomical Right, not alternate with the gameplay carry hand.");
                    Assert.That(creator.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i=>i.name=="HeldWeaponPreview"),Is.EqualTo(1));checks++;
                  }cycle.onClick.Invoke();
                }
                Assert.That(checks,Is.EqualTo(672));Debug.Log("[CREATOR-RIGHT-HAND] 672 actual presented states: 4 weapons x 8 views x 7 modes x 3 phases; one detachable prop each.");
            }finally{Object.Destroy(creator.gameObject);}
        }
        private static void FixedPreview(CharacterCreatorView creator,int mode,int phase)
        {
            creator.SetPreviewMode(mode);typeof(CharacterCreatorView).GetField("previewClock",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(creator,(phase+.1f)/(mode==0?5:mode==1?10:14));
            typeof(CharacterCreatorView).GetField("lastPreviewKey",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(creator,null);creator.SendMessage("ShowPreviewFrame");Canvas.ForceUpdateCanvases();creator.SendMessage("LateUpdate");
        }
        [UnityTest,Timeout(180000)]public IEnumerator CreatorAttachmentFourResolutionsKeepRightHandAndPixelScale()
        {
            string folder="Docs/VisualAuditAndCamera/Evidence/creator-resolutions-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var assembly=typeof(UnityEditor.Editor).Assembly;var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var catalog=sizesType.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);var group=sizesType.GetProperty("currentGroup").GetValue(catalog);var gt=group.GetType();int first=(int)gt.GetMethod("GetTotalCount").Invoke(group,null),added=0;
            var wt=assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(wt);var selection=wt.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);int previous=(int)selection.GetValue(window);var sizeType=assembly.GetType("UnityEditor.GameViewSize");var modeType=assembly.GetType("UnityEditor.GameViewSizeType");
            var creator=CharacterCreatorView.Open(new CharacterIdentity{Upper=4,Lower=4,Footwear=2,Cape=2,Scarf=2,Belt=2,Gloves=2,Shoulders=2},()=>{},id=>{});creator.enabled=false;var index=new List<string>();
            try{var cycle=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChoosePreviewWeapon");
                foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){
                    var entry=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(modeType,"FixedResolution"),size.x,size.y,"Edrath creator attachment temporary verification"});gt.GetMethod("AddCustomSize").Invoke(group,new[]{entry});selection.SetValue(window,first+added++);window.Focus();window.Repaint();
                    float deadline=Time.realtimeSinceStartup+25;while(Screen.width!=size.x||Screen.height!=size.y||ShaderUtil.anythingCompiling){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
                    for(int weapon=0;weapon<4;weapon++){
                        creator.SetPreviewDirection(0);FixedPreview(creator,4,0);yield return new WaitForEndOfFrame();var sprite=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="Sprite");float scale=sprite.rectTransform.rect.width*creator.GetComponent<Canvas>().scaleFactor/sprite.sprite.rect.width;Assert.That(scale,Is.EqualTo(Mathf.Round(scale)).Within(.001f));
                        var shot=ScreenCapture.CaptureScreenshotAsTexture();Assert.That(shot.width,Is.EqualTo(size.x));Assert.That(shot.height,Is.EqualTo(size.y));string name=creator.StartingWeapon+"-"+size.x+"x"+size.y+".png";File.WriteAllBytes(folder+"/"+name,shot.EncodeToPNG());Object.Destroy(shot);index.Add(name+" scale="+scale+" source="+creator.PreviewSprite.name);cycle.onClick.Invoke();
                    }
                }
            }finally{selection.SetValue(window,previous);for(int i=added-1;i>=0;i--)gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});window.Repaint();Object.Destroy(creator.gameObject);File.WriteAllLines(folder+"/index.txt",index);}
            Assert.That(index.Count,Is.EqualTo(16));Debug.Log("[CREATOR-RESOLUTIONS] "+folder+" 16 real GameView captures, integer portrait scale.");
        }
        [UnityTest]public IEnumerator CreatorAttachmentDiagnosticRendersIndividualPartsAndFourWeapons()
        {
            string folder="Docs/VisualAuditAndCamera/Evidence/creator-attachments-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var identities=new[]{new CharacterIdentity(),new CharacterIdentity{Upper=4},new CharacterIdentity{Lower=4},new CharacterIdentity{Footwear=2},new CharacterIdentity{Cape=2},new CharacterIdentity{Scarf=2},new CharacterIdentity{Belt=2},new CharacterIdentity{Gloves=2},new CharacterIdentity{Shoulders=2},new CharacterIdentity{HairStyle=8,Upper=4,Lower=3,Footwear=2,Cape=2,Scarf=1,Belt=2,Gloves=3,Shoulders=3}};
            var names=new[]{"Default","Upper","Lower","Boots","Cape","Scarf","Belt","Gloves","Shoulders","Combined"};var index=new List<string>();
            for(int look=0;look<identities.Length;look++){
                var creator=CharacterCreatorView.Open(identities[look],()=>{},id=>{});creator.enabled=false;
                try{for(int d=0;d<8;d++){
                    creator.SetPreviewDirection(d);creator.SetPreviewMode(4);creator.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();
                    var sprite=creator.PreviewSprite;File.WriteAllBytes(folder+"/"+names[look]+"-"+d+".png",sprite.texture.EncodeToPNG());
                    index.Add(names[look]+" direction="+d+" source="+sprite.name+" identity="+JsonUtility.ToJson(identities[look]));
                    yield return new WaitForEndOfFrame();
                    if(look==0){var button=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChoosePreviewWeapon");
                        for(int weapon=0;weapon<4;weapon++){
                            creator.SetPreviewMode(4);creator.SendMessage("LateUpdate");Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();
                            var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/UI-"+creator.StartingWeapon+"-"+d+".png",shot.EncodeToPNG());Object.Destroy(shot);
                            var held=creator.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i=>i.name=="HeldWeaponPreview");index.Add("weapon="+creator.StartingWeapon+" direction="+d+" local="+held.rectTransform.anchoredPosition+" rotation="+held.rectTransform.localEulerAngles+" scale="+held.rectTransform.localScale);
                            button.onClick.Invoke();
                        }
                    }
                }
                if(look==identities.Length-1){var cycle=creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="ChoosePreviewWeapon");
                    for(int d=0;d<8;d++)for(int weapon=0;weapon<4;weapon++){
                        creator.SetPreviewDirection(d);foreach(int mode in new[]{3,5,6}){
                            FixedPreview(creator,mode,mode==6?6:3);yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();string name="Action-"+creator.StartingWeapon+"-"+d+"-mode"+mode+".png";File.WriteAllBytes(folder+"/"+name,shot.EncodeToPNG());Object.Destroy(shot);index.Add(name+" source="+creator.PreviewSprite.name);
                        }cycle.onClick.Invoke();
                    }
                }
                }finally{Object.Destroy(creator.gameObject);}yield return null;
            }
            File.WriteAllLines(folder+"/index.txt",index);Debug.Log("[CREATOR-ATTACHMENTS] "+folder+" individual=80 UI=32 actions=96; exact preview sampling, no combat activation.");
        }
        [UnityTest]public IEnumerator CreatorRotatesAnimatesCancelsAndPersistsConfirmedWardrobeAcrossSceneReload()
        {
            using(var focus=new InputFocusTestScope()){
                var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(new CharacterIdentity());var original=appearance.Identity.Copy();
                bool cancelled=false,applied=false;
                var creator=CharacterCreatorView.Open(original,()=>cancelled=true,id=>{applied=true;appearance.Apply(id);});yield return null;
                Canvas.ForceUpdateCanvases();
                foreach(var tab in creator.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b=>b.name=="Tab")){
                    var text=tab.GetComponentInChildren<UnityEngine.UI.Text>();
                    Assert.That(text.preferredWidth,Is.LessThanOrEqualTo(text.rectTransform.rect.width),"Category caption must fit: "+text.text);
                    Assert.That(text.preferredHeight,Is.LessThanOrEqualTo(text.rectTransform.rect.height),"Category caption must not wrap out of its button.");
                }
                creator.Draft.HairStyle=8;creator.Draft.Upper=5;creator.SetPreviewDirection(0);creator.SetPreviewMode(2);
                // A single delayed sample can alias a looping eight-slot animation on a
                // slow compositing frame. Observe real Updates, without forcing phase.
                var previewFrames=new HashSet<Sprite>{creator.PreviewSprite};
                float previewStarted=Time.realtimeSinceStartup,previewDeadline=previewStarted+3;
                float previewClockStarted=(float)typeof(CharacterCreatorView).GetField("previewClock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(creator);
                int previewUpdates=0;float previewWorstFrame=0;
                while(previewFrames.Count<3&&Time.realtimeSinceStartup<previewDeadline){
                    yield return null;previewUpdates++;previewWorstFrame=Mathf.Max(previewWorstFrame,Time.unscaledDeltaTime);previewFrames.Add(creator.PreviewSprite);
                }
                float previewClockEnded=(float)typeof(CharacterCreatorView).GetField("previewClock",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(creator);
                Debug.Log("[CREATOR-ANIMATION-OBSERVED] unique="+previewFrames.Count+" updates="+previewUpdates+" elapsed="+(Time.realtimeSinceStartup-previewStarted)+" clock="+previewClockStarted+".."+previewClockEnded+" worstFrame="+previewWorstFrame+" sprites="+string.Join(",",previewFrames.Select(s=>s.name)));
                Assert.That(previewFrames.Count,Is.GreaterThanOrEqualTo(3),"A running preview must visibly advance through at least three actual presented sprites; a frozen or two-pose preview fails.");
                Assert.That(previewClockEnded,Is.GreaterThan(previewClockStarted),"The creator's own Update must advance its clock.");
                for(int d=0;d<8;d++){creator.SetPreviewDirection(d);yield return new WaitForEndOfFrame();Assert.That(creator.PreviewDirection,Is.EqualTo(d));Assert.That(creator.PreviewSprite.name,Does.Contain(Edrath.ArtTests.PixelMotionSet.Views[d]));}
                creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Cancel").onClick.Invoke();yield return null;Assert.That(cancelled,Is.True);Assert.That(applied,Is.False);Assert.That(appearance.Identity.IsDefault,Is.True);Assert.That(AppearanceProfileStore.Open().Load().Status,Is.EqualTo(SaveLoadStatus.NotFound));
                creator=CharacterCreatorView.Open(original,()=>{},id=>{applied=true;appearance.Apply(id);});yield return null;
                creator.Draft.HairStyle=7;creator.Draft.HairColor=4;creator.Draft.Upper=4;creator.Draft.Lower=3;creator.Draft.Cape=2;creator.Draft.Footwear=2;creator.Draft.Scarf=1;creator.Draft.Belt=2;creator.Draft.Gloves=3;creator.Draft.Shoulders=3;creator.Draft.HeadShape=1;creator.SetPreviewDirection(6);
                for(int mode=0;mode<7;mode++){creator.SetPreviewMode(mode);yield return new WaitForEndOfFrame();Assert.That(creator.PreviewSprite,Is.Not.Null);}
                var expected=JsonUtility.ToJson(creator.Draft);creator.ConfirmButton.onClick.Invoke();yield return null;Assert.That(applied,Is.True);Assert.That(JsonUtility.ToJson(AppearanceProfileStore.Load()),Is.EqualTo(expected));
                EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/PrototypeRoom.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return new WaitForEndOfFrame();PreviousCameraRegression.Select();
                var reloaded=Object.FindAnyObjectByType<ProtagonistController>().GetComponent<CharacterAppearance>();Assert.That(JsonUtility.ToJson(reloaded.Identity),Is.EqualTo(expected));Assert.That(reloaded.LayerRenderer(AppearanceLayer.Hair).enabled,Is.True);
            }
        }
    }
}
#endif
