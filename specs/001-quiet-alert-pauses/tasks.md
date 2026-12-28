# Tasks: Quiet Alert Pauses

**Input**: `specs/001-quiet-alert-pauses/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: required by the constitution (principle VII). The QA Analyst writes the scenarios before any
code; each phase then builds the custom steps its scenarios need. The Lead Developer runs the tests.

**Format**: `[ID] [P?] [Story] Description`. [P] = can run in parallel (different files, nothing
unfinished needed). [Story] = the user story in spec.md. "R1" and so on are decisions in research.md.

## Before code: scenarios

- [x] T001 Write the scenarios from spec.md and quickstart.md in `Pickle/Features/ancient-danger.feature`, `other-alerts.feature`, `options.feature`, `isekai-hunt.feature`, `existing-save.feature`, `loads-cleanly.feature` and `looks.feature`, and list the custom steps needed in `specs/001-quiet-alert-pauses/contracts/test-steps.md` (QA Analyst)

## Phase 1: Setup

**Goal**: an empty mod that loads, and a test map to work on.

- [x] T002 Create `Source/StopBuggingMe.csproj` on the model of `../ColonistNamePlates/Source/ColonistNamePlates.csproj`: net10.0, output to `Assemblies/`, Krafs reference, Harmony compile-time only, copy to the `Mods` folder without `Pickle/Steps`
- [x] T003 [P] Create `Source/Startup.cs`: the one entry point, with one Harmony instance and no patches yet
- [x] T004 [P] Create `Languages/English/Keyed/StopBuggingMe.xml` with every key in contracts/options-page.md
- [x] T005 Create `Pickle/Steps/StopBuggingMe.Steps.csproj` and `Pickle/Steps/Harness.cs` (main-thread helper, log check), on the model of the same files in Colonist Name Plates; `loads-cleanly.feature` passes
- [x] T006 Create `Pickle/Steps/TestMap.cs`: build and load a small test save with a few colonists and no incidents (R5), only as much as the scenarios in T001 need

## Phase 2: Foundation, the pause

**Goal**: prove R1 in the running game before anything is built on it.

- [x] T007 Create `Source/Alerts/ListedAlert.cs` and `Source/Alerts/AlertList.cs` with the `AncientDanger` entry, as in data-model.md, ListedAlert (`ListedAlert.Id`, `ListedAlert.PausesByDefault`, `ListedAlert.RequiredPackageId`)
- [x] T008 Create `Source/StopBuggingMeSettings.cs` with `MayPause` and `SetMayPause`, as in data-model.md, StopBuggingMeSettings (`StopBuggingMeSettings.choices`), and `Source/StopBuggingMeMod.cs` that loads it (no page yet)
- [x] T009 Create `Source/Patches/PausePatches.cs` with the three patches in plan.md, and apply them in `Source/Startup.cs`, `Pause()` first. Null-check each target; one log line for a missing one, and the alerts that depend on it then pause
- [x] T010 Settle the inlining risk (R1): build only the steps listed under "Needed early" in contracts/test-steps.md (in the files T011, T012 and T016 name), then run US1.1 of `Pickle/Features/ancient-danger.feature` and US2.1 of `other-alerts.feature`, and write the result into `specs/001-quiet-alert-pauses/research.md`. If `Pause()` is bypassed, use the transpiler described in R1

**Checkpoint**: push the branch, open the draft PR.

## Phase 3: User Stories 1 and 2, ancient dangers and everything else (P1)

**Goal**: an ancient danger doesn't stop play, and every other threat still does. The two ship together.

**Independent test**: spec.md, User Stories 1 and 2.

- [x] T011 [US1] Steps in `Pickle/Steps/AncientDangerSteps.cs`: place the game's own trigger and letter action, walk a colonist in, compare title, text, type, sound and jump target with the game's own
- [x] T012 [P] [US2] Steps in `Pickle/Steps/PauseSteps.cs`: set the speed and the automatic pause option (and put it back), read speed and pause, fire a raid, send another major threat letter, two alerts in the same moment in either order
- [x] T013 [US1] `ancient-danger.feature` passes; fix what it finds in `Source/Patches/PausePatches.cs`
- [x] T014 [US2] `other-alerts.feature` passes, including a letter titled "Ancient danger" from another source, which must pause. US2.5 uses the options page, so it's left for T017

**Checkpoint**: usable on its own (MVP).

## Phase 4: User Story 3, the options page (P2)

**Goal**: the player decides, alert by alert.

**Independent test**: spec.md, User Story 3.

- [x] T015 [US3] Draw the page in `Source/StopBuggingMeMod.cs` as in contracts/options-page.md, all text from the language file
- [x] T016 [US3] Steps in `Pickle/Steps/OptionsSteps.cs`: open the mod's options window, read the rows, change a switch, write the settings and read them back from the file, close the window
- [x] T017 [US3] `options.feature` passes (its FR-006 and FR-010 scenarios need the monster hunt entry, so they're left for T024), US2.5 of `other-alerts.feature` passes, and the base scenarios of `looks.feature` take their screenshots
  - 2026-12-26: options 6/8 (only FR-006 and FR-010 fail, no `IsekaiHuntEngaged` yet), other-alerts 10/10, looks 2 passed and 3 Isekai skipped (both match mockup round 1), loads-cleanly 3 passed and 1 Isekai skipped

## Phase 5: User Story 5, safe to add and remove (P2)

**Goal**: works in a colony that's already running and leaves nothing behind.

**Independent test**: spec.md, User Story 5.

- [x] T018 [US5] Steps in `Pickle/Steps/SaveSteps.cs`: save and reload with an undiscovered ancient danger on the map, and check that the save file holds nothing of this mod's beyond the game's own mod list
- [x] T019 [US5] `existing-save.feature` passes
- [x] T020 [US5] By hand: remove the mod from a save made with it (quickstart.md, By hand 1), and record the result here
  - 2026-12-26: checked in game by a one-off Pickle run instead of by hand. A save made with the mod, holding an undiscovered ancient danger, loaded in a setup without the mod with no errors, the danger paused the game again, and saving and reloading logged no errors (1 passed)

## Phase 6: User Story 4, the Isekai monster hunt (P3)

**Goal**: "Engaged" doesn't pause; the other alerts of that mod do. Can be left out without touching the rest.

**Independent test**: spec.md, User Story 4.

- [x] T021 [US4] Build a test setup with Isekai Leveling (3657580708), Isekai Creatures (3757560461) and this mod in `../_investigations/sbm-isekai/` (environment-engineer). An earlier setup didn't load them from the Steam folder; settle that first
  - 2026-12-26: built. A leftover link to an older download of Isekai Leveling had duplicated it; with that removed both load from the Steam folder
- [x] T022 [US4] Add the `IsekaiHuntEngaged` entry to `Source/Alerts/AlertList.cs`, matched by its text (R2) and shown only when its mod is loaded (R4), with the start-up check of its text key in `Source/Startup.cs`
- [x] T023 [US4] Steps in `Pickle/Steps/IsekaiSteps.cs`: the "Engaged", "Incoming" and "Raid" letters from the other mod's own text keys, without a reference to its assembly. First check in its code which letter type "Incoming" and "Raid" use: US4.3 expects a pause only if that type pauses without this mod
- [x] T024 [US4] `isekai-hunt.feature`, `loads-cleanly.feature` and the Isekai scenario of `looks.feature` pass in that setup (`-Filter @isekai`, 0 skipped); all of `options.feature` passes in the base setup, FR-006 and FR-010 included
  - 2026-12-26: Isekai setup 12/12, 0 skipped. Base setup: options 8/8, other-alerts 10/10, loads-cleanly 3 passed and 1 Isekai skipped, looks 2 passed and 3 Isekai skipped

## Phase 7: Polish

- [x] T025 [P] Update `README.md`, and the description in `About/About.xml`: it covers two alerts now
- [x] T026 [P] Record the monster hunt and the owner's defaults in `docs/PRD.md` (sections 5.3, 6 and the log), marked as not yet seen by the customer
- [x] T027 Check another language by hand (quickstart.md, By hand 3) and record the result here
  - 2026-12-26: checked by a Pickle run instead of by hand, with the game set to German: all 8 ancient danger scenarios passed (no pause, message unchanged), and the options page opens. The mod has English text only, so its lines fall back to English
- [x] T028 Code review and security review, findings fixed
  - Reviews: code approve with minor fixes, security no issues; fixes applied.
- [x] T029 The full test run passes in the base setup (only the 12 Isekai scenarios skipped), `-Filter @isekai` passes in the Isekai setup with 0 skipped, and the look check: every state of the options page matches mockup round 1
  - 2026-12-26, on the reviewed code: base setup 34 passed, 0 failed, 12 skipped (all Isekai); Isekai setup 12 passed, 0 skipped. Look check: 5 states, all match mockup round 1

## Phase 8: Casino Waves warning (US6, change request C1)

- [x] T030 [US6] `casino-warning.feature` (tag `@casino`) and `@looks` scenarios for the row (qa-analyst)
- [x] T031 [US6] Entry `CasinoWarning` in `Source/Alerts/AlertList.cs`, recognised by patching `NightHorror.MapComponent_NightHorror.SendArrivalLetter` (no reference to its assembly), text key, start-up log line if the method is missing, README, About and PRD
- [x] T032 [US6] Custom steps in `Pickle/Steps/CasinoSteps.cs`
- [x] T033 [US6] Code and security review
  - 2026-12-28: code approve with minor fixes (applied), security no issues.
- [x] T034 [US6] Tests in the base and Casino setups, look check, playtest upload
  - 2026-12-28: the game's screen was blank, so only scenarios that draw nothing could pass. Base 26 passed, 8 failed, 21 skipped; Isekai 8 passed, 4 failed; Casino 6 passed, 3 failed. All 15 failures are the options page not being drawn. Rerun all three with the screen back.
  - 2026-12-28, screen back: base 34 passed, 0 failed, 21 skipped (Isekai and Casino scenarios); Isekai 12 passed; Casino 9 passed. Look check: 5 states, all match the layout of mockup round 1. Upload follows the merge.

## Dependencies and order

- T001 comes before all code. Phases 1 and 2 come before every story.
- Phase 3 needs T010. Phases 4, 5 and 6 each need only phase 3; build them in the order given.
- T021 needs a build of the mod, and can start any time after phase 3.
- Phase 7 comes last.

**In parallel**: T003 and T004; T011 and T012; T025 and T026.

**MVP**: phases 1 to 3, stories 1 and 2 together. Quieting an alert is never delivered without the proof that
raids still pause.
