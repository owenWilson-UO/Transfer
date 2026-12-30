"""Post-process Transfer PNG sequences. Run from the project root."""
import argparse,csv,json,math,subprocess,statistics
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

def rotation(a,b):
    q=[[float(r['q'+axis]) for axis in 'xyzw'] for r in (a,b)]
    return math.degrees(2*math.acos(min(1,abs(sum(i*j for i,j in zip(*q)))/(math.hypot(*q[0])*math.hypot(*q[1])))))

class Take:
    def __init__(self,folder):
        self.dir=Path(folder)
        req=json.loads((self.dir/'request.json').read_text())
        self.rate=req['fps']
        self.label=req['shot'],self.dir.parent.name
        self.frames=sorted(self.dir.glob('f*ms.png'))
        self.pose=list(csv.DictReader((self.dir/'poses.csv').open()))
        assert (self.dir/'done.txt').exists() and len(self.frames)==len(self.pose)>1
        assert all(int(r['frame'])==i and abs(float(r['time'])-i/self.rate)<.00001 and
                   self.frames[i].name.startswith(f'f{i:04d}_') for i,r in enumerate(self.pose))
    def report(self):
        p=self.pose
        speed=[rotation(a,b)*self.rate for a,b in zip(p,p[1:])]
        accel=[(b-a)*self.rate for a,b in zip(speed,speed[1:])]
        out=dict(frames=len(p),fps=self.rate,median_deg_per_second=statistics.median(speed),
            peak_deg_per_second=max(speed),peak_frame=1+speed.index(max(speed)),
            peak_acceleration_deg_per_s2=max(map(abs,accel)),max_bend_deg=max(float(r['rightBend']) for r in p),
            transitions=[(i,k,b[k]) for i,(a,b) in enumerate(zip(p,p[1:]),1)
                         for k in ['knife','airborne','teleported'] if a[k]!=b[k]])
        print(self.dir.parent.parent.name,self.dir.parent.name,out)
        (self.dir/'motion.json').write_text(json.dumps(out,indent=2))
    def movie(self,speed):
        import imageio_ffmpeg
        args=[imageio_ffmpeg.get_ffmpeg_exe(),'-loglevel','error','-y','-f','image2pipe','-vcodec','png',
              '-framerate',str(self.rate*speed),'-i','-','-vf','pad=ceil(iw/2)*2:ceil(ih/2)*2',
              '-an','-c:v','libx264','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',
              str(self.dir/f'preview-{speed:g}x.mp4')]
        with subprocess.Popen(args,stdin=subprocess.PIPE) as enc:
            for path in self.frames: enc.stdin.write(path.read_bytes())
            enc.stdin.close()
            if enc.wait(): raise RuntimeError('Encoding failed')

def sheet(takes,ids,path,width,crop):
    cols=len(ids) if len(takes)>1 else min(4,len(ids))
    rows=math.ceil(len(ids)/cols)*len(takes)
    height=round(width*(.92 if crop else 9/16))
    out=Image.new('RGB',(cols*width,rows*(height+26)),'#0a1621')
    pen=ImageDraw.Draw(out)
    try: font=ImageFont.truetype('consola.ttf',15)
    except OSError: font=ImageFont.load_default()
    for row,take in enumerate(takes):
        for i,ref in enumerate(ids):
            n=round(ref*take.rate/takes[0].rate)
            x=i%cols*width
            y=(row*math.ceil(len(ids)/cols)+i//cols)*(height+26)
            if n>=len(take.frames):continue
            with Image.open(take.frames[n]) as im:
                if crop: im=im.crop((int(im.width*.50),0,im.width,int(im.height*.82)))
                im.thumbnail((width-2,height))
                out.paste(im,(x+(width-im.width)//2,y+25))
            pen.text((x+9,y+4),f'{take.label[1]}   {n:03d}   {n/take.rate:.3f}s',font=font,fill='#a1deee')
    out.save(path)

if __name__=='__main__':
    arg=argparse.ArgumentParser()
    arg.add_argument('folder')
    arg.add_argument('--compare')
    arg.add_argument('--frames',nargs='+',type=int)
    arg.add_argument('--width',type=int,default=360)
    arg.add_argument('--wrist',action='store_true')
    arg.add_argument('--mp4',type=float,choices=[.25,.5,1],nargs='+')
    arg.add_argument('--name',default='sheet')
    opt=arg.parse_args()
    takes=[Take(opt.folder)]
    if opt.compare:takes.append(Take(opt.compare))
    for t in takes:t.report()
    ref=takes[0]
    if len(takes)==2:
        alt=takes[1]
        delta=[rotation(r,alt.pose[round(i*alt.rate/ref.rate)]) for i,r in enumerate(ref.pose)
               if round(i*alt.rate/ref.rate)<len(alt.pose)]
        print('Wrist difference: peak',max(delta),'frame',delta.index(max(delta)),'end',delta[-1])
    count=4 if len(takes)==2 else 12
    ids=opt.frames or [round(i*(len(ref.pose)-1)/(count-1)) for i in range(count)]
    sheet(takes,ids,ref.dir/(opt.name+'.png'),opt.width,opt.wrist)
    for speed in opt.mp4 or []: ref.movie(speed)
