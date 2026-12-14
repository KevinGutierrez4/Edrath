const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonAssetBatch_20261204',raw='ArtDirection/raw/3d/DungeonInteriors_20261204_v001';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8')),write=(p,v)=>fs.writeFileSync(path.join(root,p),typeof v==='string'?v:JSON.stringify(v,null,2));
const manifest=read(doc+'/ModelBatchManifest.json'),models=[];
for(const item of manifest.items){const base=raw+'/'+item.id,result=base+'/Result.json',op=base+'/Operation.json';const row={...item,state:'not-submitted'};
 if(fs.existsSync(path.join(root,op))){const o=read(op);row.state=o.error?'rejected':o.task?.status||'acceptance-unresolved';row.task_id=o.task?.task_id;row.idempotency_key=o.idempotency_key;}
 if(fs.existsSync(path.join(root,result))){Object.assign(row,read(result),{state:'downloaded'});const preview=base+'/preview.png';if(fs.existsSync(path.join(root,preview))){const folder=doc+'/ModelPreviews';fs.mkdirSync(path.join(root,folder),{recursive:true});const out=folder+'/'+item.id+'.png';if(!fs.existsSync(path.join(root,out)))fs.copyFileSync(path.join(root,preview),path.join(root,out));row.preview='ModelPreviews/'+item.id+'.png';}}
 models.push(row);
}
const done=models.filter(x=>x.state==='downloaded'),complete=done.length===18,blocked=models.some(x=>x.state==='rejected'),bytes=done.reduce((n,x)=>n+x.bytes,0),triangles=done.reduce((n,x)=>n+x.stats.triangles,0);
const status={utc:new Date().toISOString(),dateLocal:'2026-12-04',server:'tripo-studio',accountAuthorized:true,requested:18,downloaded:done.length,complete,blocked,blocker:blocked?'Studio rejected model 17: insufficient_balance; model 18 not submitted':null,bytes,triangles,actualCreditsVerified:false,referenceCredits:900,models,unityIntegrated:false,humanModelApproved:false};write(doc+'/ProductionState.json',status);
let html='<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Edrath — colección Tripo Studio</title><style>body{background:#101816;color:#e1ddd0;font:17px system-ui;max-width:1450px;padding:24px;margin:auto}a{color:#b6d8c0}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:18px}.card{background:#1c2823;padding:14px;border:1px solid #52614b}.pair{display:grid;grid-template-columns:1fr 1fr;gap:6px}img{width:100%;height:230px;object-fit:contain;background:#030604}small{display:block;overflow-wrap:anywhere} @media(max-width:850px){.grid{grid-template-columns:1fr}}</style><h1>Colección de interiores — Tripo Studio</h1><p>4 diciembre 2026. '+done.length+'/18 modelos descargados. <a href="ProductionReport.md">Informe</a> · <a href="README.md">Especificación</a>.</p><p>Izquierda: referencia aislada y comprobada. Derecha: vista previa entregada por Studio. Son originales candidatos; no representan integración ni aprobación visual en Unity.</p><div class="grid">';
for(const item of models){const source=item.reference.slice(doc.length+1);html+='<article class="card"><h2>'+item.id.slice(0,2)+' · '+item.name+'</h2><div class="pair"><a href="'+source+'"><img loading="lazy" src="'+source+'" alt="Referencia"></a>'+(item.preview?'<a href="'+item.preview+'"><img loading="lazy" src="'+item.preview+'" alt="Modelo Tripo"></a>':'<p>Pendiente: '+item.state+'</p>')+'</div>'+(item.stats?'<p>'+item.stats.triangles.toLocaleString('es-ES')+' triángulos · '+item.stats.images+' imágenes · UV '+item.stats.uv+'</p>':'')+'<small>Tarea: '+(item.task_id||'Sin enviar')+'</small></article>';}
html+='</div></html>';write(doc+'/ModelsGallery.html',html);
const table=models.map(m=>'| '+m.id+' | '+m.state+' | '+(m.stats?.triangles??'—')+' | '+(m.model_id||'—')+' |').join('\n');
write(doc+'/ProductionReport.md',`# Producción de interiores — Tripo Studio

4 diciembre 2026, America/La_Paz. Última actualización UTC: ${status.utc}. **${done.length}/18 modelos descargados**. ${complete?'Producción del lote concluida; aceptación e integración pendientes.':blocked?'Producción detenida: Studio rechazó el modelo 17 por insufficient_balance en stage preview; modelo 18 sin enviar. No se reintentó ni se cambió de modelo/precio para eludir el rechazo. No hay una tarea aceptada del modelo 17 en la respuesta.':'Producción en curso; no se declara terminado el lote.'} [Galería de referencia/modelo](ModelsGallery.html), [estado y tareas](ProductionState.json).

## Autorización y conexión

Kevin aprobó la lámina y pidió «mandalo a tripo a que lo haga»; después completó OAuth («listo»). El login oficial de Codex informó éxito. Se utilizó exclusivamente tripo-studio, servidor oficial configurado con studio-codex, sin API comercial, cambio de cuenta Codex ni extracción manual de credenciales. El conector Studio apareció también entre las herramientas de la sesión; el transporte existente de app-server se usó para transferir bytes y ejecutar el lote con grants y URLs efímeras solo en memoria. No se guardan grants, cabeceras ni URLs firmadas. El acceso siguió operativo; el bloqueo final es de saldo, no de autenticación.

## Referencias y generación

La primera separación produjo diez imágenes: ocho pares y dos piezas sueltas. Se inspeccionaron y se dividieron los ocho pares nuevamente. Resultado: 18 referencias individuales, identificadas por su contenido, no por el orden devuelto. Nueve tareas de separación en total. No se generó una colección fusionada en una sola malla.

Modelado: Smart Mesh P1, Nexus-v1.0-20260214; triángulos, límites explícitos de 10.000–20.000 por pieza, texturas standard/2K, PBR y eliminación de iluminación horneada solicitados. Cada referencia se sube con PUT HTTPS antes de modelar. Una tarea de modelado por intención y clave estable; una generación activa a la vez, sin regeneraciones automáticas. Los targets no sustituyen medir la entrega real.

Originales descargados: **${(bytes/1048576).toFixed(2)} MiB**, **${triangles.toLocaleString('es-ES')} triángulos** entre los ${done.length} terminados. GLB completo, encabezado/longitud, primitives triangulares, UV, materiales, texturas e imágenes embebidas comprobados en cada Result.json. Si hay EXT_meshopt_compression o cuantización, se conserva el original y hace falta verificar soporte/decodificación antes de importar. No se confirma calidad de la cara posterior, manifold, colisiones, escala o rendimiento por el mero hecho de leer metadatos.

## Inventario

| Pieza | Estado | Triángulos medidos | Model ID |
|---|---|---:|---|
${table}

Tareas, identificadores de intención, hashes y parámetros sin claves de subida en Operation.json/Result.json de cada carpeta. Originales: C:/Users/Kevin/EDRARH/${raw}. Los modelos son candidatos, no assets aprobados. Registro append-only ArtDirection/assets.jsonl por pieza y por referencias. No se modificaron Assets, escenas, cámara, controles, GDD ni mecánicas; no se ejecutó Unity ni se creó una build en esta producción.

## Créditos y límites

Referencia documental: 35 de modelado P1 + 10 de textura 2K + 5 PBR = 50 por pieza, aproximadamente 900 por 18 (800 para los 16 completados). Las nueve separaciones figuran sin consumo de créditos pero requieren el plan aplicable. **Esta suma es una referencia de reglas, no el saldo ni el cargo real.** Studio MCP no expone herramientas de saldo o facturación; no se utilizó el saldo separado de OpenAPI para inferirlo. Ante rechazo, insuficiencia o aceptación incierta se conserva la identidad y se detienen nuevas escrituras; no hay reintentos gratuitos prometidos. El rechazo final insufficient_balance está conservado en Tripo/LastBlocker.json y en Operation.json de 17_BotanicalRelief. El número de créditos restante y cualquier cobro de intentos rechazados no se verificaron. La gestión del saldo corresponde al sitio oficial https://studio.tripo3d.ai/.

## Incidencias conservadas

La ruta histórica del ejecutable Codex ya no existía: se sustituyó por el ejecutable instalado detectado, sin reinstalarlo. Studio pidió OAuth y el usuario completó el acceso oficial. Ninguna generación se envió antes de ese login. Tras descargar el primer modelo, un ID con mayúsculas fue rechazado por el registro local de arte. Se normalizó a minúsculas y se retomó el mismo resultado por su tarea/modelo existente; no se volvió a generar la pieza. Esa recuperación está registrada en LocalRegistryRecovery.json. El bloqueo vigente en Tripo/LastBlocker.json es el saldo insuficiente al pedir el modelo 17.

## Preparación posterior

Revisar visualmente los 18 modelos completos, validar huecos de arcos/rejillas y raíz-barrera, escala/pivotes y módulos, materiales URP, LOD y colisiones proxy. Solo después sustituir decoración de D2/D3/D4 de forma reversible. La primera mazmorra queda conservada. No se inicia otra fase ni se declara aprobación humana del resultado 3D.

Skills aplicadas: tripo-studio-mcp (generation, delivery, recovery, credit-rules, account-and-safety) y art-asset-registry. Herramienta local StudioBatch.cjs; los renders de preview pertenecen a Studio y no son capturas de Unity.
`);
const report={downloaded:done.length,requested:18,complete,bytes,triangles,actualChargeVerified:false};console.log(JSON.stringify(report));
if(process.argv[2]==='final'){
 const checked=done.map(m=>({path:m.file,sha256:m.sha256,match:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,m.file))).digest('hex')===m.sha256}));write(doc+'/ModelHashVerification.json',{utc:new Date().toISOString(),checked:checked.length,success:checked.every(x=>x.match),files:checked});
 const statePath='Docs/DevelopmentRoadmap/CurrentTaskState.json',state=read(statePath);state.phase9DungeonModelBatch20261204={dateLocal:'2026-12-04',updatedUtc:new Date().toISOString(),phase:9,phaseClosed:false,requested:18,downloaded:done.length,complete,blocked,blocker:status.blocker,pending:['17_BotanicalRelief: rejected insufficient_balance','18_CeilingRoots: not submitted','Visual acceptance and Unity integration'],report:doc+'/ProductionReport.md',gallery:doc+'/ModelsGallery.html',unityIntegrated:false,humanModelApproved:false,actualChargeVerified:false};write(statePath,state);
 fs.appendFileSync(path.join(root,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'),`\n\n## 2026-12-04 — Producción del lote Tripo Studio\n\nOAuth oficial completado. Skill tripo-studio-mcp y referencias generation/delivery/recovery/credit-rules/account-and-safety; art-asset-registry aplicadas. Separación iterativa de ocho pares tras diez resultados iniciales: 18 referencias inspeccionadas. P1 con presupuesto explícito, textura 2K/PBR, tareas secuenciales y claves estables. Descargados ${done.length}/18 modelos; GLB y metadatos medidos, originales y hashes conservados. Facturación real no consultable por Studio MCP, sin inferencia de saldo API. [Informe](../../Phase9/DungeonAssetBatch_20261204/ProductionReport.md). Sin Unity, builds ni integración; aceptación visual y QA de modelos pendientes.\n`);
}
