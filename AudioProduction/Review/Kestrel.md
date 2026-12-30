# P7-Kestrel opening

The 26-second transmission starts after the menu launch sound. W-03 addresses the prototype as Kestrel. The captions follow the spoken lines and leave a pause for the switch.

## Audio sources

Sound generated four original recordings for this mix. Each source is a stereo 48 kHz WAV in `AudioProduction/Originals`. Run `python Tools/Audio/wake.py` with NumPy installed to rebuild the six game clips in `Assets/Lab/Audio`.

| Recording | Unity clips | Mix |
| --- | --- | --- |
| KestrelVO | W03Transmission | The dry VoiceCaster performance is leveled phrase by phrase. A faint metallic modulation and short reflections suggest a speaker grille. Dialogue goes to Master. |
| KestrelTheme | WakeScore | A soft piano motif returns over strings and a low synth pulse as Kestrel wakes. The Music slider controls this layer. The original WakeScore recording remains available for comparison. |
| VisorStart | VisorOnline | A brief electrical sweep and focus chime share the frame when the visor lights at 13.3 seconds. W-03 pauses for this cue. The Environmental effects slider controls it. |
| WakeMechanisms | WakeMachinery, ReleaseDown, ReleaseUp | The arm servo, six bolts, pneumatic shutter and radio static play on the picture timeline. The switch sounds follow the fingertip. All use Environmental effects. |

## Review

Run `OpeningPreview.Run` in Unity batch mode with stereo audio to capture the menu and opening. `OpeningPreview.Cinema` records the opening alone. The amber release turns green at the press, before W-03 speaks Kestrel’s name. A quieter spring returns the cap. The light remains on. Listen for a single startup sound between “You're the only prototype” and “They haven't tested you yet.” Skipping should silence the opening before the tutorial.
