"""Audition Transfer's walking and sprinting at matching speed, without auto-leveling."""
import numpy as np
from produce import lab,root,sr,frames,write,run,raw,db,analyse

def sequence(gait,speed,count,room,old):
    # Same cadence, movement gain and alternating stereo bias as LabFoley.Stride.
    rate=1.66+(3.97-1.66)*np.clip((speed-1.5)/10.5,0,1)
    mix=np.zeros((frames(count/rate+.45),2),'f')
    for i in range(count):
        key=gait+str([0,3,2,4,1,2,0,1,4,3][i%10])+room
        path=root/'Assets/Lab/Resources/Foley' if old else lab/'Candidates'
        data=run(['-v','error','-i',str(path/(key+'.wav')),*raw,'-']).stdout
        y=np.frombuffer(data,'<f4').reshape(-1,2)
        offset=frames(.08+i/rate)
        y=y[:len(mix)-offset]
        mix[offset:offset+len(y)]+=y*.84*np.array([1,.88][::1 if i%2 else -1])
    return mix

if __name__=='__main__':
    new=[]
    for gait,speed,count,room in [('Walk',4,6,'Bay'),('Run',11,10,'Hall')]:
        before=sequence(gait,speed,count,room,True)
        after=sequence(gait,speed,count,room,False)
        print(gait,db(after.std()/before.std()),'dB RMS relative to the original Foley bank',
              db(abs(after).max()),'dBFS peak')
        new.append(after)
    x=np.concatenate(new)
    path=lab/'Review/RobotFootsteps.wav'
    write(path,x)
    print(analyse(path,x))
    run(['-v','error','-y','-i',str(path),'-b:a','224k',str(path.with_suffix('.mp3'))])
