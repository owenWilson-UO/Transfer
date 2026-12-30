# Transfer audio production

## Start with the review

[Watch the 14-second Unity take](AudioProduction/Review/Transfer.mp4) or [hear the captured mixer](AudioProduction/Review/UnityRun.wav). The camera passes through Control 03, terminal navigation and Back, loads Relay 07 and shows an equipped flame, roll, catch, throw and mid-flight transfer. This is an automated test run with an editor-only inventory grant. It leaves progression alone. The video captures the game cameras, without the overlay HUD. The only edits to the audio are 40 ms and 80 ms edge fades and output encoding.

- [Console comparison](AudioProduction/Review/Console.wav) plays hover A, B, C, selection A, B, C, then Back, with gaps.
- [Inside the Glass](AudioProduction/Selected/InsideGlass.wav) is the full 84.7 s score loop. [Room loop](AudioProduction/Selected/Facility.wav) and [intake](AudioProduction/Selected/Ventilation.wav) play on independent clocks.
- [Longer audition](AudioProduction/Review/Transfer.wav) is a scripted offline mix including two room responses. The MP4 uses Unity's own performance. [Loop joins](AudioProduction/Review/Seams.wav) puts each join at the middle of its four-second window, in order of room, intake, burner and score.
- [Alternate cuts](AudioProduction/Review/Options.wav) plays return B, camera, start A/B, arc, roll, catch, roll B, cast A/B and three arrivals.
- [Direction and event briefs](AUDIO_DIRECTION.md) define the creative gate. All decisions are pending the owner's review. Producing a candidate or putting it into the test build does not approve it.

## Editor workflow

Open **Tools > Transfer > Audio Review**. Choose Room, Music, Console, Transition, Knives or Shift. The waveform, duration and status follow the chosen take. Play mix auditions the mastered PCM file. Next take walks the category in display order. Preview level and playback rate affect the next preview. Original plays the available legacy reference at its asset level. An unavailable comparison means the event lacked a matching reference. Stop also cancels loops.

Drag any source layer to isolate or rebalance a recording, then choose **Play layer balance**. This is a diagnostic sum before bus EQ, compression, crossfade and final normalization. Re-render a chosen balance in the recipe for an exact loop. Approve, Reject and Reset write individual text decisions under AudioProduction/Review. They never delete recordings or switch the published set automatically. The player mix foldout controls the eight exposed levels through PlayerPrefs. Preview gain is separate from game gain.

**Control room** and **Relay 07** start the actual scenes. Enter Play, navigate with the pointer or keyboard, press Escape for Back and choose Relay for practice. Acquire both knives, hold the right mouse button for the roll, release to cast and press again in flight. **Animated run** drives the same journey with the real menu buttons and simulated right trigger. The previous play-mode start scene is restored on return to Edit Mode. In ordinary interactive Play Mode you can hear the live mix. Batch recording uses Unity AudioRenderer, which diverts speaker output during capture.

## Tools and source choices

| Capability | Local check and production decision |
|---|---|
| Effects and ambience | The built-in Sound integration returned original stereo WAVs. Recorded prompts and seeds live in [generation.json](AudioProduction/Specs/generation.json). Timings in briefs are aims. Mark cuts from the actual take. |
| Music | Sound produced two separate instrumental performances. Suspension was selected for its slowly expanding voicings and glass answer. Glass is a more static drone with a discontinuity near 60 s. PedalStudy retains its usable first section. Neither take supplied discrete instrument stems. |
| Unity | The local Coplay MCP server 3.4.18 identified Transfer, Unity 6000.7.1f1, Windows 64. Scene inspection, mixer creation, import, compilation and play checks ran through this bridge. Its audio provider list returned only fal, unconfigured. No provider credentials, paid API or external account were added. |
| Local models | NVIDIA reported an RTX 4070 Ti with 12,282 MiB. No Torch installation or cached model in the checked default environment. [Stable Audio Open](https://huggingface.co/stabilityai/stable-audio-open-1.0) has its own community terms. [MusicGen small](https://huggingface.co/facebook/musicgen-small) lists non-commercial weights. Neither was installed or benchmarked. Revisit before a model download. |
| Editing and mastering | Python 3.10, NumPy 1.25.1 and project-local FFmpeg 9.0.2 from imageio-ffmpeg. Verified EQ, FFT denoising, compression, resampling, tempo, limiter and EBU R128 filters. No system FFmpeg, SoX, Audacity or REAPER executable was found in the checked locations. No DAW is required. |
| Listening | The audio review channel decoded overlapping WAV windows of the generated takes, the selected score, transition and comparison reels, seam cuts and gameplay capture. Code-mode listening copies were mono. Stereo balance, distance and headphone fatigue still need human review. Objective checks were separate. |
| Library fallback | [Sonniss GameAudioGDC](https://sonniss.com/gameaudiogdc/) provides licensed production recordings under its terms. The bundles were not downloaded. Preserve license evidence and never use those recordings as training data. No demo-pack or commercial game samples enter the new masters. |

## Project layout and rights

All paths are relative to the Transfer root. The production tree stays outside Assets.

| Location | Contents |
|---|---|
| AudioProduction/Originals | 15 untouched generated stereo takes and local companion files. Private continuation data is ignored by Git. |
| AudioProduction/Specs | Detailed generation requests and the non-destructive [edit list](AudioProduction/Specs/mix.json). |
| AudioProduction/Licenses | [Per-source ledger](AudioProduction/Licenses/sources.json) with origin, terms reference, specification key and SHA-256. |
| AudioProduction/Profiles | [Master chains](AudioProduction/Profiles/master.json) shared by recording families. |
| AudioProduction/Processed | Isolated, gain-adjusted, time-aligned layers for the Editor. |
| AudioProduction/Candidates and Selected | All 28 masters and the 21 chosen for Unity. The remaining seven alternatives stay outside the player. |
| AudioProduction/Review | Listening reels, decisions, measurements, audit and captured evidence. |
| Assets/Lab/Resources/ControlAudio | Game-ready stereo WAVs only. The sibling TransferMix.mixer contains routing and snapshots. |
| Logs/AudioCheck | Disposable local frames, raw stereo float stream, screenshots and test log. |

The slice uses original Sound generations with no uploaded reference track, commercial game extraction, or purchased source pack. Retain applicable [OpenAI terms](https://openai.com/policies/terms-of-use/) and the account agreement with release records. The ledger records provenance, not a guarantee of exclusivity. Do not treat older credit links as release clearance. Keep third-party licenses with their sources. Distribution of legacy material remains a separate review.

## Rebuild and extend

Use the root PowerShell terminal. The checked workstation already has the dependencies. On a new machine, a project-local virtual environment can use numpy==1.25.1 and imageio-ffmpeg. The scripts look for TRANSFER_FFMPEG, FFmpeg on PATH, the existing animation lab and then the installed Python package. Raw and processed data never need manual conversion.

~~~powershell
python Tools/Audio/inspect_takes.py
python Tools/Audio/produce.py --publish
python Tools/Audio/review.py
python Tools/Audio/audit.py
python Tools/Audio/verify.py
~~~

1. Define the physical event, material, energy, listener, setting, information, emotional purpose, duration and rejection criteria. Vary the actual mechanism or performance between important takes.
2. For new original material, use Sound's generate_audio with the chosen request in Specs/generation.json. Use dedicated instrumental briefs for music, short isolated passes for effects and extra handles for loops. Keep both originals together. The generation service runs through the agent integration, not a stored API key. Repeated seeds are directions, not a bit-exact rebuild. The saved take is the reproducible input.
3. Give each new WAV a unique stem under Originals. Record its source, terms, spec key and digest in Licenses/sources.json. A source hash mismatch stops rendering. For third-party material record author, actual license, receipt, usage restrictions and credit before selection.
4. Inspect onset reports and listen through the actual tail. Choose cuts that exclude leading silence and unwanted sounds. In mix.json each layer array holds source stem, in seconds, out seconds, speed ratio, destination offset seconds, peak dBFS and optional FFmpeg filters. Negative rates reverse a cut. For independent timing append atempo. Use afftdn sparingly for recorded noise, retain natural air and avoid gating sustained flame. No synthesized tone or noise generator is involved.
5. Each recipe names a profile, ceiling, optional RMS target, optional overlap in seconds and publication flag. The renderer resamples to 48 kHz, applies fades and gain, sums layers, filters and compresses, then rotates an equal-power loop crossfade so its endpoints are adjacent source samples. An overshoot, silent file, broken seam or invalid input fails validation. Compare new masters with the dry layers. For example, run `python Tools/Audio/produce.py Flip Cast` to audition a revision without changing the player. Use --publish only for chosen recipes.
6. Unity's asset postprocessor imports short effects as preloaded PCM, the two longer room layers as memory-compressed Vorbis and InsideGlass as streamed Vorbis. The flame is short enough to keep in PCM. Refresh the Asset Database through MCP after publishing outside the Editor. TransferAudioImport.Refresh() forces the same policy over existing production WAVs. Run verify.py after import. After a clean checkout, rebuild the ignored candidate and processed files before using the review window.
7. For a new event, register its candidate family in TransferAudioReview, route a bounded voice through TransferAudio and attach it to the physical event. Avoid per-frame loads and independently playing copies of a prefab loop. Check cancellations, pause, low frame rate and rapid reuse. Preserve playback timing when moving a cue to a new animation.
8. For music, keep a theme brief and the selected full mix. Preserve loop lengths at sample precision. When real stems are supplied, give each its own aligned recipe and identical handles, rate and overlap. PlayAdaptiveScore accepts equal-length, equal-rate bed and detail exports, schedules both on one DSP boundary and leaves the quiet stem running in phase. SetIntensity fades the detail in or out. No alternate level score was commissioned for this gate. The live menu uses the stereo performance, recedes on docking and fades into Start.

## Runtime and test boundary

### Footstep revision

The Steps tab compares five walks and five runs in each of the bay and hall. AlloySole supplies a short steel heel contact. HeelPlate settles against the floor 53–68 ms later for walking and 33–45 ms later for running. SoftStride and QuietSoles give the articulated foot weight, with a small amount of friction from TreadBrush. The room profiles add quiet early returns. The original Foley clips stay available for comparison. Wall runs still use the sprint bank.

Run `python Tools/Audio/steps.py` after production to rebuild [the walk-to-sprint audition](AudioProduction/Review/RobotFootsteps.wav). It uses the stride rates for 4 and 11 units per second, fixed take order, and the same gain for both banks. It omits random pitch and player mixer settings. Relative to the original Foley bank the walk in the bay dropped 10.8 dB RMS and the sprint in the hall dropped 13.1 dB RMS.

The last layer of each walk, run, takeoff and landing is the short steel ring after the latch on the original Blade recording. It represents a lightly sprung joint above the sole. Each take varies the cut, pitch and delay. Keep the pitched-down ring behind the padded contact and check it over a sustained sprint. The room profile processes both together. Adjust the Blade layer in the Steps or Jump tab to compare it with the underlying contacts.

### Floor contacts

Walk, sprint, wall runs and landings use the collider supplied by the movement controller. The robot's original room mix still carries the sole and steel joint. A short floor response plays through the same Movement source, matching its pitch and pan. Each surface has three takes with immediate repeats excluded. The response is lighter on a walk and stronger on landing. Takeoff and the continuous slide retain their separate mixes.

| Floor | Contact | Examples |
| --- | --- | --- |
| HardFloor | Original padded step and joint ring | Test deck, standard deck, plain concrete and unknown floors |
| Steel | HollowDeck panel flex and a muted grid contact | Elevator, service bridge, alloy grip blocks and service shuttle |
| Grate | GridTread with a short secondary rattle | Shelf Grate and grating colliders |
| Tile | Short, low SafetyPane knock with QuietSoles | Clean room panels, porcelain and tile |
| Glass | Brighter SafetyPane contact and a second short resonance | Glass colliders or a manual glass assignment |
| Rubber | SoftStride compression with TreadBrush friction | Magnetic track wall pads, grip walls and catch floor |

For a new floor, add **Footstep Surface** to its collider object or an ancestor and select the finish. The nearest override takes precedence. Otherwise the resolver checks the physics material, known structural names, the shared render material, then object and group names. Give different finishes separate contact colliders if a single mesh spans them. Decorative meshes without a collider do not change the sound.

Under **Tools > Transfer > Audio Review > Floors**, select a take and compare the same hall footfall with and without its response. Play mix auditions the isolated floor layer. To rebuild all takes, run `python Tools/Audio/produce.py --publish` and `python Tools/Audio/verify.py`. The source ledger and generation briefs cover HollowDeck, GridTread and SafetyPane. The rubber treatment reuses the tread recordings.

### Wrist display and suit power loss

Audition the Wrist tab under **Tools > Transfer > Audio Review**. WristFocus uses a small contact from TouchGlass with the first resonance of LightField. WristAccept adds a lower attack and a second contact 52 ms later. Listen for a single soft cue per pointer entry or directional selection. The automatic selection on opening should stay quiet. Confirmation uses the Interface mixer and can finish across a scene cut.

Open and close pause in Play Mode. The hands dip, the wrist rolls up, then WristOnline starts as the lens powers up. WristOffline follows the collapsing screen. Both draw on the same two Sound takes. The transition follows unscaled time and can reverse while the game is paused. Check Resume and Retry, controller navigation, rapid pause reversals and returning to play with a clear view.

SuitFailure combines the PowerLoss chassis hit with Piston, Coil and a lower register of LightField. A single Environmental Effects voice plays through short scene reloads. Check a tutorial fall past the second wall, a checkpoint hazard and falling off Relay. Manual retry should leave this voice silent. The cue adds no wait to the death or recovery logic.

```powershell
python Tools/Audio/produce.py --publish WristOnline WristOffline WristFocus WristAccept SuitFailure
python Tools/Audio/verify.py
```

### Gameplay ambience and Open Circuit

Listen in **Tools > Transfer > Audio Review** under Room and Music. In Play Mode, stand still in the tutorial, pass the pump cabinets by the slide, then run along the suspended cells. The distant room tone should stay audible between footsteps. Air and coolant swell gradually near vents and pumps. Listen for a soft pressure release and a smaller metallic latch from the equipment as you pass. In Relay, trigger the service shuttle and listen for the rail movement followed by a brake at the stopping position.

LabSoundscape starts with LabFoley. It reuses the room probe and scans the scene once for named equipment. Keep the equipment names in its constructor in sync with the scene builders when changing props. Facility, Ventilation and Circulation run independently on Ambience at randomized offsets. PressureBleed and CellIndex share one positional voice with a minimum 2.5 seconds between events. Rail and ShuttleBrake have their own moving voice. Both route to Environmental Effects and fall silent at 17 metres.

Open Circuit is a single streamed 100-second loop on Music. The tutorial begins at the opening, Levels 1–3 enter at 10, 30 and 60 seconds, and Relay starts at 40 seconds. Sustained horizontal speed opens the low-pass filter and gently raises the music. Stopping eases it back down. Pause softens the music and ambience. Check that returning to the menu leaves only the menu mix.

The original Sound takes Transduction and CoolantBank supply the score and pump bed. The equipment cues reuse the project's Pressure, Coil, Piston, Induction and Blade recordings. See the generation briefs, source ledger and mix recipes under AudioProduction. Rebuild and check with

```powershell
python Tools/Audio/produce.py --publish OpenCircuit Circulation PressureBleed CellIndex ShuttleBrake
python Tools/Audio/verify.py
```

### Limb motors and room response

Use **Tools > Transfer > Audio Review > Servos** with **Loop audition** to inspect the four wrist and four knee loops dry. Judge the timing in Play Mode. Each loop combines continuous travel and fine gear movement from separate parts of PrecisionDrive with a softened mechanical texture from WristDrive. Keep the brake and hard stops out of the cuts. Reserve Slipstream for sliding. All layers are original Sound generations. Generation prompts, source hashes and per-take EQ, timing and layer levels live in the same ledgers as the floor responses.

Rebuild with `python Tools/Audio/produce.py --publish ArmDrive0 ArmDrive1 ArmDrive2 ArmDrive3 LegDrive0 LegDrive1 LegDrive2 LegDrive3`, then run `python Tools/Audio/verify.py`.

JointFoley reads the solved pose each frame. Each wrist combines rotation and travel relative to the camera. Each knee follows the boot lifting or swinging forward relative to the body. Each joint controls its own loop, with gain and pitch following speed. The loop stops when the joint settles. A pause clears the previous pose. Preserve the hand bone suffixes and the boot names under Unit 07 joints when changing the rig. All four sources follow their joints and route to Movement.

Treat the drives as mechanisms under the suit. Pitch wrist travel slightly above knee travel. Soften the motor resonance after pitching, let the gears coast through direction changes and keep the metallic accent on the sole. Listen at gameplay volume for the wrist during a glove inspection and the knee between the last two footsteps. The approach draws on [Ben Burtt's motor performances](https://designingsound.org/2009/09/ben-burtt-special-wall-e-the-definitive-interview/) and [mechanical Foley in War for Cybertron](https://designingsound.org/2010/07/27/exclusive-interview-with-the-audio-team-of-transformers-war-for-cybertron/). No audio from either production is used.

Motor source gains top out at 0.047 for hands and 0.023 for boots. Each loop has a −26 dBFS peak ceiling and a −40.4 dBFS RMS target. LabFoley applies a separate 0.43 gain to contact, glide and air before the player's mixer setting. For comparisons, use the same input sequence and playback gain. Seed joint and footstep variations independently in the test copy to keep the same floor contacts across takes. Leave the game's random selection enabled in production.

For the stationary glove check, confirm that the right wrist sounds during the lift (0–0.32 s), goes quiet while held (0.32–0.61 s) and sounds again as it lowers (0.61–1.04 s). No other limb should engage. Verify that pausing mid-gesture leaves no motor running.

Each foot contact stays at the point of impact as the listener passes it. The existing bay and hall recordings carry the short steel ring and initial reflections. Every 180 ms LabFoley measures four horizontal clearances and the roof. The nearest boundary sets the early return delay. Span and enclosure control a single moving Unity reverb zone with 0.24–1.20 s decay. Keep the late return quiet enough to hear gaps between steps. The sends are 0.68 for soles, 0.35 for glide, 0.12 for legs and 0.07 for wrists. The close TransferAudio voices bypass the zone. Other spatial sources that use Unity zones can share the room. This estimates enclosure from colliders and does not simulate sound transmission through walls.

In Play Mode, check a stationary glove inspection before walking and sprinting through induction. Listen for a brief wrist stroke without a footfall. Slide through the gate, run both walls and stop. The last step should trail away behind the listener and the motors should go quiet. Compare a tight lift, a high enclosed chamber and an exposed platform. For a controlled check, play the same Run0Bay take in each space with pitch and volume fixed. Listen past the end of the 293 ms recording for the room alone.

### Takeoff and landing

Treat the robot's feet as articulated hardware with padded soles. SoftStride and QuietSoles carry the load against the floor. TreadBrush follows the toe as it releases. A filtered AlloySole click suggests the joint opening. On landing, two contacts spaced 54–64 ms apart absorb the weight, followed by a muted HeelPlate catch. The source ledger covers these recordings and the shared Blade accent.

Use the Jump tab in Tools > Transfer > Audio Review for three variations per action in each room. The Land entries can also play the archived landing. Rebuild with `python Tools/Audio/produce.py --publish Takeoff0Bay Takeoff0Hall Land0Bay Land0Hall Takeoff1Bay Takeoff1Hall Land1Bay Land1Hall Takeoff2Bay Takeoff2Hall Land2Bay Land2Hall` and run `python Tools/Audio/verify.py`.

Test a standing jump, a running jump, a wall push and a drop. Only a successful push should make the toe sound. Check that the last sprint step and the takeoff do not double up. A fall longer than 170 ms with downward speed above 3.1 units per second qualifies for a landing outside a slide. The gain increases and pitch lowers with speed up to 11 units per second. All these cues share the Movement mixer group.

### Sliding

Use the Slide tab in Tools > Transfer > Audio Review. SlideBay and SlideHall play the initial weight transfer. Their Original buttons play the previous full slide for reference. Glide is the continuous steel contact, SlideAir is the wind layer and Settle is the foot plate returning to the floor. Audition the loops at several rates. The gameplay mix runs them together at reduced gain.

Rebuild with `python Tools/Audio/produce.py --publish SlideBay SlideHall GlideBay GlideHall SettleBay SettleHall SlideAir`, then run `python Tools/Audio/verify.py`. The three new dry Sound recordings are SkidPlate (steel on sealed flooring), Runner (fine edge friction) and Slipstream (air past a shell). The soft contacts reuse the footstep recordings. Mix recipes specify the cuts, room profiles, loop crossfades and level limits.

In the induction course, sprint and slide beneath the amber gate. Check the quieter entry against the last sprint step. The two Movement loops start at independent offsets and follow horizontal velocity between 3 and 19 units per second. Listen for the air to fall away faster than the steel as speed drops. Repeat on open floor and jump early. Floor friction should fade within about 60 ms and the grounded recovery should be absent. Pausing or disabling movement must also release both loops.

### Routing and playback

TransferAudio persists across scene changes. The interlock, wrist confirmation and suit power loss can finish across scene cuts. The room and intake loop independently for 18.94 and 14.81 s. The rear rail and valve move between left and right emitters after an initial five seconds, then wait 10–25 s. A dedicated hover voice rejects overlaps and immediate repeats. A three-voice control pool handles navigation. Selection A and C alternate. B remains available for comparison. Start leaves the existing 0.17 s launch timing intact.

The active left-hand grip gates the burner. FirstPersonMotion triggers the right release at 20 percent and catch at 74 percent of the actual windup. Quick taps bypass gestures they never reach. LabFoley reserves six close voices for equipment and abilities and five stationary voices for contacts. Its successful launch and relocation events use Cast and the correct Shift render. A fresh room probe selects the bay or hall. The Shift snapshot briefly pulls movement, ambience and environmental effects down 5 dB, then recovers in 260 ms. Mouse, physics and charge logic are unchanged.

In the existing project MCP workflow use refresh_unity with compile requested, wait for readiness, then execute `return TransferAudioCheck.RunVideo();` in a dedicated batch editor. RunVideo writes a 30 fps camera sequence and synchronously rendered stereo audio. Wait for PASS slice in Logs/AudioCheck/result.txt, then run `python Tools/Audio/export_capture.py`. Use Run() for a shorter setup without image capture. The opening regression is OpeningChecks.RunSkip in its own batch session, which exits when complete.

[The test log](AudioProduction/Review/UnityRun.txt) records routing, hover suppression, menu selection, flame gating, flip and catch, projectile flight, teleport and measured peak. The captured run measured −6.7 dBTP and −25.4 LUFS integrated. [Candidate metrics](AudioProduction/Review/measurements.json) include true peak, RMS, crest factor, seam jump and energy percentages below 160 Hz, between 160 Hz and 4 kHz and above 4 kHz for up to the first four seconds. Null LUFS indicates insufficient gated duration for a meaningful integrated measurement. Never interpret it as silence.

## Baseline and outstanding work

[All 73 original files](AudioProduction/Review/Legacy.md) have a proposed disposition. [MCP scene inventory](AudioProduction/Review/SceneSources.txt) includes inactive sources. The menu, tutorial, Levels 1–3 and Relay had 1, 19, 17, 57, 14 and 7 sources respectively, each with one active listener. There was no mixer. The previous automatic menu silence check was updated to require three routed beds. Legacy scene references, wrist controls, pickups, elevators, ability scripts and retained historical audio still need their full routing and rights pass after creative approval.

The active slice was captured on Windows in Unity Play Mode. It did not test a standalone build, long headset sessions, multiple speaker configurations or an uninterrupted campaign. The optional two-stem API compiled but was not auditioned with separate musical stems. Hold the remaining surface, traversal, hazard, equipment, UI and weapon families for the owner's decision.
