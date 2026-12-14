"""F8 documentary audit and reversible geography G1. Never writes Unity source/assets/settings."""
import pathlib,json,hashlib,datetime,shutil,re,math,random,html,sys
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/ProposalG1';V=D/'WorldMapReview'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def dump(p,v):p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf-8')
def utc():return datetime.datetime.now(datetime.timezone.utc).isoformat()
def esc(v):return html.escape(str(v),quote=True)
if sys.argv[1]=='audit':
    assert not D.exists(),'Keep earlier F8 work; inspect before updating'
    E.mkdir(parents=True);V.mkdir()
    b=R/'.phase-backups/Phase8AuditBefore_20261116_01';assert not b.exists();b.mkdir()
    rel='Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md';target=b/rel;target.parent.mkdir(parents=True);shutil.copy2(R/rel,target)
    dump(b/'Manifest.json',dict(utc=utc(),files=[dict(path=rel,sha256=sha(R/rel))],verified=sha(R/rel)==sha(target),scope='Documentary audit only; no Unity content changes authorized before geography gate.'))
    originals=[pathlib.Path('C:/Users/Kevin/.codex/attachments')/ident/'Pasted text.txt' for ident in ['7c966ae4-7759-4300-aab0-c52a5d725ca8','eaa1eea5-953c-40f5-87bd-6eed78630136']]
    assert sha(originals[0])==sha(originals[1]);shutil.copy2(originals[0],D/'SourceInstruction.original.txt')
    inputs=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md',
      'Docs/Checklists/Sources/Checklist_Maestro_Definitivo_20261108.original.txt','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt',
      'Docs/DevelopmentRoadmap/ToolsLibrary/SkillsCatalog.md','Docs/DevelopmentRoadmap/ToolsLibrary/PhaseToolsMatrix.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',
      'Docs/Phase4/Phase4CloseoutReport.md','Docs/Phase5/Phase5ImplementationReport.md','Docs/Phase6/Phase6ImplementationReport.md',
      'Docs/Phase7/Phase7ImplementationReport.md','Docs/Phase7/InitialAuditAndPlan.md','Docs/Phase7/Evidence/20261116-01/FinalCheckpoint.json']
    source={p.relative_to(R).as_posix():sha(p) for folder in ['Assets','Packages','ProjectSettings'] for p in (R/folder).rglob('*') if p.is_file()}
    dump(E/'ProtectedUnitySource.json',source)
    old=json.loads((R/'Docs/Phase7/Evidence/20261116-01/FinalCheckpoint.json').read_text(encoding='utf-8'))
    protected=[v for v in old['files'] if v['path'].startswith(('Assets/','Packages/','ProjectSettings/'))]
    differences=[v['path'] for v in protected if source.get(v['path'])!=v['sha256']]
    receipt=dict(utc=utc(),instructionHashes=[dict(path=str(p),sha256=sha(p)) for p in originals],
      documents=[dict(path=p,sha256=sha(R/p)) for p in inputs],sourceFiles=len(source),
      phase7DeltaFilesChecked=len(protected),phase7DeltaDifferences=differences,
      scenes=sorted(p.name for p in (R/'Assets/Scenes').glob('*.unity')),
      findings=['No world/region atlas or exploration registry found in project game scripts/assets; input action maps and regional inventory materials are different systems.',
      'GDD8.5 fixes16 dungeon names; GDD8.6 fixes progression and guardian+core regional unlock, not exact geographic coordinates.',
      'CurrentTaskState/master still describe older F5/F6 status. Explicit F8 request authorizes current audit without rewriting or closing earlier phases.',
      'F7 reference and final build05 exist; prior actual test evidence is historical for this audit, not a new Unity execution.'],
      noUnityTestsExecuted=True,noGameChanges=True,geographyApproved=False)
    dump(E/'InitialAuditReceipt.json',receipt);assert not differences,differences
    print(json.dumps(dict(sourceFiles=len(source),phase7DeltaChecked=len(protected),differences=differences)),flush=True)
elif sys.argv[1] in ['proposal','proposal-revision']:
    assert E.is_dir()
    if sys.argv[1]=='proposal':assert not (V/'index.html').exists()
    else:assert (R/'.phase-backups/Phase8ProposalG1BeforeLabelFix_20261116_01/Manifest.json').is_file() and not (E/'ProposalRevision2.json').exists()
    text=(R/'Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt').read_text(encoding='utf-8-sig')
    section=text.split('8.5. Estructura completa de las 16 mazmorras')[1].split('8.6.')[0]
    names=[m.group(1).strip() for m in re.finditer(r'^\d\. (.+?)(?: \(mazmorra principal\))?\. ',section,re.M)]
    assert len(names)==16,names
    ids=['veldrath','nivoria','xalkora','ignaroth'];titles=['Veldrath','Nivoria','Xal’Kora','Ignaroth'];sub=['Bosque Marchito','Antártida Eterna','Jungla Devoradora','Reino de las Cenizas']
    positions=[[(.23,.26),(.30,.63),(.72,.46),(.63,.81)],[(.22,.30),(.46,.76),(.72,.40),(.65,.73)],[(.24,.70),(.72,.65),(.33,.35),(.60,.24)],[(.21,.25),(.63,.32),(.34,.62),(.67,.78)]]
    colors=[['#445a42','#192f2a','#9eb178','#789b97'],['#b4c9cb','#486676','#f0f0df','#8bc2ce'],['#416e4a','#153b37','#b2bd60','#59a69b'],['#63483d','#201f28','#be7d4d','#eb8b38']]
    regions=[]
    for i,key in enumerate(ids):
        regions.append(dict(id=key,name=titles[i],biome=sub[i],levels=[i*10+1,i*10+10],
          worldQuadrant=['NW','NE','SW','SE'][i],coastSeed=200+i,
          dungeons=[dict(id=f'{key}.dungeon.{j+1}',name=names[i*4+j],order=j+1,principal=j==3,proposedUV=list(positions[i][j])) for j in range(4)]))
    data=dict(id='G1',status='PROPOSED_NOT_APPROVED',schema='document-only',
      coordinateConvention='u east,v north; normalized0..1 per region; no canonical distance/scale',regions=regions,
      placement='VeldrathNW,NivoriaNE,XalKoraSW,IgnarothSE, based on the four-panel reference; world compass/hemispheres are proposed, not canon.',
      waterways='Unlabelled proposed coast/relief/water geometry only; no named sea, city or extra dungeon.',
      progression='GDD8.6:1→2→3→4; next continent requires principal guardian completion and regional core. No physical intercontinental travel route is asserted.',
      reference7=dict(proposedUV=[.24,.36],scope='Proposed cartographic insertion in southwest Veldrath; exact physical-to-cartographic scale and placement pending approval.'))
    dump(D/'GeographicProposalG1.json',data)
    def svg_head(title):
        return f'''<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="1000" viewBox="0 0 1600 1000"><title>{esc(title)} · propuesta G1 no integrada</title><defs><radialGradient id="sea"><stop stop-color="#233d43"/><stop offset="1" stop-color="#0a171e"/></radialGradient><linearGradient id="rim"><stop stop-color="#bc9a5c"/><stop offset=".5" stop-color="#544c3b"/><stop offset="1" stop-color="#a98b57"/></linearGradient><filter id="shadow"><feDropShadow dx="4" dy="6" stdDeviation="7" flood-opacity=".65"/></filter><pattern id="grid" width="100" height="100" patternUnits="userSpaceOnUse"><path d="M100 0H0V100" fill="none" stroke="#b2bd9c" stroke-opacity=".07"/></pattern></defs><rect width="1600" height="1000" fill="#0b1117"/><rect x="16" y="16" width="1568" height="968" rx="14" fill="url(#sea)" stroke="url(#rim)" stroke-width="5"/><rect x="29" y="29" width="1542" height="942" rx="8" fill="url(#grid)" stroke="#856f48"/><text x="800" y="78" fill="#e5d7b4" font-family="Georgia,serif" font-size="38" text-anchor="middle">{esc(title)}</text><text x="800" y="115" fill="#b9c3b3" font-family="Georgia,serif" font-size="19" text-anchor="middle">EDRATH · EL ÚLTIMO MANDATO</text><g fill="none" stroke="#b39058" stroke-width="2">'''+''.join(f'<path d="M{x} {y+40}Q{x+5} {y+5} {x+40} {y}M{x} {y+22}Q{x+8} {y+8} {x+22} {y}"/>' for x,y in [(39,38),(1519,38),(39,913),(1519,913)])+'''</g><text x="800" y="953" text-anchor="middle" fill="#d4b376" font-size="18" font-family="sans-serif">PROPUESTA G1 · POR APROBAR · DOCUMENTO VISUAL, NO CAPTURA DE UNITY</text>'''
    def land(i,x,y,w,h,markers=True):
        rng=random.Random(200+i);c=colors[i];points=[]
        for k in range(48):
            a=2*math.pi*k/48;rad=.40+.035*math.sin(3*a+i)+.045*math.cos(5*a+i*2)+rng.uniform(-.022,.022)
            points.append((x+w*(.5+rad*math.cos(a)),y+h*(.5+rad*math.sin(a))))
        coords=' '.join(f'{a:.1f},{b:.1f}' for a,b in points);clip=f'land{i}';s=f'<defs><clipPath id="{clip}"><polygon points="{coords}"/></clipPath></defs>'
        s+=f'<polygon points="{coords}" fill="none" stroke="#7eaaa1" stroke-opacity=".2" stroke-width="22"/><polygon points="{coords}" fill="{c[0]}" stroke="#b5b18b" stroke-width="2" filter="url(#shadow)"/><g clip-path="url(#{clip})">'
        for k in range(36):
            cx=x+rng.random()*w;cy=y+rng.random()*h;r=w*rng.uniform(.03,.16)
            s+=f'<ellipse cx="{cx:.1f}" cy="{cy:.1f}" rx="{r:.1f}" ry="{r*.6:.1f}" fill="{c[1]}" opacity=".12"/>'
        for k in range(6):
            yy=y+h*(.18+k*.12);s+=f'<path d="M{x} {yy}Q{x+w*.25} {yy-h*.13} {x+w*.55} {yy}T{x+w} {yy-h*.09}" stroke="{c[2]}" fill="none" opacity=".13"/>'
        river=f'M{x+w*.65} {y+h*.02} C{x+w*.52} {y+h*.23} {x+w*.75} {y+h*.29} {x+w*.5} {y+h*.49} S{x+w*.4} {y+h*.76} {x+w*.45} {y+h}'
        if i!=3:
            s+=f'<path d="{river}" fill="none" stroke="{c[1]}" stroke-width="{w*.018}"/><path d="{river}" fill="none" stroke="{c[3]}" stroke-width="{w*.010}"/>'
        count=[290,150,330,140][i]
        for k in range(count):
            u=rng.uniform(.05,.95);v=rng.uniform(.1,.94);px=x+w*u;py=y+h*v;sz=w*rng.uniform(.008,.021)
            if i==1 and v<.48 or i==3:
                height=sz*2.8;s+=f'<path d="M{px-sz} {py}L{px} {py-height}L{px+sz} {py}Z" fill="{c[1]}" stroke="{c[2]}" stroke-width=".6"/>'
                if i==1:s+=f'<path d="M{px-sz*.45} {py-height*.5}L{px} {py-height}L{px+sz*.46} {py-height*.48}L{px} {py-height*.63}Z" fill="{c[2]}"/>'
            elif i==0:
                s+=f'<path d="M{px} {py}l{-sz*.15} {-sz*2.2}m{sz*.1} {sz*.7}l{-sz} {-sz*.65}m{sz*.9} {sz*.2}l{sz*.9} {-sz*.7}" stroke="#28372a" stroke-width="{sz*.24}" fill="none"/>'
            else:
                s+=f'<ellipse cx="{px}" cy="{py-sz}" rx="{sz}" ry="{sz*.7}" fill="{c[1]}" stroke="{c[2]}" stroke-opacity=".5" stroke-width=".8"/><path d="M{px} {py-sz*.7}v{sz}" stroke="{c[2]}" stroke-width="1"/>'
        if i==3:
            vx=x+w*.67;vy=y+h*.22;s+=f'<path d="M{vx-w*.14} {vy+h*.18}L{vx-w*.025} {vy-h*.045}L{vx+w*.025} {vy-h*.045}L{vx+w*.15} {vy+h*.18}Z" fill="#292a30" stroke="#97816a" stroke-width="2"/>'
            for dx in [-.25,.05,.23]:
                s+=f'<path d="M{vx} {vy}Q{vx+w*dx} {vy+h*.24} {vx+w*dx*.8} {vy+h*.5}T{vx+w*dx*1.5} {y+h}" fill="none" stroke="#963f2b" stroke-width="{w*.016}"/><path d="M{vx} {vy}Q{vx+w*dx} {vy+h*.24} {vx+w*dx*.8} {vy+h*.5}T{vx+w*dx*1.5} {y+h}" fill="none" stroke="#ed9a3b" stroke-width="{w*.005}"/>'
            s+=f'<ellipse cx="{vx}" cy="{vy}" rx="{w*.025}" ry="{h*.012}" fill="#f5bb58"/>'
        # Proposed main route and branch: documentation, not traversal or shipping.
        route=[(x+w*u,y+h*(1-v)) for u,v in positions[i]]
        s+=f'<polyline points="'+(' '.join(f'{a},{b}' for a,b in route))+f'" fill="none" stroke="#111e20" stroke-width="{max(5,w*.009)}"/><polyline points="'+(' '.join(f'{a},{b}' for a,b in route))+'" fill="none" stroke="#d6bd7f" stroke-width="2.6" stroke-dasharray="9 6"/>'
        s+='</g>'
        if markers:
            for j,(a,b) in enumerate(route):
                col='#e9be60' if j==3 else '#e2dfc3';s+=f'<circle cx="{a}" cy="{b}" r="19" fill="#152528" stroke="{col}" stroke-width="2"/><path d="M{a-7} {b+6}v-11h14v11m-10 0v-6h6v6" stroke="{col}" fill="none" stroke-width="2"/><text x="{a+24}" y="{b+7}" font-family="Georgia,serif" font-size="22" fill="{col}">D{j+1}</text>'
        return s
    world=svg_head('Atlas del mundo · distribución propuesta')
    for i in range(4):
        x=90+(i%2)*760;y=145+(i//2)*378
        world+=land(i,x,y,700,330,True)
        world+=f'<rect x="{x+150}" y="{y+292}" width="400" height="58" rx="5" fill="#171e1e" stroke="#a78c59"/><text x="{x+350}" y="{y+316}" text-anchor="middle" font-size="25" font-family="Georgia,serif" fill="#e1d4ae">{esc(titles[i])} · {i*10+1}–{i*10+10}</text><text x="{x+350}" y="{y+339}" text-anchor="middle" font-size="17" font-family="Georgia,serif" fill="#b7c1a7">{esc(sub[i])}</text>'
    world+='<text x="800" y="916" text-anchor="middle" fill="#bdc9bd" font-family="sans-serif" font-size="18">La posición relativa se propone; las conexiones de progresión no representan barcos, puentes ni viaje rápido.</text></svg>'
    (V/'World-G1.svg').write_text(world,encoding='utf-8')
    for i in range(4):
        s=svg_head(titles[i]+' · '+sub[i]);s+=land(i,48,150,1020,738)
        s+='<rect x="1100" y="161" width="433" height="736" rx="8" fill="#0e1b20" stroke="#88794f"/>'
        s+=f'<text x="1130" y="207" fill="#dfcca2" font-size="26" font-family="Georgia,serif">Nivel recomendado {i*10+1}–{i*10+10}</text><text x="1130" y="250" fill="#9eafa4" font-size="18" font-family="sans-serif">CUATRO MAZMORRAS · GDD §8.5</text>'
        for j,name in enumerate(names[i*4:i*4+4]):
            words=name.split();lines=['']
            for word in words:
                if len(lines[-1]+' '+word)>28:lines.append(word)
                else:lines[-1]=(lines[-1]+' '+word).strip()
            yy=294+j*104;s+=f'<text x="1130" y="{yy}" fill="{colors[i][2]}" font-size="20" font-family="sans-serif">D{j+1}'+(' · PRINCIPAL' if j==3 else '')+'</text>'
            for line,nm in enumerate(lines):s+=f'<text x="1130" y="{yy+29+line*24}" fill="#e0dfc9" font-size="22" font-family="Georgia,serif">{esc(nm)}</text>'
        s+='<path d="M1140 787h70" stroke="#d6bd7f" stroke-width="3" stroke-dasharray="9 6"/><text x="1220" y="793" fill="#b8c3b2" font-size="17" font-family="sans-serif">Trazado propuesto</text><text x="1130" y="836" fill="#b8c3b2" font-size="17" font-family="sans-serif">N ↑ · esquema sin escala canónica</text><text x="1130" y="865" fill="#c3a574" font-size="16" font-family="sans-serif">No son accesos jugables existentes.</text>'
        if i==0:
            s+='<circle cx="292.8" cy="622.32" r="11" fill="#72c2cd" stroke="#e2f9ed" stroke-width="2"/><text x="312" y="630" font-size="18" font-family="sans-serif" fill="#d9eee8">Inserción F7 propuesta</text>'
        s+='</svg>';(V/(ids[i]+'-G1.svg')).write_text(s,encoding='utf-8')
    items=[('world','Mundo','World-G1.svg')]+[(ids[i],titles[i],ids[i]+'-G1.svg') for i in range(4)]
    nav=''.join(f'<button data-map="{key}">{esc(label)}</button>' for key,label,_ in items)
    sections=''.join(f'<section id="{key}" hidden><a href="{file}"><img src="{file}" alt="{esc(label)}: propuesta G1 no integrada en Unity"></a></section>' for key,label,file in items)
    page='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Edrath · propuesta geográfica G1</title><style>body{margin:0;background:#0b1118;color:#e6dfcd;font:17px Georgia,serif}main{max-width:1600px;margin:auto;padding:18px}h1{font-size:30px}.notice{border-left:4px solid #b6a16e;background:#1d2c2e;padding:16px;line-height:1.55}a{color:#a7cbd1}nav{display:flex;gap:12px;flex-wrap:wrap;margin:18px 0}button{border:1px solid #9d895a;background:#1e3331;color:#e5ddc2;padding:12px 22px;cursor:pointer;font:18px Georgia,serif}button[aria-current=true]{background:#594d32}img{width:100%;height:auto}p,li{line-height:1.6}table{border-collapse:collapse;width:100%}td,th{padding:12px;border:1px solid #475b55;text-align:left}section{margin:0}</style><main><h1>Edrath · propuesta cartográfica G1</h1><p class="notice"><b>Pendiente de aprobación geográfica.</b> Estos cinco diagramas se crearon para decidir costas, posiciones y trazados. Son documentos SVG propios, no capturas de Unity ni pruebas de un sistema implementado. Los nombres/niveles/16 mazmorras proceden del GDD; su posición se propone. <a href="../Phase8WorldMapExplorationReport.md">Auditoría, límites y plan</a> · <a href="../GeographicProposalG1.json">Coordenadas propuestas</a>.</p><nav>'''+nav+'''</nav>'''+sections+'''<h2>Qué propone G1</h2><ul><li>Veldrath al noroeste; Nivoria al noreste; Xal’Kora al suroeste; Ignaroth al sureste. Es una propuesta de posición relativa, sin hemisferios ni distancias canónicas.</li><li>Cuatro siluetas y relieves distintos: bosque de raíces, glaciar montañoso, cuenca selvática y caldera volcánica. Las costas y aguas dibujadas requieren aprobación; no se añaden ciudades ni topónimos.</li><li>Cuatro posiciones D1–D4 por región. Los trazados dorados proponen el orden regional1→2→3→4; no definen interiores ni medios de viaje entre continentes.</li><li>La referencia F7 se propone en el suroeste de Veldrath. Sigue siendo el único tramo físico continental existente.</li></ul><h2>Qué no se da por hecho</h2><p>Las imágenes adjuntas contienen nombres de otros mapas, edificios y geografía ilustrativa; no se incorporan al canon. La cuadrícula2×2 de la referencia puede ser una composición de interfaz, no una posición mundial obligatoria: por eso se solicita aprobar G1 antes de integrarla.</p><p>Los marcadores visibles revelan posiciones solo para revisar esta propuesta. Todavía no existe descubrimiento, desbloqueo, zoom, desplazamiento, guardado o viaje de mapa en Unity. La aprobación geográfica no convierte una región en contenido jugable ni cierra Fase7/8.</p><p><a href="../GeographicProposalG1.md">Listado de las16 ubicaciones y decisiones</a> · <a href="../Evidence/ProposalG1/InitialAuditReceipt.json">Acta documental</a></p></main><script>const buttons=[...document.querySelectorAll('button[data-map]')];function show(key){if(!buttons.some(b=>b.dataset.map===key))key='world';for(const b of buttons){const on=b.dataset.map===key;document.getElementById(b.dataset.map).hidden=!on;b.setAttribute('aria-current',String(on));}}for(const b of buttons)b.onclick=()=>show(b.dataset.map);show(new URLSearchParams(location.search).get('region')||'world');</script></html>'''
    (V/'index.html').write_text(page,encoding='utf-8')
    if sys.argv[1]=='proposal-revision':dump(E/'ProposalRevision2.json',dict(utc=utc(),changes=['Markers render above the coastline clip so symbols near shore remain complete.','F7 insertion moved to(.24,.36) inside southwest Veldrath instead of the coastal edge; remains proposed.'],backup='.phase-backups/Phase8ProposalG1BeforeLabelFix_20261116_01/Manifest.json',gameChanges=False))
    print('G1: five documentary SVGs and HTML viewer. No Unity implementation.',flush=True)
else:raise ValueError(sys.argv[1])
