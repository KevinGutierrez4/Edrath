"""Reuse contextual views for the pre-existing campaign rest workbench as well."""
import pathlib
root=pathlib.Path(__file__).resolve().parents[2];p=root/'Assets/Game/Scripts/Phase6/Runtime/InventoryStationPanel.cs';s=p.read_text(encoding='utf-8')
s=s.replace('using Edrath.Inventory;','using Edrath.Inventory;\nusing Edrath.Character;')
s=s.replace('public InventoryDemoHost Host{get;private set;}','public InventoryDemoHost Host{get;private set;}\n        InventoryRuntimeBinding Owner;InventoryPanel Modal;')
s=s.replace('Host.Actor','Owner').replace('Host.Panel','Modal').replace('Host.Arena.PlayerCombat','Owner.GetComponent<WeaponCombat>()').replace('Host.Arena.PlayerVitals','Owner.GetComponent<CharacterVitals>()')
old='public static InventoryStationPanel Create(InventoryDemoHost host)\n        {'
new='public static InventoryStationPanel Create(InventoryDemoHost host)=>Create(host.Panel,host.Actor,host);\n        public static InventoryStationPanel Create(InventoryPanel modal,InventoryRuntimeBinding owner,InventoryDemoHost host=null)\n        {'
assert old in s;s=s.replace(old,new).replace('host.gameObject.scene','owner.gameObject.scene').replace('view.Host=host;','view.Host=host;view.Owner=owner;view.Modal=modal;')
s=s.replace('host.Panel.ContextClosed+=view.Closed;host.Actor.Session.Changed+=view.Changed;','modal.ContextClosed+=view.Closed;owner.Session.Changed+=view.Changed;')
s=s.replace('()=>Do(Host.CompleteTrialQuest)','()=>Do(()=>Host!=null&&Host.CompleteTrialQuest())')
s=s.replace('void OnDestroy(){if(Host!=null){if(Modal!=null)Modal.ContextClosed-=Closed;if(Owner!=null&&Owner.Session!=null)Owner.Session.Changed-=Changed;}}','void OnDestroy(){if(Modal!=null)Modal.ContextClosed-=Closed;if(Owner!=null&&Owner.Session!=null)Owner.Session.Changed-=Changed;}')
p.write_text(s,encoding='utf-8')
p=root/'Assets/Game/Scripts/Phase6/Runtime/InventoryCampaignExtensions.cs';s=p.read_text(encoding='utf-8')
old='if(panel!=null){panel.AtStation=id=>id=="workbench"&&rest!=null&&Vector3.Distance(actor.transform.position,rest.transform.position)<2.4f;panel.Controls.Interact=()=>panel.OpenStation("workbench");}'
new='''if(panel!=null&&rest!=null){var station=rest.GetComponent<InventoryWorldSource>();if(station==null)station=rest.gameObject.AddComponent<InventoryWorldSource>();station.PersistentId="campaign:workbench:prototype-room";station.Label="Mesa de descanso";station.Kind=ResourceSourceKind.Workbench;
                var contextual=InventoryStationPanel.Create(panel,actor);panel.AtStation=id=>id=="workbench"&&station.InReach(actor);panel.ContextRequested=id=>id=="workbench"&&contextual.Open(station);panel.Controls.Interact=()=>panel.OpenStation("workbench");}'''
assert old in s;s=s.replace(old,new);p.write_text(s,encoding='utf-8');print('Shared contextual workbench with existing campaign rest adapter.')
