using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Enemies
{
    public static class CombatDemoMenuEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]private static void Register()
        {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        private static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path!=PhaseOneScenes.MainMenu||UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Phase4CombatDemo.unity")<0)return;
            var canvas=PrototypeUiFactory.Overlay("Phase4DemoMenuEntry",5);SceneManager.MoveGameObjectToScene(canvas.gameObject,scene);
            var rect=PrototypeUiFactory.Rect("DemoButton",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-168,20),new Vector2(168,66));
            PrototypeUiFactory.Button(rect,"StartPhaseFourDemo","Demostración de combate",()=>{if(Bootstrap.Instance!=null)Bootstrap.Instance.BeginCombatDemo();});
            var label=PrototypeUiFactory.Rect("DemoLabel",canvas.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-240,69),new Vector2(240,96));var text=PrototypeUiFactory.Label(label,"Label","Fase 4 · arena de ensayo · sin guardar la partida",15);text.alignment=TextAnchor.MiddleCenter;
        }
    }
}
