using System;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using UnityEngine;
namespace Edrath.Inventory
{
    // UI commands have their own latch in the existing device reader. Combat keeps
    // its original ConsumePressed consumer; I must still close a blocked inventory.
    [DefaultExecutionOrder(60)] public sealed class InventoryInputBinding:MonoBehaviour
    {
        InventoryPanel panel;ProtagonistController player;GameplayInputReader reader;
        ConsumableBelt belt;
        void OnDestroy()=>belt?.Dispose();
        void LateUpdate()
        {
            if(panel==null||player==null)return;
            var binding=player.GetComponent<InventoryRuntimeBinding>();
            if(binding==null||binding.Use==null)return;
            belt??=new ConsumableBelt(transform,binding);
            belt.Tick(reader,!panel.IsOpen&&!player.InputSuspended&&Time.timeScale>0&&player.GetComponent<CharacterVitals>().Alive);
        }
        public Func<bool> Interact;
        public void Configure(InventoryPanel view,ProtagonistController actor){panel=view;player=actor;}
        void Update()
        {
            if(panel==null||player==null)return;
            reader=player.InputSource as GameplayInputReader;if(reader==null)return;
            // Initialize may replace the private action clone on the same component.
            reader.EnableInventoryControls();var command=reader.ConsumeInterfacePressed();
            if(panel.IsOpen&&reader.ConsumeCameraMenuPressed()){panel.Close();return;}
            if(Time.timeScale<=0||!player.GetComponent<CharacterVitals>().Alive)return;
            if((command&InputCommand.Inventory)!=0){if(panel.IsOpen)panel.Close();else panel.Open();return;}
            if(!panel.IsOpen&&!player.InputSuspended&&(command&InputCommand.Interact)!=0)Interact?.Invoke();
        }
    }
}
