const fs=require('fs');const root='Docs/Verification/NeckIntegrity',v=JSON.parse(fs.readFileSync(root+'/verification-final-20261108-01.json'));if(!v.success)throw Error('Executed evidence gate required before closeout');
const report='Docs/Phase3/NeckIntegrityCorrection.md',draft=root+'/report-in-progress-preserved.md';
if(fs.readFileSync('Docs/VisualAuditAndCamera/FINAL_REPORT.md','utf8').includes('Corrección posterior verificada: [integridad del cuello'))throw Error('Closeout already applied; do not append twice');
if(fs.existsSync(draft)){if(!fs.readFileSync(draft).equals(fs.readFileSync(report)))throw Error('Existing draft differs; do not overwrite');}else fs.writeFileSync(draft,fs.readFileSync(report),{flag:'wx'});
const text=`# Integridad del cuello durante movimiento y combate

Cierre técnico: 08-11-2026, America/La_Paz. Se trabajó sobre la instancia existente de Unity 6000.5.5f1 y se verificó el ejecutable Windows. **No se inicia Fase 4.**

## Causa y corrección

La captura se reprodujo en **Axe_Back_4**, con Lower4/Footwear1/Scarf1/Belt2/Mark1. La base de la cabeza quedaba unos 4,63 píxeles desplazada lateralmente respecto del cuello real. El defecto estaba en el PNG: el generador pegaba la cabeza neutral a partir de una estimación del cabello y corregía únicamente su altura contra cualquier píxel cercano. No seguía la inclinación del torso. Cinemachine, Billboard, los clips y la interpolación no eran su origen.

Se reutilizó el contrato **HeadPose** que ya usan carrera y otras acciones: misma cabeza direccional aprobada, pivote sobre el cuello del torso, rotación derivada de su eje y muestreo entero inverso. Los píxeles originales de cuerpo, brazos, manos, ropa y armas se conservan, incluso cuando ocluyen el cuello. Pelo, rostro y capas modulares consumen ese mismo registro. No se dibujaron rasgos ni colores nuevos.

Se corrigieron **55 poses**: bastón 20, hacha 21, estoque 5 y arco 9. Se conservaron las otras 201 poses de armas y los 448 fotogramas de locomoción/acciones: **649 fuentes ajenas a la corrección, idénticas**. Los 112 clips —96 acciones y16 cargas—, GUID, pivotes, PPU, importadores, materiales, 704 registros de manos y32 bindings de equipo permanecen intactos. No cambió ningún script Runtime, estadística, control, mecánica, colisión ni configuración de cámara; Cinemachine 3.1.7 y la selección trasera de Q anterior se conservan.

[55 ajustes exactos](../Verification/NeckIntegrity/adjustments-20261108-01.csv), [registro y hashes](../Verification/NeckIntegrity/candidate-20261108-01/registration.json), [auditoría anatómica](../Verification/NeckIntegrity/integration-audit-20261108-01.json), [generador reproducible 256/256](../Verification/NeckIntegrity/regeneration-20261108-01/audit.json). El análisis inicial de 256 fuentes era triaje, no aprobación artística automática.

## Pruebas ejecutadas

| Ejecución | Resultado real |
|---|---|
| EditMode completo | ${v.tests[0].passed}/${v.tests[0].passed}, cero fallos/omitidas/inconclusas |
| PlayMode completo | ${v.tests[1].passed}/${v.tests[1].passed}, cero fallos/omitidas/inconclusas |
| Composición real en PlayMode | 704 fotogramas ×3 aspectos =2112 muestras, 33 hojas revisadas |
| Combate modular | 96 ataques reales: cuatro armas ×ocho vistas ×básico/fuerte/especial; cargas, defensas y contraataques |
| Q del hacha, recorrido visual | Dos ataques reales, 96 renders congelados de preparación/impacto/recuperación en ocho vistas a17°/38° |
| GameView | Cuatro armas ×cuatro resoluciones =16 capturas; cero píxeles desiguales en los controles del mundo |
| Build Windows | ${v.build.duration}, ${v.build.warnings} avisos y ${v.build.errors} errores |
| Ejecutable real | 355/355 comprobaciones, cero errores del juego, salida nativa 0 |
| Reapertura/persistencia | 8/8, salida nativa 0 |
| Correspondencia de fuente | ${v.source.files} archivos idénticos al snapshot previo a la build comprobada |

[EditMode JSON](../Verification/Phase2Billboard/runs/neck-final-edit-20261108-01.json), [XML](../Verification/Phase2Billboard/runs/neck-final-edit-20261108-01.xml), [PlayMode JSON](../Verification/Phase2Billboard/runs/neck-final-play-20261108-01.json), [XML](../Verification/Phase2Billboard/runs/neck-final-play-20261108-01.xml), [acta final con rutas nativas](../Verification/NeckIntegrity/verification-final-20261108-01.json).

El control negativo previo ejecutó tres pruebas y fallaron las tres sobre los originales. El primer control posterior fue2/3 porque la caja de comprobación no contemplaba antebrazos que ocluyen las primeras filas del cuello del bastón. Se corrigió el comprobador para medir la frontera canónica visible; se mantuvieron las pruebas exactas de procedencia, cabeza y cada píxel corporal. Los resultados fallidos se conservan. La recuperación de escena temporal fue rechazada por su guard: no había una escena generada eliminada que descartar. No se forzó ni guardó otra escena; el preflight final confirmó PrototypeRoom limpio.

La suite conserva regresiones de ocho direcciones, reposo/caminar/correr, giro y liberación W+D, movimiento desarmado/con cuatro armas, transiciones, carga/liberación/cancelación, defensa/contraataque, proyectiles, impactos y recursos, equipo sin duplicados, Billboard Y, seguimiento y órbita Cinemachine, colisiones, sombras y Alpha Clipping. En el player se recorren 160 muestras de movimiento con dispositivos virtuales que llegan al lector real; no equivalen a mando físico. No se ajustó daño ni duración para acomodar pruebas.

## Capturas y revisión visual

[Galería completa](../Verification/NeckIntegrity/Gallery.html) · [Antes/después del ángulo del usuario](../Verification/NeckIntegrity/axe-q-review-20261108-01/impact-user38-before-after.png) · [Acta de imágenes abiertas](../Verification/NeckIntegrity/visual-review-final-20261108-01.json).

Se inspeccionaron las 33 hojas de cuello de los tres aspectos —base, personalización observada y cabeza/pelo/ropa distintos— y las comparaciones de las cuatro armas. Cubren los 704 fotogramas de reposo, caminar, correr, ataque, esquiva, daño, caída y poses de armas. También se abrieron renders 3D y capturas nativas de ataques/carga/especiales. La cabeza acompaña el cuello y la inclinación del torso; no se observó la separación denunciada en la matriz revisada. La bufanda, pelo y ropa siguen unidos, y brazos/manos/armas conservan sus píxeles y agarres. Las poses de fuente que no usa un clip siguen conservadas; no se presentan como ataques adicionales.

Resoluciones GameView: 1280×960, 1920×1080, 2560×1080 y900×1600, escalas enteras2/2/2/3; [16 capturas y controles](../Verification/Phase3/captures-20261108T073746738/gallery.json). El player produjo también renders de cámara en esas resoluciones y tres impactos reales de Q con cámara trasera a38°. Se distinguen expresamente de la ventana nativa, cuyo tamaño efectivo es1280×720 en este entorno. Los renders de pose se congelaron para compararlos: 2112 muestras no significan2112 activaciones. Esta revisión técnica no sustituye la aprobación artística humana ni todas las combinaciones posibles.

## Archivos y respaldos

Cambios de contenido:55 PNG, parts.json, poses.json y los55 registros correspondientes de ModularAppearanceLibrary/WeaponVisualSet. Herramientas: registro determinista, generador y promoción protegida; pruebas nuevas y guards históricos delegados a la nueva prueba exacta. Los otros scripts Runtime y todas las secuencias de clips permanecen idénticos. [Inventario final con hashes](NeckIntegrityChangeManifest.json).

- .phase-backups/NeckIntegrityBefore_20261108_01/Manifest.json:5588 archivos antes de intervenir.
- NeckIntegrityCodeBefore_20261108_01:7 archivos de código/configuración.
- NeckIntegrityPromotionBefore_20261108_01:114 originales y metadatos.
- NeckIntegrityDocumentsBefore_20261108_01:5 documentos anteriores.
- NeckIntegrityBuildSettingsBefore_20261108_01 y NeckIntegrityPostBuildSettings_20261108_01:2 archivos cada uno, antes de build/restauración.
- Checkpoint final: .phase-backups/NeckIntegrityClosed_20261108_01/Manifest.json y AdditionalManifest.json. Darlo por comprobado solo junto a [su auditoría](../Verification/NeckIntegrity/checkpoint-final-20261108-01.json).

La build restauró UnityConnectSettings; se respaldó y restauró mediante API el Preloaded Assets incidental de Input System. Los ${v.source.files} archivos volvieron a coincidir con el snapshot. El ledger conserva revisiones anteriores y nuevos hashes, estado candidate sin aprobación humana. No se eliminaron originales, no se instalaron dependencias y no se integró Veldrath.

**Pendientes reales:** aprobación visual humana, Alt+Tab OS y DualShock4 físicos aplazados expresamente. El alcance nativo aprobado registra completeScope=false por el foco aplazado; no se presenta como una prueba de foco ejecutada. Trabajo detenido para revisión, antes de Fase4.
`;
// Keep template backticks literal without shell interpolation.
fs.writeFileSync(report,text);
const note=`Corrección posterior verificada: [integridad del cuello en movimiento y combate](../Phase3/NeckIntegrityCorrection.md). 55 poses ancladas al cuello/inclinación del torso con la misma cabeza aprobada, sin repintar cuerpo/manos/armas ni modificar combate, clips o cámara. EditMode117/117 y PlayMode117/117 completos; 2112 composiciones revisadas, Windows355/355 y reapertura8/8, salidas0. [Capturas antes/después y Windows](../Verification/NeckIntegrity/Gallery.html). Se mantienen los pendientes físicos; no se inicia Fase4.\n\n`;
const main='Docs/VisualAuditAndCamera/FINAL_REPORT.md',old=fs.readFileSync(main,'utf8'),line=old.indexOf('\n');fs.writeFileSync(main,old.slice(0,line+1)+'\n'+note+old.slice(line+1));
const resume='<!-- NECK-INTEGRITY-STATE -->\n## Cuello en movimiento/combate — cierre técnico, 08-11-2026\n\nInforme vigente: Docs/Phase3/NeckIntegrityCorrection.md. Se corrigieron55 poses usando HeadPose existente y cabeza aprobada sobre cuello real; cuerpo/manos/armas intactos,649 fuentes y112 clips idénticos. No Runtime/cámara/estadísticas cambiados. Edit117/117 y Play117/117 completos;2112 composiciones (704×3),96 ataques modulares reales y16 GameView con cero píxeles desiguales. Build neck-integrity-win64-20261108-01:75,82s,0 avisos/errores; nativo355/355 y reapertura8/8,0 errores/salidas0. Fuente2993 coincide. Galería Docs/Verification/NeckIntegrity/Gallery.html. Respaldos originales conservados; checkpoint NeckIntegrityClosed_20261108_01 solo verificado si existe checkpoint-final-20261108-01.json. No repetir promoción/sync/ledger ya ejecutados ni pruebas verdes sin cambios nuevos. Alt+Tab OS/DS4 físicos y aprobación artística humana pendientes. Trabajo detenido para revisión; no Fase4. Notas anteriores son históricas.\n<!-- /NECK-INTEGRITY-STATE -->\n\n';
for(const p of ['Docs/VisualAuditAndCamera/PROGRESS.md','Docs/VisualAuditAndCamera/RESUME_INSTRUCTIONS.md']){let old=fs.readFileSync(p,'utf8');if(!old.startsWith('<!-- NECK-INTEGRITY-STATE -->'))throw Error('Expected own resume marker');fs.writeFileSync(p,resume+old.replace(/^<!-- NECK-INTEGRITY-STATE -->[\s\S]*?<!-- \/NECK-INTEGRITY-STATE -->\s*/,''));}
const check='\n\n## Corrección del cuello antes de Fase4 — 08-11-2026\n\n- [x] Revisar704 fotogramas ×3 aspectos y corregir55 registros de cabeza/cuello conservando cuerpo, manos, paleta, clips y cámara.\n- [x] Ejecutar117/117 EditMode y117/117 PlayMode completos; inspeccionar capturas antes/después y96 ataques modulares reales.\n- [x] Generar y ejecutar Windows:355/355 comprobaciones y8/8 de reapertura, salidas0; cuatro resoluciones y fuente2993 comprobada.\n- [x] Conservar respaldos y documentar causa, archivos y límites en [el informe](../Phase3/NeckIntegrityCorrection.md).\n- [ ] Aprobación artística humana; Alt+Tab OS y DS4 físicos continúan aplazados, sin declarar ejecución.\n\nNo se inicia Fase4 ni se modifica ninguna de sus casillas anteriores.\n';
for(const p of ['Docs/Checklists/Checklist_Fase3.md','Docs/Checklists/Checklist_Maestro_v3.md'])fs.appendFileSync(p,check);console.log({report,edit:117,play:117,native:355,reopened:8,phase4Started:false});
