# Map01 checkpoint — known baseline issue

## BASELINE-UI-001: phase-sensitive inventory preview assertion

The user authorized a checkpoint exception on 2026-12-07 for the existing
`UiWindowsFocusMarkerDevAndEnhanceEffectsWork` sprite-identity assertion at
[BambooProbeEconomyUiTests.cs:689](../../apps/client-unity/Assets/Gameplay/Tests/PlayMode/BambooProbeEconomyUiTests.cs).
This records a visible baseline issue; it does not disable or alter a test.

The control revision was `19529559f9963d1de3b8440f77e3b7d3851938c3`, before Map01
integration and camera refinement. Two isolated copies used Unity 6000.5.9f1,
Test Framework 1.7.0, the same OpenGLCore/Mesa Intel Iris Xe renderer and matched
font caches/package lock. The main working tree was never reset, stashed or
overwritten. Baseline source and LFS artwork were checked against Git objects.
Clone-only Editor changes to `runInBackground` and the package-owned
`SENTIS_ANALYTICS_ENABLED` symbol were recorded separately; gameplay/UI code
was unchanged. GUI comparisons used the same 1125×500 Game View.

| Check | Baseline | Map01 approved-v2 + reviewed camera |
| --- | --- | --- |
| Three standalone runs of the unchanged testcase | 1 PASS, 2 FAIL | 0 PASS, 3 FAIL |
| Full PlayMode suite with actual Game View rendering | 40 PASS, 0 FAIL, 0 skipped | 58 PASS, 0 FAIL, 0 skipped |
| Common tests | All 40 passed | All 40 passed; 18 additional tests passed |

Both revisions failed the same assertion with the same `XichDiem_Movement_P01`
sprite and stack location. The UI, equipment, visual Idle implementation and
testcase source hashes matched. The fixture enters Sandbox before opening
inventory, so the failure also occurs without displaying Map01.

[BambooProbeVisual.IdlePoseAt](../../apps/client-unity/Assets/Gameplay/Runtime/Combat/BambooProbeVisual.cs)
keeps pose 0 for 0.5s and pose 1 for 1s in a 1.5s cycle. Waiting 0.62s does not guarantee
a different sprite: both samples may fall inside the same pose 1 interval.
Read-only per-frame traces showed `P00 → P01` updates on both revisions. The
passing complete GUI runs also exercised the equipment/UI assertions after
this line. Loading/frame timing changes which phase the assertion samples;
the observed failure is not evidence that the preview is frozen.

No new failure was found in the paired full suites. These small Editor samples
do not establish production FPS or a statistical change in flake rate. Prior
user gameplay/camera approval remains the manual experience evidence.

The exception is limited to this Map01 checkpoint and this exact assertion.
Other failures remain blocking. UI, equipment code, wait duration and assertions
are untouched; no ignore/skip or CI suppression was added. Raw XML, traces,
observer code and logs remain outside Git in temporary verification storage.

## Map02 integration follow-up

For the Map02 integration accepted on2026-12-07, the user explicitly authorized
reuse of the same baseline evidence and the same exact sprite-identity timing
exception. The UI/equipment code and the `.62s` wait/assertion remain unchanged.
Map02 checks do not suppress, skip or mark that test as passed. Failures caused
by obsolete NSO028 geometry expectations are separate integration consumers and
must be updated to the approved native Map02 geometry, not covered by this
exception. All other failures require investigation.

## Map03 checkpoint follow-up

On2026-12-08 the user authorized reuse of BASELINE-UI-001 for the Map03
checkpoint only if the full-suite failure matches the same sprite-identity
assertion and no new regression is observed. This is not a skip, suppression,
or a change to the UI/testcase. Other failures remain blocking.

## Map04 checkpoint follow-up

On2026-12-09 the user approved Map04 in CombatArena and authorized reuse of
BASELINE-UI-001 only for the same already-verified sprite-identity timing
assertion. A full PlayMode run is required for the checkpoint. This does not
permit ignoring other failures, changing waits/assertions, modifying UI/equipment
or treating an excepted failure as a pass. See MAP04_CHECKPOINT.md for the actual
full-suite outcome; no suppression is added to the test runner or CI.
