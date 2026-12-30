# Transfer animation workflow

Read ANIMATION_ARCHITECTURE.md before editing. Work on one move at a time. Record a baseline before writing keys. Keep FBX experiments, UI, scene overrides and tests in Assets/Editor. Store takes under Logs/TransferReview, outside Unity's import tree. Only the two signature mesh prefabs, runtime pose data, materials, shader and gameplay presentation code belong in the player.

## Current ability workflow

The empty-hand and summon system supersedes permanent knife grips. Read SUMMON_REVIEW.md before editing. Use Signature for Transfer, Forge for Ignition, Pitch for the dim pitched-camera test, Cutoff for a left-hand cancellation and Dual for a moving two-hand hold. A pickup restores availability. The visual stays hidden until the player presses the corresponding input.

## Local sessions on Windows

Use the editor in ProjectSettings/ProjectVersion.txt (tested with 6000.7.1f1) and Blender 3.6.1. From the Transfer root in PowerShell, run the following as needed.

~~~powershell
.\Tools\AnimationReview\Local.ps1 Setup
.\Tools\AnimationReview\Local.ps1 Blender
.\Tools\AnimationReview\Local.ps1 Unity
.\Tools\AnimationReview\Local.ps1 Check
~~~

Setup downloads pinned server sources and installs Python dependencies if missing. Skip it when the local environments already exist. It creates project-local environments in Logs/AnimationLab. Git and Python with pip are required. Blender starts a dedicated factory session on 127.0.0.1 port 19876 with automatic execution disabled. Unity starts Coplay's stdio bridge. The observed loopback port was 6400. Never launch a second editor on the same project. If Transfer is already open, use that editor's MCP stdio connection. Let the user resolve any editor terms prompts.

The client starts local MCP stdio processes per request. These tools have code execution capability. Keep the connections local, use only trusted scripts and close the dedicated sessions after review. No global agent configuration is required. Setup pins ahujasid/blender-mcp at b4b723bbe1f26c3c24ac14802c31eabddc50b0d9 and CoplayDev/unity-mcp at a2918e7255010d5dfa7ce0dfc149f4411635f228. Match the Unity package revision in Packages/manifest.json.

Check queries the Unity project resource, rejects another root, activates animation and testing via manage_tools, reads the active Unity scene and queries the Blender scene. Check the returned data after each startup. If instances are ambiguous, set TRANSFER_INSTANCE to the exact ID returned by Coplay. For additional tools create a JSON array in Logs/AnimationLab. Each triple is a tool, its argument object and a unique short label. The client writes JSON results and images there. Activate optional groups in the same call when needed.

~~~json
[
  ["manage_tools", {"action":"activate", "group":"animation"}, "anim"],
  ["manage_tools", {"action":"activate", "group":"testing"}, "tests"],
  ["manage_scene", {"action":"get_active"}, "scene"],
  ["execute_code", {"action":"execute", "code":"return TransferReview.Start(\"Signature\",60,\"candidate01\");"}, "take"]
]
~~~

~~~powershell
$py = '.\Logs\AnimationLab\unity\Scripts\python.exe'
& $py Tools/AnimationReview/local_mcp.py unity request.json
~~~

Use blender as the service name for Blender. Use ["list",{},"schemas"] to query available tools. When editing scripts, use refresh_unity with compile requested and wait for domain reload and readiness before running a take. Wait for done.txt and Edit Mode after each take. A folder or a successful request alone does not establish completion. Read failed.txt and read_console on failure. Use run_tests with mode EditMode and assembly_names ["Transfer.Review.Tests"], then poll get_test_job with the returned job_id. In a dedicated batch session only, TransferReview.FinishBatch(expectedPid) can release the project lock once the editor is clean and idle.

## Reversible rig validation

1. Preserve local changes and record the inventory with python Tools/AnimationReview/inventory.py. Archive previous reports before rerunning it. Keep original files and .meta pairs together. Capture the current Idle and raw Clip first.
2. On a fresh factory Blender session only, send ["exec","bring.py","sourceRig"] and then ["exec","rigExport.py","unchanged"]. The first script requires the factory objects and refuses an existing RigCopy.blend. If the scratch rig already exists, open that copy in the dedicated session instead. Do not run factory cleanup in a working artist scene.
3. Use ["look",{"mode":"frames","shading":"solid","frames":[1,30,60],"max_size":930},"poses"] and inspect the sheet. Run rigAligned.py with exec and compare from Logs/AnimationLab using python ../../Tools/AnimationReview/compare.py source UnchangedBack. Keep automatic bone orientation off, anim_offset zero, 30 Hz and imported armature scale 0.01. Export selected mesh and armature, -Z forward, Y up, applied unit scale, no extra leaf bones, no NLA, only the active action, step 1 and simplification 0.
4. In Unity use TransferRigAudit.Import("Unchanged") only on a fresh probe directory. Use TransferRigAudit.Compare("Unchanged") on an existing import. Verify the rest pose, parent paths, duration, rotations, skin displacement, events, root flags and avatar. Stop on any unaccounted difference.
5. Run editRig.py via Blender MCP against the source action to create a separate Pulse take. It changes the four wrist quaternion curves with a 9 degree envelope. Import and compare Pulse the same way. Keep raw probe assets off the runtime controller.
6. The actual FP_Idle is Unity-native. TransferRigAudit.DuplicateIdle() creates WristPulse.anim once. Reuse the existing copy. Compare Clip with and without replacement Assets/Editor/TransferProbe/WristPulse.anim. Tools/AnimationReview/native-check.cs.txt contains the sample comparison for execute_code. Confirm both temporary overrides disappear on Play Mode exit. Recheck the scene, original GUID, input timing and knife mount.
7. For signature edits, open the unmodified RigCopy.blend and run ../SignatureKnives.py followed by ../SignatureGesture.py via the Blender exec helper. These write the designated new model FBXs and isolated SignatureHand.fbx. Back up those derivative assets before regeneration. LongEdge.blend contains the latest blade geometry. Earlier scratch sessions may also include an older knife scene. Use the latest Signature knives scene. Inspect the keyframes in Clasp.blend at 1, 7, 15, 24, 31, 40 and 61. Refresh Unity, then run Tools > Transfer > Bake signature knives. SignatureBuilder checks 60 Hz, one second and 31 joints. For a gesture-only rebake, invoke SignatureBuilder.BakeHand() through Unity MCP to leave the knife meshes and materials alone. Use the original scripts or a saved action copy for the next edit. Keep test rig imports outside Resources.

## Capture and review

Open Tools > Transfer > Animation Review. Choose 30 or 60 Hz, a unique version and a shot. Use Clip with a compatible arm .anim for raw playback, or supply a temporary replacement on a composite take. Record in Play Mode starts Relay07 for that run. Keep the Game tab visible for end-of-frame capture. Save current Game view takes a still. Use Latest → A, Open A and Open B to review. Freeze, step, seek by timestamp, restart and use 0.25× or 1×. A/B playback uses recorded frames so a paused comparison does not change game simulation.

The benchmark is idle → walk → sprint → throw → teleport → recovery. Additional shots cover idle, walk, sprint, strafe, jump, fall, land, slide, throw, teleport, reacquisition, rapid transitions, raw clip, held Signature, Dim, RunningCast, Tap, Cancel, Heat, Burst and MidFlip. Suite runs all cases. The runner stages movement, body position, velocity, contact flags, inventory and timing. It uses the real animator, IK, gameplay camera, FOV, effects, virtual gamepad input, launch and teleport logic. Cancel directly clears preparation. Heat stages charge and calls the real Ignition launch. Dim lowers lights and ambient illumination for this run. Test collision, real inputs and unconstrained traversal separately. Fixed capture time steps give reproducible sampling, not guaranteed identical physics or particle seeds.

~~~powershell
$take = (Get-ChildItem Logs/TransferReview/Signature/candidate01 -Directory | Sort-Object Name | Select-Object -Last 1).FullName
& $py Tools/AnimationReview/review.py $take --frames 15 49 57 65 74 116 120 124 130 165 178 201 --mp4 1 0.25
& $py Tools/AnimationReview/check_grip.py $take
# For matched takes, set $other to the other timestamped directory.
& $py Tools/AnimationReview/review.py $take --compare $other --frames 15 55 65 121 --name pair
~~~

Each take has request.json, timestamped PNGs, poses.csv and a completion or failure marker. The Python tool checks sequence continuity and timestamps, reports angular speed, acceleration and state changes, builds contact sheets and optionally encodes silent H.264. The trace's airborne flag is the gameplay projectile state. The cosmetic flip is measured from the grip axes. After launch those axes describe the hidden socket. Use tipZ and pommelZ for camera depth before release. Negative values put the points behind the camera. Index and thumb XYZ columns track the distal plates in the knife's local coordinates. The Signature grip check compares both sides of the blade and checks for drift on the draw. For takes marked `rearDraw`, measure the quarter turn from the pinch at 1.10 s, check that both ends and the wrist clear the camera, and verify the input-up frame at 30 or 60 Hz. Older takes retain their original grip expectations. Use Slide to check the diagonal right guard and lowered left hand. SlideCast starts a summon on approach and releases during the slide to test that the ability takes priority.

Open the images. Compare neighboring frames around velocity peaks and all attachment changes. Check silhouette, anatomy, wrist bend, finger contact, weight, acceleration, deceleration, arcs, follow-through, camera obstruction, contact with geometry and transitions at full speed and quarter speed. Check both lit and dim rooms. Fix weak poses in the action, tune IK, blend and sockets in Unity, then repeat the same take. Do not solve a grip problem with the camera. Keep the original next to the candidate. Log any clipping or discontinuities and recheck release latency on taps, early releases and rapid throws.

## Unit 07 body and shadow

The player keeps the original FPSBody animator as a source of leg and spine motion. At runtime PrototypeBody disables both legacy skins. The visible Unit07View mesh uses eight joints and excludes the head and arms. Unit07Caster includes the head, sleeves and both manipulators. It draws only in shadow passes. Its forearm, hand and finger bones are references into the two first-person rigs. The visible and shadow bodies share the same crouch and slide poses.

After changes to CalibrationSuit.py, the Unit07 FBX or either manipulator, regenerate the source models first. Run **Tools > Transfer > Rebuild Unit 07 body** in Unity and keep both generated meshes and their metadata. Check the island boundaries in PrototypeBodyBuilder if a joint or pocket moves in the source. The hardware pivots are in metres. Check that only one nearby recessed light has been given extra shadows and test the shadow cost on target hardware.

Run `PrototypeBodyChecks.Run` in a disposable Unity batch session with graphics enabled and omit `-quit`. Inspect the Unit and Side PNGs under Logs. The side view is a rig diagnostic. A temporary inspection light is active for the idle, flip and ready shots. For a 30 fps gameplay-camera sequence under the authored lights, add `-bodyPreview`. Frames start at `Logs/BodyFrame008.png`. Run `TraversalChecks.Run` separately to test crouch clearance, including a shutter that overlaps the upper cap during a rise.

For knife releases, run `PrototypeBodyChecks.Run` with one flag per session. Use `-knifePreview` for 60 fps held throws and `-quickKnives` for one-frame taps. Inspect `Logs/CastFrame*.png` or `Logs/TapFrame*.png` around frames 86 (Transfer) and 111 (Ignition). Use `-bodyPreview` for close floor throws at frames 187 and 201. The checks invoke the gameplay handlers and sample the projectile mesh before another update can hide a one-frame jump. The held mesh must be inactive and the live blade must start within 1 mm and 0.2 degrees of the grip. Inspect the following frames for a visible pinch through the forward swing and a continuous tip-over above the left index finger. The collider launches immediately along the gameplay path.

Use `-partialKnives` to interrupt the draw and the forge, then inspect `Logs/PartialFrame*.png` at the same release frames. At default playback speed, compare Transfer frames 36–43 against 86–97 in the held take. The wrist rolls after the catch and keeps the blade in the same vertical plane through release. The forward spin should advance about 18 degrees per frame at 60 fps. Ignition stays on the moving fingertip through frame 118 and converges horizontally on the center of the view by frame 124. The projectile retains its upward impulse and gravity.

## Validation status

Both local MCP sessions responded to live calls. Tested Blender scene and object reads, bone and action inspection, F-curve writes, frame changes, viewport and sequence capture, FBX export, reimport and sampled mesh comparison. Tested Unity project identity, scene and component reads, controllers, clips, events, import, refresh, Play Mode, console, screenshots, temporary overrides and five passing Edit Mode tests, including rig bindings, temporary override isolation, hand channel timing and both visual-only prefabs. Relay07 was clean after testing. The final console query returned zero errors or warnings.

The unchanged import matched 38 of 38 mapped transforms and 5,014 Unity skinned vertices with at most 0.0008 mm sampled displacement. Both takes had 30 Hz timing, 1.966667 seconds, zero events, no avatar and no root motion. Blender's separate evaluated mesh comparison sampled 4,542 vertices over seven poses. The deliberate roll reached about 9 degrees. On the native duplicate the 84 sampled poses showed no other local rotation, position or scale changes. The reversible idle comparison predates the signature changes.

The interactive editor was waiting on the Unity Editor Software Terms. In batch mode the MCP screenshot call reported a camera fallback. Review movies use Play Mode renders of the actual 1280×720 first-person camera with post-processing. They omit screen-space overlay UI. The interactive Game view capture path, button interaction and final HUD composite still require validation. The later ability pass and its verification limits are recorded in SUMMON_REVIEW.md.
