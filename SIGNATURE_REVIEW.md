# Transfer • Signature knives

## Final geometry

The latest request prioritizes blades bigger than their grips. Dimensions below are in millimetres in the Blender source, before the existing Unity mount scales the entire model. The blade length starts beyond the guard. The hilt measurement includes the pommel. Width samples intersect the actual mesh edges 25 mm above and 75 mm below the model origin.

| Model | Exposed blade | Hilt | Blade width | Grip width |
| --- | ---: | ---: | ---: | ---: |
| Ignition | 200.10 | 159.50 | 44.56 | 34.00 |
| Transfer | 202.58 | 160.50 | 44.54 | 34.00 |

Each tip ends at one vertex. The wedge narrows in thickness and width. The handles, arm meshes, hand dimensions and gameplay colliders keep their scale. The final blades are longer than the interim slim pair in the second reference. This supersedes the earlier percentage reduction. The left elbow and wrist now lead forward. The reverse grip exposes the armored glove, orange ring and four hot inserts with the blade level to the left. The right blade stands upright. The subsequent grip revision uses a keyed fist for each hand. The left wrist is rolled toward the player to expose the knuckles without hiding the guard ring. On the right the other fingers stay curled while the index finger and thumb pinch opposite faces of the tip.

## Review the motion

The normal and quarter-speed videos use the same 204 PNG frames, sampled at 60 Hz. There is no audio. Use the contact sheet alongside the video. The flip is part of preparation. A tap releases immediately without waiting to finish the full trick. A release during the flip completes a short cosmetic handoff. Existing launch checks, ammo, hit timing and teleport inputs still have priority.

| Normal time | What to check |
| --- | --- |
| 0.00–0.73 s | Asymmetric breathing, independent finger motion, level left edge and clear center |
| 0.73–0.83 s | Load through the wrist and rise into the flick |
| 0.83–1.10 s | One knife travels along the arc and turns end over end, cyan effect following it |
| 1.10–1.25 s | Index and thumb catch the tip and settle |
| 1.25–1.52 s | Wrist turns a quarter turn, the elbow draws back and both ends cross behind the camera |
| 1.52–1.95 s | Hand remains behind the shoulder while input stays down |
| 1.95–2.12 s | Launch on input-up at frame 117, then the visual mesh joins the projectile |
| 2.12–2.75 s | Open hand follows through and returns |
| 2.75–3.40 s | Reprint, close and return to guard |

## Grip checks

The original per-frame phase stepping consumed part of the pinch when a 30 Hz frame crossed a preparation boundary. The revised timeline retains that fractional time. Both 30 and 60 Hz Signature captures now measure an 89.9 degree change from the settled catch and have both ends behind the camera at 1.433 s. At full draw, the tip is about 20 cm behind the camera plane and the pommel is about 57 cm behind it. In knife coordinates the distal pads sit about 20 mm and 14 mm from the end, on opposite sides. These are measurements of tracked joints and reference points. A visible grip and the pad checks do not establish collision-free skin deformation from every viewing angle.

A held throw launches on the original input-up frame, while the projectile mesh follows the hand briefly during the forward swing. The cosmetic flip has no physics body. The launch, teleport and collision rules are unchanged. No HUD overlay is present in these renders.

## Reproduction and rollback

Use the Signature/QuarterTurn and Signature/Timed takes in Logs/TransferReview for 60 and 30 Hz. Forward is the preceding version. See ANIMATION_WORKFLOW.md and ANIMATION_ARCHITECTURE.md. The Blender action is saved in Logs/AnimationLab/Clasp.blend. Restore the pre-revision scripts and BladeGrip.asset together with the corresponding SignatureHand.fbx from Logs/AnimationLab/BeforePinch if reverting this revision. Check for subsequent edits before replacing anything. Keep the existing metadata and original arm assets.

All illustrated Unity frames are gameplay camera renders from Play Mode in Relay07. The regular Unity editor was waiting at its terms dialog. The final interactive Game view with the overlay HUD remains unverified.
