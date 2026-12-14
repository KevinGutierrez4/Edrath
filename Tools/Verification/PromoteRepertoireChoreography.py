from pathlib import Path
import re,json,uuid
r=Path.cwd();src=r/'Assets/Game/Scripts/Phase7/Tests/PlayMode';dst=r/'Assets/Game/Scripts/Phase4/Runtime'
def method(text,name):
 p=text.index('        ',text.index(name)-30) if False else text.rfind('\n        ',0,text.index(name))+1
 begin=text.index('{',text.index(name));level=1;i=begin+1
 while level:
  if text[i]=='{':level+=1
  elif text[i]=='}':level-=1
  i+=1
 return text[p:i]
def write(name,text):
 p=dst/name
 if p.exists():raise RuntimeError('One-time promotion: preserve the reviewed runtime source')
 p.write_text(text,encoding='utf-8');Path(str(p)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n',encoding='ascii')
a=(src/'ProposedAutonomousAttacks.cs').read_text(encoding='utf-8');e=(src/'ProposedExpandedRepertoires.cs').read_text(encoding='utf-8');identity=(src/'ProposedAttackIdentity.cs').read_text(encoding='utf-8')
# Keep reviewed shape mathematics. Strip all editor, pawn, camera, caption and mock renderer dependencies.
main=method(a,'bool DrawAutonomousAttack')
main=main[:main.index('            // Deliberately no player')]+ '            return true;\n        }'
main=main.replace('Subject subject,Move move','RepertoireSubject subject,RepertoireMove move')
main=main.replace('            previewContact=false;','            ')
main=re.sub(r'            if\(autonomousSubject!=subject.id\).*?\n','',main)
main=main.replace('            body.transform.localScale=Vector3.one*autonomousScale;','')
parts=[method(a,n) for n in ['void Burst','void Blade','void Slash','void Ball','void WarningDisk']]
parts +=[method(identity,n) for n in ['void Root','void Anchor','void Chain']]
parts +=[method(e,n) for n in ['void PreviewLineContact','void PreviewShot','void PreviewSweep','void PreviewFalling','bool DrawExpandedAutonomous']]
parts=[p.replace('Move move','RepertoireMove move').replace('PreviewLineContact','LineContact').replace('PreviewShot','Shot').replace('PreviewSweep','Sweep').replace('PreviewFalling','Falling') for p in parts]
text='using UnityEngine;\nnamespace Edrath.Enemies\n{\n    // Reviewed choreography promoted to runtime. Shape output and hit volumes share one evaluation.\n    public sealed partial class EnemyRepertoireChoreography\n    {\n'+ '\n'.join(parts+[main])+ '\n    }\n}\n'
write('EnemyRepertoireChoreography.Patterns.cs',text)
board=json.loads((r/'Docs/CombatAttackVideoGallery_20261206/Storyboard.json').read_text(encoding='utf-8'))
resource=r/'Assets/Game/Resources/EnemyRepertoires_v001.json';resource.write_text(json.dumps({'items':board['items']},ensure_ascii=False,indent=2),encoding='utf-8');Path(str(resource)+'.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n',encoding='ascii')
print('Ported patterns:',sum(len(s['actions']) for s in board['items']))
