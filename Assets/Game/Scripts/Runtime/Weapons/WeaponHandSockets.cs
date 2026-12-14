using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    // A frame-sprite character has projected hand sockets, not skeletal bones.
    // Runs after avatar and cosmetic presentation, never moves the actor or camera.
    [DefaultExecutionOrder(375), DisallowMultipleComponent]
    public sealed class WeaponHandSockets : MonoBehaviour
    {
        [SerializeField] private WeaponGripLibrary grips;
        private PixelMotionAvatar avatar; private WeaponCombat combat; private CharacterActions actions; private WeaponVisualSet visuals;
        private Transform sockets; private SpriteRenderer weapon, fist;
        private Material heldMaterial;
        private float carryTilt;
        public float CarryTilt => carryTilt;
        private float motionTilt;
        public float MotionTilt => motionTilt;
        private readonly Dictionary<Sprite, Sprite[]> patches = new Dictionary<Sprite, Sprite[]>();
        // Cosmetic frames have a shorter lifetime than the actor. Keep ownership bounded and
        // release patches as soon as their source/texture is retired by the appearance cache.
        public const int MaximumCachedHandSources = 64;
        private readonly LinkedList<Sprite> patchOrder = new LinkedList<Sprite>();
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public SpriteRenderer WeaponRenderer => weapon;
        public SpriteRenderer HandOccluder => fist;
        public WeaponHandBinding CurrentBinding { get; private set; }
        public HandSpriteFrame CurrentFrame { get; private set; }
        public bool Embedded { get; private set; }
        public WeaponGripLibrary Library => grips;
        private void Awake()
        {
            avatar = GetComponent<PixelMotionAvatar>(); combat = GetComponent<WeaponCombat>(); actions = GetComponent<CharacterActions>();
            var bridge = GetComponent<WeaponAnimationBridge>(); visuals = bridge != null ? bridge.Visuals : null;
            if (avatar == null || combat == null || visuals == null) { enabled = false; return; }
            if (grips == null) grips = Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");
            if (grips == null) { Debug.LogError("Weapon grip library missing."); enabled = false; return; }
            sockets = Child(avatar.Portrait.transform, "HandSockets_Runtime"); LeftHand = Child(sockets, "Hand_L"); RightHand = Child(sockets, "Hand_R");
            weapon = Renderer(Child(RightHand, "HeldWeapon"), 12); fist = Renderer(Child(sockets, "GripOcclusion"), 13);
            // FlipX reverses winding with URP Lit: only the held prop is two-sided.
            heldMaterial = new Material(avatar.Portrait.sharedMaterial) { name = "HeldWeapon_LitTwoSided_Runtime" }; heldMaterial.SetFloat("_Cull", 0); weapon.sharedMaterial = heldMaterial;
        }
        private static Transform Child(Transform parent, string name)
        { var child = parent.Find(name); if (child == null) { child = new GameObject(name).transform; child.SetParent(parent, false); } return child; }
        private SpriteRenderer Renderer(Transform child, int order)
        {
            var renderer = child.GetComponent<SpriteRenderer>(); if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            child.gameObject.layer = 0; renderer.sharedMaterial = avatar.Portrait.sharedMaterial; renderer.sortingLayerID = avatar.Portrait.sortingLayerID;
            renderer.sortingOrder = avatar.Portrait.sortingOrder + order; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = true; return renderer;
        }
        // Match the carried silhouette to the painted poses at the same pixels per unit.
        public static float CarrySize(WeaponKind kind) => kind switch
        {
            WeaponKind.Axe => .77f,
            WeaponKind.Bow => .68f,
            WeaponKind.Staff => .90f,
            WeaponKind.Rapier => .63f,
            _ => 1f
        };
        private void LateUpdate() => Present();
        public void Present()
        {
            if (weapon == null || !grips.TryFrame(avatar.Portrait.sprite, out var frame)) { Hide(); return; }
            CurrentFrame = frame; var sprite = avatar.Portrait.sprite;
            LeftHand.localPosition = (Vector3)((frame.Left - sprite.pivot) / sprite.pixelsPerUnit);
            RightHand.localPosition = (Vector3)((frame.Right - sprite.pivot) / sprite.pixelsPerUnit);
            CurrentBinding = grips.Binding(combat.Equipped, avatar.DirectionIndex); Embedded = frame.Embedded;
            if (!combat.isActiveAndEnabled || !avatar.Portrait.enabled || actions.Action == CharacterAction.Death || Embedded) { Hide(); return; }
            var binding = CurrentBinding; var hand = binding.LeftHand ? LeftHand : RightHand;
            if (weapon.transform.parent != hand) weapon.transform.SetParent(hand, false);
            weapon.sprite = visuals.Equipment[(int)combat.Equipped * 8 + avatar.DirectionIndex];
            weapon.flipX = CarryMirrorForHand(grips,avatar.Motion,binding,avatar.DirectionIndex,binding.LeftHand);
            float targetTilt=0;
            if(combat.Equipped==WeaponKind.Bow){
                var gait=frame.Sprite.name.StartsWith("Run_")?PixelGait.Run:frame.Sprite.name.StartsWith("Walk_")?PixelGait.Walk:PixelGait.Idle;
                targetTilt=BowCarryTarget(grips,avatar.Motion,binding,avatar.DirectionIndex,gait);
            }
            carryTilt=combat.Equipped==WeaponKind.Bow?Mathf.MoveTowardsAngle(carryTilt,targetTilt,360*Time.deltaTime):0;
            var gaitNow=frame.Sprite.name.StartsWith("Run_")?PixelGait.Run:frame.Sprite.name.StartsWith("Walk_")?PixelGait.Walk:PixelGait.Idle;
            float desiredMotion=LocomotionTilt(combat.Equipped,gaitNow,avatar.Phase,avatar.DirectionIndex);
            motionTilt=Mathf.MoveTowardsAngle(motionTilt,desiredMotion,60*Time.deltaTime);
            var rotation = Quaternion.Euler(0, 0, binding.Angle+carryTilt+motionTilt); var grip = (Vector3)((binding.Grip - weapon.sprite.pivot) / weapon.sprite.pixelsPerUnit);
            if (weapon.flipX) grip.x = -grip.x;
            float carryScale=binding.Scale*CarrySize(combat.Equipped);
            weapon.transform.localRotation = rotation; weapon.transform.localScale = Vector3.one * carryScale;
            weapon.transform.localPosition = -(rotation * grip * carryScale) + Vector3.back * .0001f; weapon.enabled = true;
            bool left = binding.LeftHand; var point = left ? frame.Left : frame.Right; var rect = PatchRect(sprite, point);
            var appearance=GetComponent<CharacterAppearance>();var patchSource=appearance!=null&&appearance.CompositeSprite!=null&&appearance.CompositeSprite.name==sprite.name?appearance.CompositeSprite:sprite;
            fist.sprite = Patch(patchSource, left, rect); fist.transform.localPosition = (Vector3)((rect.center - sprite.pivot) / sprite.pixelsPerUnit) + Vector3.back * .0002f;
            fist.enabled = true;
        }
        public Vector3 GripWorldPosition()
        {
            var sprite = weapon.sprite; var p = (Vector3)((CurrentBinding.Grip - sprite.pivot) / sprite.pixelsPerUnit); if (weapon.flipX) p.x = -p.x;
            return weapon.transform.TransformPoint(p);
        }
        public static float LocomotionTilt(WeaponKind kind,PixelGait gait,float phase,int direction)
        {
            float amplitude;
            if(gait==PixelGait.Idle)amplitude=kind==WeaponKind.Staff?.6f:kind==WeaponKind.Axe?.35f:kind==WeaponKind.Rapier?1.1f:.45f;
            else if(kind==WeaponKind.Bow)amplitude=0; // Existing bow stance is already direction-calibrated.
            else amplitude=(kind==WeaponKind.Staff?2:kind==WeaponKind.Axe?1.5f:1)*(gait==PixelGait.Run?2:1);
            float side=direction>=3&&direction<=5?-1:1;
            return Mathf.Sin(phase*Mathf.PI*2)*amplitude*side;
        }
        public static float BowCarryTarget(WeaponGripLibrary library,PixelMotionSet motion,WeaponHandBinding binding,int direction,PixelGait gait)
        {
            // Stable direction reference: a swinging hand can cross the pivot during a stride.
            // Using its instantaneous X would reverse the tilt on successive animation frames.
            var neutral=motion.Frame(PixelGait.Idle,direction,0);float side=1;
            if(library.TryFrame(neutral,out var registration))side=(binding.LeftHand?registration.Left.x:registration.Right.x)-neutral.pivot.x;
            return(side>=0?-1:1)*(gait==PixelGait.Run?35:gait==PixelGait.Walk?22:0);
        }
        public static bool CarryMirrorForHand(WeaponGripLibrary library,PixelMotionSet motion,WeaponHandBinding binding,int direction,bool leftHand)
        {
            // The two frontal bow drawings put their string left of the grip. Open
            // the bow away from the torso, around the unchanged grip. Use the neutral
            // hand so a crossing arm in a stride never flips the prop between frames.
            // The string faces the torso in both the creator and gameplay.
            if(binding.Kind==WeaponKind.Bow&&(direction==0||direction==1)){
                var neutral=motion.Frame(PixelGait.Idle,direction,0);
                if(library.TryFrame(neutral,out var frame))return (leftHand?frame.Left.x:frame.Right.x)<neutral.pivot.x;
            }
            return binding.Mirror;
        }
        public static Rect PatchRect(Sprite sprite, Vector2 point)
        {
            // Only the fingers cross the handle. The former 9x8 body rectangle
            // covered the entire palm/cuff and made long shafts disappear into it.
            int width = Mathf.Min(5, (int)sprite.rect.width), height = Mathf.Min(4, (int)sprite.rect.height);
            int x = Mathf.Clamp(Mathf.FloorToInt(point.x) - 2, 0, (int)sprite.rect.width - width);
            int y = Mathf.Clamp(Mathf.FloorToInt(point.y) - 1, 0, (int)sprite.rect.height - height);
            return new Rect(x, y, width, height);
        }
        private Sprite Patch(Sprite source, bool left, Rect rect)
        {
            for (var node = patchOrder.First; node != null;)
            {
                var next = node.Next;
                if (node.Value == null || node.Value.texture == null) ReleasePatch(node);
                node = next;
            }
            if (!patches.TryGetValue(source, out var pair))
            {
                while (patches.Count >= MaximumCachedHandSources) ReleasePatch(patchOrder.First);
                pair = new Sprite[2]; patches.Add(source, pair); patchOrder.AddLast(source);
            }
            else
            {
                var node = patchOrder.Find(source); patchOrder.Remove(node); patchOrder.AddLast(node);
            }
            int index = left ? 0 : 1; if (pair[index] != null) return pair[index];
            rect.position += source.rect.position;
            var patch = Sprite.Create(source.texture, rect, Vector2.one * .5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect); patch.name = source.name + (left ? "_Hand_L" : "_Hand_R");
            pair[index] = patch; return patch;
        }
        private void ReleasePatch(LinkedListNode<Sprite> node)
        {
            // Dictionary removal uses the retained object's identity even after Unity destroys it.
            if (patches.TryGetValue(node.Value, out var pair))
                foreach (var sprite in pair) if (sprite != null) Destroy(sprite);
            patches.Remove(node.Value); patchOrder.Remove(node);
        }
        private void Hide() { if (weapon != null) weapon.enabled = false; if (fist != null) fist.enabled = false; }
        private void OnDisable() => Hide();
        private void OnDestroy() { foreach (var pair in patches.Values) foreach (var sprite in pair) if (sprite != null) Destroy(sprite); patches.Clear(); patchOrder.Clear(); if (sockets != null) Destroy(sockets.gameObject); if (heldMaterial != null) Destroy(heldMaterial); }
    }
}
