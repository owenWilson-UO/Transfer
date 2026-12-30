"""Find useful cuts in the original recordings. Times in seconds."""
import wave
from pathlib import Path
import numpy as np

for p in sorted((Path(__file__).resolve().parents[2]/'AudioProduction/Originals').glob('*.wav')):
    with wave.open(str(p)) as f:
        sr=f.getframerate()
        x=np.frombuffer(f.readframes(f.getnframes()),'<i2').astype(float).reshape(-1,f.getnchannels())/32768
    peak=np.abs(x).max()
    block=sr//100
    amps=np.abs(x[:len(x)//block*block]).reshape(len(x)//block,-1).max(1)
    hits=np.where(amps>peak*.055)[0]
    segments=np.split(hits,np.where(np.diff(hits)>8)[0]+1)
    print(p.stem,round(peak,3),'peak',round(x.std(),4),'rms')
    for seg in segments[:14]:
        if len(seg):
            print('  %.2f-%.2f peak %.2f @%.2f'%(seg[0]/100,(seg[-1]+1)/100,amps[seg].max(),seg[amps[seg].argmax()]/100))
