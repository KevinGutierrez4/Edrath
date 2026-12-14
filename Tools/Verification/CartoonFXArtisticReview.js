// Inline extension of the existing offline review; no network or external libraries.
(()=>{
 const scope=document.querySelector('#scope'),category=document.querySelector('#category'),search=document.querySelector('#search');
 scope.innerHTML='<option value="audited">24 auditados (incluye descartes)</option><option value="recommended">20 recomendados</option><option value="discarded">4 descartados de la auditoría</option><option value="all">Catálogo completo: 65</option><option value="reference">41 referencias adicionales</option>';
 const weapon=document.createElement('select');weapon.id='weapon';weapon.setAttribute('aria-label','Arma o uso');weapon.add(new Option('Todas las armas / usos','Todas'));
 for(const w of [...new Set(entries.filter(e=>e.selected).map(e=>e.weapon))].sort())weapon.add(new Option(w,w));
 const decision=document.createElement('select');decision.id='decision';decision.setAttribute('aria-label','Decisión artística');for(const d of ['Todas','CONSERVAR','AJUSTAR','DESCARTAR','REFERENCIA'])decision.add(new Option(d==='Todas'?'Todas las decisiones':d,d));
 category.after(weapon,decision);
 const style=document.createElement('style');style.textContent='.toolbar select{max-width:100%}.toolbar input{min-width:0}.decision{color:var(--gold);font-weight:650;font-size:14px}.discarded-art{border-color:#8c635e}.discarded-art .decision{color:#e1ad9f}.versions{display:flex;gap:8px;margin:12px 0}.versions button{font-size:14px}.preview a{display:block}.preview img{cursor:zoom-in}.evidence-note{font-size:13px;color:var(--muted)}';document.head.append(style);
 function renderArt(){
  const q=search.value.toLocaleLowerCase();const cat=category.value;
  const list=entries.filter(e=>{
   const inScope=scope.value==='all'||(scope.value==='audited'&&e.selected)||(scope.value==='recommended'&&e.recommended)||(scope.value==='discarded'&&e.selected&&e.decision==='DESCARTAR')||(scope.value==='reference'&&!e.selected);
   return inScope&&(cat==='Todas las categorías'||e.category===cat)&&(weapon.value==='Todas'||e.weapon===weapon.value)&&(decision.value==='Todas'||e.decision===decision.value)&&[e.title,e.use,e.sourcePath,e.artisticReason,e.weapon].join(' ').toLocaleLowerCase().includes(q);
  });
  document.querySelector('#count').textContent=list.length+' efectos';const grid=document.querySelector('#grid');grid.replaceChildren();
  for(const e of list){
   const article=document.createElement('article');article.className='card'+(!e.selected?' discard':'')+(e.decision==='DESCARTAR'?' discarded-art':'');article.dataset.decision=e.decision;
   const color=e.tint;const rgb=`rgb(${Math.round(color.r*255)},${Math.round(color.g*255)},${Math.round(color.b*255)})`;
   article.innerHTML=`<div class="category">${esc(e.weapon)} / ${esc(e.category)}</div><h2>${esc(e.title)}</h2><div class="decision">${esc(e.decision)}${e.adjustmentApplied?' · AJUSTE REALIZADO':''} · REVISIÓN HUMANA PENDIENTE</div><p class="reason">${esc(e.selected?e.artisticReason:e.reason)}</p><div class="legends"><span>ORIGINAL</span>${e.selected?'<span>VARIANTE EDRATH</span>':''}</div><div class="preview"><a target="_blank" rel="noopener"><img loading="lazy" alt="${esc(e.title)}"></a></div><div class="versions"></div><div class="frames"></div><p class="evidence-note"></p><div class="facts"><span>Escala ×${e.scale.toFixed(2)}</span><span>Emisión ${e.duration.toFixed(2)} s</span><span><i class="swatch" style="background:${rgb}"></i></span></div><p>${esc(e.changes||'Referencia original conservada.')}</p><div class="path">${esc(e.sourcePath)}</div><textarea aria-label="Notas de ${esc(e.title)}" placeholder="Notas de revisión artística…"></textarea>`;
   let frame=200,version='after';const img=article.querySelector('img'),anchor=article.querySelector('.preview a');
   function load(){const url=(version==='before'?e.beforeBase:e.imageBase)+e.id+'-'+frame+'.png';img.src=url;anchor.href=url;article.querySelector('.evidence-note').textContent=version==='before'?'Evidencia previa: contacto a altura de suelo.':e.decision==='DESCARTAR'?'Referencia conservada, sin recomendar para integración.':`Revisión actual. Altura de contacto en la galería: ${e.previewHeight.toFixed(2)} m. Pulsa la imagen para ampliar.`;}
   if(e.selected&&e.decision!=='DESCARTAR')for(const v of ['before','after']){const b=document.createElement('button');b.textContent=v==='before'?'Antes':'Refinado';b.dataset.version=v;if(v==='after')b.classList.add('active');b.onclick=()=>{version=v;article.querySelectorAll('.versions button').forEach(x=>x.classList.toggle('active',x===b));load();};article.querySelector('.versions').append(b);}
   for(const t of e.samples){const b=document.createElement('button');b.textContent=(t/1000).toFixed(2)+' s';if(t===200)b.classList.add('active');b.onclick=()=>{frame=t;article.querySelectorAll('.frames button').forEach(x=>x.classList.toggle('active',x===b));load();};article.querySelector('.frames').append(b);}
   const area=article.querySelector('textarea');area.value=notes[e.id]||'';area.oninput=()=>{notes[e.id]=area.value;localStorage.setItem('edrath-cfx-notes-v1',JSON.stringify(notes));};load();grid.append(article);
  }
  if(!list.length){const p=document.createElement('p');p.textContent='No hay coincidencias. Cambia los filtros para ver otros efectos.';grid.append(p);}
 }
 scope.onchange=category.onchange=weapon.onchange=decision.onchange=search.oninput=renderArt;renderArt();
})();
