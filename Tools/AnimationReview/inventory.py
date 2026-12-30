"""Inventory animation assets and controller links without opening or saving any source."""
from pathlib import Path
from collections import Counter
import re,csv,hashlib,json

out=Path('Logs/TransferReview/Audit')
out.mkdir(exist_ok=True,parents=True)
files=[x for x in Path('Assets').rglob('*') if x.is_file() and 'TransferProbe' not in x.parts]
paths={}
for x in files:
    if x.suffix!='.meta': continue
    with x.open('rb') as f: match=re.search(rb'^guid: (\w+)',f.read(300),re.M)
    if match: paths[match[1].decode()]=x.with_suffix('').as_posix()
def field(key,text):
    m=re.search(r'^\s*'+key+r':\s*([^\r\n]+)',text,re.M)
    return m[1].strip() if m else ''
def digest(x):return hashlib.sha256(x.read_bytes()).hexdigest()
counts=Counter()
with (out/'assets.csv').open('w',newline='',encoding='utf-8') as f,(out/'links.csv').open('w',newline='',encoding='utf-8') as links:
    writer=csv.writer(f)
    writer.writerow(['path','guid','type','fps','seconds','events','animationType','avatarSetup','fileScale','sourceSHA256','metaSHA256'])
    edges=csv.writer(links)
    edges.writerow(['asset','state or property','target','fileID'])
    for x in sorted(files):
        suffix=x.suffix.lower()
        if suffix not in {'.anim','.fbx','.blend','.controller','.overridecontroller','.avatar','.dae','.bvh','.gltf','.glb','.mask','.playable'} and x.name!='PlayerAndCam.prefab':continue
        counts[suffix]+=1
        meta=Path(str(x)+'.meta')
        m=meta.read_text(encoding='utf8',errors='replace') if meta.exists() else ''
        text=x.read_text(encoding='utf8',errors='replace') if suffix in ('.anim','.controller','.prefab','.overridecontroller') else m
        writer.writerow([x.as_posix(),field('guid',m),suffix,field('m_SampleRate',text),field('m_StopTime',text),
            ' | '.join(re.findall(r'functionName: (.+)',text)),field('animationType',m),field('avatarSetup',m),
            field('globalScale',m),digest(x),digest(meta) if m else ''])
        state=''
        for line in text.splitlines():
            if line.startswith('  m_Name: '): state=line.split(': ',1)[1]
            ref=re.search(r'(m_Motion|m_Avatar|m_Controller|m_SourcePrefab|m_OriginalClip|m_OverrideClip): .fileID: (-?\d+), guid: (\w+)',line)
            if ref: edges.writerow([x.as_posix(),state if ref[1]=='m_Motion' else ref[1],paths.get(ref[3],ref[3]),ref[2]])
print(dict(counts))
print('Controller references saved to',out)

