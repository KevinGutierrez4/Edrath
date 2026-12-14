using Edrath.ArtTests;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Character
{
    [DefaultExecutionOrder(350), DisallowMultipleComponent]
    public sealed class CharacterAppearance : MonoBehaviour
    {
        private readonly CompleteOutfitSpriteCache cache = new CompleteOutfitSpriteCache();
        private PixelMotionAvatar avatar;
        private readonly SpriteRenderer[] layers = new SpriteRenderer[11];
        public Sprite CompositeSprite { get; private set; }
        public SpriteRenderer LayerRenderer(AppearanceLayer layer) => layer == AppearanceLayer.Body ? avatar.Portrait : layers[(int)layer];
        public CharacterIdentity Identity { get; private set; } = new CharacterIdentity();
        private void Awake(){avatar=GetComponent<PixelMotionAvatar>();}
        private void Start() => Apply(Bootstrap.Instance != null ? Bootstrap.Instance.Character : AppearanceProfileStore.Load());
        private CharacterIdentity visibleIdentity;
        public CharacterIdentity VisibleIdentity=>visibleIdentity??Identity;
        public AppearanceResolution Compatibility=>AppearanceCompatibility.Resolve(Identity);
        private void RestoreSource(){if(avatar==null)avatar=GetComponent<PixelMotionAvatar>();if(avatar==null||avatar.Portrait==null||avatar.Portrait.sprite==null)return;var lib=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");if(lib!=null&&lib.TrySource(avatar.Portrait.sprite,out var row))avatar.Portrait.sprite=row.Sprite;}
        public void SetEquipmentArmor(string armor) { /* Legacy callers cannot override a cosmetic identity. */ }
        public void Apply(CharacterIdentity identity) { identity.Validate();look=-1;RestoreSource();Identity = identity.Copy();visibleIdentity=Identity.Copy();cache.SetIdentity(visibleIdentity); }
        int look;
        public void Dress(int style){
            if(look==style)return;
            look=style;RestoreSource();visibleIdentity=Identity.Copy();
            if(style>0){
                visibleIdentity.CompleteOutfit=new[]{"","forest-silver","ember-ash","iris-silver"}[style];
                visibleIdentity.FullLookVersion=1;
            }
            cache.SetIdentity(visibleIdentity);
        }
        private void LateUpdate() => Present();
        public void SetLayerVisible(AppearanceLayer layer, bool visible)
        {
            var draft=Identity.Copy(); if(visible)draft.HiddenParts&=~(1<<(int)layer);else draft.HiddenParts|=1<<(int)layer;Apply(draft);
        }
        public void Present()
        {
            if (avatar == null || avatar.Portrait == null || avatar.Portrait.sprite == null) return;
            foreach(var part in layers)if(part!=null)part.enabled=false;
            avatar.Portrait.sprite=cache.Resolve(avatar.Portrait.sprite,avatar.DirectionIndex);
            CompositeSprite=avatar.Portrait.sprite;
        }
        private void OnDestroy(){cache.Dispose();foreach(var part in layers)if(part!=null)Destroy(part.gameObject);}
    }
}
