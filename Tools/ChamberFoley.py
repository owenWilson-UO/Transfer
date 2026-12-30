"""Build game one-shots and a listening reel. Python 3 + NumPy.
All recordings are local non-musical cues from Tools/LabEffects.py.
Room response is printed into the clips, so the game needs no live convolution.
"""
from pathlib import Path
import wave
import numpy as np
root=Path(__file__).resolve().parents[1]
folder=root/'Assets/Lab/Resources/Foley'
folder.mkdir(exist_ok=True)
sr=44100
rng=np.random.default_rng(741)
uniform=rng.uniform
pi=np.pi
def unit(a):return a/max(1e-10,np.max(np.abs(a)))
def time(d):return np.arange(round(d*sr))/sr
def envelope(t,attack,decay):
    return np.minimum(1,t/attack)*np.exp(-t/decay)*np.clip((t[-1]-t)/.009,0,1)
def sample(name,speed=1):
    with wave.open(str(folder.parent/'Cues'/(name+'.wav')),'rb') as f:
        v=np.frombuffer(f.readframes(f.getnframes()),dtype='<i2')/32768
        return unit(np.interp(np.arange(0,len(v),speed*f.getframerate()/sr),np.arange(len(v)),v))
def save(p,v):
    assert np.isfinite(v).all() and np.max(abs(v))<.998
    with wave.open(str(p),'wb') as f:
        f.setparams((2,2,sr,len(v),'NONE',''))
        f.writeframes((v*32767).round().astype('<i2').tobytes())
def mix(a,when,b,gain=1):
    i=int(when*sr)
    n=min(len(b),len(a)-i)
    if n>0:a[i:i+n]+=b[:n]*gain
def band(x,lo,hi):
    hz=np.fft.rfftfreq(len(x),1/sr)
    return np.fft.irfft(np.fft.rfft(x)*(1-np.exp(-((hz/lo)**2)))*np.exp(-((hz/hi)**2)),n=len(x))
def grit(t,low,high):return unit(band(rng.normal(size=len(t)),low,high))
def sweep(t,a,b,s=1):
    f=b+(a-b)*np.exp(-s*t/t[-1])
    return np.sin(2*pi*np.cumsum(f)/sr)
def contact(hz,tail,hardness):
    t=time(.22)
    body=sweep(t,hz*1.63,hz,22)*envelope(t,.001,tail)
    for mult,amp in [(2.17,.38),(3.72,.27),(7.8,.14),(13.23,.08),(26.6,.032)]:
        body+=amp*np.sin(2*pi*hz*mult*t)*envelope(t,.0003,tail*uniform(.34,1.25))
    return unit(body+grit(t,450,9400)*hardness*envelope(t,.0005,.017))

def step(i,run):
    # Heel strike, toe roll, tread flex, then a small actuator closing.
    x=time(.31)*0
    pitch=uniform(.91,1.1)
    delay=uniform(.033,.054) if run else uniform(.066,.081)
    mix(x,0,contact((84 if run else 108)*pitch,.039,1.4),.71 if run else .53)
    mix(x,.002,sample('Step',pitch),.53)
    mix(x,delay,contact(uniform(139,191),.025,2),uniform(.40,.61))
    mix(x,delay+.009,sample('Latch',uniform(1.35,1.75)),.084)
    t=time(.145)
    mix(x,.004,grit(t,2900,9800)*envelope(t,.003,.027),.28)
    mix(x,delay+.011,grit(t,1480,6450)*envelope(t,.005,.021),.22)
    for freq in [1133,1947,3789]:
        mix(x,delay,np.sin(2*pi*t*freq*pitch)*envelope(t,.001,.035),.026)
    mix(x,delay+.028,(.16*sweep(t,770,315,4)+grit(t,1070,7000))*envelope(t,.008,.024),.115)
    mix(x,.002,np.sin(2*pi*t*uniform(390,480))*envelope(t,.001,.076),.042)
    return x

def slide():
    t=time(.61)
    x=grit(t,85,1000)*.5+grit(t,800,4900)*.24
    x*=np.interp(t,[0,.025,.12,.38,.51,.55,.61],[0,1,.82,.58,.35,0,0])
    x*=.83+.17*np.sin(2*pi*(125*t-73*t*t))
    mix(x,0,sample('Slide',.69),.54)
    mix(x,0,contact(76,.05,1.7),.74)
    for u in [.066,.143,.238,.354,.49]:
        mix(x,u,contact(uniform(110,171),.018,1.5),uniform(.08,.21))
    mix(x,.48,contact(139,.028,1.8),.32)
    return x

def transfer():
    t=time(.49)
    x=(grit(t,330,9000)*.44+.34*sweep(t,1720,107,14)+.36*sweep(t,142,60,9))*envelope(t,.004,.085)
    mix(x,.003,sample('Contact',1.25),.65)
    mix(x,.026,contact(72,.067,.44),.73)
    for when in [.036,.053,.073,.123,.151]:
        a=time(.024)
        mix(x,when,grit(a,2600,12800)*envelope(a,.0003,.004),uniform(.13,.47))
    return x

def ignition():
    t=time(.87)
    x=(grit(t,39,430)*1.3+grit(t,430,3800)*.46+sweep(t,137,48,13)*.27)*envelope(t,.024,.225)
    mix(x,.012,contact(73,.052,.78),.87)
    for u in uniform(.035,.74,48):
        a=time(.036)
        mix(x,u,grit(a,887,11500)*envelope(a,.0004,.006),uniform(.08,.45)*np.exp(-u*2.66))
    return x

def magnetic():
    t=time(.58)
    x=(sweep(t,470,196,9)+.29*sweep(t,1125,332,6))*envelope(t,.012,.098)*.42
    mix(x,.013,sample('Link',1.2),.39)
    mix(x,.046,contact(96,.064,.52),.72)
    mix(x,.088,sample('Latch',.93),.51)
    return x

def cast(kind):
    t=time(.335)
    x=sample('Throw',1.27)[:len(t)]*envelope(t,.007,.127)
    air=grit(t,217,5300)*np.exp(-((t-.07)/.048)**2)*.47
    if kind==0:
        mix(x,.015,sample('Contact',1.81),.35)
        x+=.23*sweep(t,1340,490,7)*envelope(t,.003,.06)
    if kind==1:
        x+=.44*grit(t,60,750)*envelope(t,.012,.13)
        mix(x,.001,contact(91,.028,1.3),.62)
    if kind==2:
        x+=.21*sweep(t,210,931,3)*envelope(t,.028,.084)
        mix(x,.001,sample('Charge',1.43),.29)
    return x+air

def focus(back):
    # The same air movement runs in both directions. Stretch the turbulent
    # source and its resonances together through the 300 ms time ramp.
    t=time(.45)
    speed=np.exp(-6.4*t)
    source=np.random.default_rng(902).normal(size=len(t))
    cursor=np.cumsum(speed)
    def drift(lo,hi):
        return unit(np.interp(cursor,np.arange(len(t)),band(source,lo,hi)))
    def bell(center,width):
        return np.exp(-((t-center)/width)**2)
    air=.66*drift(1500,5900)+.35*drift(420,1570)+.24*drift(3200,10100)
    air*=.09*bell(.038,.032)+bell(.184,.079)+.46*bell(.296,.114)
    low=np.sin(2*pi*np.cumsum(48+193*speed)/sr)
    body=(.205*low+.28*drift(155,475))*bell(.207,.088)
    # Re-clock a small torn slice of the leading edge. The widening gaps
    # and descending bit-clock slow down with the air, then lock on exit.
    packet=unit(band(source[:round(sr*.033)],1600,7650))
    glitch=t*0
    for i,(at,length,rate) in enumerate(((.002,.016,1),(.027,.015,1),
            (.059,.020,.67),(.102,.023,.48),(.162,.031,.31),(.248,.044,.16))):
        u=time(length)
        tick=np.floor(u*sr*rate/4)*4
        shard=packet[tick.astype(int)%len(packet)]
        gate=np.minimum(1,u/.001)*np.clip((length-u)/.0015,0,1)
        clock=2*pi*rate*(1570*u-9300*u*u)
        bits=np.tanh(2.4*(np.sin(clock)+.42*np.sin(2.23*clock)))
        mix(glitch,at,(.51*shard+.42*bits)*gate,.82*.89**i)
    x=(air+body+glitch)*np.clip(t/.009,0,1)*np.clip((t[-1]-t)/.052,0,1)
    if back:
        # Keep the rising edge of the reverse pass on the return to 1x.
        x=x[:round(.387*sr)][::-1].copy()
        x[:480]*=np.linspace(0,1,480)
    return x

def response(wide,ch):
    # Discrete side walls, rear return, diffuse reflections with faster
    # high-frequency damping. No samples are emitted outside an action.
    t=time(.97 if wide else .59)
    ir=t*0
    for ms,level in [(14,.28),(23,.24),(38,.18),(56,.13),(78,.092),(117,.069)]:
        lag=ms*(1.69 if wide else 1)+uniform(-3.2,3.2)
        ir[int(lag*sr/1000)]=level*uniform(.8,1.12)
    ir=band(ir,125,6900)
    predelay=.038 if wide else .024
    late=np.maximum(0,t-predelay)
    wash=(band(rng.normal(size=len(t)),100,3500)*np.exp(-late/(.159 if wide else .093))+
          band(rng.normal(size=len(t)),1800,8500)*np.exp(-late/(.083 if wide else .05))*.57)
    ir+=unit(wash*np.minimum(1,late/.018))*(.015 if wide else .014)
    return ir

rooms=[[response(w,c) for c in range(2)] for w in (False,True)]
clips={}
def render(name,x,peak):
    x=unit(band(x,42,14900))
    x=unit(np.tanh(1.48*x))
    x[-380:]*=np.linspace(1,0,380)
    for wide,ir in enumerate(rooms):
        n=len(x)+len(ir[0])
        length=1<<(n-1).bit_length()
        wet=np.stack([np.fft.irfft(np.fft.rfft(x,length)*np.fft.rfft(h,length),length)[:n] for h in ir],1)
        wet*=.54 if not wide else .83
        wet[:len(x)]+=x[:,None]
        wet[-2000:]*=np.linspace(1,0,2000)[:,None]
        audio=unit(wet)*peak
        key=name+('Hall' if wide else 'Bay')
        clips[key]=audio
        save(folder/(key+'.wav'),audio)
def focus_pair():
    render('Slow',focus(False),.43)
    render('Release',focus(True),.39)

if __name__=='__main__':
    import sys
    if '--focus-only' in sys.argv:
        focus_pair()
        sys.exit(0)

for i in range(5):
    render('Run'+str(i),step(i,True),.47)
    render('Walk'+str(i),step(i,False),.32)
render('Slide',slide(),.5)
render('Land',contact(71,.065,1.42),.4)
for i,name in enumerate(['Arc','Heat','Pull']):render(name,cast(i),.43)
render('Shift',transfer(),.66)
render('Burn',ignition(),.62)
render('Clamp',magnetic(),.52)
focus_pair()
# Audition using the same rendered assets as the player.
track=np.zeros((sr*16,2))
for i in range(3):mix(track,.18+i*.445,clips['Walk'+str(i)+'Bay'])
for i in range(12):
    mix(track,1.48+i*.262+.012*np.sin(i*1.78),clips['Run'+str([0,2,1,4,3][i%5])+('Bay' if i<5 else 'Hall')])
for u,key in [(4.57,'Slide'),(5.21,'Land'),(6.65,'Arc'),(7.04,'Shift'),(8.83,'Pull'),(9.17,'Clamp'),
              (10.98,'Heat'),(11.34,'Burn'),(13.42,'Slow'),(14.37,'Release')]:
    mix(track,u,clips[key+'Hall'])
assert abs(track).max()<1
save(root/'Logs/ChamberFoley.wav',track)
print(len(clips),'stereo assets. Reel peak',round(abs(track).max(),3),'RMS',round(np.std(track),4))
