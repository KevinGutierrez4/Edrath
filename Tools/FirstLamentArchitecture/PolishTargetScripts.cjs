// Documentation/ledger wording only; never touches game sources.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
function update(name, replacements) {
  const file = path.join(__dirname, name);
  let text = fs.readFileSync(file, 'utf8');
  for (const [from, to] of replacements) {
    if (!text.includes(from)) throw Error('Expected wording missing: ' + from);
    text = text.replaceAll(from, to);
  }
  fs.writeFileSync(file, text);
}
update('TargetFinalRegistry.cjs', [
  ["version:'4'", "version:'5'"],
  ['Existing Navigation.asset rebuilt after vertical roof/wall/arch proxy update.', 'Existing Navigation.asset rebuilt after vertical roof/wall/arch update and 90 root contact capsules fitted to 18 trunks.'],
  ['smooth96-triangle collision arches', 'smooth 96-triangle collision arches and 90 root contact capsules'],
  ['protected ground/horizontal footprints/camera/exterior', 'protected original floor and wall XZ footprints/camera/exterior, with 90 new peripheral root contact capsules']
]);
update('TargetDeliver.cjs', [
  ["if(!native.success||", "if(native.build!==build)throw Error('Native receipt belongs to another build');if(!native.success||"],
  ['El suelo y las huellas horizontales se conservaron.', 'Los colliders originales del suelo y las huellas XZ de los muros se conservaron. Los 18 troncos incorporan 90 cápsulas nuevas de contacto en el perímetro, y por eso se regeneró la navegación.'],
  ['tras volumen final', 'tras volumen y contacto de raíces finales'],
  ['de2026', 'de 2026'],
  ['eleva10 cubiertas1,6m', 'eleva 10 cubiertas 1,6 m'],
  ['ajustaron931', 'ajustaron 931'],
  ['y307 dinteles', 'y 307 dinteles'],
  ['añadieron6 proxies de arco de96 tri', 'añadieron 6 proxies de arco de 96 tri'],
  ['Los13 bloques', 'Los 13 bloques'],
  ['Cinemachine3.1.7', 'Cinemachine 3.1.7'],
  ['Unity6000.5.5f1', 'Unity 6000.5.5f1'],
  ['tiene${metrics', 'tiene ${metrics'],
  ['en${metrics.renderers}', 'en ${metrics.renderers}'],
  ['generaron16 capturas', 'generaron 16 capturas'],
  ['conservaron${backupEntries', 'conservaron ${backupEntries'],
  ['en${backupNames.length}', 'en ${backupNames.length}'],
  ['fuente anteriores modificados y${added', 'fuente anteriores modificados y ${added'],
  ['PlayMode4/4', 'PlayMode 4/4'],
  ['completa71/71', 'completa 71/71'],
  ['URP17.5', 'URP 17.5'],
  ['El EXE04 anterior pasó749', 'El EXE 04 anterior pasó 749'],
  ['apoyo0,45m', 'apoyo 0,45 m'],
  ['añadieron90 cápsulas suaves para18', 'añadieron 90 cápsulas suaves para 18'],
  ['build04', 'build 04'],
  ['Fase9 abierta', 'Fase 9 abierta'],
  ['render1920', 'render 1920'],
  ['Las16 resoluciones', 'Las 16 resoluciones'],
  ['resoluciones1280', 'resoluciones 1280'],
  ['y900', 'y 900']
]);
const doc='Docs/Phase9/FirstLamentConceptTarget_20261128_01';
const progress=path.join(root,doc,'Progress.md');
fs.appendFileSync(progress,'\n\n## Reanudación de cierre\n\nEditMode final target-root-final-edit-20261128-05: 71/71. PlayMode final target-root-final-play-20261128-06: 4/4, ejecutado hasta 21:52:45 UTC. Invariantes finales correctos: 6 arcos y 90 cápsulas nuevas; suelo original, cámara y exterior conservados. RootContactFinal/BuildGate.json fija 11.145 archivos de fuente. Build acumulativa 05 en ejecución; aún no contarla como aprobada ni como revisada visualmente.\n');
console.log('Updated documentation generators and recovery progress only.');
