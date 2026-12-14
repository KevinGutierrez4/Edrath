const fs=require('node:fs'),path=require('node:path');
const file=path.join(__dirname,'TargetDeliver.cjs');let t=fs.readFileSync(file,'utf8');
for(const[a,b]of[
 ['PlayMode campaña/puzzle/cámara y tres recorridos de combate','PlayMode: integración, combate/puzzle, secreto y descanso entre escenas'],
 ['tres recorridos de combate y192 muestras de cámara','un recorrido completo con combate real y 192 muestras de cámara'],
 ['de10 cubiertas+1,6m,931 muros verticales,307 dinteles y6 proxies','de 10 cubiertas +1,6 m, 931 muros verticales, 307 dinteles y 6 proxies'],
 ['suelo/huellas horizontales,13 bloques','colliders originales de suelo/muro y 13 bloques'],
]){if(a===b)continue;if(!t.includes(a))throw Error('Wording missing '+a);t=t.replaceAll(a,b);}
fs.writeFileSync(file,t);console.log('Aligned PlayMode description to the four actual test names.');
