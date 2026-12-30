"""Rebuild review reels and seam checks from candidate WAVs."""
from produce import *
def clip(key):
    with wave.open(str(lab/'Candidates'/(key+'.wav'))) as w:
        return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2).astype('f')/32768
def reel(name,x):
    print(name,db(np.max(abs(x))),db(x.std()))
    p=lab/'Review'/(name+'.wav')
    write(p,x)
    run(['-loglevel','error','-y','-i',str(p),'-b:a','224k',str(p.with_suffix('.mp3'))])
def compare(keys,seconds):
    clips=[]
    for key in keys.split():
        c=clip(key)[:frames(seconds)]
        clips.extend([c,np.zeros((frames(.38),2),'f')])
    return np.concatenate(clips)
reel('Console',compare('HoverA HoverB HoverC SelectA SelectB SelectC Back',1))
reel('Options',compare('ReturnB Traverse Start StartB Electrical Flip Catch FlipB Cast CastB ShiftBay ShiftHall ShiftB',3))
seams=[]
for k in ['Facility','Ventilation','Ignition','InsideGlass']:
    a=clip(k)
    seams.extend([a[-sr*2:],a[:sr*2]])
reel('Seams',np.concatenate(seams))
x=np.zeros((sr*27,2),'f')
def add(key,t,g=1,dur=None,fade=0,pan=0):
    a=clip(key)
    if dur:
        n=frames(dur)
        a=np.tile(a,(n//len(a)+1,1))[:n]
        m=frames(fade)
        if m:
            a[:m]*=np.linspace(0,1,m)[:,None]
            a[-m:]*=np.linspace(1,0,m)[:,None]
    a*=np.array([min(1,1-pan),min(1,1+pan)])*g
    x[frames(t):frames(t)+len(a)]+=a
add('InsideGlass',0,.44,13,.85)
add('Facility',0,.45,13,.56)
add('Ventilation',0,.25,13,.56)
add('Valve',1.2,.115,pan=-.35)
for k,t,g in [('HoverC',3,.63),('SelectA',3.65,.75),('Traverse',3.65,.48),('HoverA',5.32,.6),('SelectA',5.74,.75),('Back',6.6,.7),('Traverse',7.9,.52),('SelectA',7.9,.75),('HoverB',10,.55),('Start',10.65,.75)]:add(k,t,g)
add('Ignition',13.5,.59,11.7,.35,-.3)
add('Electrical',14.7,.32,pan=.26)
for t in [16,21]:
    add('Flip',t,.82,pan=.2)
    add('Catch',t+.27,.7,pan=.2)
    add('Cast',t+1.09,.87,pan=.14)
    add('ShiftBay' if t==16 else 'ShiftHall',t+1.52,.9)
reel('Transfer',x)
