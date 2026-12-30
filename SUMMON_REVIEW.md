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

