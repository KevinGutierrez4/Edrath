// Derived documentation only: no Unity texture, pivot or animation writes.
const fs=require('fs');
const {decode}=require('../Art/BuildPixelMotionAssets.cjs');
const data=JSON.parse(fs.readFileSync('Docs/Verification/WeaponGrips/authoring-v2.json'));
const views=['Frente','Frente izquierda','Izquierda','Espalda izquierda','Espalda','Espalda derecha','Derecha','Frente derecha'];
const names={Staff:'Bastón',Axe:'Hacha',Rapier:'Estoque',Bow:'Arco'};
const out='Docs/Phase3/WeaponGripCalibration.md';
if(fs.existsSync(out))throw Error('Preserve existing calibration report.');
let md='# Calibración de empuñaduras\n\nCoordenadas de agarre en píxeles desde la esquina inferior izquierda de cada PNG de equipo original. Pivote central original, 64 píxeles/unidad, escala local (1,1,1). Rotación local solo Z; X/Y = 0. La posición indicada es la del renderer respecto al socket de la mano seleccionada; Z = −0,0001. Los sockets se desplazan por fotograma: `(manoPx − pivoteDelCuerpo) / PPU`. No son posiciones fijas respecto al torso.\n\n| Arma | Vista | Socket | Agarre px (X,Y) | Z grados | Reflejo X | Posición local (X,Y) |\n|---|---|---|---|---:|---|---|\n';
for(const b of data.bindings){const img=decode(b.path),meta=fs.readFileSync(b.path+'.meta','utf8');if(!meta.includes('spritePivot: {x: 0.5, y: 0.5}')||!meta.includes('spritePixelsToUnits: 64'))throw Error('Unexpected original import '+b.path);
 let x=(b.grip[0]-img.w/2)/64,y=(b.grip[1]-img.h/2)/64;if(b.mirror)x=-x;const a=b.angle*Math.PI/180,px=-(Math.cos(a)*x-Math.sin(a)*y),py=-(Math.sin(a)*x+Math.cos(a)*y);
 md+=`| ${names[b.kind]} | ${views[b.direction]} | ${b.hand==='Left'?'Hand_L':'Hand_R'} | (${b.grip.join(', ')}) | ${b.angle} | ${b.mirror?'Sí':'No'} | (${px.toFixed(6)}, ${py.toFixed(6)}) |\n`;
}
md+='\nLa mano elegida por vista sigue las poses de ataque ya existentes, incluidas sus vistas reflejadas. En perfiles con una mano oculta se usa la proyección de muñeca disponible. Las poses de armas incorporadas conservan su propio dibujo: se ocultan tanto el equipo independiente como la oclusión adicional.\n\nFuente completa de 704 anclajes y 32 configuraciones, con hashes de las imágenes originales: [authoring-v2.json](../Verification/WeaponGrips/authoring-v2.json). Los pivotes originales permanecen intactos.\n';
fs.writeFileSync(out,md);console.log(JSON.stringify({out,bindings:data.bindings.length}));
