"""Run with Python and NumPy to edit the 48 kHz Sound originals for the opening."""
from pathlib import Path
import wave
import numpy as np

root = Path(__file__).resolve().parents[2]
rate = 48000


def read(name):
    with wave.open(str(root / 'AudioProduction/Originals' / (name + '.wav'))) as src:
        assert src.getparams()[:3] == (2, 2, rate)
        return np.frombuffer(src.readframes(src.getnframes()), '<i2').reshape(-1, 2) / 32768


def save(name, x):
    assert np.max(abs(x)) < .98
    print(name, 'peak %.3f RMS %.3f' % (np.max(abs(x)), np.mean(x*x)**.5))
    with wave.open(str(root / 'Assets/Lab/Audio' / (name + '.wav')), 'wb') as dst:
        dst.setparams((1 if x.ndim == 1 else 2, 2, rate, 0, 'NONE', ''))
        dst.writeframes(np.rint(x * 32767).astype('<i2').tobytes())


def region(x, start, end, ramp=.004):
    y = x[round(start*rate):round(end*rate)].copy()
    fade = np.linspace(0, 1, round(ramp*rate))
    y[:len(fade)] *= fade
    y[-len(fade):] *= fade[::-1]
    return y


# Level individual phrases and trim the mouth noise between transmissions.
dry = read('KestrelVO').mean(axis=1)
vo = np.zeros_like(dry)
# Leave an uninterrupted beat for the eye light and its startup cue.
for a, b, start in [(.45,3.82,.45),(4.12,6.62,4.12),(8.35,9.98,8.35),(10.23,11.87,10.23),
                    (12.22,14.61,13.73),(15.81,17.63,16.29),(18.78,20.93,18.78),
                    (21.28,23.08,21.28),(23.36,25.97,23.36)]:
    line = region(dry, a, b, .03)
    line *= .083 / np.mean(line*line)**.5
    pos = round(start*rate)
    vo[pos:pos+len(line)] = line

# A narrow, quiet metallic sideband under the clear voice and two very short
# grille reflections give W-03 a speaker without obscuring consonants.
time = np.arange(len(vo)) / rate
vo *= 1 + .17*np.sin(2*np.pi*73*time)
vo[309:] += .18*vo[:-309]
vo[593:] -= .12*vo[:-593]
save('W03Transmission', .74*np.tanh(vo/.68))

# Give the piano room between lines. Dip for the switch and visor, then
# bring the strings forward as Kestrel looks up and the shutters part.
score = read('KestrelTheme')
gain = np.interp(time, [0,.24,1.6,3.8,5.9,6.8,7.9,8.3,9.7,12.2,13.1,13.65,14.6,15.4,16,17.7,18.7,21,22.9,23.5,26],
                 [0,.65,.58,.84,.8,.85,.31,.36,.79,.78,.38,.42,.84,.88,.62,.8,.63,.64,.65,.53,0])
save('WakeScore', score*gain[:,None])

# Cut the leading silence so light and sound share the same start. Layer
# the short glassy chirp over the electrical sweep as the focus settles.
optics = read('VisorStart').mean(axis=1)
visor = region(optics,.067,1.78)
visor *= np.interp(np.arange(len(visor))/rate, [0,.15,.34,.95,1.64,1.71],
                   [1.65,1.65,.6,.69,.48,0])
chirp = region(optics,1.907,2.51,.012)
offset = round(.11*rate)
visor[offset:offset+len(chirp)] += 28*chirp
save('VisorOnline', visor)

# The switch strokes are played by the actual contact in WakeSequence.
foley = read('WakeMechanisms').mean(axis=1)
down = region(foley,.324,.92)
up = region(foley,2.122,2.42)
down[648:648+len(up)] += .52*up
save('ReleaseDown', down*1.27)
save('ReleaseUp', up*.68)

fx = np.zeros_like(score)


def place(at, a, b, level, pan=0, speed=1):
    sound = region(foley, a, b)
    sound = np.interp(np.arange(0,len(sound),speed), np.arange(len(sound)),sound)
    start = round(at*rate)
    fx[start:start+len(sound)] += sound[:,None]*level*np.sqrt([1-pan,1+pan])


# Shoulder servo, six separate staggered bolts, and a motor under load.
place(6.06,7.1,7.94,.43,.3,.75)
for i, (a,b,gain,speed) in enumerate([
        (4.35,4.61,.85,.84),(6.64,6.77,.53,.68),(7.47,7.76,.84,.97),
        (6.78,7.11,.53,.88),(7.93,8.24,.67,.75),(4.61,5.83,.51,.88)]):
    place(9.81+.2*i,a,b,gain,.4 if i%2 else -.4,speed)
place(15.23,9.21,12.24,1.02,0,1.27)
place(16.91,4.34,4.61,.42,-.3,.69)
place(16.96,7.91,8.28,.49,.32,.72)
# Camera static clears when playback takes over. A brief squelch signs off.
place(18.69,12.42,12.94,1.38,-.12)
place(21.27,12.72,12.94,1.05,.06,1.61)
place(25.79,12.44,12.68,.85,0,1.38)
save('WakeMachinery', fx)
