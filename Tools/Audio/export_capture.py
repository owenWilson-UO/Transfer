"""Export the latest passing batch run without substituting an offline soundtrack."""
from produce import *
source=root/'Logs/AudioCheck'
dest=lab/'Review'
log=(source/'result.txt').read_text()
if 'PASS slice' not in log or 'Recording True' not in log:
    raise RuntimeError(log)
rate=int(re.search(r'at (\d+) Hz Stereo',log)[1])
x=np.fromfile(source/'mix.f32',dtype='<f4').reshape(-1,2)
n=int(len(x)*sr/rate)
if rate!=sr:
    x=np.frombuffer(run(['-f','f32le','-ar',str(rate),'-ac','2','-i','-',*raw,'-'],x.tobytes()).stdout,'<f4').reshape(-1,2).copy()
if not (10*sr<len(x)<22*sr):
    raise ValueError('Recording duration is inconsistent with the test clock.')
x[:1920]*=np.linspace(0,1,1920)[:,None]
x[-3840:]*=np.linspace(1,0,3840)[:,None]
wav=dest/'UnityRun.wav'
write(wav,x)
for file in [wav,lab/'Selected/InsideGlass.wav']:
    run(['-v','error','-y','-i',str(file),'-b:a','256k',str(dest/(file.stem+'.mp3'))])
stats=analyse(wav,x)
print(stats)
(dest/'UnityRun.txt').write_text(log+'\n'+json.dumps(stats,indent=2)+'\n')
if (source/'Frames/00000.jpg').exists():
    run(['-v','error','-y','-framerate','30','-i',str(source/'Frames/%05d.jpg'),'-i',str(wav),
         '-map','0:v','-map','1:a','-shortest','-t',str(len(x)/sr),'-c:v','libx264','-crf','16',
         '-preset','fast','-pix_fmt','yuv420p','-c:a','aac','-b:a','256k','-movflags','+faststart',str(dest/'Transfer.mp4')])
