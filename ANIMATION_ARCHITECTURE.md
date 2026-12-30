# Transfer • Animation architecture

## Current handling

See SUMMON_REVIEW.md for the new per-hand state machine, empty pose channels, input arbitration, materialization, hold and release. Earlier descriptions of permanent grips and rear draw are historical.

## Where a pose comes from

| System | Runtime ownership | Safest editing point |
| --- | --- | --- |
| Arms | Assets/Prefabs/PlayerAndCam.prefab contains FPS_ARMS_LEFT and FPS_ARMS_RIGHT. Each has an Animator using Assets/Models/FP_Dummy.controller. The opposite branch is stripped from each instance. | Copy Assets/Models/FPS_ARMS.fbx into an isolated Blender project for new skeletal work. Keep the names, joint axes and bind matrices. |
| Glove skin | LabTool.FitArms swaps in the ManipulatorLeft and ManipulatorRight meshes and materials, retaining the skinned hierarchy and bounds. | Check skin weights against that exact bone array. Changing a mesh will not fix a wrong grip. |
| Native animation | Assets/Models/Animations/FP_Idle.anim, GUID ce6c480f963a0ae419220396ed509cba, is a Unity clip at 25 Hz, 3.32 seconds, 822 bindings and no events. Inspect, Psylink, sprint, slide, windup, hold and both throws have separate clip references. Mask_LeftArm and Mask_RightArm live in Assets/Models. | Duplicate the .anim, modify its curves with AnimationUtility and compare through a temporary AnimatorOverrideController. Preserve clip settings, events and masks. Do not infer the live animation from an FBX name. |
| Embedded animation | FPS_ARMS.fbx has a 30 Hz take lasting 1.966667 seconds. Several alternate throw and older idle files coexist. | Use an isolated copy for validation. This take has different timing from the controller idle. |
| IK and blending | FirstPersonMotion solves shoulders, elbows and wrists in camera space in LateUpdate. AnimationStateController supplies the underlying state. The solver fades when transitioning away from FP_Idle. | Review the raw clip with Shot.Clip and the composite with Shot.Idle or Shot.Signature. Changing idle wrist curves alone can be masked by IK. |
| Transfer grip | z_Inspect/Transfer.controller and Transfer.fbx retain the inspect bone. LabTool mounts the visual under its one-bone renderer. KnifePerformance defines Handle grip and Blade pinch on the wrist. | Tools/SignatureGesture.py keys wrist and phalanges. SignatureBuilder samples 31 joint tracks (right wrist and all 30 finger joints) from the isolated SignatureHand.fbx into Resources/BladeGrip.asset. GripKeys interpolates between samples. Change the grip offsets and cosmetic arc separately from the rig. |
| Ignition | Left wrist reverse grip, keyed finger curl and the original IgnitionThrowable hand object. | Tools/SignatureKnives.py builds EmberKnife and ArcKnife with helpers from Tools/LabModels.py. Originals remain under Assets/Lab/Models. The latest blades extend roughly 200 and 203 mm beyond the guards. Both retain the original grip scale. The complete grind now tapers from a 44.9 mm base to a single point. |
| Effects | AbilityFX runs after the pose and derives the edge, arcs and embers from the live mesh transform. AbilityLight.shader renders the effects. | Check scale, emitters, local edge direction, face occlusion and exposure during rotation. Particle renderers on replaced weapon children are disabled at runtime. |
| Character and UI | DummyAnim, MainMenuCharacter, MainMenuState, UpgradeAnimator and TransferLockout have separate controllers. | Keep edits isolated to first person. The test dummy, menu and UI controller assets were outside the signature pass. |

The arm path is Arms_Rig/root/mixamorig8:RightArm/mixamorig8:RightForeArm/mixamorig8:RightHand, then thumb, index, middle, ring and pinky chains. Left uses the corresponding Left names. The arms are Generic with no Avatar and no root motion. The tested skeleton has 38 mapped transforms. These results do not establish compatibility for other avatars or humanoid retargeting.

## Gameplay boundaries

PlayerMovement and WallRun own locomotion. PlayerLook and MoveCamera supply orientation, the live field of view and camera following. LabFoley supplies footfall phase. The small stride offset is applied at render time. Both active AnimationStateController instances on PlayerAndCam read the camera's initial FOV at startup and blend toward 85 degrees while sprinting. WallRun applies its own ground or wall blend. Use the grounded Sprint shot to measure the combined effect. Shots with WallRun disabled isolate the arm controllers.

TransferThrowable owns input, charges, lockouts, launch and teleport. Pressing with a projectile active still requests teleport. Release still checks KnifePhysics.CanLaunch and instantiates the single original projectile on the gameplay ray. ThrowableDetection blends the visible mesh from the grip to that body for roughly the first tenth of a second. Collision can win before that blend completes. IgnitionThrowable uses its own launch and charge path. PsylinkThrowable remains separate. No animation event is required for launch.

Jump.anim contains EndJumpAnimation at 0.766667 seconds. No matching receiver was found in the inspected scripts. It is outside the active first-person idle path and was left intact. Preserve events on all derivatives. Imported FBX subclips and .anim assets have different ownership.

## Evidence and limits

The pre-change asset inventory counted 230 FBXs, 53 Unity clips, 7 controllers, 2 masks, no .blend source and no saved override controllers. Tools/AnimationReview/inventory.py writes source and metadata hashes, import settings, controller-to-clip and prefab links to Logs/TransferReview/Audit. It excludes the Editor probe folder. A new inventory will include the two signature meshes. Runtime overrides exist only in review sessions.

The inventory covers the asset tree. Deformation and animation sampling were restricted to the first-person rig and the test takes. Do not apply the measured error bounds to every imported asset. See ANIMATION_WORKFLOW.md for the repeatable procedure.
