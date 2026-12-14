#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class AccessoryPresentationJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Sample{public string file,option,source;public int value,direction,mode;}
        [Serializable]private sealed class Gallery{public string utc;public List<Sample> entries=new List<Sample>();}
        [UnityTest,Timeout(180000)]
        public IEnumerator EveryAccessoryOptionRendersInTheRealCreatorAcrossEightViewsAndFivePoses()
        {
            string folder="Docs/Verification/Accessories/creator-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var report=new Gallery{utc=DateTime.UtcNow.ToString("O")};
            var options=new[]{"Original","Bufanda","Cinturón","Guantes","Hombreras","Detalle clásico","Combinados"};
            for(int kind=0;kind<options.Length;kind++)for(int value=1;value<=(kind==0||kind==6?1:kind==5?2:3);value++){
                var identity=kind==6?new CharacterIdentity{Upper=3,Scarf=3,Belt=3,Gloves=3,Shoulders=3,Accessory=2}:new CharacterIdentity();
                var creator=CharacterCreatorView.Open(identity,()=>{},id=>{});creator.enabled=false;
                try{
                    creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Tab"&&b.GetComponentInChildren<UnityEngine.UI.Text>().text=="Accesorios").onClick.Invoke();
                    if(kind>0&&kind<6){var row=creator.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t=>t.name=="Caption"&&t.text==options[kind]).transform.parent;var select=row.GetComponentInChildren<UnityEngine.UI.Button>();for(int n=0;n<value;n++)select.onClick.Invoke();}
                    foreach(int direction in Enumerable.Range(0,8))foreach(int mode in new[]{0,1,2,3,5}){
                        creator.SetPreviewDirection(direction);creator.SetPreviewMode(mode);
                        typeof(CharacterCreatorView).GetField("previewClock",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(creator,3.1f/(mode==0?5:mode==1?10:14));
                        typeof(CharacterCreatorView).GetField("lastPreviewKey",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(creator,null);creator.SendMessage("ShowPreviewFrame");Canvas.ForceUpdateCanvases();creator.SendMessage("LateUpdate");
                        yield return new WaitForEndOfFrame();
                        string file=kind+"-v"+value+"-d"+direction+"-m"+mode+".png";File.WriteAllBytes(folder+"/"+file,creator.PreviewSprite.texture.EncodeToPNG());
                        report.entries.Add(new Sample{file=file,option=options[kind],value=value,direction=direction,mode=mode,source=creator.PreviewSprite.name});
                        Assert.That(creator.GetComponentsInChildren<UnityEngine.UI.Image>().Count(i=>i.name=="HeldWeaponPreview"),Is.EqualTo(1));
                        if(direction==0&&mode==0){var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/UI-"+kind+"-v"+value+".png",shot.EncodeToPNG());Object.Destroy(shot);}
                    }
                }finally{Object.Destroy(creator.gameObject);}yield return null;
            }
            File.WriteAllText(folder+"/index.json",JsonUtility.ToJson(report,true));Assert.That(report.entries.Count,Is.EqualTo(640));Debug.Log("[ACCESSORY-CREATOR] "+folder+" 640 actual UI preview samples, all14 options, baseline and combined;8views x5poses. No combat activated.");
        }
    }
}
#endif
