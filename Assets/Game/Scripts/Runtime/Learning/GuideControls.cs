using System.Collections.Generic;
using Edrath.InputSystem;
using Edrath.UI;
using UnityEngine.InputSystem;

namespace Edrath.Learning
{
    public static class GuideControls
    {
        public static readonly string[] Actions={"Move","CameraLookDelta","CameraLookStick","AimPointer","AimStick","Interact","AttackBasic","AttackStrong","Dodge","Block","Special","UseItem","Inventory","Atlas","QuestJournal","Pause"};
        public static string Label(string id)
        {
            switch(id){case "Move":return "Moverse";case "CameraLookDelta":case "CameraLookStick":return "Cámara libre";case "AimPointer":case "AimStick":return "Apuntar (seguimiento)";case "Interact":return "Interactuar";case "AttackBasic":return "Ataque básico";case "AttackStrong":return "Ataque fuerte / cargar y soltar";case "Dodge":return "Esquivar";case "Block":return "Defensa / parada";case "Special":return "Especial del arma";case "UseItem":return "Trampa (sólo arco)";case "Inventory":return "Inventario";case "Atlas":return "Mapa";case "QuestJournal":return "Diario de misiones";case "Pause":return "Pausa";default:return id;}
        }
        public static bool GamepadActive(GameplayInputReader reader)=>EdrathMenuInputHints.UsesGamepad;
        public static string Display(GameplayInputReader reader,string name,bool pad)
        {
            if(name=="CameraLookDelta"&&pad)name="CameraLookStick";
            var action=reader?.RuntimeActions?.FindActionMap(GameplayInputReader.MapName)?.FindAction(name);
            if(action==null)return name.StartsWith("CameraLook")?"Vista automática · Pausa → Cámara":name=="QuestJournal"&&pad?"Pausa → Guía → Misiones":"Disponible al entrar en la campaña";
            return Display(action,pad);
        }
        public static string Display(InputAction action,bool pad)
        {
            var parts=new List<string>();for(int i=0;i<action.bindings.Count;i++)if(EdrathControlPreferences.IsDevice(action.bindings[i],pad))
            {var value=pad?(EdrathDeviceUsage.PadButton(action.bindings[i].effectivePath)??Translate(action.GetBindingDisplayString(i))):Translate(action.GetBindingDisplayString(i));if(!string.IsNullOrWhiteSpace(value)&&!parts.Contains(value))parts.Add(value);}
            return parts.Count>0?string.Join(" / ",parts):action.name=="QuestJournal"&&pad?"Pausa → Guía → Misiones":"Sin asignar para este dispositivo";
        }
        static string Translate(string s)=>s.Replace("Up Arrow","↑").Replace("Down Arrow","↓").Replace("Left Arrow","←").Replace("Right Arrow","→").Replace("Left Shift","Mayús izq.").Replace("Space","Espacio").Replace("LMB","Clic izquierdo").Replace("RMB","Clic derecho").Replace("Position","Cursor del ratón").Replace("Delta","Movimiento del ratón").Replace("Left Stick","Stick izquierdo").Replace("Right Stick","Stick derecho");
    }
}
