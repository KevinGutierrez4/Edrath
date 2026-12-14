const fs=require('fs'),crypto=require('crypto');const {decode}=require('../Art/BuildPixelMotionAssets.cjs');
const source=fs.existsSync('Docs/Verification/WeaponGrips/authoring-v7.json')?'Docs/Verification/WeaponGrips/authoring-v7.json':'Docs/Verification/WeaponGrips/authoring-v6.json',author=JSON.parse(fs.readFileSync(source));
const views=['Frente','Frente izquierda','Izquierda','Espalda izquierda','Espalda','Espalda derecha','Derecha','Frente derecha'];
const records=author.bindings.map(b=>{const im=decode(b.path),v=[b.grip[0]-im.w/2,b.grip[1]-im.h/2];if(b.mirror)v[0]*=-1;const a=b.angle*Math.PI/180,offset=[-(Math.cos(a)*v[0]-Math.sin(a)*v[1])*b.scale,-(Math.sin(a)*v[0]+Math.cos(a)*v[1])*b.scale];const f=author.frames.find(f=>f.name==='Idle_'+['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'][b.direction]+'_0');if(!f)throw Error('Neutral pose missing.');const tilt=b.kind==='Bow'?(f.right[0]>=80?-1:1):0;return{weapon:b.kind,view:b.direction,creatorHand:'Right',gameplayCarryHand:b.hand,grip:b.grip,angle:b.angle,mirror:b.mirror,scale:b.scale,rendererOffsetPerRatio:offset,bowWalkExtra:tilt*22,bowRunExtra:tilt*35,source:b.path};});
if(records.length!==32)throw Error('32 calibrations required.');
fs.writeFileSync('Docs/VisualAuditAndCamera/CreatorGripCalibration.md',`# Empuñaduras del panel Personalizar

Fuente actual: ${source}; SHA256 ${crypto.createHash('sha256').update(fs.readFileSync(source)).digest('hex')}. Son32 calibraciones existentes; este documento no cambia datos. Toda previsualización utiliza Right **anatómica**. Gameplay conserva la mano elegida para sus poses y armas incrustadas.

Posición de UI por fotograma: (RightPx − centro del cuadro corporal) × ratio + offset × ratio. Offset es −rotaciónZ × espejoX × (gripPx − pivoteEquipo) × escala. La mano procede del registro del fotograma actual, no de la cabeza ni del pecho. RotacionesX/Y=0; no se alteran pivotes. La palma se dibuja delante del mango; el arma pasa detrás del cuerpo en vistas1..3 para respetar la mano lejana. Un solo HeldWeaponPreview reutilizado al cambiar.

| Arma | Vista | Agarre px X/Y | Z reposo grados | ReflejoX | Escala | Offset X/Y por ratio | Bow extra caminar/correr grados |
|---|---|---|---:|---|---:|---|---|
${records.map(r=>`| ${r.weapon} | ${views[r.view]} | ${r.grip.join('/')} | ${r.angle} | ${r.mirror?'Sí':'No'} | ${r.scale} | ${r.rendererOffsetPerRatio.map(x=>x.toFixed(4)).join('/')} | ${r.bowWalkExtra}/${r.bowRunExtra} |`).join('\n')}

En Bow, el offset se recalcula después de sumar la inclinación de caminar/correr: no es una traslación fija que cambie el agarre. Los demás usan sus ángulos por vista. Durante ataque/carga/especial de inspección se reutiliza v003 desarmada + un prop derecho, conservando los ataques armados del juego. El panel no pretende simular su daño o hitbox.

Ver [creador](CharacterCustomizationReport.md), [48 capturas nativas](Evidence/orbit-native-creator-review-20261107-01/index.json) y [calibración histórica de juego](../Phase3/WeaponGripCalibration.md). La tabla histórica de juego no reemplaza esta política específica del panel.
`);
console.log(JSON.stringify({records:records.length,out:'Docs/VisualAuditAndCamera/CreatorGripCalibration.md'}));
