# P7-Kestrel opening

The 26-second transmission starts after the menu launch sound. W-03 addresses the prototype as Kestrel. The captions follow the spoken lines and leave a pause for the switch.

## Audio sources

This mix uses six original Sound recordings. Each source is a stereo 48 kHz WAV in `AudioProduction/Originals`. Run `python Tools/Audio/wake.py` with NumPy installed to rebuild the six game clips in `Assets/Lab/Audio`.

| Recording | Unity clips | Mix |
| --- | --- | --- |
| KestrelVO | W03Transmission | W-03 keeps his original phrasing and intonation. A parallel vocoder follows the vowels, with metallic modulation and two short reflections. Dialogue goes to Master. |
| KestrelTheme | WakeScore | A soft piano motif returns over strings and a low synth pulse as Kestrel wakes. The Music slider controls this layer. The original WakeScore recording remains available for comparison. |
| PowerCore, VisorStart, Induction | VisorOnline | An electrical contact sounds when the eyes light up at 13.30 seconds. Two brief surges of electrical crackle follow the hum as it glides from 73 to 104 Hz. The pitch settles as the head comes up at 13.97 seconds and fades out by 14.38 seconds. The Environmental effects slider controls this sound. |
| WakeMechanisms | WakeMachinery, ReleaseDown, ReleaseUp | The arm servo, six bolts, pneumatic shutter and radio static play on the picture timeline. The switch sounds follow the fingertip. All use Environmental effects. |

## Review

Run `OpeningPreview.Run` in Unity batch mode with stereo audio to capture the menu and opening. `OpeningPreview.Cinema` records the opening alone. The amber release turns green at the press, before W-03 speaks Kestrel’s name. A quieter spring returns the cap. The light remains on. Between “You're the only prototype” and “They haven't tested you yet,” listen for a continuous rise in pitch that levels off when the head is upright. Let the charge fade into the score before the pod starts opening. Keep the visor close-up clear of dialogue and captions. Skipping should silence the opening before the tutorial.
