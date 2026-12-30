"""Compare the Relay 07 running takes. Run from the Transfer root with the take versions."""
import math
from pathlib import Path
import sys
from review import Take, rotation


def check(path):
    take = Take(path)
    shot = path.parents[1].name
    rows = take.pose
    if shot == 'Sprint':
        # Project wrist positions onto the 1280 x 720 batch camera. Avoid
        # acceleration and stopping, which include the blend to idle.
        run = [p for p in rows if .51 <= float(p['time']) <= 1.11]
        for hand in ('left','right'):
            def pixels(axis):
                return [360 * float(p[hand+axis]) /
                        (float(p[hand+'Z']) * math.tan(math.radians(float(p['fov']) / 2))) for p in run]
            x, y = pixels('X'), pixels('Y')
            width, height = max(x)-min(x), max(y)-min(y)
            print(f'{hand} wrist, {take.rate} Hz: {width:.1f} px horizontal, {height:.1f} px vertical')
            assert height > 160 and width < height*.32 and max(y) < -170
        return
    side = '-1' if shot in ('WallLeft','WallFire','WallBlock') else '1'
    hold = [p for p in rows if .83 <= float(p['time']) <= 1.43]
    assert hold and all(p['wallSide']==side for p in hold)
    assert rows[0]['wallSide']==rows[-1]['wallSide']=='0'
    sleeve = [float(p['gloveGap']) for p in rows if p['wallSide']==side]
    assert min(sleeve)>0, (shot, 'glove or cuff entered the wall', min(sleeve))
    if shot == 'WallCast':
        assert any(p['knife']=='True' for p in hold)
        return
    if shot in ('WallFire','WallBlock'):
        assert any(float(p['palmDot'])<.95 for p in hold)
        return
    gap = [float(p['indexGap']) for p in hold]
    pads = [float(p['padGap']) for p in hold]
    assert min(pads)>0 and max(pads)<.022, (shot,min(pads),max(pads))
    # Check bone proxies, not per-vertex contact or the rendered bob offset.
    assert min(float(p['palmDot']) for p in hold) > .97
    assert .008 < min(gap) and max(gap) < .032
    assert all(.055 < float(p['wristGap']) < .07 for p in hold)
    free = 'rightY' if side=='-1' else 'leftY'
    ys = [float(p[free]) for p in hold]
    assert max(ys)-min(ys) > .045
    peak = max(rotation(a,b) for a,b in zip(rows,rows[1:]))
    print(f'{shot}, {take.rate} Hz: index {min(gap)*1000:.1f} to {max(gap)*1000:.1f} mm, free wrist travel {(max(ys)-min(ys))*100:.1f} cm, peak step {peak:.1f} deg')
    assert peak*take.rate < 1350


if __name__ == '__main__':
    paths = [p.parent for v in sys.argv[1:] for p in Path('Logs/TransferReview').glob(f'*/{v}/*/done.txt')
             if p.parents[2].name in ('Sprint','WallLeft','WallRight','WallAim','WallCast','WallFire','WallBlock')]
    assert paths, 'Supply a completed review version'
    for folder in sorted(paths):
        check(folder)

