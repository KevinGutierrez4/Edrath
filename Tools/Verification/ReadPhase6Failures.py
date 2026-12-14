import pathlib,xml.etree.ElementTree as ET,json,sys
root=pathlib.Path(__file__).resolve().parents[2];p=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'/(sys.argv[1]+'.xml')
for c in ET.parse(p).getroot().iter('test-case'):
    if c.get('result')!='Failed':continue
    print(c.get('fullname'));print((c.findtext('failure/message') or '')[:1300]);print((c.findtext('failure/stack-trace') or '')[:450])
