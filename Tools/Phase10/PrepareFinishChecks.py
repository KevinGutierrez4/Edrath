from pathlib import Path
import shutil
base=Path('Assets/Game/Scripts/Phase10')
p=base/'Runtime/NivoriaFamilies.cs'
s=p.read_text(encoding='utf-8').replace('float clock;int kind;public string Pose','float clock;int kind;public bool SupportPreparing;public string Pose').replace('body.color=dead?','body.color=SupportPreparing&&!dead?new Color(.6f,1,.8f):dead?')
p.write_text(s,encoding='utf-8')
p=base/'Runtime/NivoriaFinishContent.cs';s=p.read_text(encoding='utf-8')
s=s.replace('if(!active)return;var priest=familyActors[4];','var priest=familyActors[4];if(priest!=null)priest.GetComponent<NivoriaRegionalPose>().SupportPreparing=priestChannel>0;if(!active)return;')
s=s.replace('if(cryptGuards[i]!=null&&!cryptGuards[i].Vitals.Alive)World.Host.Actor.Session.Claim(', 'if(cryptGuards[i]!=null&&!cryptGuards[i].Vitals.Alive&&!World.Host.Actor.Session.HasClaimed("campaign:f10:crypt-guard:"+i))World.Host.Actor.Session.Claim(')
s=s.replace('if(id<0)for(int i=0;i<5;i++)if(', 'for(int i=0;i<5;i++)if((id==0?i==1:id<0&&i!=1)&&')
p.write_text(s,encoding='utf-8')
p=base/'Editor/NivoriaWindowsBuild.cs';s=p.read_text(encoding='utf-8').replace('        static void BuildToEvidence','        public static void BuildFinish()=>BuildToEvidence("ArtDirection/candidates/NivoriaFinish_v001/Evidence");\n        static void BuildToEvidence');p.write_text(s,encoding='utf-8')
s=(base/'Tests/PlayMode/NivoriaRegionalJourney.cs').read_text(encoding='utf-8');s=s[:s.index('        [UnityTest,Timeout')]+Path('Tools/Phase10/FinishJourney.methods.txt').read_text(encoding='utf-8')+s[s.index('        [UnityTearDown]'):]
s=s.replace('NivoriaRegionalJourney','NivoriaFinishJourney').replace('NivoriaRegionalCompletion_v001','NivoriaFinish_v001').replace('Assert.True(frontier.AtShelter);','Assert.IsNotNull(frontier.Prompt);')
(base/'Tests/PlayMode/NivoriaFinishJourney.cs').write_text(s,encoding='utf-8')
shutil.copyfile('Tools/Phase10/FinishRulesTests.cs.txt','Assets/Game/Tests/EditMode/NivoriaFinishRulesTests.cs')
s=Path('Tools/Phase10/GateRegionalCompletion.cjs').read_text().replace('NivoriaRegionalCompletion_v001','NivoriaFinish_v001').replace('NivoriaMapPolish_v001','NivoriaRegionalCompletion_v001');s=s.replace("for(const p of ['Assets/Game/Tests/EditMode/NivoriaRegionalRulesTests.cs','Assets/Game/Tests/EditMode/NivoriaRegionalRulesTests.cs.meta'])files.add(p);","collect('Assets/Game/Tests/EditMode',p=>/Nivoria.*\\.cs(\\.meta)?$/.test(p));")
Path('Tools/Phase10/GateFinish.cjs').write_text(s)
print('Finish checks and build entry prepared')
