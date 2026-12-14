using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Edrath.InputSystem
{
    public static class EdrathControlPreferences
    {
        [Serializable] sealed class Records { public List<Record> bindings=new List<Record>(); }
        [Serializable] sealed class Record { public string action,id,path,part,overridePath; }
        public static string StorageKey="Edrath.Options.Bindings.v1";
        static string summary,summaryLayout;
        static GameplayInputReader summaryReader;
        static InputActionAsset summaryActions;
        static EdrathControlPreferences(){UnityEngine.InputSystem.InputSystem.onDeviceChange+=DeviceChanged;}
        static void DeviceChanged(InputDevice device,InputDeviceChange change)=>InvalidateSummary();
        static void InvalidateSummary(){summary=null;summaryReader=null;summaryActions=null;}
        public static InputActionAsset CreatePreview()
        {
            var catalog=Resources.Load<EdrathControlCatalog>("EdrathControls");
            if(catalog==null||catalog.Source==null)throw new InvalidOperationException("Control catalog unavailable");
            var asset=UnityEngine.Object.Instantiate(catalog.Source);EnsureOptional(asset);Apply(asset);return asset;
        }
        public static void EnsureOptional(InputActionAsset asset)
        {
            var map=asset.FindActionMap(GameplayInputReader.MapName,true);
            AddBelt(map);
            foreach(var name in new[]{"Inventory","Atlas","QuestJournal"})if(map.FindAction(name)==null)
            {
                var action=map.AddAction(name,InputActionType.Button,expectedControlLayout:"Button");
                action.AddBinding(name=="Inventory"?"<Keyboard>/i":name=="Atlas"?"<Keyboard>/m":"<Keyboard>/j",groups:"Keyboard&Mouse");
                action.AddBinding(name=="Inventory"?"<Gamepad>/select":name=="Atlas"?"<Gamepad>/dpad/up":"<Gamepad>/buttonWest",groups:"Gamepad");
            }
        }
        public static void AddBelt(InputActionMap map)
        {
            void Add(string name,string key,string direction)
            {
                if(map.FindAction(name)!=null)return;
                var action=map.AddAction(name,InputActionType.Button,expectedControlLayout:"Button");
                action.AddBinding("<Keyboard>/"+key,groups:"Keyboard&Mouse");
                action.AddBinding("<Gamepad>/dpad/"+direction,groups:"Gamepad");
            }
            Add("BeltPrevious","z","left");Add("BeltNext","x","right");Add("BeltUse","c","down");
        }
        public static void Apply(InputActionAsset asset)
        {
            InvalidateSummary();
            Records records;
            try{records=JsonUtility.FromJson<Records>(PlayerPrefs.GetString(StorageKey,"{}"));}catch(ArgumentException){return;}
            if(records?.bindings==null)return;
            foreach(var record in records.bindings)
            {
                if(record==null||string.IsNullOrEmpty(record.overridePath))continue;
                var action=asset.FindActionMap(GameplayInputReader.MapName)?.FindAction(record.action);if(action==null)continue;
                for(int i=0;i<action.bindings.Count;i++)
                {
                    var b=action.bindings[i];bool optional=(record.action?.StartsWith("Belt")==true)||record.action=="Inventory"||record.action=="Atlas"||record.action=="QuestJournal";
                    if(b.id.ToString()!=record.id&&!(optional&&b.path==record.path&&(b.name??"")==(record.part??"")))continue;
                    if(!b.isComposite)action.ApplyBindingOverride(i,record.overridePath);break;
                }
            }
            // Preserve an older player's explicit West-button assignment. The new optional
            // journal shortcut yields to it until the player chooses a free binding.
            foreach(var a in asset.FindActionMap(GameplayInputReader.MapName))
                if(a.name.StartsWith("Belt"))for(int i=0;i<a.bindings.Count;i++)
                {
                    var binding=a.bindings[i];
                    if(binding.overridePath==string.Empty)a.RemoveBindingOverride(i);
                    if(!a.bindings[i].hasOverrides&&HasConflict(asset,a,i,binding.path))a.ApplyBindingOverride(i,string.Empty);
                }
            var journal=asset.FindActionMap(GameplayInputReader.MapName)?.FindAction("QuestJournal");
            if(journal!=null)for(int i=0;i<journal.bindings.Count;i++)if(!journal.bindings[i].hasOverrides&&journal.bindings[i].path=="<Gamepad>/buttonWest"&&HasConflict(asset,journal,i,journal.bindings[i].path))journal.ApplyBindingOverride(i,string.Empty);
        }
        public static void Save(InputActionAsset asset)
        {
            InvalidateSummary();
            var records=new Records();
            foreach(var action in asset.FindActionMap(GameplayInputReader.MapName))foreach(var b in action.bindings)
                if(b.hasOverrides)records.bindings.Add(new Record{action=action.name,id=b.id.ToString(),path=b.path,part=b.name,overridePath=b.overridePath});
            PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(records));PlayerPrefs.Save();
            foreach(var reader in UnityEngine.Object.FindObjectsByType<GameplayInputReader>())reader.ReloadBindingPreferences();
        }
        public static bool IsDevice(InputBinding b,bool gamepad)=>!b.isComposite&&b.path!=null&&(gamepad?b.path.StartsWith("<Gamepad>"):b.path.StartsWith("<Keyboard>")||b.path.StartsWith("<Mouse>"));
        public static void ResetDevice(InputActionAsset asset,bool gamepad)
        {
            foreach(var action in asset.FindActionMap(GameplayInputReader.MapName))for(int i=0;i<action.bindings.Count;i++)if(IsDevice(action.bindings[i],gamepad))action.RemoveBindingOverride(i);
            Save(asset);
        }
        public static bool HasConflict(InputActionAsset asset,InputAction target,int index,string path)
        {
            foreach(var action in asset.FindActionMap(GameplayInputReader.MapName))for(int i=0;i<action.bindings.Count;i++)
                if(!(action==target&&i==index)&&!action.bindings[i].isComposite&&string.Equals(action.bindings[i].effectivePath,path,StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        public static string Display(string actionName,bool gamepad,string fallback)
        {
            var reader=UnityEngine.Object.FindAnyObjectByType<GameplayInputReader>();
            var action=reader?.RuntimeActions?.FindActionMap(GameplayInputReader.MapName)?.FindAction(actionName);
            if(action!=null)for(int i=0;i<action.bindings.Count;i++)if(IsDevice(action.bindings[i],gamepad))return gamepad?(EdrathDeviceUsage.PadButton(action.bindings[i].effectivePath)??action.GetBindingDisplayString(i)):action.GetBindingDisplayString(i);
            return fallback;
        }
        public static string InteractionHint
        {
            get {var reader=UnityEngine.Object.FindAnyObjectByType<GameplayInputReader>();return Display("Interact",EdrathDeviceUsage.IsGamepad,"E");}
        }
        public static string ControlsSummary
        {
            get
            {
                // Display-only cache. Binding/application and hot-plug events invalidate it;
                // scene readers and their action assets are checked independently of time.
                if(Application.isPlaying){if(summaryReader==null)summaryReader=UnityEngine.Object.FindAnyObjectByType<GameplayInputReader>();var actions=summaryReader?.RuntimeActions;if(summary!=null&&summaryActions==actions&&summaryLayout==EdrathDeviceUsage.Layout)return summary;summaryActions=actions;summaryLayout=EdrathDeviceUsage.Layout;}
                string Pair(string action)=>Display(action,false,action)+" / "+Display(action,true,action);
                var text="CONTROLES · Esc / Start: pausa\n"+Pair("Inventory")+": mochila · "+Pair("Atlas")+": mapa\n"+Pair("Interact")+": interactuar\n"+Pair("AttackBasic")+": básico · "+Pair("AttackStrong")+": fuerte\n"+Pair("Special")+": especial · "+Pair("UseItem")+": trampa\n"+Pair("Dodge")+": esquiva · "+Pair("Block")+": defensa";
                if(Application.isPlaying)summary=text;return text;
            }
        }
    }
}
