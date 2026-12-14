using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueHomeFinish
    {
        public static void ApplyOakAndVerifyImportedAnimation()
        {
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            try
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prologue_OriginVillage.unity");
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Prologue/Environment/Textures/OriginOak_v001.png");
                if(texture==null)throw new InvalidOperationException("Authored oak albedo missing");
                foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Game/Prologue/Models/HeroHome/Materials"}))
                {
                    var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if(!material.name.Contains("OldOak"))continue;
                    material.SetTexture("_BaseMap",texture);material.SetColor("_BaseColor",new Color(.76f,.69f,.6f));EditorUtility.SetDirty(material);
                }
                var controller=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Game/Prologue/Art/Candidates/PrologueExpressions_v001.controller");
                if(controller==null)throw new InvalidOperationException("Imported candidate Animator missing");
                var go=new GameObject("Sprite animation inspection · Editor only");var sprite=go.AddComponent<SpriteRenderer>();var animator=go.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();animator.Update(0);
                int changes=0;Sprite prior=null;
                for(int i=0;i<17;i++){animator.Update(.1f);if(sprite.sprite!=null&&sprite.sprite!=prior){changes++;prior=sprite.sprite;}}
                UnityEngine.Object.DestroyImmediate(go);
                if(changes<12)throw new InvalidOperationException("Candidate Animator did not advance enough distinct sprites: "+changes);
                AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
                File.WriteAllText(evidence+"/HomeFinish.json","{\"oakAssigned\":true,\"spriteChangesObserved\":"+changes+",\"candidateAnimationApproved\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/HomeFinishFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
