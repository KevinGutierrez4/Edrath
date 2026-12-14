using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        public Vector3 SanctuaryMemoryPosition=>At(6,49);
        void InitializeSanctuaryMemory()
        {
            // The GDD revelation belongs to this place, independent of the optional explorer branch.
            var marker=new GameObject("SanctuaryMemoryPlaque");SceneManager.MoveGameObjectToScene(marker,gameObject.scene);
            marker.transform.position=SanctuaryMemoryPosition;
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);plate.name="MemoryStone";plate.transform.SetParent(marker.transform,false);
            plate.transform.localPosition=Vector3.up*.65f;plate.transform.localScale=new Vector3(.9f,1.3f,.25f);plate.GetComponent<Renderer>().sharedMaterial=content.Stone;
            var obstacle=marker.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=Vector3.up*.65f;obstacle.size=new Vector3(.9f,1.3f,.25f);obstacle.carving=true;
            LocalLabel(marker.transform,Vector3.up*1.65f,"Memoria de los sellos\nE · Examinar");
        }
        public bool ExamineSanctuaryMemory()
        {
            if(!InSanctuary||!Usable||Host.Arena.State==Edrath.Enemies.ArenaState.Fighting||Completed<2||Facts.totemMask!=7||!Near(SanctuaryMemoryPosition))return false;
            if(!Host.Panel.BeginContext("Memoria del Santuario"))return false;
            Facts.EnableRegionalCampaign();Facts.Regional.sanctuaryMemoryRevealed=true;
            dialogue.GetComponent<UnityEngine.UI.Image>().color=new Color32(15,24,26,255);
            dialogueText.text="MEMORIA DEL SANTUARIO\n\nLos antiguos sellos consumían recuerdos humanos.";
            for(int i=0;i<3;i++)choices[i].gameObject.SetActive(false);choices[3].gameObject.SetActive(true);dialogue.gameObject.SetActive(true);
            World.SetNotice("Revelación del Santuario registrada.");return true;
        }
    }
}
