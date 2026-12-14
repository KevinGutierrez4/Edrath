using System;
using System.IO;
using System.Collections;
using Edrath.Core;
using Edrath.Phase6;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace Edrath.Atlas.Tests
{
    public sealed class AtlasVisualJourney
    {
        [UnityTest]public IEnumerator ActualAtlasRendersWorldAndFourRegionsWithResponsiveUI()
        {
            Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Temp/AtlasVisualSave/"+Guid.NewGuid().ToString("N"));
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseSevenScenes.Reference,new LoadSceneParameters(LoadSceneMode.Single));
#endif
            AtlasSceneBinding binding;float until=Time.realtimeSinceStartup+30;while((binding=UnityEngine.Object.FindAnyObjectByType<AtlasSceneBinding>())==null||!binding.Ready){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until));yield return null;}
            var world=UnityEngine.Object.FindAnyObjectByType<Edrath.Veldrath.VeldrathWorldDirector>();world.AutomaticEncounters=false;world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.ResumeWorld();yield return null;yield return null;yield return null;Assert.That(binding.Open(),Is.True);yield return null;
            string folder=Path.GetFullPath("Docs/Phase8/VisualRuns/"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));Directory.CreateDirectory(folder);
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})for(int region=-1;region<4;region++){binding.Panel.ShowRegion(region);yield return null;yield return AtlasCapture.Render(binding.Panel,Path.Combine(folder,(region<0?"World":Edrath.Exploration.AtlasCatalogue.Load().regions[region].id)+"-"+size.x+"x"+size.y+".png"),size.x,size.y);Assert.That(binding.Panel.Rig.Target.IsCreated(),Is.True);}
            File.WriteAllText(Path.Combine(folder,"provenance.txt"),"Actual Unity uGUI and atlas relief, camera rendered to requested-size targets. Not desktop/window resolution. No artwork approval inferred.");binding.Panel.Close();InventoryDemoHost.PersistenceRootOverride=null;
        }
    }
}
