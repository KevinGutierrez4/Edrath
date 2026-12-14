using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Edrath.InputSystem
{
    public sealed partial class GameplayInputReader
    {
        InputAction journalAction;bool journalPressed;
        // UI extension of the reader's private clone. Does not modify the shared input asset.
        public void EnableJournalControls()
        {
            if(map==null||journalAction!=null&&journalAction.actionMap==map)return;
            ReleaseJournalControls();bool active=map.enabled;if(active)map.Disable();
            journalAction=map.FindAction("QuestJournal")??map.AddAction("QuestJournal",InputActionType.Button,expectedControlLayout:"Button");
            if(journalAction.bindings.Count==0){journalAction.AddBinding("<Keyboard>/j",groups:"Keyboard&Mouse");journalAction.AddBinding("<Gamepad>/buttonWest",groups:"Gamepad");}
            EdrathControlPreferences.Apply(actions);
            journalAction.performed+=JournalPerformed;if(active)map.Enable();
        }
        void JournalPerformed(InputAction.CallbackContext context)
        {
            if(optionsInputBlocked)return;
            var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            if(selected!=null&&(selected.GetComponent<UnityEngine.UI.InputField>()!=null||selected.GetComponent<TMPro.TMP_InputField>()!=null))return;
            journalPressed=true;
        }
        public bool ConsumeJournalPressed(){bool result=journalPressed;journalPressed=false;return result;}
        void ReleaseJournalControls(){if(journalAction!=null)journalAction.performed-=JournalPerformed;journalAction=null;journalPressed=false;}
    }
}
