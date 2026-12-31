# Equipment stations

The station releases a field, the instrument travels and the robot takes its energy. Keep the first contact rounded. A short motor movement and brushed steel connect the three machines. Preserve the timing of the hand and avoid extra impact sounds on trigger entry.

| Ability | Motion and material | Hand contact |
| --- | --- | --- |
| Transfer | Draw the two blue arcs inward with reversed induction and a soft pressure change. The right capacitor settles into two registers of glass resonance. | 482 ms |
| Ignition | Bring up gas flow under a fine sizzle. The left igniter takes a low, warm flame with a short furnace tail. | 470 ms |
| Psylink | Let the rotating field widen as the socket opens. Lower the resonance into the left palm as the disc settles and the covers close. | 795 ms |

## Rebuild

Run `python Tools/Audio/stations.py` from the project root using the normal Python, NumPy and FFmpeg setup in [AUDIO_PIPELINE.md](../../AUDIO_PIPELINE.md). Listen to `AudioProduction/Review/Stations.wav` in the order above. The script renders six stereo candidates, saves individual layers outside Assets and writes [measurements](../Review/stations.json). Add `--publish` to update the six 48 kHz PCM masters in `Assets/Lab/Resources/ControlAudio`. Preserve their Unity metadata.

The reel combines the two parts at unity gain. In play, the Weapons mixer receives a spatial release at the pickup (0.38 volume) and a close sound panned toward the receiving hand (0.40 volume). `StationField.Intake` signals actual contact. An interrupted animation never queues a late catch. Relay and rigs without a reception animation use the same contact interval on the audio clock. Keep the old latch and particle audio out of this path. Psylink's normal targeting and launch cues are separate.

## Sources

All layers use Transfer's own OpenAI Sound recordings under the account terms documented in the [source ledger](../Licenses/sources.json). The [render script](../../Tools/Audio/stations.py) verifies source hashes and specifies cuts, direction, speed, filters, gain and fades. No third-party game audio is used.

| Recording | Use |
| --- | --- |
| PrecisionDrive, Blade, RotorFoley | Carriage travel, brushed steel and receiver, shared by all three |
| Induction, Pressure | Electrical intake and pressure for Transfer, filtered gas detail for Ignition |
| Burner, Embers | Burner onset, sustained fire and low-level sizzle between cracks |
| LightField | Field resonance and decay for Transfer and Psylink |

For a regression check, approach the active docks in IntroSequence, Level1 and Level2. Check READY to ISSUED, exactly one release, exactly one contact and a clean tail beyond field cleanup. Verify the normal Psylink lid sounds still play when aiming after installation.
