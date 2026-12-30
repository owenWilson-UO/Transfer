"""Validate every take, selected WAV, Unity importer and original provenance record."""
from produce import *
recipes=read('Specs/mix.json')
specs=read('Specs/generation.json')
rights=read('Licenses/sources.json')
report=read('Review/measurements.json')
assert set(recipes)==set(report)
for k,entry in rights.items():
    assert k in specs and entry['origin'] and entry['terms']
    assert hashlib.sha256((lab/'Originals'/(k+'.wav')).read_bytes()).hexdigest()==entry['sha256']
for key,r in recipes.items():
    filename=key+'.wav'
    p=lab/'Candidates'/filename
    assert all(a[0] in rights for a in r['layers'])
    assert report[key]['dBTP']<-.9 and report[key]['crestDB']>3,key
    with wave.open(str(p)) as w:
        assert w.getparams()[:3]==(2,2,sr)
        a=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float).reshape(-1,2)
        assert 0 < np.max(abs(a)) < 32767
        if r.get('crossfade'):
            assert np.max(abs(a[-1]-a[0]))<=np.percentile(abs(np.diff(a,axis=0)),99.99)*1.5+1,key
        else:
            assert not a[0].any() and not a[-1].any(),key
    if r['publish']:
        assert (lab/'Selected'/filename).read_bytes()==p.read_bytes()==(out/filename).read_bytes(),key
        meta=(out/(filename+'.meta')).read_text()
        lt=2 if key in ('InsideGlass','OpenCircuit') else 1 if key in ('Facility','Ventilation','Circulation') else 0
        assert f'loadType: {lt}' in meta and 'forceToMono: 0' in meta,key
assert set(p.stem for p in out.glob('*.wav'))=={k for k,v in recipes.items() if v['publish']}
print(len(specs),'sources,',len(recipes),'candidates,',sum(r['publish'] for r in recipes.values()),'published. Verification passed.')
