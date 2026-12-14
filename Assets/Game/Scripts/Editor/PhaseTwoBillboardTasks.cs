using System;
using System.IO;
using Edrath.ArtTests;
using Edrath.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.Editor
{
    public static class PhaseTwoBillboardTasks
    {
        private const string PrefabPath = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
        private const string MotionPath = "Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset";
        private const string MaterialPath = "Assets/Game/Art/Phase2PixelMotion/PixelBillboardLit.mat";

        [MenuItem("Tools/El Ultimo Mandato/Pixel Art/Instalar billboard 2.5D en PrototypeRoom")]
        public static void InstallPrototypeBillboard()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before installing the billboard presentation.");
            var motion = AssetDatabase.LoadAssetAtPath<PixelMotionSet>(MotionPath);
            if (motion == null || motion.Frames == null || motion.Frames.Length != 192 || motion.Controller == null)
                throw new InvalidOperationException("Pixel Art v002 is incomplete; no prefab changes were made.");
            var material = CreateOrLoadLitMaterial();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var actor = root.GetComponent<ProtagonistController>();
                var presentation = root.GetComponent<ProtagonistPresentation>();
                if (actor == null || presentation == null || presentation.ModelRoot == null)
                    throw new InvalidOperationException("Protagonist prefab does not match the expected Phase 2 composition.");
                if (root.GetComponent<PixelMotionAvatar>() != null || root.transform.Find("Model_ReplaceWithApprovedArt/PixelSprite_v002") != null)
                    throw new InvalidOperationException("A billboard presentation is already installed; refusing to duplicate it.");

                foreach (var oldRenderer in presentation.ModelRoot.GetComponentsInChildren<Renderer>(true))
                {
                    oldRenderer.enabled = false;
                    EditorUtility.SetDirty(oldRenderer);
                }

                var spriteObject = new GameObject("PixelSprite_v002");
                spriteObject.layer = root.layer;
                spriteObject.transform.SetParent(presentation.ModelRoot, false);
                var sprite = spriteObject.AddComponent<SpriteRenderer>();
                sprite.sprite = motion.Frame(PixelGait.Idle, 4, 0);
                sprite.sharedMaterial = material;
                sprite.receiveShadows = true;
                sprite.shadowCastingMode = ShadowCastingMode.Off;
                sprite.allowOcclusionWhenDynamic = true;
                spriteObject.AddComponent<SpriteYBillboard>();
                var animator = spriteObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = motion.Controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.speed = 0;

                var avatar = root.AddComponent<PixelMotionAvatar>();
                avatar.Configure(actor, null, sprite, animator, motion);

                var shadowObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
                shadowObject.name = "PixelContactShadow_PresentationOnly";
                shadowObject.layer = root.layer;
                shadowObject.transform.SetParent(root.transform, false);
                UnityEngine.Object.DestroyImmediate(shadowObject.GetComponent<Collider>());
                var shadowRenderer = shadowObject.GetComponent<MeshRenderer>();
                shadowRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Game/Art/Phase2PixelMotion/PixelContactShadow.mat");
                shadowRenderer.shadowCastingMode = ShadowCastingMode.Off;
                shadowRenderer.receiveShadows = false;
                var shadow = shadowObject.AddComponent<PixelContactShadow>();
                shadow.Configure(actor, shadowRenderer);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Installed the v002 Y-axis billboard and contact shadow on the Phase 2 protagonist prefab. Cinemachine settings were not changed.");
        }

        private static Material CreateOrLoadLitMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing != null) return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit is unavailable; no prefab changes were made.");
            var material = new Material(shader) { name = "PixelBillboardLit" };
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_Cull", 2f);
            material.SetColor("_BaseColor", Color.white);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            AssetDatabase.CreateAsset(material, MaterialPath);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
