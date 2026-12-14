const fs=require('node:fs');
let shader=fs.readFileSync('Assets/Game/Scripts/Phase7/Runtime/DungeonWorldSurface.shader','utf8').replace('Shader "Edrath/Veldrath/DungeonWorldSurface"','Shader "Edrath/Veldrath/GroveFinishSurface"');
shader=shader.replace('  _WorldScale(', '  _LitterMap("Bark and litter",2D)="white"{}\n  _GroveGround("Forest ground",Float)=0\n  _Wet("Rain pool",Float)=0\n  _WorldScale(');
shader=shader.replace('TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);','TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_LitterMap);SAMPLER(sampler_LitterMap);');
shader=shader.replace('_Visibility,_Wind,_Cull;','_Visibility,_Wind,_Cull,_GroveGround,_Wet;');
shader=shader.replace('    InputData input=(InputData)0;',`    float wet=_Wet;
    if(_GroveGround>.5)
    {
     float z=i.world.z;float cx=z<45?0:z<78?24:z<111?0:16;float cz=z<45?27:z<78?62:z<111?94:129;
     float edge=smoothstep(3.8,10,length(i.world.xz-float2(cx,cz)));
     float variation=Noise(i.world.xz*.22+Noise(i.world.xz*.7));
     float litter=edge*smoothstep(.32,.70,variation);
     half3 bark=SAMPLE_TEXTURE2D(_LitterMap,sampler_LitterMap,i.world.xz*.72).rgb;
     half3 leaves=lerp(half3(.20,.23,.09),half3(.38,.29,.12),Noise(i.world.xz*1.7));
     albedo=lerp(albedo,leaves*(.6+bark*.7),litter*.80);
     float path=1-smoothstep(1.4,3.5,abs(i.world.x-cx-sin(z*.19)*1.4));
     albedo=lerp(albedo,albedo*half3(1.12,1.04,.88),path*.4);
     wet=smoothstep(.52,.85,variation)*(z>45&&z<78?.8:.28);
     albedo*=lerp(1,.72,wet);
    }
    if(_Wet>.5)
    {
     float ripple=sin(length(i.world.xz-float2(24,62))*19-_Time.y*2.1)*.035+sin(i.world.x*11+i.world.z*9-_Time.y)*.025;
     n=normalize(n+half3(ripple,0,ripple*.7));albedo=lerp(albedo,half3(.055,.105,.085),.55);
    }
    InputData input=(InputData)0;`);
shader=shader.replace('surface.smoothness=.16;','surface.smoothness=lerp(.16,.72,wet);');
fs.writeFileSync('Assets/Game/Scripts/Phase7/Runtime/GroveFinishSurface.shader',shader);
const p='Assets/Tools/StudioMapIntegration/Editor/GroveFinishAuthor.cs';let s=fs.readFileSync(p,'utf8');
s=s.replace('var bough=new Shape();var crowns=new Shape();','');
s=s.replace('float side=n%2==0?-1:1;var a=center+new Vector3(side*(11.5f+n*.35f),3.5f+(n%3)*.6f,(n/2==0?-1:1)*6.7f);var b=a+new Vector3(-side*(3.7f+n*.25f),1.3f+n*.18f,1.1f);',`var bough=new Shape();var crowns=new Shape();float side=n%2==0?-1:1;
                        var target=center+new Vector3(side*13,0,(n/2==0?-1:1)*7);
                        var tree=All<Transform>(scene).Where(t=>t.name=="Env_05_TwistedDeadTree"&&t.gameObject.activeInHierarchy).OrderBy(t=>(t.position-target).sqrMagnitude).First();
                        var a=tree.position+Vector3.up*(4.2f+(n%2)*.6f);var b=Vector3.Lerp(a,center+Vector3.up*4.8f,.43f)+Vector3.up*.6f;`);
s=s.replace('                    }\n                    marker.AddedTriangles+=bough.Triangles+crowns.Triangles;cut.Add(bough.Save("InterlacedBoughs"+zone,zgo.transform,bark));var crown=crowns.Save("CanopyLeaves"+zone,zgo.transform,fern);cut.Add(crown);',`                        marker.AddedTriangles+=bough.Triangles+crowns.Triangles;cut.Add(bough.Save("InterlacedBoughs"+zone+"_"+n,zgo.transform,bark));cut.Add(crowns.Save("CanopyLeaves"+zone+"_"+n,zgo.transform,fern));
                    }`);
fs.writeFileSync(p,s);
// Reuse the actual motor/camera capture fixture; keep the historical test unchanged.
let test=fs.readFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/GroveGroundJourney.cs','utf8').replaceAll('GroveGroundJourney','GroveFinishJourney').replaceAll('GroveGround_20261205_01','GroveFinish_20261205_01').replaceAll('SculptedSoilSupportsActualMotorAndPreservesHiddenPathClues','FinishedGroveRetainsMotorCluesAndReadableViews');
test=test.replace('Assert.That(marker.FinishedHints,Is.EqualTo(6));','Assert.That(marker.FinishedHints,Is.EqualTo(6));var finish=Object.FindAnyObjectByType<GroveFinishPresentation>();yield return Wait(()=>finish!=null&&finish.Ready,"Finished Grove presentation");Assert.That(finish.ZoneRoots.Length,Is.EqualTo(4));Assert.That(finish.GetComponentsInChildren<Collider>(),Is.Empty);');
// Check scaled animation/particles and record A/B cost in the same scene, camera and actor state.
test=test.replace('   File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(report,true));','   yield return ScenicBudget(finish);File.WriteAllText(folder+"/Results.json",JsonUtility.ToJson(report,true));');
const marker='  [UnityTearDown]';
test=test.replace(marker,`  [Serializable]sealed class PerfRow{public bool detailed;public int window;public float median,p95;public long triangles,setPass;}
  [Serializable]sealed class PerfRows{public string scope="Editor-windowed; same actor/camera. Finish root toggled only; underlying physical geometry unchanged. Three alternating 90-frame windows each. Not release FPS.";public string gpu,pipeline;public int width,height;public PerfRow[] rows;}
  IEnumerator ScenicBudget(GroveFinishPresentation finish)
  {
   var effects=finish.Effects;Time.timeScale=0;yield return null;float clock=finish.MotionClock;var times=effects.Select(p=>p.time).ToArray();yield return new WaitForSecondsRealtime(.15f);Assert.That(finish.MotionClock,Is.EqualTo(clock));for(int i=0;i<times.Length;i++)Assert.That(effects[i].time,Is.EqualTo(times[i]).Within(.0001f));Time.timeScale=1;
   var rows=new List<PerfRow>();using(var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count"))using(var sets=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count"))
   {for(int w=0;w<6;w++){bool detailed=w%2==1;finish.gameObject.SetActive(detailed);for(int warm=0;warm<20;warm++)yield return null;var ms=new List<float>();float last=Time.realtimeSinceStartup;for(int n=0;n<90;n++){yield return null;float now=Time.realtimeSinceStartup;ms.Add((now-last)*1000);last=now;}ms.Sort();rows.Add(new PerfRow{detailed=detailed,window=w/2,median=ms[45],p95=ms[85],triangles=tris.Valid?tris.LastValue:-1,setPass=sets.Valid?sets.LastValue:-1});}}
   finish.gameObject.SetActive(true);File.WriteAllText(folder+"/PresentationBudget.json",JsonUtility.ToJson(new PerfRows{gpu=SystemInfo.graphicsDeviceName,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,width=Screen.width,height=Screen.height,rows=rows.ToArray()},true));
  }
`+marker);
fs.writeFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/GroveFinishJourney.cs',test);
console.log('Shader and isolated final-presentation fixture prepared');
