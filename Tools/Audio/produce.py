"""Transfer offline editor. No synthesized sources. Render recipes from authorized recordings."""
import argparse, hashlib, json, math, os, re, shutil, subprocess, wave
from pathlib import Path
import numpy as np

root=Path(__file__).resolve().parents[2]
lab=root/'AudioProduction'
out=root/'Assets/Lab/Resources/ControlAudio'
sr=48000
ffmpeg=os.getenv('TRANSFER_FFMPEG') or shutil.which('ffmpeg') or next(
    root.glob('Logs/AnimationLab/unity/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg*.exe'),None)
if not ffmpeg:
    import imageio_ffmpeg
    ffmpeg=imageio_ffmpeg.get_ffmpeg_exe()
def read(name): return json.loads((lab/name).read_text(encoding='utf-8-sig'))
def amp(db): return 10**(db/20)
def db(x): return round(20*math.log10(max(x,1e-9)),2)
def frames(s): return round(s*sr)
def write(path,x):
    path.parent.mkdir(parents=True,exist_ok=True)
    assert np.isfinite(x).all() and 0 < np.max(abs(x)) < 1, path
    with wave.open(str(path),'wb') as f:
        f.setparams((2,2,sr,len(x),'NONE',''))
        f.writeframes(np.rint(x*32767).astype('<i2').tobytes())
def run(args,data=None):
    return subprocess.run([str(ffmpeg),'-hide_banner','-nostdin',*args],input=data,
                          capture_output=True,check=True)
raw=['-f','f32le','-ar',str(sr),'-ac','2']
def process(x,filters):
    if not filters: return x
    p=run(['-v','error',*raw,'-i','-', '-af',filters,*raw,'-'],x.astype('<f4').tobytes())
    return np.frombuffer(p.stdout,'<f4').reshape(-1,2).copy()
def cut(layer):
    source,start,end,rate,offset,gain,*options=layer
    path=lab/'Originals'/(source+'.wav')
    if source not in rights or hashlib.sha256(path.read_bytes()).hexdigest()!=rights[source]['sha256']:
        raise ValueError('Source missing from verified ledger: '+source)
    args=['-v','error','-ss',str(start),'-t',str(end-start),'-i',str(path)]
    fx=['asetrate='+str(round(sr*abs(rate))),'aresample=48000']
    if rate<0: fx.append('areverse')
    fx.extend(options)
    a=run([*args,'-af','aresample=48000,'+','.join(fx),*raw,'-'])
    x=np.frombuffer(a.stdout,'<f4').reshape(-1,2).copy()
    n=min(len(x)//3,frames(.002))
    x[:n]*=np.linspace(0,1,n)[:,None]
    n=min(len(x)//4,frames(.045))
    x[-n:]*=np.linspace(1,0,n)[:,None]
    return frames(offset),x*(amp(gain)/np.max(abs(x)))
def loop(x,seconds):
    # Move the join into continuous material. The outside samples become neighbours.
    n=frames(seconds)
    if not n:return x
    if 2*n>=len(x):raise ValueError("Insufficient handles for loop")
    t=np.linspace(0,np.pi/2,n)[:,None]
    blend=x[-n:]*np.cos(t)+x[:n]*np.sin(t)
    return np.concatenate([x[n:-n],blend]).astype('f')
def analyse(path,x):
    scan=run(['-i',str(path),'-af','ebur128=peak=true','-f','null','-']).stderr.decode(errors='replace').split('Summary:')[-1]
    def number(pattern):return float(re.search(pattern,scan)[1])
    # Short UI contacts may be below the 400 ms integrated gate.
    lufs=number(r'I:\s+([-\d.]+)')
    peak=number(r'Peak:\s+([-\d.]+)')
    n=min(len(x),sr*4)
    frame=x[:n]*np.hanning(n)[:,None]
    energy=(abs(np.fft.rfft(frame,axis=0))**2).sum(axis=1)
    hz=np.fft.rfftfreq(n,1/sr)
    bands=[round(float(100*energy[(hz>=a)&(hz<b)].sum()/energy.sum()),2)
           for a,b in [(0,160),(160,4000),(4000,24001)]]
    if peak>-.9:raise ValueError('Insufficient headroom: '+str(path))
    return dict(seconds=round(len(x)/sr,4),dBTP=peak,LUFS=lufs if lufs>-70 else None,
                rmsDB=db(x.std()),crestDB=db(abs(x).max()/x.std()),bandPercent=bands,
                seamJump=float(np.max(abs(x[-1]-x[0]))))
def render(name,r):
    parts=[cut(layer) for layer in r['layers']]
    x=np.zeros((max(i+len(y) for i,y in parts),2),'f')
    for k,(i,y) in enumerate(parts):
        x[i:i+len(y)]+=y
        if len(parts)>1:
            write(lab/'Processed'/name/f'{k:02d}-{r["layers"][k][0]}.wav',np.pad(y,((i,0),(0,0))))
    x*=.8/abs(x).max()
    x=process(x,profiles[r['profile']])
    x=loop(x,r.get('crossfade',0))
    scale=amp(r['peak'])/abs(x).max()
    if 'rms' in r:scale=min(scale,amp(r['rms'])/x.std())
    x*=scale
    if not r.get('crossfade'):
        x[:24]*=np.linspace(0,1,24)[:,None]
        x[-240:]*=np.linspace(1,0,240)[:,None]
    path=lab/'Candidates'/(name+'.wav')
    write(path,x)
    result=analyse(path,x)
    if r.get('crossfade') and result['seamJump']>np.percentile(abs(np.diff(x,axis=0)),99.99)*1.5:
        raise ValueError('Inspect seam '+name)
    return result
if __name__=='__main__':
    ap=argparse.ArgumentParser()
    ap.add_argument('--publish',action='store_true')
    ap.add_argument('names',nargs='*')
    args=ap.parse_args()
    rights=read('Licenses/sources.json')
    profiles=read('Profiles/master.json')
    recipes=read('Specs/mix.json')
    report=read('Review/measurements.json') if args.names and (lab/'Review/measurements.json').exists() else {}
    for name in args.names or recipes:
        recipe=recipes[name]
        report[name]=render(name,recipe)
        print(name,report[name]['seconds'],report[name]['dBTP'],report[name]['LUFS'],flush=True)
        if args.publish and recipe.get('publish'):
            selected=lab/'Selected'/(name+'.wav')
            selected.parent.mkdir(exist_ok=True)
            shutil.copyfile(lab/'Candidates'/selected.name,selected)
            out.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(selected,out/selected.name)
    (lab/'Review/measurements.json').write_text(json.dumps(report,indent=2)+'\n')
