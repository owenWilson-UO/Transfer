import sys,json,math
from pathlib import Path
from PIL import Image,ImageDraw

from review import Take,rotation
takes=sorted(Path('Logs/TransferReview').glob('*/suite/*/done.txt'))
im=Image.new('RGB',(5*198,7*135),'#081521')
d=ImageDraw.Draw(im)
for row,path in enumerate(takes):
    if row%7==0: d.rectangle((0,0,im.width,im.height),fill='#081521')
    t=Take(path.parent)
    short=t.dir.parent.parent.name
    t.report()
    m=json.loads((t.dir/'motion.json').read_text())
    n=m['peak_frame']
    for i in range(5):
        k=min(len(t.pose)-1,max(0,n+i-2))
        frame=Image.open(t.frames[k])
        x=i*198;y=(row%7)*135
        im.paste(frame.resize((196,110)),(x,y+20))
        d.text((x+4,y+2),f'{short}   {k}',fill='#baf7f9')
    if row%7==6:im.save(Path('Logs/TransferReview')/f'peak{row//7}.png')

