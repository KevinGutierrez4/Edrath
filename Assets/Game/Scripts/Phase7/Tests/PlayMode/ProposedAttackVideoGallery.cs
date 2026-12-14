#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
using Process=System.Diagnostics.Process;
using ProcessStartInfo=System.Diagnostics.ProcessStartInfo;

namespace Edrath.Veldrath.Tests
{
    // Explicit test-only design studies. No EnemyAttackController, damage, saved profile or scene edits.
    public sealed partial class ProposedAttackVideoGallery
    {
        [Serializable]public sealed class Move{public string name,pattern,response,rule,trigger,debuff;public int phase;public bool autonomous;public float windup,execution,recovery;}
        [Serializable]public sealed class Subject{public string id,name;public bool boss;public Move[] actions;}
        [Serializable]public sealed class Board{public string scope;public Subject[] items;}
        [Serializable]public sealed class Chapter{public string name,pattern,response,rule,trigger,debuff;public int phase,firstFrame,lastFrame,visualContactFrames;public bool autonomous,stationaryTarget,preparation,execution,recovery;public List<string> features=new List<string>();}
        [Serializable]public sealed class Clip{public string enemy,name,scope="Unity-rendered visual mockup. No damage/collision/AI certification; silent, fixed-step offline review.";public int frames,fps=24,width=960,height=540;public List<Chapter> chapters=new List<Chapter>();}
        sealed class Piece{public Transform transform;public Renderer renderer;}
        readonly List<Piece> pieces=new List<Piece>();readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        GameObject root;Camera camera;Material solid,spriteMaterial;SpriteRenderer body;TextMesh title,subtitle,hint;
        RenderTexture target;Texture2D frame;int used;Color element;
        readonly Vector3 start=new Vector3(-3,0,0);Vector3 aim=new Vector3(2,0,0);
        float oldScale,oldDelta;string oldSave,oldAppearance,folder;
        IEnumerator Wait(Func<bool> ready){float until=Time.realtimeSinceStartup+100;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until);yield return null;}}

        [UnityTest,Timeout(1200000)]public IEnumerator RenderAllProposedRepertoiresAsDesignStudies()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_PROPOSED_VIDEO_OUTPUT");
            string encoder=Environment.GetEnvironmentVariable("EDRATH_VIDEO_FFMPEG");
            Assert.True(!string.IsNullOrEmpty(folder)&&!Directory.Exists(folder),"Fresh video collection required");
            Assert.True(File.Exists(encoder),"Installed encoder required");Directory.CreateDirectory(folder);
            oldScale=Time.timeScale;oldDelta=Time.captureDeltaTime;oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu);
            Time.timeScale=1;Time.captureDeltaTime=1f/24;BuildStage();
            var board=JsonUtility.FromJson<Board>(File.ReadAllText("Docs/CombatAttackVideoGallery_20261206/Storyboard.json"));Assert.AreEqual(20,board.items.Length);
            foreach(var subject in board.items)
            {
                var profile=Profile(subject.id);int family=Family(subject.id);element=subject.id.StartsWith("nivoria:")?new Color(.25f,.72f,1):new Color(.46f,.8f,.28f);
                var clip=new Clip{enemy=subject.id,name=subject.name};string file=Path.Combine(folder,subject.id.Replace(':','-')+".mp4");
                var info=new ProcessStartInfo(encoder,"-hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size 960x540 -framerate 24 -i pipe:0 -vf vflip -an -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p -movflags +faststart -n \""+Path.GetFullPath(file)+"\"")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
                using(var process=Process.Start(info))
                {
                    var errors=process.StandardError.ReadToEndAsync();
                    try
                    {
                        foreach(var move in subject.actions)
                        {
                            var chapter=new Chapter{name=move.name,pattern=move.pattern,response=move.response,rule=move.rule,trigger=move.trigger,debuff=move.debuff,phase=move.phase,firstFrame=clip.frames,autonomous=move.autonomous,stationaryTarget=move.autonomous};
                            if(move.pattern.StartsWith("new_auto_"))Assert.True(move.autonomous);
                            // Each study has a full visible preparation, release and recovery.
                            float windup=move.windup>0?move.windup:1.15f,execution=move.execution>0?move.execution:1.6f,recovery=move.recovery>0?move.recovery:1;
                            int count=Mathf.CeilToInt((windup+execution+recovery)*24);
                            for(int i=0;i<count;i++)
                            {
                                float t=i/24f;int stage=t<windup?0:t<windup+execution?1:2;float progress=stage==0?t/windup:stage==1?(t-windup)/execution:(t-windup-execution)/recovery;
                                chapter.preparation|=stage==0;chapter.execution|=stage==1;chapter.recovery|=stage==2;
                                Draw(subject,profile,family,move,stage,Mathf.Clamp01(progress));
                                PresentStatusVolume(subject,move,stage,Mathf.Clamp01(progress));
                                if(move.autonomous){Assert.NotNull(pawn);var delta=pawn.transform.position-aim;Assert.Less(Mathf.Abs(delta.x)+Mathf.Abs(delta.z),.001f,"Autonomous preview must keep its target still");if(stage==1&&previewContact)chapter.visualContactFrames++;}
                                yield return null;
                                foreach(var feature in identityFeatures)if(!chapter.features.Contains(feature))chapter.features.Add(feature);
                                var previous=RenderTexture.active;camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                                frame.ReadPixels(new Rect(0,0,960,540),0,0);frame.Apply();RenderTexture.active=previous;
                                var bytes=frame.GetRawTextureData<byte>();process.StandardInput.BaseStream.Write(bytes.ToArray(),0,bytes.Length);clip.frames++;
                            }
                            chapter.lastFrame=clip.frames-1;clip.chapters.Add(chapter);Assert.True(chapter.preparation&&chapter.execution&&chapter.recovery);Assert.IsNotEmpty(chapter.features,"Every move must use an authored identity, not the old fallback");Assert.AreEqual(2,root.GetComponentsInChildren<SpriteRenderer>(true).Length,"Only enemy and target may use sprites; effects must be 3D");
                        }
                        process.StandardInput.Close();Assert.True(process.WaitForExit(15000),"Encoder timeout");Assert.AreEqual(0,process.ExitCode,errors.Result);
                    }
                    finally{if(!process.HasExited){try{process.StandardInput.Close();process.Kill();}catch{}}}
                }
                File.WriteAllText(file+".json",JsonUtility.ToJson(clip,true));Assert.Greater(new FileInfo(file).Length,1000);
                if(subject.id.StartsWith("nivoria:")){Object.Destroy(profile.DirectionalArt);Object.Destroy(profile.Vitals);Object.Destroy(profile);}
            }
            int studies=0;foreach(var item in board.items)studies+=item.actions.Length;File.WriteAllText(folder+"/Completed.json","{\"complete\":true,\"enemies\":20,\"designStudies\":"+studies+",\"productionIntegration\":false}");
        }

        void BuildStage()
        {
            root=new GameObject("ProposedAttackVideo_TEST_ONLY");root.layer=31;
            camera=new GameObject("ReviewCamera").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);camera.enabled=false;camera.orthographic=true;camera.orthographicSize=5.6f;camera.aspect=960f/540;
            camera.transform.position=new Vector3(0,10,-12);camera.transform.LookAt(Vector3.zero);camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.1f);
            solid=new Material(Shader.Find("Universal Render Pipeline/Unlit"));spriteMaterial=new Material(Resources.Load<Shader>("Nivoria/RegionalSprite"));
            target=new RenderTexture(960,540,24);frame=new Texture2D(960,540,TextureFormat.RGB24,false);
            var plane=GameObject.CreatePrimitive(PrimitiveType.Cube);plane.name="Design review floor";plane.layer=31;plane.transform.SetParent(root.transform,false);plane.transform.position=Vector3.down*.15f;plane.transform.localScale=new Vector3(22,.2f,16);plane.GetComponent<Renderer>().sharedMaterial=solid;SetColor(plane.GetComponent<Renderer>(),new Color(.12f,.16f,.19f));Object.Destroy(plane.GetComponent<Collider>());
            body=new GameObject("ExistingEnemyArt").AddComponent<SpriteRenderer>();body.gameObject.layer=31;body.transform.SetParent(root.transform,false);body.transform.rotation=Quaternion.Euler(0,camera.transform.eulerAngles.y,0);
            title=Text(4.95f,.13f);subtitle=Text(4.4f,.115f);hint=Text(-4.7f,.1f);
        }
        TextMesh Text(float y,float size){var go=new GameObject("Caption");go.layer=31;go.transform.SetParent(camera.transform,false);go.transform.localPosition=new Vector3(-9.2f,y,2);var text=go.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=40;text.characterSize=size;text.anchor=TextAnchor.MiddleLeft;text.color=new Color(.9f,.95f,1);text.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;return text;}
        void SetColor(Renderer renderer,Color color){properties.Clear();properties.SetColor("_BaseColor",color);properties.SetColor("_Color",color);renderer.SetPropertyBlock(properties);}
        Piece Put(PrimitiveType kind,Vector3 position,Vector3 scale,Color color,string category=null)
        {
            // Pools are separate by primitive type; all objects belong only to this temporary review.
            string name=category??kind.ToString();Piece piece=null;
            for(int i=used;i<pieces.Count;i++)if(pieces[i].transform.name==name){piece=pieces[i];pieces[i]=pieces[used];pieces[used]=piece;break;}
            if(piece==null){var go=GameObject.CreatePrimitive(kind);go.name=name;go.layer=31;go.transform.SetParent(root.transform,false);Object.Destroy(go.GetComponent<Collider>());piece=new Piece{transform=go.transform,renderer=go.GetComponent<Renderer>()};piece.renderer.sharedMaterial=solid;pieces.Add(piece);int last=pieces.Count-1;pieces[last]=pieces[used];pieces[used]=piece;}
            used++;piece.transform.gameObject.SetActive(true);piece.transform.SetPositionAndRotation(position,Quaternion.identity);piece.transform.localScale=scale;SetColor(piece.renderer,color);return piece;
        }
        void Segment(Vector3 a,Vector3 b,float radius,Color color){var delta=b-a;if(delta.sqrMagnitude<.00001f)return;var p=Put(PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius*2,delta.magnitude*.5f,radius*2),color);p.transform.rotation=Quaternion.FromToRotation(Vector3.up,delta);}
        void Ring(Vector3 at,float radius,float progress,Color color,float gap=60){int n=24;for(int i=0;i<n;i++){float angle=gap*.5f+(360-gap)*i/n,next=gap*.5f+(360-gap)*(i+1)/n;var a=at+Quaternion.Euler(0,angle,0)*Vector3.forward*radius;var b=at+Quaternion.Euler(0,next,0)*Vector3.forward*radius;Segment(a,b,.025f+.02f*progress,color);}}
        void Pillar(Vector3 at,float height,Color color){Put(PrimitiveType.Cylinder,at+Vector3.up*height*.5f,new Vector3(.3f,height*.5f,.3f),color);Put(PrimitiveType.Sphere,at+Vector3.up*height,new Vector3(.4f,.4f,.4f),Color.Lerp(color,Color.white,.4f));}
        void Draw(Subject subject,EnemyDefinition profile,int family,Move move,int stage,float p)
        {
            bool close=(move.pattern=="thrust"||move.pattern=="cleave"||move.pattern=="slam"||move.pattern=="double")&&!subject.id.Contains("capitan");
            aim=new Vector3(close?-.9f:2,0,0);
            used=0;var danger=stage==0?Color.Lerp(new Color(.32f,.4f,.45f),element,p):stage==1?element:new Color(.2f,.25f,.28f);
            identityFeatures.Clear();ghostUsed=0;
            title.text=subject.name+(subject.boss?"  |  FASE "+move.phase:"");subtitle.text=move.name+"  /  "+new[]{"PREPARACION","EJECUCION","RECUPERACION"}[stage];
            hint.text="MAQUETA VISUAL - SIN DANO REAL  |  "+move.response;
            body.sharedMaterial=subject.id.StartsWith("nivoria:")?spriteMaterial:Resources.Load<Material>("EnemyAbilities/SpellAtlas");
            // Existing Veldrath art uses the campaign's sprite shader, not a spell texture material.
            if(!subject.id.StartsWith("nivoria:"))body.sharedMaterial=spriteMaterial;
            int pose=move.pattern=="new_auto_wolf_roar"?6:stage==0?4:stage==1?5:0;body.sprite=family>=0?NivoriaFamilies.AttackFrame(family,2,stage==1):profile.DirectionalArt!=null?profile.DirectionalArt.Frame(pose,2):profile.Views[2];
            NivoriaSilhouetteMask.Bind(body,new MaterialPropertyBlock());body.color=Color.white;body.transform.SetPositionAndRotation(start,Quaternion.Euler(0,camera.transform.eulerAngles.y,0));
            if(!move.pattern.StartsWith("new_")){Put(PrimitiveType.Capsule,aim+Vector3.up*.65f,new Vector3(.5f,.65f,.5f),new Color(.78f,.83f,.85f));Ring(aim+Vector3.up*.02f,.55f,0,new Color(.3f,.9f,.8f),0);}
            float fire=stage==0?0:stage==1?p:1;bool active=stage==1;
            if(!DrawNewAttack(subject,move,stage,p,danger)&&!DrawIdentity(subject,move,stage,p,danger))switch(move.pattern)
            {
                case "thrust":
                    Segment(start+Vector3.up*.07f,aim+Vector3.up*.07f,.025f,danger);
                    if(active){float reach=Mathf.Sin(p*Mathf.PI);body.transform.position+=Vector3.right*.35f*reach;Segment(start+Vector3.right*.45f+Vector3.up*.85f,start+Vector3.right*(.6f+1.6f*reach)+Vector3.up*.85f,.12f,element);}
                    break;
                case "bolt":case "sidestep":
                    if(move.pattern=="sidestep")body.transform.position+=Vector3.forward*(stage==0?p:1)*1.4f;
                    Segment(body.transform.position+Vector3.up*.7f,aim+Vector3.up*.7f,.025f,danger);
                    if(active){var at=Vector3.Lerp(body.transform.position,aim,fire)+Vector3.up*.7f;Put(PrimitiveType.Sphere,at,new Vector3(.32f,.25f,.25f),element);}
                    break;
                case "cleave":case "double":
                    Ring(start+Vector3.up*.25f,2.7f,p,danger,210);
                    if(active){float angle=Mathf.Lerp(-65,65,move.pattern=="double"?Mathf.Repeat(p*2,1):p);Segment(start+Vector3.up, start+Vector3.up+Quaternion.Euler(0,angle,0)*Vector3.right*2.7f,.13f,element);}
                    break;
                case "charge":case "doublecharge":case "jump":
                    Segment(start+Vector3.up*.04f,aim+Vector3.up*.04f,.05f,danger);Ring(aim+Vector3.up*.03f,1.2f,p,danger);
                    if(active){float t=move.pattern=="doublecharge"?Mathf.PingPong(p*2,1):p;body.transform.position=Vector3.Lerp(start,aim,t)+Vector3.up*(move.pattern=="jump"?Mathf.Sin(t*Mathf.PI)*1.5f:0);}
                    break;
                case "fan":case "radial":case "cone":
                    int count=move.pattern=="radial"?9:5;for(int i=0;i<count;i++){float angle=move.pattern=="radial"?i*40:(i-2)*18;var dir=Quaternion.Euler(0,angle,0)*Vector3.right;Segment(start+Vector3.up*.04f,start+dir*7+Vector3.up*.04f,.025f,danger);if(active)Put(PrimitiveType.Sphere,start+dir*p*7+Vector3.up*.7f,new Vector3(.25f,.4f,.25f),element);}
                    break;
                case "heal":case "armor":
                    Ring(start+Vector3.up*.05f,1.1f,p,move.pattern=="heal"?new Color(.25f,1,.55f):danger,0);
                    if(active)for(int i=0;i<6;i++){float angle=i*60+p*180;var at=start+Quaternion.Euler(0,angle,0)*Vector3.right*.8f+Vector3.up*(.3f+p*2);Put(PrimitiveType.Sphere,at,Vector3.one*.23f,danger);}
                    break;
                case "wall":case "walls":
                    for(int row=0;row<(move.pattern=="walls"?2:1);row++)for(int z=-3;z<=3;z++)if(z!=0&&z!=1){var at=new Vector3(row*2,0,z*1.2f);Put(PrimitiveType.Cube,at+Vector3.up*(active?.8f:.03f),new Vector3(.4f,active?1.6f:.06f,1),danger);}
                    break;
                case "clone":case "clones":
                    for(int i=0;i<(move.pattern=="clones"?2:1);i++){var at=start+Vector3.forward*(i==0?2:-2);Put(PrimitiveType.Capsule,at+Vector3.up,new Vector3(.6f,1,.6f),new Color(.3f,.35f,.45f));Ring(at+Vector3.up*.03f,.7f,p,danger);}
                    Ring(start+Vector3.up*.03f,.85f,p,element);if(active)Segment(start+Vector3.up,aim+Vector3.up,.1f,element);
                    break;
                case "beam":case "reflect":case "beamgrid":
                    var mirror=new Vector3(-1,0,2.5f);Put(PrimitiveType.Cube,mirror+Vector3.up*.8f,new Vector3(.3f,1.6f,.8f),new Color(.6f,.7f,.9f));Segment(start+Vector3.up*.8f,mirror+Vector3.up*.8f,active?.12f:.025f,danger);Segment(mirror+Vector3.up*.8f,aim+Vector3.up*.8f,active?.12f:.025f,danger);
                    if(move.pattern!="beam")Segment(aim+Vector3.up*.8f,new Vector3(4,.8f,3),active?.1f:.025f,danger);
                    if(move.pattern=="beamgrid")Segment(new Vector3(-1,.1f,-3),new Vector3(6,.1f,-3),active?.12f:.025f,danger);
                    break;
                case "ring":case "wave":case "waves":
                    for(int i=0;i<(move.pattern=="waves"?3:1);i++){float radius=stage==0?3:Mathf.Repeat(fire*4+i*1.7f,6)+.4f;Ring(aim+Vector3.up*.08f,radius,p,danger,move.pattern=="wave"?190:65);}
                    break;
                default:
                    int zones=move.pattern=="sequence"||move.pattern=="line"||move.pattern=="cross"||move.pattern=="coronation"?3:1;
                    for(int i=0;i<zones;i++){var at=move.pattern=="line"?Vector3.Lerp(start,aim,(i+1)/3f):aim+Vector3.forward*(i-1)*2;Ring(at+Vector3.up*.03f,1,p,danger,0);if(active&&(zones==1||Mathf.Clamp((int)(p*3),0,2)==i))for(int j=0;j<5;j++)Pillar(at+Quaternion.Euler(0,j*72,0)*Vector3.right*.65f,(move.pattern=="slam"?.8f:1.4f)*Mathf.Sin(Mathf.Clamp01(p*1.5f)*Mathf.PI),element);}
                    break;
            }
            // A persistent open route makes the design question visible, without claiming pathfinding proof.
            if(!move.pattern.StartsWith("new_"))Segment(new Vector3(1,.025f,-2),new Vector3(5,.025f,-2),.045f,new Color(.22f,.5f,.42f));
            for(int i=used;i<pieces.Count;i++)pieces[i].transform.gameObject.SetActive(false);
            for(int i=ghostUsed;i<ghosts.Count;i++)ghosts[i].gameObject.SetActive(false);
        }
        int Family(string id)=>Array.IndexOf(new[]{"nivoria:caballero-sepultado","nivoria:espectro-glacial","nivoria:gusano-hielo","nivoria:coloso-permafrost","nivoria:sacerdote-nieve","nivoria:lobo-escarcha"},id);
        EnemyDefinition Profile(string id)
        {
            if(id.StartsWith("nivoria:")){int family=Family(id);return family>=0?NivoriaFamilies.Profile(family):id=="nivoria:capitan-escarchado"?NivoriaRegionalActors.Profile(true):NivoriaCast.Boss(id.Contains("astronoma")?1:id.Contains("abismo")?2:3);}
            foreach(var guid in AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase9Veldrath","Assets/Game/Data/Phase7Canonical"})){var profile=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));if(profile.Id==id&&!profile.PrototypeOnly)return profile;}
            throw new InvalidOperationException("Canonical profile missing: "+id);
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(camera!=null)camera.targetTexture=null;if(root!=null)Object.Destroy(root);if(solid!=null)Object.Destroy(solid);if(spriteMaterial!=null)Object.Destroy(spriteMaterial);if(spikeMesh!=null)Object.Destroy(spikeMesh);if(target!=null){target.Release();Object.Destroy(target);}if(frame!=null)Object.Destroy(frame);
            Time.timeScale=oldScale;Time.captureDeltaTime=oldDelta;Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;yield return null;
        }
    }
}
#endif
