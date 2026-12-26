# Implementation Plan: Quiet Alert Pauses

**Branch**: `001-quiet-alert-pauses` | **Date**: 2026-12-26 | **Spec**: [spec.md](./spec.md)

## Summary

Discovering an ancient danger, and being noticed on an Isekai monster hunt, no longer pause the game. The
messages stay, everything else pauses as before, and an options page has a switch per alert.

The game pauses inside the method that receives a letter. We note when that method is handling a quieted
alert and skip the pause for just that call (research.md, R1). The alerts are a short list in code; each
entry knows how to recognise its own letter (R2).

## Technical Context

**Language/Version**: C#, `net10.0`, RimWorld 1.7 only (read against 1.7.5041)

**Primary Dependencies**: Harmony 3.0 (compile-time reference; the Harmony mod supplies it),
`Krafs.Rimworld.Ref` 1.7.4984-unstable

**Storage**: the game's mod settings file; nothing in saves

**Testing**: Pickle, with a custom steps project (`Pickle/Steps/`) and a test save the steps build

**Target Platform**: RimWorld on Windows

**Project Type**: RimWorld mod, one assembly

**Performance Goals**: work only when a letter arrives or the game pauses; nothing per tick

**Constraints**: a mistake must end in a pause, never in a threat that doesn't pause; no DLC and no other
mod required

**Scale/Scope**: 2 alerts, 3 patched methods, 1 options page, about 6 source files

## Constitution Check

| Principle | How the plan meets it | Result |
|---|---|---|
| I. 1.7 only | One `net10.0` assembly in `Assemblies/`, no `LoadFolders.xml` | Pass |
| II. Only the pause changes | Only `Pause()` is skipped, only during the quieted letter's own call | Pass |
| III. Updates don't change behaviour | Each alert has its own switch and its own default; only the player's choices are stored | Pass |
| IV. Smallest patch | See the table below. Prefixes and finalizers only, applied from one place | Pass |
| V. Other authors' mods untouched | The monster hunt is recognised by its text; no patch on that mod | Pass |
| VI. No trace in a save | Settings only | Pass |
| VII. Tested in game | Every scenario maps to a Pickle test or a manual check (quickstart.md) | Pass |

Checked again after the design: no violations.

**Patched methods.** The game offers no extension point for the pause check or for a letter's source.

| Method | Patch | Why |
|---|---|---|
| `Verse.LetterStack.ReceiveLetter(Letter, string, int, bool)` | prefix, finalizer | Knows which letter is arriving, and for how long |
| `Verse.TickManager.Pause()` | prefix | The pause itself; skipped only during a quieted letter |
| `RimWorld.SignalAction_Letter.DoAction(SignalArgs)` | prefix, finalizer | The only place that tells an ancient danger from other threats for certain |

If any of the three is missing, one line is logged and the alerts that depend on it pause as normal. The
patches are applied `Pause()` first (R1, inlining).

## Project Structure

### Documentation (this feature)

```text
specs/001-quiet-alert-pauses/
├── spec.md, plan.md, research.md, data-model.md, quickstart.md, tasks.md
├── checklists/requirements.md
└── contracts/
    ├── options-page.md      # layout, text and keys of the options page
    └── test-hooks.md        # what the test steps may use from the mod
```

### Source Code (repository root)

```text
Source/
├── StopBuggingMe.csproj
├── StopBuggingMeMod.cs          # Mod class: settings and the options page
├── StopBuggingMeSettings.cs     # the player's choices
├── Startup.cs                   # applies the patches, start-up checks
├── Alerts/
│   ├── ListedAlert.cs           # one entry of the list
│   └── AlertList.cs             # the two alerts; a new one is added here
└── Patches/
    └── PausePatches.cs          # the three patches and their shared state
Languages/English/Keyed/StopBuggingMe.xml
Pickle/
├── Features/
└── Steps/                       # StopBuggingMe.Steps, builds to Pickle/Assemblies/
```

**Structure Decision**: one small assembly. `Defs/`, `Patches/` (XML) and `Textures/` stay empty.

## Kept easy to change

- **The arrival pause on hunts** (FR-011) is a separate game method that this plan doesn't touch. If the
  customer wants it gone too, it's one more patch and a new name for the second row.
- **The options page wording** is all in the language file.

## Complexity Tracking

No violations.
