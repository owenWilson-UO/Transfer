"""Render non-musical switch, relay, actuator and pod sounds at 48 kHz."""
from array import array
from pathlib import Path
from math import exp, sin, pi
from random import Random
import wave

folder=Path(__file__).resolve().parents[1]/'Assets'/'Lab'/'Audio'
folder.mkdir(exist_ok=True)
rate=48000
rng=Random(7)

def save(name,seconds,events):
    data=array('f',[0])*int(rate*seconds)
    for start,duration,frequency,end,gain,noise,attack,decay in events:
        phase=low=0
        for i in range(min(int(duration*rate),len(data)-int(start*rate))):
            t=i/rate
            u=t/duration
            phase+=2*pi*(frequency+(end-frequency)*u)/rate
            low+=.18*(rng.uniform(-1,1)-low)
            env=min(1,t/attack,(1-u)*15)*exp(-u*decay)
            data[i+int(start*rate)]+=gain*env*(sin(phase)*(1-noise)+low*noise*2.1)
    with wave.open(str(folder/(name+'.wav')),'wb') as file:
        file.setparams((1,2,rate,0,'NONE',''))
        file.writeframes(array('h',(int(max(-.97,min(.97,x))*32767) for x in data)).tobytes())

def latch(t,v):
    return [(t,.135,332,87,v,.35,.0006,7),(t+.012,.076,1920,1400,v*.62,.82,.0002,9),
            (t+.049,.11,820,690,v*.32,.18,.002,6)]
save('Focus',.08,[(0,.074,1260,1830,.145,.16,.002,6)])
save('Switch',.18,latch(0,.58))
save('Travel',1.28,latch(0,.45)+[(.07,1.05,61,180,.15,.32,.27,1.5),
     (.14,.88,580,237,.085,.82,.32,.9)]+latch(1.08,.36))
fx=[]
for t in [4.1,8.1,8.22,9.8,10,10.2,10.4,10.6,10.8,11.05,11.4,12,15,15.27,18.7,20,21.3,23.7]:
    fx+=latch(t,.16 if 9.5<t<11.6 else .44)
for t in [0,4,8.15,12,15,18.7,23.7]:
    fx+=[(t,1.9,83,24,.35,.04,.02,4),(t,1.4,240,74,.09,.97,.32,2)]
fx+=[(6.8,1.26,146,410,.087,.24,.43,.84),(12,1,1850,330,.12,.25,.02,6),
     (15.23,2.6,400,200,.36,.99,.1,2.6),(15.34,1.28,67,168,.19,.22,.17,.9),
     (18.7,1,1760,197,.24,.92,.12,4),(20,1.35,134,50,.28,.93,.22,2),
     (21.3,1.5,135,585,.12,.2,.24,2),(23.67,2.1,130,16,.41,.18,.11,2)]
save('Override',26,fx)
