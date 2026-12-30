"""Prepare short, non-looping one shots from the project's effects. Standard Python."""
from pathlib import Path
import wave
import math
from array import array

assets = Path(__file__).resolve().parents[1] / "Assets"
target = assets / "Lab/Resources/Cues"
target.mkdir(parents=True,exist_ok=True)

def edit(name,path,length,gain,fade,cutoff):
    with wave.open(str(assets/path),"rb") as f:
        rate = f.getframerate()
        channels = f.getnchannels()
        size = f.getsampwidth()
        samples = f.readframes(f.getnframes())
    source = [int.from_bytes(samples[i:i+size],"little",signed=True)
              for i in range(0,len(samples),size)]
    mono = [sum(source[i:i+channels])/channels for i in range(0,len(source),channels)]
    threshold = max(map(abs,mono))*.032
    start = max(0,next(i for i,x in enumerate(mono) if abs(x)>threshold)-int(rate*.008))
    mono = mono[start:start+int(length*rate)]
    bass = tone = 0
    body = 1-math.exp(-2*math.pi*65/rate)
    air = 1-math.exp(-2*math.pi*cutoff/rate)
    for i,x in enumerate(mono):
        bass += body*(x-bass)
        tone += air*(x-bass-tone)
        edge = min(1,i/(rate*.003),(len(mono)-1-i)/(rate*fade))
        mono[i] = tone*edge*edge*(3-2*edge)
    scale = 1.28/max(map(abs,mono))
    pcm = array("h",(int(32767*gain*math.tanh(x*scale)) for x in mono))
    with wave.open(str(target/(name+".wav")),"wb") as f:
        f.setparams((1,2,rate,len(pcm),"NONE","not compressed"))
        f.writeframes(pcm.tobytes())
    assert max(map(abs,pcm))<30000 and pcm[0]==pcm[-1]==0
    print(name,round(len(pcm)/rate,3),max(map(abs,pcm)))

edit("Step","SciFi Warehouse Kit/Demo/Audio/SFX/footstep.wav",.24,.46,.10,5700)
edit("Slide","Audio/TRIMMED_sliding sfx.wav",.37,.46,.13,5350)
edit("Throw","Audio/knife throwing.wav",.54,.71,.18,8700)
edit("Link","Audio/trimmed psylink object sound.wav",.69,.64,.25,7400)
edit("Charge","Audio/psylink knife idle.wav",.42,.32,.24,5900)
edit("Contact","Audio/knife lightining sfx.wav",.37,.44,.14,8200)
edit("Latch","Lab/Audio/Switch.wav",.18,.56,.045,7800)
edit("Tick","Lab/Audio/Focus.wav",.08,.41,.02,7600)
