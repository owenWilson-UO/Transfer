import json, math, sys
from pathlib import Path
a,b=[json.loads(Path(x+'.json').read_text()) for x in sys.argv[1:3]]
def calc(x,y):
 d=math.dist([r[3] for r in x],[r[3] for r in y])
 c=sum(sum(z*t for z,t in zip(u[:3],v[:3]))/(math.hypot(*u[:3])*math.hypot(*v[:3])) for u,v in zip(x[:3],y[:3]))
 return d*1000,math.degrees(math.acos(min(1,max(-1,(c-1)/2))))
def report(points):
 return [round(max(m),5) for m in zip(*points)]
print('frame',a['frames'],b['frames'],'fps',a['fps'],b['fps'])
print('parents', {k:v[0] for k,v in a['bones'].items()}=={k:v[0] for k,v in b['bones'].items()},'rest mm/deg',report(calc(v[1],b['bones'][k][1]) for k,v in a['bones'].items()))
for f,x in a['samples'].items():
 y=b['samples'][f]
 print(f,'pose mm/deg',report(calc(v,y['bones'][k]) for k,v in x['bones'].items()),'verts mm',round(max(math.dist(i,j) for i,j in zip(x['mesh'],y['mesh']))*1000,5))
