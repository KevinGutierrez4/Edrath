using Edrath.Inventory;
using Edrath.Character;
using Edrath.Player;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Edrath.UI
{
    public sealed class WeaponArsenalView : MonoBehaviour
    {
        private ProtagonistSceneBinding binding; private WeaponCombat combat; private WeaponTrainingArena arena;
        private UnityEngine.UI.Text status, summary;
        private readonly UnityEngine.UI.Text[] upgradeLabels = new UnityEngine.UI.Text[3];
        private bool campaign;
        readonly UnityEngine.UI.Text[] wornLabels=new UnityEngine.UI.Text[9];
        readonly UnityEngine.UI.Image[] wornIcons=new UnityEngine.UI.Image[9];
        void BuildSlots(RectTransform panel)
        {
            var rows=new[]{Row(panel,6),Row(panel,7),Row(panel,8)};
            for(int i=0;i<9;i++){
                var slot=(GearSlot)i;
                int col=i%3;
                var anchor=PrototypeUiFactory.Rect("Slot"+slot,rows[i/3],new Vector2(col/3f,0),new Vector2((col+1)/3f,1),new Vector2(2,0),new Vector2(-2,0));
                var button=PrototypeUiFactory.Button(anchor,"Wear"+slot,"",()=>{
                    var actor=binding.Player.GetComponent<InventoryRuntimeBinding>();
                    bool changed=actor.Session.CycleSlot(slot);
                    string id=actor.Session.Worn(slot);
                    status.text=!changed?"No hay otra pieza disponible para este espacio.":string.IsNullOrEmpty(id)?Gear.Label(slot)+" · Sin equipar":ItemCatalogue.Get(id).Description;
                    Refresh();
                });
                var label=button.GetComponentInChildren<UnityEngine.UI.Text>();
                label.alignment=TextAnchor.MiddleLeft;label.rectTransform.offsetMin=new Vector2(45,1);label.rectTransform.offsetMax=new Vector2(-4,-1);
                label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=16;wornLabels[i]=label;
                var icon=PrototypeUiFactory.Rect("Glyph",button.transform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(6,-17),new Vector2(40,17)).gameObject.AddComponent<UnityEngine.UI.Image>();
                icon.raycastTarget=false;icon.preserveAspect=true;wornIcons[i]=icon;
            }
        }
        private UnityEngine.UI.Text stats;
        private UnityEngine.UI.Image equippedArt;
        public static WeaponArsenalView Open(ProtagonistSceneBinding scene, WeaponCombat weapons, WeaponTrainingArena fixtures)
        {
            var canvas = PrototypeUiFactory.Overlay("WeaponArsenal", 110); var view = canvas.gameObject.AddComponent<WeaponArsenalView>();
            view.binding = scene; view.combat = weapons; view.arena = fixtures; scene.Player.InputSuspended = true; scene.Player.ResetIntent(); view.Build(); return view;
        }
        private void Build()
        {
            campaign=Edrath.SceneFlow.Bootstrap.Instance!=null&&Edrath.SceneFlow.Bootstrap.Instance.IsWorldCampaign;
            gameObject.AddComponent<UnityEngine.UI.Image>().color = PrototypeUiFactory.Ink;
            var panel = PrototypeUiFactory.Rect("ArsenalPanel", transform, Vector2.one * .5f, Vector2.one * .5f, new Vector2(-420, -340), new Vector2(420, 340));
            if(campaign)InkboundArt.ReadingSurface(panel);
            PrototypeUiFactory.Label(Row(panel, 0), "Title", campaign?"EQUIPAMIENTO":"ARMAS · PERFIL PROVISIONAL P0", 26);
            summary = PrototypeUiFactory.Label(Row(panel, 1), "Summary", "", 18);
            var equipment = Row(panel, 2);
            for (int i = 0; i < 4; i++)
            {
                var kind = (WeaponKind)i; var slot = PrototypeUiFactory.Rect(kind.ToString(), equipment, new Vector2(i / 4f, 0), new Vector2((i + 1) / 4f, 1), new Vector2(3, 0), new Vector2(-3, 0));
                var equip=PrototypeUiFactory.Button(slot, "Equip" + kind, combat.Catalogue.Get(kind).DisplayName, () => { bool equipped=campaign?binding.Player.GetComponent<Edrath.Inventory.InventoryRuntimeBinding>().EquipWeapon(kind):combat.TryEquip(kind);status.text=equipped?"Arma equipada.":campaign?"Adquiere esa arma en el mundo.":combat.LastMessage+" Entrar al ensayo habilita las cuatro.";Refresh(); });
                if(campaign){
                    equip.interactable=combat.Known(kind);
                    var art=PrototypeUiFactory.Rect("Emblem",equip.transform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(7,-17),new Vector2(41,17));
                    var icon=art.gameObject.AddComponent<UnityEngine.UI.Image>();
                    icon.sprite=InkboundArt.Item(Edrath.Inventory.InventoryRuntimeBinding.WeaponId(kind));
                    icon.raycastTarget=false;
                    var label=equip.GetComponentInChildren<UnityEngine.UI.Text>();
                    label.rectTransform.offsetMin=new Vector2(44,0);
                    label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=17;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                var branch = (UpgradeBranch)i;
                var button = PrototypeUiFactory.Button(Row(panel, i + 3), "Upgrade" + branch, "", () => { status.text = combat.Progression.TryUpgrade(combat.Equipped, branch, out var reason) ? "Mejora aplicada y costes consumidos." : reason; Refresh(); });
                upgradeLabels[i] = button.GetComponentInChildren<UnityEngine.UI.Text>();
                if(campaign)button.interactable=false;
            }
            if(campaign)
            {
                BuildSlots(panel);
            }
            else
            {
            PrototypeUiFactory.Button(Row(panel, 6), "GrantTrialMaterials", "Materiales de ensayo (sin misión legendaria)", () => { foreach (UpgradeMaterial material in System.Enum.GetValues(typeof(UpgradeMaterial))) combat.Progression.GrantFixtureMaterial(material, material == UpgradeMaterial.Coins ? 1000 : 10); status.text = "Materiales de fixture. No completan misiones."; Refresh(); });
            PrototypeUiFactory.Button(Row(panel, 7), "RefillArrows", "Reponer 30 flechas de ensayo", () => { combat.Ammunition.Add(30); status.text = "Reserva limitada a " + combat.Ammunition.Maximum + ". Descansar no repone flechas."; Refresh(); });
            PrototypeUiFactory.Button(Row(panel, 8), "EnterMelee", "Entrar al ensayo de melee / defensa", () => { arena.Enter(false); Close(); });
            PrototypeUiFactory.Button(Row(panel, 9), "EnterRanged", "Entrar al ensayo de proyectiles / lluvia", () => { arena.Enter(true); Close(); });
            PrototypeUiFactory.Button(Row(panel, 10), "ResetTargets", "Restaurar blancos", () => { arena.ResetTargets(); status.text = "Blancos restaurados."; });
            }
            if(campaign)
            {
                var relic=PrototypeUiFactory.Rect("EquippedRelic",panel,new Vector2(0,1),new Vector2(0,1),new Vector2(36,-561),new Vector2(144,-453));
                InkboundArt.Wash(relic,"Bloom",Color.white);
                equippedArt=EdrathUiTheme.Fill(relic,"EquippedIcon").gameObject.AddComponent<UnityEngine.UI.Image>();
                equippedArt.rectTransform.offsetMin=Vector2.one*15;
                equippedArt.rectTransform.offsetMax=-Vector2.one*15;
                equippedArt.preserveAspect=true;
                equippedArt.raycastTarget=false;
                var readout=PrototypeUiFactory.Rect("BasicReadout",panel,new Vector2(0,1),new Vector2(1,1),new Vector2(157,-561),new Vector2(-36,-453));
                stats=PrototypeUiFactory.Label(readout,"Statistics","",18);
                stats.resizeTextForBestFit=true;stats.resizeTextMinSize=13;stats.resizeTextMaxSize=18;
            }
            status = PrototypeUiFactory.Label(Row(panel, 11), "Status", campaign?"Elegí un espacio para alternar piezas o quitarlas. Tu aspecto se conserva.":"Completa la misión correspondiente para desbloquear la mejora legendaria.", 17);
            var close = PrototypeUiFactory.Button(Row(panel, 12), "CloseArsenal", "Volver", Close);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(close.gameObject); Refresh();
        }
        private static RectTransform Row(Transform parent, int row) => PrototypeUiFactory.Rect("Row" + row, parent, new Vector2(0, 1), Vector2.one, new Vector2(36, -row * 50 - 58), new Vector2(-36, -row * 50 - 14));
        private void Refresh()
        {
            if(campaign)
            {
                var bag=binding.Player.GetComponent<Edrath.Inventory.InventoryRuntimeBinding>();
                foreach(var slot in Gear.Slots){
                    int i=(int)slot;var id=bag.Session.Worn(slot);bool empty=string.IsNullOrEmpty(id);
                    wornLabels[i].text=Gear.Label(slot)+"\n"+(empty?"—":ItemCatalogue.Get(id).Name);
                    wornIcons[i].sprite=empty?null:InkboundArt.Item(id);wornIcons[i].enabled=wornIcons[i].sprite!=null;
                }
                var attack=combat.Progression.Resolve(combat.Definition,WeaponMove.Basic);
                equippedArt.sprite=InkboundArt.Item(Edrath.Inventory.InventoryRuntimeBinding.WeaponId(combat.Equipped));
                stats.text=$"EQUIPADA    /    {combat.Definition.DisplayName}    ·    Protección física {bag.Session.PhysicalGuard}%\n"+
                    $"Daño básico {attack.Damage*bag.DamageMultiplier(combat.Equipped==WeaponKind.Staff):0.##}    ·    Alcance {attack.Range:0.##} m\n"+
                    $"Resistencia {attack.Stamina*bag.StaminaCostMultiplier:0.##}    ·    Maná {attack.Mana*bag.ManaCostMultiplier:0.##}";
            }
            summary.text = $"{combat.Definition.DisplayName} | Flechas {combat.Ammunition.Count} | Monedas {combat.Progression.Material(UpgradeMaterial.Coins)} · Guardar al descansar";
            var names = new[] { combat.Definition.OffensiveBranch, combat.Definition.TechnicalBranch, combat.Definition.SpecialBranch };
            for (int i = 0; i < 3; i++)
            {
                int level = combat.Progression.Level(combat.Equipped, (UpgradeBranch)i); string cost = "máximo";
                if (level < 4)
                {
                    var counts = combat.Progression.Costs(level + 1); cost = "";
                    var labels = new[] { "monedas", "básicos", "bioma", "herramienta", "élite", "jefe", "núcleo" };
                    for (int c = 0; c < counts.Length; c++) if (counts[c] > 0) cost += (cost.Length > 0 ? ", " : "") + counts[c] + " " + labels[c];
                    if (level == 3) cost += " + misión";
                }
                upgradeLabels[i].text = names[i] + " " + level + "/4 · " + cost;
            }
        }
        public void Close() { if (binding != null && binding.Player != null) { binding.Player.InputSuspended = false; binding.Player.ResetIntent(); } Destroy(gameObject); }
        private void OnDestroy() { if (binding != null && binding.Player != null) { binding.Player.InputSuspended = false; binding.Player.ResetIntent(); } }
    }
}
