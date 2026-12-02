# v208 supported entry, parry and collision review

The source compiled without errors in Unity 6000.3.23f1. The captured Editor state is recorded in `LOCAL_OUTPUT/animation-continuation-20261014/final-native-state-v208.json`.

The UVCS resolution manifest covered 14 files. Only `Story1WreckFinale.cs` differed after this revision. Both scenes matched their recorded hashes. Test saves were kept apart from player progress.

## Active source and resources

- **Parry171, Slash128, Hop086, Bite078, Tail/ShipSmash097** remain active. Original062 ordinary left attack, legacy walk/run/roll and moving charge remain. New186/194/197/198 actions are preserved but INACTIVE.198 was tested again in207 and reverted after the first probe failed. No rig, bone names, Avatar, rest mesh or skin weights were rebuilt.
- The conservative v192 soft3ms budget for optional attitude alternatives remains. It activates only after freshly fully scoring the existing clear-endpoint route. Every candidate's whole detour search finishes; the cursor resumes later candidates. First/blocked searches still can exceed3ms. Earlier per-detour188 variant is rejected because restarting offsets could starve deeper routes.
- **v204 current-arc entry scoring** now also penalizes a new bite heading when its CURRENT progressed trajectory point lies beyond this frame's real24m/s+.15m root allowance. Previously the whole old-start arc could pass a speed test while switching its late endpoint requested a six-metre jump in one frame. Native before/after trace201 established that discontinuity; this change ranks routes, never moves wood/actors or loosens collision/contact thresholds. v206 adds allocation-free counters `BiteTransitionPenaltyCount`/`LargestBiteTransitionExcess`;206 exercised555 penalties, largest6.899m excess. This is a scoped continuity improvement, not a claim that every contact/layout now works.
- Backups: `Story1WreckFinale-before-v188.cs` is before all current budget work; `Story1WreckFinale-before-v200-entry-facing.cs` is conservative192 before the new arc score. `accepted-source-diff-v208.patch` shows only the current score/counters relative to192. v200 endpoint-only admission orientation and v202 every-refresh bite rebasing are REJECTED; preserved in their named trial backups, not production.

## Native evidence and its limits

All artifacts below are `LOCAL_OUTPUT/animation-continuation-20261014/`. Fixed simulation timesteps and four-camera offline rendering are functional/art evidence, never independent game FPS. These wreck layouts evolve with real physics/wave time; matching scatter seeds are not controlled A/B comparisons.

| Run | Actual result |
|---|---|
|189 controls|Real released thin hull, isolated only in fixture; sprint swim3.800m/.6s; continuous intent auto-climb while actual board moved1.502m; walking ordinary attack; real fracture releases support/lock. No steering/surfing/paddling.|
|192 budget query fixture|14 paired clear-endpoint setups, alternating order: bounded mean4.821/max6.678ms vs unrestricted mean5.063/max7.164ms; one budget yield. No roots moved; fixture state/bones restored.|
|193 clean full film|625frames; first probe64.369mm FAIL, other five pass. Facing planning still spikes38.022ms. Four movies/key sheet now encoded and inspected. Foreground sail/timber hides the actor in several views; no artistic final approval.|
|194/196 parry trial|Native402-image preserved support/hand comparison;196 full625frames probe.720m FAIL, other five pass.194 reverted. Four movies/key sheet encoded and inspected.|
|197 parry trial|Native import rotates shaft backward, forward component-.324. REJECTED; never activated.|
|198/199 parry trial|Authored right forearm/wrist yaw/pitch modifies actual bones; native402images on original Avatar: shaft forward.224→.838, feet<=1.421micrometres, hand<=.993micrometres; six1.1s/60FPS native clip previews retained.199 full625frames probe4.942m/reversal.693m FAIL; four movies/key sheet encoded and inspected.198 reverted.|
|200 admission trial|No reachable supported surface; NO full film, all six999 unattempted.98-entry-facing method never exercised. Honest unconscious fallback; no hit success claimed.|
|201 admission trial|Original171 plus sliced endpoint-oriented entry trial:625frames, probe.943m/landing5.329m/reversal.609m FAIL; remaining three pass. Four movies/key sheet encoded and inspected. Trace caught a late6.19m requested root step vs.95m solved travel. v200 reverted.|
|202 rebase trial|No reachable surface; NO film;999 means unattempted. Ending passed.|
|203 rebase trial|Explicit actor-only real-board fixture,614frames; only throw contact passes, first probe5.017m and final6.117m miss. Natural exhaustion ending, not an invented final hit. v202 rebasing reverted. Four movies retained.|
|**204 current arc score**|Explicit actor-only standing handoff at8s; wood never repositioned. Full625frames, **all six genuine contacts**, max.299mm;4hero/2shark counters. Feet1.323mm, fixed-plant slide1.226mm;0large escapes/0travel overruns, maximum residual.884mm. No eligible neighbor, SAME-BOARD variant. Four movies and key sheet encoded/inspected;177 sightline samples, no head/chest wood blockers in this layout. Ending263samples/25pause/0upright/0clock drift/0paused motion, lost stick/unconscious unarmed shore passed. This is ONE supported fixture, not natural admission or all-layout acceptance.|
|205 full10FPS attempt|Actual supported fixture initially stable, but later no supported admission; NO full film. Honest no-contact exhaustion; held floating/pause/shore passed. This does not validate the main film at10FPS.|
|**206 admitted-film10FPS**|Admission uses30FPS; switches to10FPS at film.01253s,210native samples. All four hero contacts pass (throw39.425mm); final tail passes; reversal tail **misses2.263m**. Feet1.223mm/slide1.250mm,0large escapes/0travel overruns. Ending247samples/25pause/0upright/held clock, lost stick/unconscious shore passed. This is a partial low-timestep pass, NOT full acceptance.|
|207 outward parry re-test|Current204 score plus198, actual support fixture. First probe5.987m FAIL; trial stopped at16.083s, before final contact. Other four attempted contacts pass. `parry-trial-v207-aborted.json` is authoritative; NO full movie/ending acceptance.198 REVERTED to171; partial PNGs/history retained.|

Historical188 all-six movie and19010FPS all-six numerical pass predate conservative192 and current204; preserve them as historical evidence, never current final approval.

## Next production work

1. Diagnose actual supported admission and first approach as one physical route. The stance search can accept a high shark-pose cost even with clear hero feet; dynamic decks then obstruct the real approach. Source/native poses alone cannot establish full paired contact. Preserve read-only trace tools; do not repeatedly move the actor or seek a lucky scatter and call it general acceptance.
2. Fix the reversal's real tail/body approach around the actually moving deck, including low-timestep progression.206 identifies splinter3 blocking native tail anatomy and2.66m downward correction; do not relax5cm, shrink colliders, disable wood, place boards or trigger a fake reaction.
3. Resolve route/entry continuity before promoting outward parry198. It already preserves original support/hand positions and has useful original-Avatar previews; rebuilding another superficial version will not fix root admission. Then re-review actual game/front/side/three-quarter continuously, including contact, fall and shore. Game204 still reads as same-board footwork, not the complete desired spectacle.
4. Validate actual eligible-neighbor hopping when real released geometry allows it, supported fallback, water/HP/random safe handoff, pause and current full10FPS. No surfing or paddling. Keep old ordinary movement/attack.
5. Whole performance remains unfinished: first/blocked facing work and solid geometry still need profiling; independent1080p GPU/player FPS is unverified. The standalone measurements were subject to the [Windows profiling constraint](network-test-launch-constraint.md).

Preserve shipBreakPower1.35 with deferred inactive-body launch, original mesh fragmentation/free gravity/natural buoyancy, voyage patrol,2.39letterbox, no audio, terse black/white UI with colour images,1000HP/both30%/20–35s safe handoff, held face-up wave float and unarmed unconscious arrival. User authorized independent production, no further questions. No user action is currently required. The automation remains useful; do not delete it for a partial successful take.
