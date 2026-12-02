> Superseded by implementation-review-v208.md. No pending native run;198 is INACTIVE and all old RUNNING notes are historical.

# Oct 14 continuation — v186–198; entire objective INCOMPLETE

Current native trial: `RunReviewV199` is RUNNING in the sole Unity Editor 6000.3.23f1, PID16920, Pipeline7800. This Editor was opened only after process inventory and Editor.log confirmed that the former Editor22012 had exited. No second Editor or standalone Player was launched. Do not duplicate the recording or edit Assets before it finishes.

The original human save at this continuation's start was SHA256 DA0FFBB38D301E72633F8830CCACCD5DA78F6A658E93CFF77822E7D791D20E84. Authority: `LOCAL_OUTPUT/animation-continuation-20261014/save-before.json`. Preserve any genuinely newer human progress. Diagnostic saves185–196 were retained separately, and this original was restored after each confirmed stop. Restore it again AFTER stopping199 before any yield. Never restore older AB/51C snapshots.

## Active changes and measured limits

`Story1WreckFinale` now has a conservative soft3ms budget for optional ATTITUDE alternatives once the existing clear-endpoint route has been freshly fully scored. Each attitude's entire detour search finishes before yielding, and the existing candidate cursor resumes other attitudes next pass. Native geometry,5cm contact authorization,3mm escape tolerance, movement budgets and timing are unchanged. First windups and obstructed endpoints can still take the original full search. This is a partial CPU improvement, not completion of the performance target. Backup: `Story1WreckFinale-before-v188.cs` in this task folder. Earlier per-detour budget188 was revised because restarting the first offsets could starve deeper routes; preserve that rejected variant in the task backup, not production.

Native hypothetical192:24 attempted/14 clear-endpoint setups; two alternating-order evaluations per actual timber layout. Fully scored attitude mode: mean4.821ms/max6.678 vs unrestricted mean5.063/max7.164ms; ONE budget yield observed. Root never moved. State/bones restored by the fixture finally. These are small Editor query measurements, not whole-game FPS or proof that50ms stalls are gone. Native193 still recorded a38.022ms facing-planning spike. Independent1080p performance remains unverified under the user's existing network/Player launch constraint.

Native189 current controls PASS: actual released original thin hull isolated only for the fixture; sprint swimming3.800m/.6s, sustained swim intent.2s, automatic climb while real body moved1.502m, ordinary attack while walking, actual original hull fracture releases support/lock. No surfing, steering, propulsion or paddling. This is targeted controls evidence, not full dense-wreck traversal acceptance.

## Animation work

- Tail186 copies original097 rig/skin and changes only rear spine/base/mid arch; native170curves/60FPS/1.5s/.65 contact passed. Full186 still missed probe/reversal, so it was REVERTED. Original097 Tail/ShipSmash remain active; new source/history/resources and controller/set backups retained. Native physical blocking187 was DIAGNOSTIC ONLY,875contacts and up to3.151m proxy lag; two intended contacts still missed. It was NOT installed into Assets/gameplay.
- Parry194 changes actual right forearm roll and wrist pitch on the original171 rig. Native402images confirmed original feet/hand positions within micrometres and a more forward shaft. Natural195 correctly took the no-reachable-support unconscious ending, so no complete fight movie exists for195. Recorder error/999 contacts are retained and must not be described as a full pass. Supported fixture196 recorded a full625frames but probe missed.720m; other five genuine contacts passed.194 was REVERTED to171. Movies196 still need encoding.
- Parry197 is STAGED ONLY and REJECTED: imported Humanoid yaw sent the shaft backward (forward component-.324). Never activate it. Preserve original rig/Avatar/rest/skin.
- Parry198 corrects that authored yaw, with forearm roll12deg and smoothly developing wrist pitch20/yaw-40deg. Original loaded knees, hips, torso, left arm and hand positions remain. Source1.1s/60FPS/.484 cue. Native original Avatar402images: maximum feet1.421micrometres, hand.993micrometres; shaft forward component.224→.838. Full source and native key sheets inspected. Six native1.1s60FPS previews should be encoded after199. It is currently ACTIVE FOR INTEGRATION TRIAL ONLY via `InstallParryV198`, definition backup `Assets/Resources/Encounter/v198/PreviousEncounterDefinition.asset`. Only the cinematic Parry beat changed. Normal left attack062, walk/run/roll, moving charge, other combat clips/rigs/Avatar untouched. Guarded rollback is `InstallParryV198.Revert` if needed.

## Full runs and acceptance

Artifacts are `LOCAL_OUTPUT/animation-continuation-20261014/`.

Original171/097 baseline185: full625frames,4hero/1shark, reversal missed1.075m, others<=46.839mm; feet1.236mm/slide1.263mm. All four movies encoded and key sheet inspected; foreground timber hides action around11s. It predates the CPU budget.

188 (earlier budget variant, zero budget yields): full625frames all SIX actual contacts, max26.260mm,4hero/2shark; feet1.227mm/slide1.480mm; no whole-run large escapes, residual.903mm. Four movies encoded/key sheet inspected. Ending280samples/25pause/0upright/0clock drift/0paused motion, head+4cm/unarmed unconscious shore PASS. Same-board fallback; no real neighbor hop. Clean10FPS190 all SIX max24.783mm, foot1.392mm/slide1.365mm/0escapes; numerical evidence only. Both precede the later conservative whole-attitude slice, so are historical passes, not current final acceptance.

192 includes hypothetical query fixture; all six contacts passed but is not a clean movie/performance comparison. Clean193 of CURRENT CPU source plus171Parry: full625frames, probe honestly missed64.369mm (DO NOT relax5cm); other five passed; feet1.433mm/slide1.600mm,0escapes/residual.818mm, held floating/pause/shore PASS. Four movies encoded, key-sheet art review still needed. This is why a new actual outward parry198 is being tested.

NEXT: finish199 and check its own report/ending before stopping; encode and inspect game/front/side/three-quarter. Keep198 only with actual native contact/continuity evidence; do not promote from source images alone. Check current lowFPS with198 and actual hop/fallback/thresholds. Dense probe/reversal reliability and complete normal-speed artistic approval remain outstanding. Preserve no-audio, minimal BW UI/colour images,2.39bars, voyage patrol, power1.35 deferred launch, true mesh/gravity/buoyancy,1000HP/both30%/20–35s safe handoff and lost-stick wave-float shore bridge. No surfing or fake hits. No commit/push, scene saves, rig rebuild or new numbered network-listening Player.

## Superseding checkpoint — v200 entry orientation trial

199 completed and FAILED probe4.942m/reversal.693m, other four genuine contacts passed; feet1.544mm/slide1.275mm; three large escapes happened in playable combat.198 was REVERTED to171.198 is preserved as inactive source/resources and native402images/six60FPS clip previews, not final integrated improvement. Original171Parry/097Tail remain active.199 four movies still need encoding.

Diagnosed code mismatch: `PlanSharkEntry` called the attack-facing solver as `Entry preparation`, which ranked a .52-second bite from the distant CURRENT shark even though a separate, longer swimming route would be executed first. A new sliced v200 `PlanEntryContactFacing` grades actual first-contact anatomy/endpoint clearance and exposure independently of that unrelated short journey. The original whole-swim-cycle staging and complete physical swimming-route checks still run after choosing the orientation. The real first bite is planned again from the actual arrived pose.98 endpoint tests are sliced at2ms; only <=1mm squared-sum contact endpoints use the new preference; if none clears the previous full method is retained. No root/wood poses moved, time budgets or hit thresholds relaxed. This is a TEST TRIAL, not acceptance. Backup: `Story1WreckFinale-before-v200-entry-facing.cs` in the task folder. Compilation just requested; no benchmark active at this checkpoint.

At the end of trial 199 the test save was restored. The v200 entry geometry, controls and timing still needed a full native run.
