# P7-Kestrel opening

The 26-second transmission starts after the menu launch sound. W-03 addresses the prototype as Kestrel. The captions follow the spoken lines and leave a pause for the switch.

## Audio sources

Sound generated five original recordings for this mix. Each source is a stereo 48 kHz WAV in `AudioProduction/Originals`. Run `python Tools/Audio/wake.py` with NumPy installed to rebuild the seven game clips in `Assets/Lab/Audio`.

| Recording | Unity clips | Mix |
| --- | --- | --- |
| KestrelVO | W03Transmission | W-03 keeps his original phrasing and intonation. A parallel vocoder follows the vowels, with metallic modulation and two short reflections. Dialogue goes to Master. |
| FacilityVO | SystemsOnline | A separate female VoiceCaster performance announces “P7. Systems online.” A short reflection gives the facility voice a different sound from W-03. The same dialogue source plays both voices. |
| KestrelTheme | WakeScore | A soft piano motif returns over strings and a low synth pulse as Kestrel wakes. The Music slider controls this layer. The original WakeScore recording remains available for comparison. |
| BootRelay | VisorOnline | A relay engages on the first lit frame at 13.3 seconds. The motor drops in level under the announcement. The Environmental effects slider controls it. |
| WakeMechanisms | WakeMachinery, ReleaseDown, ReleaseUp | The arm servo, six bolts, pneumatic shutter and radio static play on the picture timeline. The switch sounds follow the fingertip. All use Environmental effects. |

## Review

Run `OpeningPreview.Run` in Unity batch mode with stereo audio to capture the menu and opening. `OpeningPreview.Cinema` records the opening alone. The amber release turns green at the press, before W-03 speaks Kestrel’s name. A quieter spring returns the cap. The light remains on. Listen for the relay and a single system announcement between “You're the only prototype” and “They haven't tested you yet.” The captions should identify the system, then return to W-03. Skipping should silence the opening before the tutorial.
