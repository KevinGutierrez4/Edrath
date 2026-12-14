using System.Collections;
using System.Linq;
using Edrath.Enemies;
using UnityEngine;

namespace Edrath.Veldrath
{
    // First-dungeon presentation only. No input, movement, puzzle or combat ownership.
    [DefaultExecutionOrder(350)]
    public sealed partial class FirstLamentFinish : MonoBehaviour
    {
        public const float TotemMarkHeight = 2.0f, TotemMarkSize = .05f;
        public const float NearbyLabelSize = .04f, ReturnLabelHeight = 2.0f;
        public GameObject DetailRoot;
        public AudioSource[] Ambience;
        public int AddedTriangles, FineBranches, Ferns, RubblePieces;
        public bool Ready { get; private set; }
        public float[] BaseVolumes;
        VeldrathWorldDirector world;
        Renderer muralLabel, returnLabel;
        bool muralWasEnabled, returnWasEnabled;
        float muralOriginalSize, returnOriginalSize;
        Vector3 returnOriginalPosition;
        IEnumerator Start()
        {
            while (world == null || !world.Ready || world.Canonical == null)
            { world = FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w => w.gameObject.scene == gameObject.scene); yield return null; }
            if (world.Canonical.LocalDungeonIndex != 0) { enabled = false; yield break; }
            // Keep the original interaction prompt and the safe-label component. Roman marks
            // reinforce the existing physical seals without printing a sentence over the actor.
            foreach (var label in FindObjectsByType<CanonicalWorldLabel>().Where(l => l.gameObject.scene == gameObject.scene && l.KeepInGameplayFrame))
            {
                var text = label.GetComponent<TextMesh>();
                if (text == null) continue;
                var parent = label.transform.parent;
                if (parent != null && parent.name.StartsWith("MuralTotem"))
                {
                    int index; if (int.TryParse(parent.name.Substring("MuralTotem".Length), out index))
                        text.text = index == 1 ? "I" : index == 2 ? "II" : "III";
                    text.characterSize = TotemMarkSize;
                    label.transform.localPosition = new Vector3(0, TotemMarkHeight, 0);
                }
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "FirstLamentMural") muralLabel = root.GetComponentInChildren<TextMesh>()?.GetComponent<Renderer>();
                if (root.name == "ReturnToVeldrath") returnLabel = root.GetComponentInChildren<TextMesh>()?.GetComponent<Renderer>();
            }
            muralWasEnabled = muralLabel != null && muralLabel.enabled;
            returnWasEnabled = returnLabel != null && returnLabel.enabled;
            if (muralLabel != null) { var text=muralLabel.GetComponent<TextMesh>(); muralOriginalSize=text.characterSize; text.characterSize=NearbyLabelSize; }
            if (returnLabel != null) { var text=returnLabel.GetComponent<TextMesh>(); returnOriginalSize=text.characterSize; text.characterSize=NearbyLabelSize; returnOriginalPosition=returnLabel.transform.localPosition; }
            foreach (var source in Ambience) if (source != null && source.clip != null)
            { source.clip.LoadAudioData(); source.volume = 0; Edrath.UI.EdrathAudioChannel.Register(source); source.Play(); }
            Ready = true;
            InitializePolish();
        }
        void LateUpdate()
        {
            if (!Ready || world == null || world.Host == null) return;
            var actor = world.Host.Arena.Player;
            var camera=world.Host.Arena.Binding.CameraRig.Output;
            // Older room-art diagnostics can reapply their label style. The final scene-specific
            // presentation owns this compact style after those updates, without moving the portal.
            if(muralLabel!=null)muralLabel.GetComponent<TextMesh>().characterSize=NearbyLabelSize;
            if(returnLabel!=null)
            {
                returnLabel.GetComponent<TextMesh>().characterSize=NearbyLabelSize;
                returnLabel.transform.localPosition=new Vector3(returnOriginalPosition.x,ReturnLabelHeight,returnOriginalPosition.z);
            }
            if (muralLabel != null) muralLabel.enabled = muralWasEnabled && NearbyLabelFits(camera,muralLabel.bounds,actor.transform.position,5);
            if (returnLabel != null) returnLabel.enabled = returnWasEnabled && NearbyLabelFits(camera,returnLabel.bounds,actor.transform.position,7);
            float factor = world.Host.Arena.State == ArenaState.Fighting ? .45f : world.Host.Panel.IsOpen ? .55f : 1;
            if(PolishRevision>0)factor=PolishAmbienceFactor(world.Host.Arena.State==ArenaState.Fighting,world.Host.Panel.IsOpen,world.Host.Arena.PlayerVitals.Alive);
            for (int i = 0; i < Ambience.Length; i++) if (Ambience[i] != null)
                Edrath.UI.EdrathAudioChannel.SetBaseVolume(Ambience[i],Mathf.MoveTowards(Edrath.UI.EdrathAudioChannel.BaseVolume(Ambience[i]), BaseVolumes[i] * factor, Time.unscaledDeltaTime * .12f));
            TickPolish();
        }
        public static bool NearbyLabelFits(Camera camera,Bounds bounds,Vector3 actorPosition,float range)
        { return Vector3.Distance(actorPosition,bounds.center)<range && CanonicalWorldLabel.FitsGameplayFrame(camera,bounds,18); }
        void OnDisable()
        {
            StopPolish();
            if (Ambience != null) foreach (var source in Ambience) if (source != null) source.Stop();
            if (muralLabel != null) { muralLabel.enabled = muralWasEnabled; muralLabel.GetComponent<TextMesh>().characterSize=muralOriginalSize; }
            if (returnLabel != null) { returnLabel.enabled = returnWasEnabled; returnLabel.GetComponent<TextMesh>().characterSize=returnOriginalSize; returnLabel.transform.localPosition=returnOriginalPosition; }
        }
    }
}
