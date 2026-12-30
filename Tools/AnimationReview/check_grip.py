"""Check the held Signature take. Run on a completed take with pad telemetry."""
import csv, json, math, sys
from pathlib import Path

def verify(path):
    folder=Path(path)
    request=json.loads((folder/'request.json').read_text())
    fps=request['fps']
    rear=request.get('rearDraw',False)
    assert (folder/'done.txt').exists()
    with (folder/'poses.csv').open() as stream:
        rows=list(csv.DictReader(stream))
    launched=next(i for i,r in enumerate(rows) if r['airborne']=='True')
    assert abs(launched/fps-1.95)<=.5/fps+1e-5, 'Unexpected projectile launch'
    def xyz(row,prefix):
        return [float(row[prefix+axis]) for axis in 'XYZ']
    # Use a settled pinch and a fully cocked pose, independent of the sample rate.
    start=round((1.10 if rear else 1.16)*fps)
    pinch=rows[start]
    held=rows[launched-1]
    a,b=xyz(pinch,'axis'),xyz(held,'axis')
    degrees=math.degrees(math.acos(max(-1,min(1,sum(u*v for u,v in zip(a,b))))))
    if not rear and (folder/'hands.csv').exists():
        # Early channeling takes kept the grip visible.
        assert min(float(held[k]) for k in ('tipZ','pommelZ'))>.1
        assert float(held['rightX'])>.32
        print('Visible blade catch. Launch %.3fs.'%(launched/fps))
    else:
        first=next(i for i,r in enumerate(rows[start:launched],start) if max(float(r[k]) for k in ('tipZ','pommelZ'))<0)
        print('Blade turn %.1f degrees. Both ends behind camera at %.3fs. Launch %.3fs.'%(degrees,first/fps,launched/fps))
        assert abs(degrees-90)<3
        assert all(float(held[k])<-.02 for k in ('tipZ','pommelZ'))
        if rear:
            assert first/fps<=1.30 and float(held['rightZ'])<-.06
    print('Tip and pommel depth (m)', held['tipZ'],held['pommelZ'])
    for finger in ('index','thumb'):
        pos=xyz(pinch,finger)
        print(finger,'distal center in model mm',tuple(round(x*1000,1) for x in pos))
        # The centers of the two distal glove plates must straddle the grind.
        # Only check the pad locations. This does not test all skin vertices.
        assert .181<pos[1]<.215 and abs(pos[0])<.009 and .004<abs(pos[2])<.018
        assert max(math.dist(xyz(row,finger),pos) for row in rows[start:launched])<.002
    assert float(pinch['indexZ'])*float(pinch['thumbZ'])<0
    return True

if __name__=='__main__':
    verify(sys.argv[1])
