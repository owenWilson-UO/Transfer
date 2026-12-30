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
# Leave room for the motor to spin up before W-03 resumes.
for a, b, start in [(.45,3.82,.45),(4.12,6.62,4.12),(8.35,9.98,8.35),(10.23,11.87,10.23),
                    (12.22,14.61,15.55),(15.81,17.63,17.86),(18.78,20.93,19.48),
                    (21.28,23.08,21.55),(23.36,25.97,23.36)]:
    line = region(dry, a, b, .03)
    if a == 15.81:
        # Tighten the silence between “keep it” and “that way”.
        line = np.concatenate((region(line, 0, .94), region(line, 1.12, len(line)/rate)))
    line *= .083 / np.mean(line*line)**.5
    pos = round(start*rate)
    vo[pos:pos+len(line)] = line

def robot_layer(speech):
    # Give the speaker a steady 120 Hz undertone that follows his vowels.
    # Each frame carries the speech energy of each band onto one harmonic.
    # A pitch-period hop keeps the overlapping frames in phase.
    hop = rate // 120
    size = 4*hop
    window = np.hanning(size)
    padded = np.pad(speech, size)
    layer = np.zeros_like(padded)
    bins = np.arange(4, 128, 4)
    phase = np.exp(1j * np.pi * np.arange(len(bins))**2 / len(bins))
    for i in range(0, len(padded)-size, hop):
        band = slice(i, i+size)
        spectrum = np.fft.rfft(padded[band] * window)
        energy = abs(spectrum[2:126].reshape(-1, 4))**2
        spectrum[:] = 0
        spectrum[bins] = np.sqrt(energy.sum(axis=1)) * phase
        layer[band] += np.fft.irfft(spectrum) * window
    return layer[size:-size]


# Keep the dry performance up front so his cadence and consonants carry.
time = np.arange(len(vo)) / rate
processed = vo * (1 + .30*np.sin(2*np.pi*73*time)) + .62*robot_layer(vo)
processed[309:] += .18*processed[:-309]
processed[593:] -= .12*processed[:-593]
save('W03Transmission', .74*np.tanh(processed/.82))

# Give the piano room between lines. Dip for the switch and visor, then
# bring the strings forward as Kestrel looks up and the shutters part.
score = read('KestrelTheme')
gain = np.interp(time, [0,.24,1.6,3.8,5.9,6.8,7.9,8.3,9.7,12.2,13.1,13.65,14.6,15.4,16,17.7,18.7,21,22.9,23.5,26],
                 [0,.65,.58,.84,.8,.85,.31,.36,.79,.78,.38,.42,.84,.88,.62,.8,.63,.64,.65,.53,0])
save('WakeScore', score*gain[:,None])

def startup():
    # The visor lights at 13.30. Keep the first contact and a little of
    # the original electrical buzz beneath the rising tone.
    core = region(read('PowerCore').mean(axis=1), .012, 1.092)
    t = np.arange(len(core)) / rate
    body = core * np.interp(t, [0,.14,.27,.68,.85,1.02], [1.22,1.22,.29,.18,.09,0])

    # Glide up six semitones, settling as the head reaches the top at 13.97.
    # Keep the overtones locked to the same glide for smaller speakers.
    rise = np.clip((t-.12)/.55, 0, 1)
    pitch = 73.4 * 2**((6/12)*rise*rise*(3-2*rise))
    angle = np.cumsum(pitch)*(2*np.pi/rate)
    charge = np.sin(angle) + .64*np.sin(2*angle+.4) + .39*np.sin(3*angle+.85)
    # Let the upper buzz surge twice while the low tone stays continuous.
    pulse = np.interp(t, [0,.14,.32,.43,.66,.86,1.08], [0,0,1,.23,1,.12,0])
    buzz = .23*np.sin(4*angle+1.7) + .12*np.sin(6*angle+.2)
    charge += buzz*(1 + pulse*(.72 + .52*np.sin(2*np.pi*53*t)))
    charge *= np.interp(t, [0,.09,.2,.53,.67,.77,.92,1.075], [0,0,.101,.139,.15,.116,.054,0])

    # Keep the visor transient, then let its bright sweep sit behind the hum.
    air = read('VisorStart')[round(.058*rate):round(.058*rate)+len(t)]
    air -= np.roll(air, 5, axis=0)
    air *= np.interp(t, [0,.06,.24,.67,.84,1.06], [0,1.4,.52,.62,.34,0])[:,None]
    # Gate the induction recording with the same surges and tame its sharp sparks.
    current = read('Induction')[round(1.91*rate):round(1.91*rate)+len(t)]
    current = .165*np.tanh(current*12)*pulse[:,None]
    return .86*np.tanh(((body+charge)[:,None]+air+current)*1.52)


save('VisorOnline', startup())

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
place(19.34,12.42,12.94,1.15,-.12)
place(21.49,12.72,12.94,1.05,.06,1.61)
place(25.79,12.44,12.68,.85,0,1.38)
save('WakeMachinery', fx)
