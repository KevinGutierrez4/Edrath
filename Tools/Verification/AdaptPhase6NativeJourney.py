"""Update existing acceptance steps to the explicitly requested contextual UI contract."""
import pathlib
root=pathlib.Path(__file__).resolve().parents[2];p=root/'Assets/Game/Scripts/Phase6/Runtime/InventoryNativeVerification.cs';s=p.read_text(encoding='utf-8')
old='var button=Array.Find(host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name==name);'
new='name=name=="BuySelected"?"BuyProduct":name=="SellSelected"?"SellProduct":name=="CraftSelected"?"CraftRecipe":name=="Upgrade0"?"UpgradeBranch0":name;var button=Array.Find(host.Stations.ActiveKind.HasValue?host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>():host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name==name);'
assert old in s;s=s.replace(old,new)
s=s.replace('host.Panel.Select(', 'SelectItem(')
before='        EnemyActor Spawn(EnemyRole role=EnemyRole.Armored)'
assert before in s;s=s.replace(before,'        void SelectItem(string id){if(host.Stations.ActiveKind.HasValue)host.Stations.Select(id);else host.Panel.Select(id);}\n'+before)
old='chest.TryCollect(host.Actor)&&host.Actor.Session.Count("relic.ancient")==1'
new='host.Stations.Open(chest)&&host.Actor.Session.Transfer(chest.PersistentId,"relic.ancient",1,false)&&host.Actor.Session.Transfer(chest.PersistentId,"material.coins",80,false)&&host.Actor.Session.Count("relic.ancient")==1'
assert old in s;s=s.replace(old,new)
s=s.replace('Capture("Props","Chest-open");','Capture("Props","Chest-open");host.Panel.Close();yield return new WaitForSeconds(.8f);')
s=s.replace('Click("Mode3");','')
old='money=host.Actor.Session.Count("material.coins");Click("Upgrade0");CheckThat('
new='money=host.Actor.Session.Count("material.coins");CheckThat(!Array.Find(host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name=="UpgradeBranch0").interactable,"Uncertified legendary button disabled");CheckThat('
assert old in s;s=s.replace(old,new)
s=s.replace('CheckThat(quest.TryCollect(host.Actor),','CheckThat(host.Actor.Session.AcceptQuest("trial:legendary-certification")&&quest.TryCollect(host.Actor),')
p.write_text(s,encoding='utf-8')
print('Native journey now uses contextual controls; existing combat/VFX checks retained.')
