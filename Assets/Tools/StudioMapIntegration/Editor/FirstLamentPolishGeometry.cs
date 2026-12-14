using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static Material PolishMaterial(string name,Material source,Color color,float smooth=.14f)
        {
            var m=new Material(source){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);
            AssetDatabase.CreateAsset(m,PolishArt+"/"+name+".mat");return m;
        }
        static GameObject PolishSave(Geo geo,string name,Transform parent,Material material,bool smooth=false)
        {
            var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);AssetDatabase.CreateAsset(mesh,PolishArt+"/"+name+".asset");
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.isStatic=true;go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;return go;
        }
        static void PolishRing(Geo geo,Vector3 center,float radius,float width,int segments=28)
        {
            Vector3 P(float a,float r)=>center+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            for(int i=0;i<segments;i++){float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;geo.Quad(P(a,radius),P(a,radius-width),P(b,radius-width),P(b,radius));}
        }
        static AudioClip PolishCue(string name,int role,float duration)
        {
            const int rate=22050;int count=Mathf.RoundToInt(rate*duration);var data=new float[count];var random=new System.Random(915+role);float low=0;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)rate,u=i/(float)(count-1);float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*u),2)*Mathf.Exp(-u*(role==2?1.5f:3));
                low+=.1f*((float)random.NextDouble()*2-1-low);
                float frequency=role==0?330+110*u:role==1?170-70*u:role==2?75+25*u:550-130*u;
                data[i]=envelope*(Mathf.Sin(2*Mathf.PI*frequency*t)*.3f+Mathf.Sin(2*Mathf.PI*frequency*1.5f*t)*.08f+low*.15f);
            }
            string file=PolishArt+"/"+name+".wav";
            using(var writer=new BinaryWriter(File.Create(file)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(count*2);foreach(var sample in data)writer.Write((short)(Mathf.Clamp(sample,-1,1)*32767));
            }
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);var importer=(AudioImporter)AssetImporter.GetAtPath(file);var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.preloadAudioData=true;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings=settings;importer.forceToMono=true;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<AudioClip>(file);
        }
        static void PolishGeometryAndSignals(PolishReceipt receipt)
        {
            var scene=Open();var finish=All<FirstLamentFinish>(scene).Single();if(finish.PolishRevision>0||Directory.Exists(PolishArt))throw new IOException("Polish already installed; preserve it");
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            Directory.CreateDirectory(PolishArt);AssetDatabase.Refresh();
            var shell=All<FirstLamentArchitecture>(scene).Single();var organic=shell.Presentation.transform;var approved=organic.Find("ApprovedConceptPresentation");
            var detail=new GameObject("SevenPointRoomPolish");detail.transform.SetParent(finish.transform,false);
            var sourceFloor=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WornFlagstone.mat");var sourceStone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat");var sourceBark=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RidgedRootBark.mat");
            var stone=PolishMaterial("CarvedRoomLimestone",sourceStone,new Color(.62f,.65f,.57f));
            var joint=PolishMaterial("SoftRecessedMortar",sourceFloor,new Color(.38f,.40f,.35f),.08f);joint.SetFloat("_BumpScale",.05f);
            var signal=PolishMaterial("MechanismStoneInlay",sourceStone,new Color(.32f,.37f,.30f));signal.EnableKeyword("_EMISSION");signal.SetColor("_EmissionColor",new Color(.01f,.01f,.005f));
            var plans=OrganicPlan();var triangulated=plans.ToDictionary(a=>a.Name,a=>EarTriangles(a.Points).ToArray());
            var bed=new Geo();foreach(var area in plans)foreach(var tri in triangulated[area.Name])Polygon(bed,tri,.006f);
            PolishSave(bed,"SoftMortarBed",detail.transform,joint);
            var floors=new[]{new Geo(),new Geo(),new Geo()};var random=new System.Random(281128);var seeds=new List<Vector2>();
            for(float z=-8;z<109;z+=1.3f)for(float x=-26;x<17;x+=1.3f)seeds.Add(new Vector2(x+(float)random.NextDouble()*1.05f,z+(float)random.NextDouble()*1.05f));
            for(int si=0;si<seeds.Count;si++)
            {
                var seed=seeds[si];if(!plans.Any(a=>Inside(seed,a.Points)))continue;
                var cell=new List<Vector2>{seed+new Vector2(-2,-2),seed+new Vector2(2,-2),seed+new Vector2(2,2),seed+new Vector2(-2,2)};
                foreach(var other in seeds){var d=other-seed;if(d.sqrMagnitude<.0001f||d.sqrMagnitude>16)continue;cell=Half(cell,seed,d,d.sqrMagnitude*.5f-.006f*d.magnitude);if(cell.Count<3)break;}
                if(cell.Count<3)continue;
                foreach(var area in plans)
                {
                    if(cell.All(p=>Inside(p,area.Points))){Polygon(floors[si%3],cell,.015f);break;}
                    if(!cell.Any(p=>Inside(p,area.Points))&&!Inside(seed,area.Points))continue;
                    foreach(var tri in triangulated[area.Name]){var clip=new List<Vector2>(cell);for(int e=0;e<3;e++){var a=tri[e];var d=tri[(e+1)%3]-a;clip=Half(clip,a,new Vector2(d.y,-d.x),0);}if(clip.Count>2)Polygon(floors[si%3],clip,.015f);}
                }
            }
            var floorColors=new[]{new Color(.60f,.63f,.57f),new Color(.64f,.66f,.60f),new Color(.57f,.61f,.56f)};
            for(int i=0;i<3;i++)
            {
                var mesh=floors[i].Mesh("NarrowJointPaving"+i);AssetDatabase.CreateAsset(mesh,PolishArt+"/"+mesh.name+".asset");
                var mf=organic.Find("IrregularFlagstones"+i).GetComponent<MeshFilter>();mf.sharedMesh=mesh;
                var mat=PolishMaterial("PavingTone"+i,sourceFloor,floorColors[i],.10f);mat.SetFloat("_BumpScale",.10f);mf.GetComponent<Renderer>().sharedMaterial=mat;
            }
            // Reuse the current eighteen trunk surfaces. The first veins continue their existing
            // lateral tips back into masonry, instead of leaving a row of pointed ends.
            var source=approved.Find("SculpturalRootMasses").GetComponent<MeshFilter>().sharedMesh.vertices;
            const int massVertices=46*84+2*28*84;int branchCount=0;
            Vector3 Station(int mass,int step,int branch=-1)=>Enumerable.Range(0,14).Select(k=>source[mass*massVertices+(branch<0?step*84:46*84+branch*28*84+step*84)+k*6]).Aggregate(Vector3.zero,(a,b)=>a+b)/14;
            var names=new[]{"Entry","Mural","Sap","Guardian"};
            for(int room=0;room<4;room++)
            {
                var area=plans.Single(a=>a.Name==names[room]);var geo=new Geo();
                Vector3 Surface(Vector3 p,float inset)
                {
                    var q=new Vector2(p.x,p.z);float best=float.MaxValue;Vector2 hit=q,normal=Vector2.zero;
                    for(int e=0;e<area.Points.Length;e++){var a=area.Points[e];var b=area.Points[(e+1)%area.Points.Length];var d=b-a;var nearest=a+d*Mathf.Clamp01(Vector2.Dot(q-a,d)/d.sqrMagnitude);float distance=(q-nearest).sqrMagnitude;if(distance<best){best=distance;hit=nearest;d.Normalize();normal=new Vector2(-d.y,d.x);}}
                    var r=new Vector3(hit.x+normal.x*inset,Mathf.Max(.035f,p.y),hit.y+normal.y*inset);if(room==1&&r.z>39&&Mathf.Abs(r.x)<3.9f)r.x=Mathf.Sign(p.x)*3.9f;return r;
                }
                for(int trunk=0;trunk<(room==1?6:4);trunk++)
                {
                    int mass=trunk<4?room*4+trunk:16+trunk-4;var origin=Station(mass,0);var normal=Vector3.ProjectOnPlane(Surface(origin,.2f)-Surface(origin,0),Vector3.up).normalized;var tangent=Vector3.Cross(Vector3.up,normal);
                    for(int branch=0;branch<9;branch++)
                    {
                        var a=branch<2?Station(mass,27,branch):Station(mass,3+(branch-2)*6);float sign=((branch+trunk)%2==0?1:-1);float length=.9f+.17f*((branch+trunk*3)%6);float rise=branch<2?.55f:1.0f+.22f*(branch%3);
                        var b=a+normal*.06f+tangent*sign*.22f+Vector3.up*.38f;
                        var c=Surface(a+tangent*sign*length*.65f+Vector3.up*(rise*.5f),.07f);
                        var d=Surface(a+tangent*sign*length+Vector3.up*rise,-.045f);
                        FinishTube(geo,a,b,c,d,branch<2?.07f:.055f+.008f*(branch%3));branchCount++;
                    }
                    for(int k=0;k<3;k++)
                    {
                        var a=origin+normal*.06f;a.y=.1f;float side=k-1;
                        var b=a+tangent*side*.35f+normal*.22f;b.y=.08f;var c=b+tangent*side*.40f+normal*.1f;c.y=.045f;var d=c+tangent*side*.5f;d.y=.025f;
                        FinishTube(geo,a,b,c,d,.055f);branchCount++;
                    }
                }
                var mesh=geo.Mesh(names[room]+"IntegratedRootVeins");SmoothTarget(mesh);AssetDatabase.CreateAsset(mesh,PolishArt+"/"+mesh.name+".asset");finish.transform.Find(names[room]+"Finish/"+names[room]+"RootFiligree").GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            var definition=VeldrathDungeonDefinition.Load(0);var responses=new List<Renderer>();
            for(int i=0;i<3;i++)
            {
                var geo=new Geo();PolishRing(geo,definition.MechanismPositions[i]+Vector3.up*.045f,.79f,.065f);
                for(int mark=0;mark<=i;mark++){var p=definition.MechanismPositions[i]+new Vector3(-.16f*i+.32f*mark,.046f,-.94f);geo.Quad(p+new Vector3(-.07f,0,0),p+new Vector3(0,0,.09f),p+new Vector3(.07f,0,0),p+new Vector3(0,0,-.09f));}
                responses.Add(PolishSave(geo,"TotemResponse"+i,detail.transform,signal).GetComponent<Renderer>());
            }
            finish.TotemResponses=responses.ToArray();var gate=new Geo();
            for(int sign=-1;sign<=1;sign+=2)for(int i=0;i<4;i++){var p=definition.GatePosition+new Vector3(sign*(1.9f+.12f*i),.026f,-.35f+i*.25f);gate.Quad(p+new Vector3(-.035f,0,-.18f),p+new Vector3(-.035f,0,.18f),p+new Vector3(.035f,0,.18f),p+new Vector3(.035f,0,-.18f));}
            finish.GateResponses=new[]{PolishSave(gate,"OpenedRootThreshold",detail.transform,signal).GetComponent<Renderer>()};
            var secret=new Geo();foreach(float x in new[]{-12f,-15f,-18f})for(int i=0;i<3;i++){var p=new Vector3(x+i*.14f,.029f,26);secret.Quad(p+new Vector3(-.04f,0,0),p+new Vector3(0,0,.08f),p+new Vector3(.04f,0,0),p+new Vector3(0,0,-.08f));}
            finish.SecretResponses=new[]{PolishSave(secret,"MuralTrailIncisions",detail.transform,signal).GetComponent<Renderer>()};
            // Distinct architectural focuses use overhead details, leaving existing combat/walking space.
            var entry=new Geo();foreach(float x in new[]{-2.8f,2.8f})for(int i=0;i<4;i++)TargetBlock(entry,new Vector3(x,3.8f+i*.43f,13.5f),Vector3.right,Vector3.back,.30f,.35f,.18f,.025f);
            PolishSave(entry,"EntryThresholdCarving",detail.transform,stone);
            var mural=new Geo();foreach(float z in new[]{23.35f,28.65f})TargetBlock(mural,new Vector3(-13.27f,1.4f,z),Vector3.forward,Vector3.right,.22f,2.3f,.12f,.025f);
            foreach(float y in new[]{.25f,2.55f})TargetBlock(mural,new Vector3(-13.27f,y,26),Vector3.forward,Vector3.right,5.5f,.20f,.12f,.025f);
            PolishSave(mural,"MuralReadingFrame",detail.transform,stone);
            var crown=new Geo();for(int i=0;i<17;i++){float angle=(i+.5f)*Mathf.PI/17;var center=new Vector3(-3+Mathf.Cos(angle)*4.3f,3+Mathf.Sin(angle)*2.3f,105.55f);TargetBlock(crown,center,new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle)*.54f,0).normalized,Vector3.back,.72f,.24f,.20f,.025f);}
            PolishSave(crown,"VigiaCrownStoneFraming",detail.transform,stone);
            var wet=PolishMaterial("SapWallMineralStreak",sourceFloor,new Color(.30f,.40f,.31f),.42f);var sap=new Geo();
            foreach(float x in new[]{-8f,8f})for(int i=0;i<4;i++){var a=new Vector3(x,4.2f+i*.24f,57+i*.42f);FinishTube(sap,a,a+Vector3.down*.5f,a+Vector3.down*1.5f+Vector3.forward*.35f,a+Vector3.down*2.4f+Vector3.forward*.2f,.035f);}
            PolishSave(sap,"SapChamberWallSeepage",detail.transform,wet,true);
            foreach(var row in new[]{("EntrySoftBounce",new Vector3(-2,3.8f,6),4.6f),("SapSoftBounce",new Vector3(-2,3.2f,60),4.6f),("GuardianSoftBounce",new Vector3(1,3.8f,94),5.1f)})
            {var light=finish.transform.Find(row.Item1).GetComponent<Light>();light.transform.position=row.Item2;light.intensity=row.Item3;light.shadows=LightShadows.None;}
            RenderSettings.ambientLight=new Color(.26f,.28f,.26f);All<Light>(scene).First(l=>l.type==LightType.Directional).intensity=.38f;
            var audio=new GameObject("RootMechanismResponseAudio");audio.transform.SetParent(finish.transform,false);var sourceAudio=audio.AddComponent<AudioSource>();sourceAudio.playOnAwake=false;sourceAudio.loop=false;sourceAudio.spatialBlend=1;sourceAudio.rolloffMode=AudioRolloffMode.Linear;sourceAudio.minDistance=2;sourceAudio.maxDistance=17;sourceAudio.dopplerLevel=0;sourceAudio.priority=96;sourceAudio.volume=.24f;sourceAudio.outputAudioMixerGroup=finish.Ambience[0].outputAudioMixerGroup;
            finish.ReturnArchMeshes=new Mesh[2];
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var arch=CanonicalSanctuaryGeometry.Tube(new[]{new Vector3(side*1.7f,0,0),new Vector3(side*1.8f,1.4f,0),new Vector3(side*1.65f,3.8f,0),new Vector3(0,5.2f,0)},.33f,12);
                arch.name="ReturnArchRaisedCrown"+i;AssetDatabase.CreateAsset(arch,PolishArt+"/"+arch.name+".asset");finish.ReturnArchMeshes[i]=arch;
            }
            finish.ReturnArchMaterial=stone;finish.MechanismAudio=sourceAudio;
            finish.CorrectCue=PolishCue("RootTotemAccepted",0,.32f);finish.IncorrectCue=PolishCue("RootTotemMismatch",1,.27f);finish.OpeningCue=PolishCue("RootGateRelease",2,.85f);finish.SecretCue=PolishCue("HiddenDripClue",3,.24f);
            finish.FineBranches=branchCount;finish.AddedTriangles=finish.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);finish.PolishRevision=1;EditorUtility.SetDirty(finish);
            receipt.triangles=finish.AddedTriangles;receipt.branches=branchCount;receipt.ferns=finish.Ferns;receipt.rubble=finish.RubblePieces;receipt.renderers=finish.GetComponentsInChildren<Renderer>().Length;receipt.sources=finish.Ambience.Length;
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Value==EditorJsonUtility.ToJson(p.Key));receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));
            if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Polish changed collision/navigation");if(finish.AddedTriangles>=100000)throw new IOException("Detail budget exceeded");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
