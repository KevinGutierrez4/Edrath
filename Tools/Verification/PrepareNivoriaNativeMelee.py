from pathlib import Path
p=Path('C:/Users/Kevin/EDRARH/Assets/Game/Scripts/Phase10/Runtime/NivoriaNativeVerification.Ascent.cs');s=p.read_text(encoding='utf-8');assert 'Actual axe damages' not in s;s='using Edrath.Weapons;\n'+s
needle='Time.timeScale=1;enemy.Vitals.ApplyInternalDamage(9999,Time.time);'
replacement='''Time.timeScale=1;
                        if(i==2){enemy.Brain.enabled=false;enemy.Attack.Cancel();enemy.Mover.Suspend(true);var player=world.Host.Arena.Player;var spot=enemy.transform.position+Vector3.left*1.35f;spot.y=NivoriaFrontier.AscentWaypoint(i).y+.05f;player.Teleport(spot,Quaternion.identity);float hp=enemy.Vitals.Health.Value;var combat=world.Host.Arena.PlayerCombat;combat.UnlockForTraining(WeaponKind.Axe);CheckThat(combat.TryEquip(WeaponKind.Axe),"Axe fixture equipped for airborne collision");CheckThat(combat.TryUse(WeaponMove.Basic,Vector3.right,Time.time),"Actual axe swing against airborne specter");float end=Time.time+4;while(enemy.Vitals.Health.Value>=hp&&Time.time<end)yield return null;CheckThat(enemy.Vitals.Health.Value<hp,"Actual axe damages the hovering mountain specter");}
                        enemy.Vitals.ApplyInternalDamage(9999,Time.time);'''
assert needle in s;s=s.replace(needle,replacement,1);p.write_text(s,encoding='utf-8');print('Added actual melee-hit verification for the existing hovering enemy collider')
