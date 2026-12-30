# Transfer | Ability handling

## Playing the new stance

After the corresponding pickup, hold right mouse for Transfer or left mouse for Ignition. Release to cast. The right button still teleports to an active Transfer. A valid targeted Psylink action still owns the left press. Inspect checks the empty glove when Transfer is available. A pickup or a recharge alone leaves both hands empty.

The two arms have independent clocks. They can prepare together when both abilities are available. The right arm catches the flat near the tip, turns the knife a quarter turn and draws the wrist and knife behind the camera until release. During a slide the empty right arm sweeps diagonally across the lower view as the left hand drops. Each ability takes priority over that hand’s slide pose. The left hand never grasps the knife. Its index and the floating knife use camera up even when looking down. Releasing either button immediately asks the original gameplay code to launch. There is no charge gate. A blocked launch or an interrupted preparation returns to the empty pose.

## Tuning

Select **Assets/Lab/Resources/SummonSettings.asset** in the Unity Inspector. These values affect the presentation. Changing this shared asset persists across scenes. Keep a copy of the values when comparing takes.

| Control | Default | Effect |
|---|---:|---|
| Transfer duration | 0.54 s | Arm rise, assembly, flip, pinch, draw |
| Ignition duration | 0.72 s | Point, ignite, grow, cool, shed |
| Playback speed | 1 | Animation clock multiplier |
| Recovery duration | 0.255 s | Ease out after the 0.32 s cast and follow-through |
| Materialization speed | 1 | Surface growth within the gesture |
| Dissolve direction | 1 | Positive strips from pommel to tip, negative reverses it |
| Dissolve noise | 0.14 | Irregularity of the advancing surface |
| Magma intensity, emissive strength | 1 each | Molten shading and shell brightness |
| Flame intensity, electrical intensity | 1 each | Channel light and blade effects |
| Hover distance, amplitude | 0.024 m, 0.003 m | Fingertip clearance and oscillation |
| Particle density | 1 | Conjuring sparks and cooling fragments |

Global playback and recovery controls do not move the physics launch time. The visual handoff to the actual projectile deliberately has a short fixed time window. Start at the defaults and verify extreme combinations with Tap, MidFlip and RunningCast.

## Authoring and rollback

1. Use the local sessions in ANIMATION_WORKFLOW.md. Open the copied RigCopy.blend in the dedicated Blender process. Keep the original Arms_Rig|Scene action. Run Tools/ChannelHands.py through Blender MCP from the copied rig. It keys both hands and exports ChannelHands.fbx under Assets/Editor/TransferProbe. The saved ChannelHands.blend lives in Logs/AnimationLab. Preserve your edits before regenerating either derivative.
2. Frames 1–11 are the idle curl and release. Frame 21 gathers the fingers for the start of a stride, 26 closes both running fists, 29 spreads the wall-side glove, 31 opens the hand, 41–51 point, and 61 extends the thumb. The previous BladeGrip asset supplies the established flip, handle grasp and blade pinch. It is still needed. The runtime blends the pose library in KnifePerformance and solves the shoulders, elbows and wrists in FirstPersonMotion. No gameplay controller or avatar replacement is required.
3. Refresh Unity. Choose **Tools > Transfer > Bake channeling hands** or call SignatureBuilder.BakeChannel() once in Edit Mode. The baker samples 31 local channels at 60 Hz, checks clip timing and preserves existing tuning assets. Run the Transfer.Review.Tests edit tests after changes.
4. TransferThrowable and IgnitionThrowable own input, cooldowns, charges, launch tests and instantiation. ThrowableDetection moves only the render child during the short handoff. SummonFX coats the shared blade geometry with ChannelSurface, then clips that layer away to uncover the original materials. SignalMesh draws sparks, flame tongues and chips. The glove uses a small shadowless light. The warp is confined to the hot surface.
5. AudioProduction/Specs/mix.json holds the new recording edits. Rebuild with the existing Tools/Audio/produce.py pipeline and the licensed local sources. The new clips are Converge, Condense, ArcHold, SparkTip, Kindle, Crucible, Fracture and Cinders. Existing catch, flip, launch, loop and teleport recordings remain in use. TransferAudio routes the stage cues through Weapons. SummonFX owns their thresholds.
6. Original glove models, knives, original animation sources, events and the previous BladeGrip remain in place. Logs/AnimationLab/BeforeSummon contains working copies of the primary motion and weapon scripts from before this pass. Logs is local scratch space. Preserve these files separately for long-term rollback. Review the working tree before restoring anything so other project edits survive.

## Review

Open **Tools > Transfer > Animation Review**. For automated batches use the local Unity MCP execute_code tool with a unique version for each run. Wait for every done.txt and a clean editor before the next call.

~~~csharp
return TransferReview.Channels(30,"ChannelExample","Teleport,WarpDim,Sprint,WallLeft,WallRight,WallAim,WallCast,WallFire,WallBlock,Slide,SlideCast,Signature,Forge,Dual,Tap,FireTap,Alternate,Cancel,Cutoff,MidFlip,Burst,Benchmark,RunningCast,Heat,Pitch");
~~~

~~~powershell
$py = '.\Logs\AnimationLab\unity\Scripts\python.exe'
& $py Tools/AnimationReview/check_channels.py ChannelExample
& $py Tools/AnimationReview/check_wall.py ChannelExample
$d = (Get-ChildItem Logs/TransferReview/Signature/ChannelExample -Directory | Select-Object -Last 1).FullName
& $py Tools/AnimationReview/check_grip.py $d
& $py Tools/AnimationReview/review.py $d --mp4 1 0.25
~~~

Teleport and WarpDim capture the same throw under normal and reduced lighting. Burst tests the next throw and Benchmark tests a moving transfer. The TransferThrowable inspector controls Warp Duration in scaled seconds, Warp Strength for the lens pulse and Spark Glow for the camera-relative sparks. Setting either strength to zero disables its own layer. TransferWarp reuses a single SignalMesh and restores the lens on completion or disable. The original world bursts and particle system are independent. In poses.csv, warping starts on the frame the active projectile disappears. The runner records the new position on the following frame.

WallLeft and WallRight approach the two outside lanes in Relay 07. The staged runner uses the original WallRun raycasts, camera roll and field of view. WallAim adds pitch and yaw. WallCast and WallFire summon with the hand that was touching the wall. Transfer releases on the right wall. Ignition releases after pushing off on the left because its projectile originates to the left of the camera. WallBlock attempts the obstructed release while still on that surface and checks for cancellation without spending a charge. A cast takes precedence over contact. For empty hands, check_wall.py checks alignment, fingertip depth and the closest vertex of the baked glove and cuff to the hit plane. These are distances to the collider before render-time bob. Decorative trim is outside that test. The projection check measures how far the wrists travel vertically and horizontally in the 1280 × 720 sprint take.

The batch runner stages velocity, camera pitch, ground flags and inventory in Relay07. Transfer uses the Input System virtual gamepad. Ignition invokes the same press/release handler used by the mouse. Cancel and Cutoff explicitly interrupt preparation. Pitch uses reduced scene lighting. Inspect hands.csv for phase, direction, counts and active models (a drawn-back Transfer stays active behind the lens), and poses.csv for wrist rotations, blade axis, finger contact and the active projectile. The automatic checks supplement visual review. Pad checks measure the distal joint proxies, not every skinned vertex.

Batch movies use the real Play Mode camera at 1280 × 720 and exclude screen-space overlay UI. The 30 Hz takes include the stereo Unity mixer output in mix.f32 at the sample rate in audio.rate. The standard review.py encoder exports silent movies. A separate 60 Hz pass provides individual frames for silent quarter-speed inspection when the DSP block exceeds one video frame. The normal-speed reel uses the recorded mixer output. Validate physical mouse feel, HUD overlays, close walls and device performance in interactive play before shipping.


## Verification record

The wall-run and sprint pass used SkimFinal, SkimDetail and WallLift6 for 1,224 frames at 30 and 60 Hz. Compare with WallBase at 30 Hz. The left and right wrists covered 27 and 36 horizontal pixels during the sampled sprint, down from 191 and 208. Vertical travel was 200 and 231 pixels. In steady wall contact the closest finger surfaces were about 7–8 mm from the collision plane. The first left-side throw test exposed the existing blocked launch. WallBlock now tests that case separately from the successful push-off release.

The slide and rear draw pass (RearFinal and RearDetail) checked 1,071 frames in 11 Play Mode takes. SlideCast tests a throw while the left arm drops. Both Signature samples measured 89.9° from the settled catch to the held pose and less than 2 mm of finger proxy drift. At 60 Hz the tip and pommel cleared the camera by 1.217 s. The projectile launched on the scripted input-up frame at 1.950 s. The Unity console returned no warnings or errors at the end of the run.

The initial channeling review used 30 takes across 24 named scenarios and 3,003 inspected transform records. Versions Cast4, Detail4 and Aisle4 were recorded with Unity 6000.7.1f1 using URP. Aisle4 replaces the earlier staged Rapid path that crossed a standby pod. The 60 Hz Signature take launched on frame 117 at 1.950 seconds. The two distal glove proxies stayed on opposite sides of the blade with under 2 mm of drift. Ready poses passed the camera-up check at ±31° pitch. Both quick releases, the two interrupted holds and the teleport into another throw passed. Six Transfer.Review.Tests Edit Mode tests passed. The final Unity MCP console query returned no warnings or errors.

The 30 Hz production-mix capture and silent 60 Hz slow-motion capture are separate Play Mode runs. Lighting, audio variants and physics sample points can differ. The presentation has been inspected from sampled frames and adjacent frame sequences. These checks do not certify all viewing angles, controller mappings, performance targets, interactive mouse feel or the HUD composite.

## Ignition burn review

Run `TransferReview.Channels(30,"CinderReview","Debris,Seal,FireTap,Heat,Pitch,Cutoff,WallBlock,WallFire,Dual,Teleport,Link")` through the local Unity bridge in Edit Mode. Once all takes finish, repeat with `TransferReview.Channels(60,"CinderSlow","Debris")` and check both versions with `Tools/AnimationReview/check_channels.py`.

Debris stages the wooden IgnitionInteractable prefab in the Relay 07 starting bay. Seal uses the actual thermal door. Both use the existing launch handler, flight and collision callbacks. Check burn.txt for the contact and removal frames. The prefab sets a two-second delay. Debris and Seal must each spend one charge, play the launch sound once, stop the ready loop and clear the target on time. The brief visual tail has no collider. Link aims the camera holder at the original shuttle, requests a launch and checks that the shuttle moves to centre without spending Ignition.

Use Tools > Transfer > Audio Review > Ignition to audition the original cuts, the throw, and the contact layers separately. Regenerate the six new mixes with `python Tools/Audio/produce.py --publish FireCast FlareHit Timber Splinter Buckle Char` if the workspace lacks the ignored candidate WAVs. FireCast and residual embers play on the Weapons bus. Impact, crackle, wood break, metal buckle and missed-hit sounds are spatial voices on Environmental Effects. The current thermal seal uses a box collider and the wood uses a mesh collider. New target types should provide explicit material selection if they reuse either collider for another surface.

Review captures use the game camera without the overlay HUD. The stance uses the existing baked finger poses plus camera-relative wrist motion. Check player input feel, moving viewpoints, wall contacts and level-specific placement in interactive play before signing off.

## White-hot Ignition blade

To rebuild only Ignition, run Tools/SignatureKnives.py via Blender MCP with the script global `ember_only=True` in a fresh isolated session created by Local.ps1 Blender. The script exports EmberKnife.fbx and saves the scratch scene to Logs/AnimationLab/WhiteHeat.blend. Refresh Unity and run Tools > Transfer > Bake Ignition blade. This keeps ArcKnife and the hand poses untouched.

WhiteHeat uses the blade UVs to distinguish the edge, bevel, flat and spine. The guard and four ports still use Kiln. The 243.6 mm cutting length starts at 13 mm and ends at 256.6 mm in imported mesh space. If the taper changes, update CuttingEdge in AbilityFX, the coating height in ChannelSurface, the chip path in SummonFX and the ready-pose projection check in TransferReview together. Keep the original grip scale reference in LabTool.

Use the Temper take for a sustained hold and Pitch in reduced light. HeatBlade2 also covers Debris, Heat, FireTap and Dual. The pilot flame stays under the pommel. Edge sparks come in groups of two to four with 0.51 to 1.33 seconds between groups.

### Inward edge and palm turn

EmberKnife has a single cutting lip on imported +X and a squared spine on −X. The upright blade appears with its edge toward screen centre and the palm facing the camera. After the 0.72 s magma reveal the wrist turns 90° between 0.755 and 1.035 s on the summon clock. The blade follows with up to 5.85° of angular lag. Both use camera space and the pommel follows the index tip. Release can interrupt any part of the turn. The visual carries on from the sampled angle as the existing projectile launches.

Capture Forge, TurnCast and Pitch in Animation Review. TurnCast releases at 1.24 s of the take, during the rotation. Run check_channels.py on the version to verify the palm and edge directions, reveal order, held alignment and mid-turn release frame. The hotIn and hotForward columns are the camera-space X and Z components of the cutting-edge direction, separate from the long axis of the blade.

### Psylink palm deployment

The player is a prototype equipped for all three tools. The rogue worker could have selected this unit because it can use every test module. This is an art direction note for the opening. The dormant socket is visible on the player's left palm from the start. The first Psylink pickup supplies the missing disc. Existing save data and inventory rules control access.

The Blender 3.6 source is `Tools/PsylinkSocket.py`. Rebuild only in a fresh scratch scene. The three meshes share the existing Carbide, Nickel and Porcelain materials through the importer on `Assets/Lab/Resources/PsySocket.fbx`. Keep the two hinges named Distal and Proximal. The glove uses its original wrist and ChannelHands finger keys. PsylinkGesture blends the pose and animates the carrier, covers, disc, light and five fingertip connections. OpenAt, PopAt and Ready are seconds on the visual clock. The disc clears the covers before expanding. All five lines stay attached while aiming and fade together on release. The disc has three rotating jaw arcs independent of the five fingertip connections.

Run `python Tools/Audio/Psylink.py` to reproduce the six effects from the verified project recordings. PsyUnlock, PsyLift and PsySeal follow the hatch, ejection and closure. PsyAlign, PsyCast and PsySeat retain the previous magnetic lock, launch and platform impact. All six go to the weapons bus.

In **Tools > Transfer > Animation Review**, record LinkLoad for the first grant without a target, Link for the complete action, LinkSnap for a cast during the reveal, LinkTap for a cast before the covers open and LinkAbort for loss of aim. LinkHold holds aim until a cast at five seconds. LinkStow looks away after a sustained hold. Both verify five live ribbon starts against the actual finger bones and check that they disappear together. Use Forge to inspect the sealed palm during Ignition. The editor grants the Relay trial inventory directly. Each socket take writes `socket.txt` with frame indices for open, pop and launch. A value of −1 means the stage was skipped. Check that quick casts register on the requested frame, interrupted previews consume nothing, the platform responds once and the palm reseals. Gameplay may interrupt the visual clock at any point.

### Body charge indicators

Use a clean Blender 3.6 scene to run `Tools/ChargeHardware.py`. The FBX contains two wrist devices, a reusable heat-resistant index sleeve and a distal focusing aperture. Preserve the mesh names and Cut UVs. ChargeGlass uses the first coordinate for the metal finish or cell index, and the second for the lens and thermal gradients. ChargeHardware mounts six rigid renderers with one shared material on the existing bones. All six parts stay mounted from the first frame, with unpowered glass until the matching unlock. The index plates light from the tip inward. The aperture shares the first cell and never represents an extra charge.

Both forearm meshes have a stepped seat between the sleeve trim and wrist bearing. Run `ManipulatorBuilder.Build()` in Edit Mode after changing the receiver profile. The insert is 26 mm wide in a 27 mm recess centred 19 mm toward the elbow from the hand joint. Parent each insert to the forearm and align its bore to the elbow-to-wrist axis. Transfer uses a fixed 158° mounting angle. The review checks both axes and centres against the animated bones on every meter and socket frame.

The upgrade tier determines installed capacity. Each bright ring is a free Psylink slot. Keep each lens continuous around the cuff with a metal divider between slots. Match the ring pitch in the Blender generator and ChargeHardware.RingGlow (6.45 mm). A full set of linked platforms can still be replaced under the usual rules. Each white-hot plate represents a stored Ignition charge. The bracelet reserves a bulb at launch because the inventory decrements after the active Transfer resolves. Adjacent charged bulbs share a spark. Lockouts, spending and cooldowns remain under gameplay control. The existing HUD stays visible when an arm moves off screen.

Use Cells to step the practice loadout through three tiers and simulate depletion, then Recharge to cast both knives and verify actual replenishment. Link exercises the purple gauge on platform contact. CellRun shows fully upgraded arms through the sprint. These takes compare the renderer property blocks and installed pieces against the practice inventory each frame. Use Slide and WallLeft or WallRight for additional motion checks. Batch camera takes omit the HUD overlay.

### Slow motion

Use `TransferReview.Channels(30,"TimeEcho","SlowFocus,SlowExpire")` in Edit Mode. Both sprint takes call the gameplay ability after one second. SlowFocus uses tier three with a second press at three seconds. SlowExpire uses tier two and runs out automatically. Verify both reach 0.2× speed, then return to 1×. The editor uses the capture interval for the ability clock so slow rendering cannot spend the charge early.

Run `python Tools/ChamberFoley.py --focus-only` to regenerate just the four Slow and Release assets in Resources/Foley. The two room responses share a dry sweep. Listen for widening glitch pulses and deceleration on entry, then the reversed sweep on manual release and automatic recovery.

PlayerMovement exposes Time Echo Strength and Sound Dissipation independently from 0 to 1. The URP pass stores two half-resolution exposures and samples the original scene for each. Inspect the hands, passing door frames and the clear centre of the image. Listen to the recorded stereo mix for the change in footstep detail, short reflections and return of high frequencies on release. The filter processes the listener mix, including other active abilities. The 30 FPS batch recording includes audio when the editor mixer supports capture.
