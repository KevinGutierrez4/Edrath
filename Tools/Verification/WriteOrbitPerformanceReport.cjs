const fs=require('fs'),path=require('path');const source=process.argv[2],out=process.argv[3];if(!source||!out)throw Error('Native source and report path required.');
const rows=fs.readFileSync(path.join(source,'orbit-performance.jsonl'),'utf8').trim().split('\n').map(JSON.parse);
if(rows.length!==6||rows.some(r=>r.count!==90||r.warmup!==30||r.frameMilliseconds.length!==90))throw Error('Actual six90-frame windows required.');
const f=n=>n.toFixed(3),mib=n=>(n/1048576).toFixed(2),counter=(r,n)=>r.counters.find(c=>c.name===n);
const table=rows.map(r=>`| ${r.mode} | ${r.round} | ${f(r.medianMs)} | ${f(r.p95Ms)} | ${f(r.maximumMs)} | ${mib(counter(r,'Total Used Memory').median)} | ${mib(counter(r,'GC Used Memory').median)} |`).join('\n');
fs.writeFileSync(out,`# Rendimiento observado en Windows

Fuente: ${source}/orbit-performance.jsonl. Seis ventanas release, cada una30 fotogramas de calentamiento y90 intervalos de final de fotograma medidos con Stopwatch; muestras crudas/catálogo junto al archivo. GPU ${rows[0].graphics}, ventana${rows[0].width}×${rows[0].height}, vsync${rows[0].vsync}, targetFrameRate${rows[0].targetFrameRate}. El Editor estaba detenido; sin capturas durante los90 intervalos y sin peer de foco hasta terminar la medición.

| Cámara | Ronda | Mediana ms | p95 ms | Máximo ms | Memoria total mediana MiB | Memoria GC mediana MiB |
|---|---:|---:|---:|---:|---:|---:|
${table}

Las tres ventanas por modo se ejecutaron de forma consecutiva en el mismo recorrido/actor/escenario; no es un ensayo aleatorio ni demuestra una mejora de FPS. Son540 intervalos observados y no representan todos los combates, equipos o PCs.

SetPass Calls Count estuvo disponible: medianas ${rows.map(r=>counter(r,'SetPass Calls Count').median).join('/')} por ventana; sumas de90 muestras ${rows.map(r=>counter(r,'SetPass Calls Count').frameSum).join('/')}. Se conservan las muestras crudas y sus valores observados, sin reemplazarlos por constantes. Draw Calls Count y GC Allocated In Frame: ${rows.every(r=>counter(r,'Draw Calls Count').missing&&counter(r,'GC Allocated In Frame').missing)?'no disponibles en las seis ventanas':'consultar disponibilidad por ventana'}; sus ceros del DTO NO se interpretan como cero trabajo/asignaciones.

Total Used Memory y GC Used Memory son niveles de memoria, no asignaciones por fotograma ni una prueba de fuga. No se suman niveles como bytes asignados; no se fuerza GC para acomodar resultados. La caché de sprites se ensayó además por separado con rondas reales:18/18/18 parches, cero claves destruidas retenidas y un solo HeldWeapon, frente al crecimiento inicial98/194/290. Ese ensayo de recursos tampoco es un benchmark FPS.
`);console.log(JSON.stringify({out,windows:rows.length,samples:rows.length*90}));
