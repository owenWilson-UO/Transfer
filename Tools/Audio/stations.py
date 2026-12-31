"""Render the pickup stations with the Transfer production editor.

Run python Tools/Audio/stations.py to audition, then add --publish for Unity.
Layers use authorized Sound takes in AudioProduction/Originals, checked against
Licenses/sources.json by produce.cut. The two halves overlap at hand contact.
"""
import argparse
import json
import shutil
import numpy as np
import produce as p


def cut(name, start, end, rate, delay, gain, attack, sustain, release, filters):
    """Source seconds, speed (negative for reverse), offset, dB, envelope seconds."""
    assert attack <= sustain and sustain + release <= (end-start)/abs(rate) + .001
    return [name, start, end, rate, delay, gain, filters,
            f'afade=t=in:d={attack}:curve=hsin,afade=t=out:st={sustain}:d={release}:curve=hsin',
            f'atrim=duration={round(sustain+release, 4)}']


# Motor and steel travel are shared by all three docks. Cut before the detent.
rail = [
    cut('PrecisionDrive', 1.477, 1.826, .88, 0, -23, .078, .144, .245, 'highpass=f=145,lowpass=f=3800'),
    cut('Blade', .335, .472, .52, .009, -23, .061, .141, .113, 'highpass=f=270,lowpass=f=5100')
]
# Seat is the resonance of the same carriage viewed through the suit.
lining = cut('RotorFoley', 1.29, 1.716, .81, 0, -22, .032, .104, .32, 'lowpass=f=1900')
stations = {
    # Each pair is driven by StationField.Intake at the times below.
    'Transfer': (.482, [
        cut('Induction', 1.35, 2.17, -.98, .035, -8, .1, .404, .182, 'highpass=f=520,lowpass=f=4700'),
        cut('Pressure', 2.799, 3.758, 1.45, .052, -18, .085, .367, .26, 'highpass=f=130,lowpass=f=4000'),
        cut('LightField', .267, .871, -1.18, .028, -12, .128, .374, .135, 'lowpass=f=3100')
    ], [
        cut('Induction', 1.29, 1.616, .68, 0, -9, .041, .098, .365, 'highpass=f=450,lowpass=f=5000'),
        cut('LightField', .375, .934, .513, 0, -17, .054, .13, .45, 'lowpass=f=990'),
        cut('LightField', .353, .954, 1.13, .006, -13, .048, .093, .43, 'highpass=f=170,lowpass=f=3800')
    ]),
    'Ignition': (.47, [
        cut('Burner', 1.23, 1.958, -.86, .04, -8, .31, .42, .28, 'highpass=f=87,lowpass=f=3600'),
        cut('Induction', 3.06, 3.75, .72, .085, -16, .192, .32, .28, 'highpass=f=1800,lowpass=f=5600'),
        cut('Embers', .513, .97, .89, .089, -17, .105, .316, .171, 'highpass=f=765,lowpass=f=5500')
    ], [
        cut('Burner', 4.15, 5.05, .97, 0, -9, .066, .143, .546, 'highpass=f=85,lowpass=f=4100'),
        cut('Embers', 1.133, 1.647, .76, .018, -13, .086, .217, .429, 'highpass=f=780,lowpass=f=5400'),
        cut('Burner', .152, .545, 1.04, 0, -12, .042, .11, .222, 'highpass=f=99,lowpass=f=1600')
    ]),
    'Psylink': (.795, [
        cut('LightField', .264, 1.037, .79, .041, -12, .18, .49, .43, 'highpass=f=220,lowpass=f=3400'),
        cut('LightField', 1.543, 2.705, 1.19, .122, -16, .42, .63, .286, 'lowpass=f=2600'),
        cut('RotorFoley', 1.289, 1.824, -.82, .196, -26, .118, .437, .197, 'lowpass=f=2600')
    ], [
        cut('LightField', 2.859, 3.773, 1.19, 0, -16, .035, .21, .517, 'lowpass=f=2800'),
        cut('PrecisionDrive', 4.78, 5.41, -1.2, .013, -16, .033, .138, .37, 'lowpass=f=3400'),
        cut('LightField', .392, .905, .595, .026, -12, .078, .2, .619, 'lowpass=f=1500')
    ])
}


def render(publish):
    p.rights = p.read('Licenses/sources.json')
    p.profiles = p.read('Profiles/master.json')
    results, reel = {}, []
    for kind, (contact, release, seat) in stations.items():
        mix = np.zeros((p.frames(2.12), 2), dtype='f')
        for suffix, layers, offset in [('Release', rail+release, 0), ('Seat', [lining]+seat, contact)]:
            name = 'Dock'+kind+suffix
            recipe = dict(layers=layers, profile='body', peak=-7, rms=-21 if offset else -22)
            results[name] = p.render(name, recipe)
            src = p.lab/'Candidates'/(name+'.wav')
            samples = np.frombuffer(p.run(['-v','error','-i',str(src),*p.raw,'-']).stdout,'<f4').reshape(-1,2)
            start = p.frames(offset)
            mix[start:start+len(samples)] += samples
            if publish:
                shutil.copyfile(src, p.lab/'Selected'/src.name)
                shutil.copyfile(src, p.out/src.name)
        proof = p.lab/'Review'/('Dock'+kind+'.wav')
        p.write(proof, mix)
        results[kind] = p.analyse(proof, mix)
        print(kind, results[kind]['LUFS'], results[kind]['dBTP'], results[kind]['bandPercent'])
        reel.append(mix)
    p.write(p.lab/'Review'/'Stations.wav', np.concatenate(reel))
    (p.lab/'Review'/'stations.json').write_text(json.dumps(results, indent=2)+'\n')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--publish', action='store_true')
    render(parser.parse_args().publish)
