# P7-Kestrel opening

The 26-second transmission starts after the menu launch sound. W-03 addresses the prototype as Kestrel. The captions follow the spoken lines and leave a pause for the switch.

## Audio sources

This mix uses six original Sound recordings. Each source is a stereo 48 kHz WAV in `AudioProduction/Originals`. Run `python Tools/Audio/wake.py` with NumPy installed to rebuild the six game clips in `Assets/Lab/Audio`.

| Recording | Unity clips | Mix |
| --- | --- | --- |
| KestrelVO | W03Transmission | W-03 keeps his original phrasing and intonation. A parallel vocoder follows the vowels, with metallic modulation and two short reflections. Dialogue goes to Master. |
| KestrelTheme | WakeScore | A soft piano motif returns over strings and a low synth pulse as Kestrel wakes. The Music slider controls this layer. The original WakeScore recording remains available for comparison. |
| BootRelay, Piston, Vent | VisorOnline | The relay and steel impact engage with the first lit frame at 13.3 seconds. The fan accelerates into a steady motor whine while the head lifts. The Environmental effects slider controls this sound. |
| WakeMechanisms | WakeMachinery, ReleaseDown, ReleaseUp, VisorOnline | The arm servo, six bolts, pneumatic shutter and radio static play on the picture timeline. The switch sounds follow the fingertip. A ratchet seats as the head steadies. All use Environmental effects. |

## Review

Run `OpeningPreview.Run` in Unity batch mode with stereo audio to capture the menu and opening. `OpeningPreview.Cinema` records the opening alone. The amber release turns green at the press, before W-03 speaks Kestrel’s name. A quieter spring returns the cap. The light remains on. Between “You're the only prototype” and “They haven't tested you yet,” listen for the impact, motor and ratchet over the score. Keep the visor close-up clear of dialogue and captions. Skipping should silence the opening before the tutorial.
