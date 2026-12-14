"""Validate and rasterize documentary SVGs with the installed headless browser. Not Unity QA."""
import pathlib,json,sys,xml.etree.ElementTree as ET,subprocess,datetime,shutil,hashlib
R=pathlib.Path(__file__).resolve().parents[2];D=R/'Docs/Phase8';E=D/'Evidence/ProposalG1';V=D/'WorldMapReview'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def dump(p,d):
    assert not p.exists(),str(p)
    p.write_text(json.dumps(d,indent=2,ensure_ascii=False),encoding='utf-8')
def inside(x,y,poly):
    odd=False
    for (ax,ay),(bx,by) in zip(poly,poly[1:]+poly[:1]):
        if (ay>y)!=(by>y) and x<(bx-ax)*(y-ay)/(by-ay)+ax:odd=not odd
    return odd
if sys.argv[1]=='check':
    data=json.loads((D/'GeographicProposalG1.json').read_text(encoding='utf-8'));rows=[];reference7=None
    for region in data['regions']:
        root=ET.parse(V/(region['id']+'-G1.svg')).getroot();first=root.find('{http://www.w3.org/2000/svg}polygon')
        poly=[tuple(map(float,p.split(','))) for p in first.attrib['points'].split()]
        if region['id']=='veldrath':
            u,v=data['reference7']['proposedUV'];reference7=inside(48+1020*u,150+738*(1-v),poly)
        for dungeon in region['dungeons']:
            u,v=dungeon['proposedUV'];x,y=48+1020*u,150+738*(1-v)
            rows.append(dict(id=dungeon['id'],name=dungeon['name'],insideProposedLand=inside(x,y,poly)))
    files=list(V.glob('*.svg'));[ET.parse(p) for p in files]
    dump(E/('ProposalGeometryCheck'+('-'+sys.argv[2] if len(sys.argv)>2 else '')+'.json'),dict(scope='Documentary geometry only; not game route traversability',svgFiles=len(files),dungeons=rows,reference7InsideProposedLand=reference7))
    print(json.dumps(dict(svgFiles=len(files),dungeons=len(rows),outside=[r for r in rows if not r['insideProposedLand']])),flush=True)
elif sys.argv[1]=='backup-draft':
    label=sys.argv[2] if len(sys.argv)>2 else 'Phase8ProposalG1Draft_20261116_01';assert label.isidentifier()
    folder=R/'.phase-backups'/label;assert not folder.exists();folder.mkdir()
    files=list(V.glob('*'))+list(E.glob('*.png'))+list(D.glob('*.md'))+[D/'GeographicProposalG1.json',R/'Tools/Verification/PreparePhase8Proposal.py'];rows=[]
    for p in files:
        if not p.is_file():continue
        target=folder/p.relative_to(R);target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target);assert sha(p)==sha(target)
        rows.append(dict(path=p.relative_to(R).as_posix(),sha256=sha(p)))
    dump(folder/'Manifest.json',dict(files=rows,verified=True));print('Draft preserved:',len(rows),flush=True)
elif sys.argv[1]=='render':
    browser=pathlib.Path('C:/Program Files/Google/Chrome/Application/chrome.exe');assert browser.is_file()
    rows=[]
    output=E/sys.argv[2] if len(sys.argv)>2 else E
    if len(sys.argv)>2:assert sys.argv[2].isidentifier();output.mkdir()
    for p in sorted(V.glob('*.svg')):
        profile=R/'Temp'/('Phase8ProposalChrome-'+output.name+'-'+p.stem)
        png=output/(p.stem+'.png');log=output/(p.stem+'.browser.log');assert not png.exists() and not log.exists()
        cmd=[str(browser),'--headless=new','--disable-gpu','--disable-background-networking','--disable-extensions','--no-first-run','--no-default-browser-check','--no-pings','--hide-scrollbars','--window-size=1600,1000','--force-device-scale-factor=1','--run-all-compositor-stages-before-draw','--virtual-time-budget=1000','--user-data-dir='+str(profile),'--screenshot='+str(png),p.as_uri()]
        with log.open('w',encoding='utf-8') as f:code=subprocess.run(cmd,cwd=R,stdout=f,stderr=subprocess.STDOUT,timeout=90).returncode
        assert code==0 and png.is_file() and png.read_bytes().startswith(b'\x89PNG\r\n\x1a\n'),(p,code)
        rows.append(dict(svg=p.relative_to(R).as_posix(),png=png.relative_to(R).as_posix(),exitCode=code,sha256=sha(png)))
        print(p.stem,'rendered',flush=True)
    dump(output/'ProposalRendering.json',dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),scope='Headless browser rasterization of documentary SVG; not Unity rendering or gameplay evidence',files=rows))
else:raise ValueError(sys.argv[1])
