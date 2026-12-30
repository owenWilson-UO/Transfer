"""Verify the channeling takes made by TransferReview.Channels in Play Mode."""
import csv, math, pathlib, sys
from review import Take, rotation

def check(path):
    take = Take(path)
    name = path.parents[1].name
    with (path/'hands.csv').open() as f:
        hands = list(csv.DictReader(f))
    assert len(hands) == len(take.pose)
    flips = launches = burns = 0
    for i, (p,h) in enumerate(zip(take.pose,hands)):
        assert int(h['frame']) == i
        assert p['knife'] == h['transfer']
        assert p['knife'] != 'True' or p['airborne'] == 'False'
        for arm,blade in [('right','transfer'),('left','ignition')]:
            assert (h[blade]=='True') == (h[arm] in ('Summoning','Preparing','Ready')), (i,arm,h)
        if h['left']=='Ready':
            assert min(float(h[k]) for k in ('indexUp','bladeUp')) > .995
        if h['right']=='Ready':
            # Index and thumb oppose one another at the flat, near the tip.
            assert float(p['indexZ'])*float(p['thumbZ']) < 0
            assert all(.17 < float(p[key]) < .224 for key in ('indexY','thumbY'))
        if h['right']=='FollowThrough' and i>1 and hands[i-2]['right']=='FollowThrough':
            assert float(h['arcForward']) > .9
        if h['left']=='FollowThrough' and i>1 and hands[i-2]['left']=='FollowThrough':
            assert float(h['fireForward']) > .9
        if not i: continue
        prev=hands[i-1]
        if h['right']=='Releasing' and prev['right']!='Releasing':
            launches+=1
            assert p['airborne']=='True' and p['knife']=='False'
        if h['left']=='Releasing' and prev['left']!='Releasing':
            burns+=1
            assert int(prev['fireCount'])-int(h['fireCount'])==1
        if h['right']=='Ready' and prev['right']!='Ready':
            flips+=1
    expected = (2 if name=='Burst' else int(name in (
        'Throw','WarpDim','Signature','Dual','Recharge','Tap','MidFlip','Benchmark','Teleport','Reacquire','RunningCast','SlideCast','WallCast','Alternate')),
        int(name in ('Forge','Temper','TurnCast','Seal','Debris','Dual','Recharge','Alternate','FireTap','Heat','Pitch','WallFire')))
    assert (launches,burns)==expected, (name,launches,burns)
    if name in ('Signature','Dual','Recharge','RunningCast','SlideCast','WallCast'): assert flips==1
    if name in ('Forge','Temper','Debris','Seal','Dual'): assert any(h['left']=='Ready' for h in hands)
    if name in ('Recharge','Cells'):
        for key in ('arcCount','fireCount'):
            steps=[(i,int(h[key])) for i,h in enumerate(hands) if i==0 or h[key]!=hands[i-1][key]]
            expected_counts=[3,2,3] if name=='Recharge' else [1,2,3,2,1,0]
            assert [n for i,n in steps]==expected_counts, (key,steps)
            if name=='Recharge':
                assert abs(steps[2][0]-steps[1][0]-5*take.rate)<=3, (key,steps)
    if name=='Dual': assert any(h['left']==h['right']=='Ready' for h in hands)
    if name=='Cancel': assert hands[-1]['right']=='Empty'
    if name in ('Benchmark','Teleport','Reacquire','Burst','WarpDim'):
        assert any(p['teleported']=='True' for p in take.pose)
        if 'warping' in take.pose[0]:
            # The trigger runs on the same frame as knife consumption.
            # The staged runner records the destination on the next frame.
            start=next(i for i,p in enumerate(take.pose) if p['warping']=='True')
            assert take.pose[start-1]['airborne']=='True' and take.pose[start]['airborne']=='False'
            assert take.pose[start+1]['teleported']=='True'
            end=next(i for i,p in enumerate(take.pose) if i>start and p['warping']=='False')
            assert all(p['warping']=='False' for p in take.pose[end:])
            assert abs(float(take.pose[-1]['distortion'])-float(take.pose[0]['distortion'])) < .001
    if 'hotIn' in hands[0] and name in ('Forge','Temper','Pitch','Debris','TurnCast'):
        # Camera-space +X faces the crosshair, +Z goes downrange.
        angle=lambda h:math.degrees(math.atan2(float(h['hotForward']),float(h['hotIn'])))
        rows=[h for h in hands if h['ignition']=='True' and h['left'] in ('Preparing','Ready')]
        assert rows and min(float(h['palmForward']) for h in rows)<-.8
        assert all(abs(angle(h))<.05 and float(h['palmForward'])<-.8
                   for h in rows if float(h['formed'])<.999)
        for a,b in zip(rows,rows[1:]):
            assert -.01<=angle(b)-angle(a)<540/take.rate, (name,b)
        for h in rows:
            palm=math.degrees(math.atan2(float(h['palmIn']),float(h['palmForward'])))
            assert -.05<=144-palm-angle(h)<=6.1, (name,h)
        if name=='TurnCast':
            assert 15<angle(rows[-1])<70
            assert hands[round(1.24*take.rate)]['left']=='Releasing'
        else:
            assert abs(angle(rows[-1])-90)<.05
            assert all(0<float(h['tipY'])<1 for h in rows)
    peak=max(rotation(a,b) for a,b in zip(take.pose,take.pose[1:]))
    print(f'{name:14s} {len(hands):3d} x {take.rate} Hz   launches {launches}/{burns}   peak wrist step {peak:.2f} deg')
    return len(hands)

if __name__=='__main__':
    paths=[p.parent for v in sys.argv[1:] for p in pathlib.Path('Logs/TransferReview').glob(f'*/{v}/*/done.txt')]
    assert paths, 'Pass a take version'
    print(sum(check(path) for path in sorted(paths)),'frames checked')

