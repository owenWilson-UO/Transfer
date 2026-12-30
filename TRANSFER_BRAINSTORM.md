# Transfer — art direction and future polish

[Project on GitHub](https://github.com/owenWilson-UO/Transfer) · Unity 6000.7.1f1 LTS · Character and sound iteration

## The brief

**You are an untested prototype escaping the facility that built you.** The player should be able to infer that from a glance at their hands, the equipment in front of them, and the room beyond it.

The priority is a cohesive, semi-realistic world. Improve the character models and bring assets from different packs into the same visual style. Keep Transfer’s sci-fi identity and the movement players already enjoy. Keep movement physics, controls, ability timing, and battery progression intact. Redesign the spaces around those mechanics. Fix hitboxes, unsafe teleports, and unintended exploits without removing legitimate shortcuts. Animation, graphics, sound, and a wrist-mounted pause display should reinforce the same world.

## Why players keep running

Owen kept retrying to beat his time even after earning every battery. That is the strongest reason to keep the current loop. The redesign should help players spot a faster line, practice it, and immediately see whether it worked. Battery targets are useful milestones. Personal bests give players a reason to return after the last one.

## Control room and opening

The orange-eyed maintenance worker W-03 cleaned the cages after the company's weapons tests. When people arrive for testing, W-03 deliberately overrides the lock on Pod 07. P7-Kestrel is the only prototype built to wield Transfer, Ignition and Psylink. The trial counter still reads zero. W-03 is betting on an untested machine to escape and shut the facility down.

Click W-03 to see the chair swivel and the worker nod before returning to the keyboard. Play pans to the computer. Tutorial starts the 26-second transmission, which can be skipped with Space or Escape. Selecting an individual level bypasses the opening. W-03 presses the manual release with his right index finger and loops the pod camera to cover Kestrel’s escape. Players discover each ability at its pickup.

For the next review, check whether a new player can explain why W-03 chose Kestrel. Watch the violet ring against a moving platform, try a blue discharge during slow motion and time a slide just as the fire clears. Keep the center of the screen legible for the next jump.

### Story possibilities for later development

W-03 appears to betray P7-Kestrel. Keep the cause open for now. In one version he chooses to turn against Kestrel. In the other, the CEO discovers W-03’s part in the escape. W-03 fights back and the CEO rewires him to hunt Kestrel. The player should believe W-03 betrayed them until the ending reveals that he fought the CEO to the end and meant what he said in the opening.

Keep the opening sincere. W-03 calls the prototype Kestrel. The number 07 identifies the pod.

**Possible payoff on the main menu.** Give players time to grow fond of W-03 and get used to finding him at his desk. If Kestrel has to destroy him, the next time the player returns to the main menu, his chair is empty. Keep the familiar camera angle and the monitors running. The fans hum, but the typing and mouse clicks are gone. Let players notice his absence on their own.

## Campaign environment pass

The white lab is the common thread. A warm diffuser in a dark service recess marks the rhythm of the corridors. Perforated acoustic tiles, glass observation rails, brushed frames and a darker deck edge repeat at the next doorway. A subtle difference in sheen separates the path from the machinery. Keep the strongest moving highlights for tools and interactions.

| Room | What changed in this build | Next route comparison |
| --- | --- | --- |
| Diagnostics | An empty 07 charging socket, transit sign, illuminated jump and slide lanes, a recovery ledge and a marked Transfer station. | Compare a single long wall run with an early landing on the shelf. Check the first unobstructed view of the pickup. |
| Cultivation | A bank of planted beds leads to the flooded basin. Broad staggered pads and a narrower line run below glass service galleries. | Compare the two crossing times and count how often a player clips the lip when coming off a wall. |
| Cryogenics | Refrigerated cases, pale fluted ice, hanging icicles, blue coolant and two ways up to the first ledge. Added landing pads break up the long basin crossing. | Try the steps and the single raised block. Watch for dead time waiting for a charge after the crossing. |
| Lockdown | Alternating low barriers replace the cart and loose clutter on the chase route. A recovery shelf flanks the moving section. Thermal rails mark the Ignition hall. | Vault the barriers, then try weaving through the open sides. Check the chase timing on both lines. |

Transfer is discovered after the tutorial drop, Ignition in the planted corridor on Level 1 and Psylink by the link wall on Level 2. On direct entry, missing prerequisite tools are physical pickups at the lift. Test a fresh start separately from a continuous run.

## Relay 07

Choose **Play → Relay 07 → Start**, one step past Level 3. Press **R** for a fresh attempt and **M** to return to the menu. This separate course uses the existing movement controller and its own empty starting inventory. The original campaign remains available.

| Section | Reliable route | Faster idea to test |
| --- | --- | --- |
| Transit | Take the right deck around the baffles. | Jump onto the left wall, chain a wall run into a landing, or time a Transfer throw across the gap. |
| Shutter | Walk around either end. | Slide under the center and aim for the next room before standing. |
| Containment | Follow the left walkway. | Pull the violet shuttle into line with Psylink, jump the gaps, or save a Transfer for this crossing. |
| Thermal seal | Pass through an outside opening. | Throw Ignition early enough to clear the center as you arrive. |

Pick up Transfer between the docks, Psylink before the shutter and Ignition after the moving platform. A fall or restart clears the course inventory. The clock uses the existing scaled game time, including slow motion. Crossing the blue line or launching Transfer starts the clock. The run shows a halfway split and stores the best local time for this course. The trial grants no campaign batteries. Review the start rule for pre-throws and keep comparisons on the same loadout and build.

## Playtest and redesign

- **Prior reports.** Friends found unreliable hitboxes and places where a knife escaped the map. Record the scene, a screenshot of the aim point, starting position, type of knife, and whether the player teleported manually. Avoid declaring a room fixed until the original throw has been reproduced and retested.
- **Collision checks.** Try thin walls, seams, corners, low ceilings, firing while pressed against a wall, throwing at a moving platform, and simultaneous tools. Include slow motion and different frame rates. A valid route keeps its speed. An invalid landing must leave the player inside the map with another throw available after the normal cooldown.
- **Route review.** Record one first attempt and five repeat attempts. Mark forced stops, waiting for cooldowns, confusing landings, and spots where a cleaner line saves time. Compare the median and fastest runs and ask which shortcut the player wants to try again.
- **Campaign pass.** Review the tutorial and each of the three levels in turn. Preserve favorite rooms, sketch alternatives for awkward sections, and test the geometry before detailing it. Leave clear sightlines for long throws and ways to recover from a missed jump. Keep deliberate in-bounds skips if they require skill.

## Character update • instrumented test dummy

The player and W-03 share a ceramic chassis. W-03 sits alone at a bank of security monitors in a dark, enclosed booth overlooking the pods. A ridged yellow hard hat with a three-lamp work light, blue maintenance suit, reflective bands and W-03 badge identify the worker from both sides of the glass. W-03 has amber optics. The selected sleeper’s optics change to cyan during early wake. The test units retain their orange coveralls, TEST patches and quartered calibration targets.

To rebuild W-03 alone, run Blender 3.6 from the project root with `--background --python Tools/LabModels.py -- --worker`, then use **Transfer → Rebuild control room** in Unity. The separate Worker03 export keeps maintenance equipment out of the test unit prefabs.

The menu worker uses the original idle clip with a seated pose applied after animation. The hands reach for the controls and the chair turns toward Pod 07 during the transmission. The CCTV views are still captures of the levels. To refresh them, run Unity in batch mode with `-executeMethod SecurityFeeds.Bake -quit`. The monitor shader draws the moving traces, sweep and status lights. The sleeping units and Relay docks reference the same static model. First-person forearms and the wrist console use a separately fitted sleeve on the existing bones. Studio lighting in the inspection images differs from the in-game lighting. The folds are modeled into the garment. They move with the rig and have no live cloth simulation.

### First-person arm and knife animation

The two arms share the footstep clock. The motion layer poses the shoulder, elbow, wrist and fingers after the base animation. It blends the stride with a low slide, side-specific wall balance, rising and falling motion, and a landing response. Held blades follow their hands. Each successful throw starts the wrist snap and hand opening on the original launch event. Collision detection stays on the gameplay trajectory. Pausing stops the motion clock. Inspection and Psylink retain their authored poses.

In the standing pose the elbow sits behind the fist, with about seven degrees of wrist bend. Transfer uses the original FP_Windup and FP_Throw poses as landmarks. The wrist rolls outward and draws low on the right, then sweeps forward from the current hold position. A short tap skips the rest of the draw. The fingers open through the flick and the arm eases back over the remainder of a 530 ms throw. The rendered knife follows the moving grip for 33 ms and meets the projectile at 105 ms or on earlier contact. Ignition keeps its 52 ms handoff.

Run `MotionChecks.Transfer` in Unity batch mode with graphics enabled for a silent 60 fps review in `Logs/TransferCast.mp4`. This stages two charges and sends a held press and a tap through a virtual gamepad. It checks standing wrist bend, frame-to-frame wrist rotation and successful launches.

Run the Unity batch method `MotionChecks.Run` with a graphics device to capture a silent 30 fps review clip in `Logs/ArmMotion.mp4`. The editor stages movement along Relay 07 and launches each knife through the game code. It bypasses normal input and omits the overlay HUD.

### Animation review checklist

- Review the idle, button press, chair turn and wrist reach in profile. Watch the cuff and collar boundaries at maximum elbow flexion and chin tilt. Preserve the worker click target.
- Compare the empty-hand sprint, draw, windup, release, flight and catch from a fixed camera. Keep camera shake small enough to hold the next jump in view. Time the fingers and wrist to the current release event.
- Review the same sequence frame by frame in slow motion with both tools equipped. Test quick swaps, a rejected throw, pausing during windup and landing after a wall run. Keep movement forces and ability timing intact.

## Movement and tool audio

The sound bank has five distinct walk and five sprint strikes per room type. Heel impact, toe roll, a tread scuff and a small servo closure give each strike a slightly different shape. The interval follows horizontal speed, with alternating left and right balance. Wall contact uses the same cadence at a lower level. Sustained crouching and slides suppress steps. A hard landing adds a short weighty impact.

The sound design follows [Audiokinetic’s explanation of heel and toe variation](https://www.audiokinetic.com/download/documents/WwiseProjectAdventure_en.pdf#page=72) and [Playdead’s account of speeding up the heel-to-toe transition](https://www.audiokinetic.com/download/documents/customer_profiles/Audiokinetic_Customer_Profile_Playdead_July2010.pdf#page=3). The room response follows [Microsoft’s overview of direct sound, early reflections and late reverberation](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ee417547%28v%3Dvs.85%29). These sources informed the technique. The recorded material comes from the existing project cues.

Each action has two stereo mixes. The bay returns the nearest reflections quickly. The hall spaces them farther apart and adds a longer diffuse decay. A handful of physics rays estimate local width and clearance at most once every 0.18 seconds while cues are playing, with a fresh reading on teleport. The room model is approximate. Echo tails are baked into each file and fade to silence, with no permanent noise source. A rotating pool of ten audio sources lets one tail finish beneath the next step.

| Action | Audible feedback |
| --- | --- |
| Slide | Initial plate contact, shifting friction and a short catch at the end of the skid. |
| Transfer | Bright electrical release, then an arcing snap and a low pressure hit on arrival. |
| Psylink | Rising actuator noise followed by a two-part magnetic clamp on attachment. |
| Ignition | Air and fuel discharge, then a crackling flare. Thermal seals give a stronger report. |
| Slow motion | Descending pressure on entry and a reversed swell on release. |

The 16-second preview uses the same source WAVs in a scripted sequence. Walking starts in a small bay and the sprint moves into a hall. Slide and landing come next, followed by Transfer, Psylink, Ignition and slow motion. Unity varies timing and gain as the player moves. The preview does not measure the final mix on every playback system.

### Rebuilding and checking the character pass

- Run Blender 3.6 in background from the project root with `--factory-startup --python-exit-code 1 --python Tools/LabModels.py -- --unit --studio`. Omit `--studio` to skip the two inspection renders.
- Run `LabEquipment.Check` in Unity batch mode without automatic quit to regenerate the arm, wrist device, material set and control room and run the opening checks. Rebuilding the control room replaces its generated scene.
- Run `python Tools/LabEffects.py`, then `python Tools/ChamberFoley.py` with NumPy available to reproduce the sound bank and reel. The bank contains 40 stereo WAV files at 44.1 kHz.
- Unity imported 94,425 vertices across 11 material slots for the full body. The menu check compares the animated mesh with the original after import. It also exercises the seated greeting, terminal and opening. Relay checks exercise movement cues with simulated speed and flags, ability sounds through actual throws and impacts, and the hall response. Campaign checks cover fresh spawn, short returns at the starting lifts and physical pickup triggers. Full performance profiling of the pod room and an uninterrupted manual campaign run remain open.

## A family of tools

The first models share a ceramic shell, metal hardware, and dark grip materials. Transfer has a narrow cyan blade, Ignition has a bright thermal core with copper vents, and Psylink is a violet three-jaw magnetic coupler. Check each at rest, in windup, in flight, and on the pickup station. The new segmented first-person hands follow the existing skeleton. The full-body model in the lab is a static chassis reference. The articulated menu worker uses these same parts on the original backflip and idle skeleton.

## Give the whole facility a shared design

Use this checklist when extending the current kit into the remaining connecting spaces.

| Design choice | How it could carry across the game |
| --- | --- |
| Shapes and scale | Repeat a clipped corner from the forearm shell on equipment housings, door frames, and wall panels. Use the robot’s hand as a scale reference for handles, switches, and tools. |
| Materials | Try warm off-white coated panels, graphite joint covers, brushed metal rails, rubber seals, and observation glass. Compare them under the same light so their surface finish and texture detail agree. |
| Color and information | Keep the existing ability colors easy to spot. Use a quieter palette for ordinary machinery. Give room IDs, safety labels, and equipment serial numbers the same lettering and layout. |
| Signs of use | Put scuffs where the wrist meets its dock, chips along cart paths, and grease around service hinges. Leave sealed panels relatively clean. |
| Lighting | Use broad work lights in testing rooms and smaller maintenance lights behind the walls. Keep doors, runnable surfaces, and landing points readable at full speed. |

**Ability rooms.** Phase Research times a moving tracer, Thermal Botany compares three plant samples under radiant heat, and Magnetics suspends test loads. Each lab has its own entrance and an exit toward the associated challenge. A split calibration ring presents Transfer, an induction furnace lifts Ignition out of the hot dies, and three magnetic poles suspend Psylink in a test cell. Approach to bring the tool forward. Crossing the trigger starts the original unlock coroutine. StationField carries the instrument to the receiving socket during the hand animation. The Psylink compartment closes over the seated disc. Only aiming at a valid socket brings it back out. The player can start a cast as soon as the original gameplay unlock completes. LabTool.DisplayModel shares the in-hand prefab selection and uses measured ready scales. At full extension, Transfer measures 365 mm and Ignition 341 mm from pommel to tip. Recheck these values if the hand rig or forge changes. The planted floor introduces Ignition with roots breaking through a drain around the corner. EquipmentBays and ResearchRooms build the scene geometry and EquipmentDock animates the machinery and fields. The pickup scripts own the unlock.

Give each area its own purpose. A test chamber might have measuring marks and observation windows. A service corridor could expose the pipes and cable trays that feed that chamber. A lockdown area could reuse those doors with shutters deployed and warning lights active. The changing conditions should make the escape feel like a journey through one facility.

## Environment checks from the preceding pass

Run ChamberChecks for isolated scene entry and AscentChecks for continuous progression. The journey check stages the player at the three instruments, fires Ignition at the root tangle through its gameplay input handler and checks the lane clears. It checks tool dimensions, approach clearance and retention of Ignition on Level 3. For a separate staged camera pass, run AscentChecks.Run in Unity batch mode with -roomPreview to write 202 frames per approach to Logs/Issue{stage}_{frame}.png at 30 fps. Omit the flag to check size and clearance, interrupt the Ignition handoff with a cast and inspect charge state from tip to knuckle. To rebuild the fixed wrist and finger attachments, run Blender 3.6 with --background --factory-startup --python Tools/ChargeHardware.py from the project root. Keep the FBX metadata and the ChargeGlass shader together with the mesh. Uncharged lenses and their housings stay visible even without an unlock.

| Fixed camera | Before, median ms | After, median ms | After, 90th percentile ms |
| --- | ---: | ---: | ---: |
| Tutorial start | 3.25 | 2.80 | 3.40 |
| Cultivation entrance | 1.81 | 1.47 | 1.89 |
| Cryogenics entrance | 6.23 | 3.19 | 3.43 |
| Lockdown entrance | 3.72 | 2.56 | 2.76 |

These are Unity editor measurements on this machine at 1280 × 720 using Direct3D 11. Each sample includes a camera render and one pixel readback. The test warms up three times and measures 15 renders per view. Results vary across runs, particularly in Cultivation. The largest improvement came from replacing many six-face point shadows with directional pools of light from a few spotlights. The comparison covers four views. It does not measure full gameplay frame times, low-end GPUs or the worst case during a run.

Relay checks cover empty hands, pickup order, a thin-wall throw, landing clearance, a Psylink attachment, Ignition, the pause and resume controls, sensitivity, fall reset and terminal navigation. The opening check covers the worker’s flip, Play pan, scene selection, skip and absence of automatic menu audio. Still needed during playtesting are full uninterrupted campaign runs, the original reported escape locations, multiple resolutions and gamepad navigation through every control.

### Rebuilding the assets

- The Unity editor entry point `ChamberChecks.Rebuild` authors Relay and the campaign scenes, then enters Play Mode. Use a clean branch for scene generation. `ChamberChecks.Run` only exercises the current scenes.
- `RelayChecks.Interface` refreshes the wrist device from the existing left-arm mesh and runs the course checks. `RelayChecks.Run` checks the current device without regenerating it.
- `Tools/LabEffects.py` reproduces the edited one-shot cues from the project’s sound files. The originals stay intact. Preserve the project and audio credits with the build.
- `TransferBuild.Playtest` creates the local Direct3D 11 Windows playtest. Run the Play Mode checks separately with the editor’s batch mode and no automatic quit.

## How we’ll review each art pass

1. **Gather evidence.** Capture the menu character, first-person hands, a pickup, and a representative room from each level. Put them side by side. Mark what already feels like Transfer and identify the specific mismatches in scale, shape, texture sharpness, finish, lighting, or visual clutter.
2. **Choose a look together.** Build two small reference boards around the sealed and serviceable robot designs. Include real lab equipment, industrial robot joints, a door, and a workstation on each. Pick the combination that makes the robot and room feel related. Save one annotated image as the reference for future assets.
3. **Sort the assets.** Start with the arms and body, ability tools and altars, then frequently repeated walls, floors, doors, and elevators. Record each asset’s source, where it appears, what clashes, and the smallest change that would bring it into the chosen style.
4. **Test one room.** Pair one finished forearm and tool with a pickup station, a doorway, and a short stretch of wall and floor. Compare the original and proposed versions from the same camera positions and during the same run. Check animation clipping, route visibility, and frame time before expanding the work.

| Decision | When it makes sense |
| --- | --- |
| Keep | The asset fits the room’s purpose and already looks at home beside the robot. |
| Refinish | The shape works. Adjust the material, texture scale, markings, or wear. |
| Remodel | The proportions, silhouette, or mechanical details clash in a way materials cannot fix. |
| Replace | The object has no convincing role in the lab, or adapting it would take more work than a purpose-built alternative. |

## Supporting polish

- **Animation.** Add small mechanical details such as finger tension around the handle and wrist plates sliding past each other. Preserve input response and release timing.
- **Sound.** Keep quiet intervals. The ventilation loop was removed. Short gameplay cues reuse the project recordings with trimmed tails, filtering and fades. The Psylink ready cue plays once. Listen for repeated footsteps and compare the slide level with the pickup latch.
- **HUD and pause.** The original lower-left hex layout returns with a timed hourglass, a blue blade, a violet chain and an orange flame. Numbers show available uses. Each tool appears on pickup, with a rim showing recharge or free Psylink capacity. The battery balance appears only on the upgrade menu and the elevator results screen. Tab or gamepad Select raises the same wrist projector for upgrades. The layout adapts to the number of abilities found. Hover or focus a tier to see the effect and price below the trees. Installed tiers have check marks. Costs stay at one battery for tier II and two for tier III. The original counters and timers still control recharge. Press P to raise the left wrist and project the controls. Resume, retry, look sensitivity and main menu share the same terminal. Check controller selection, narrow aspect ratios and rapid pause cycles.

## Questions for the first review

Show someone a short clip without explaining the premise. Ask **“What are you playing as? What happened in this room? Which object looks like it came from somewhere else?”** Use their answers to decide what to refine next. If the robot and lab already feel connected, preserve the details that made that work.
