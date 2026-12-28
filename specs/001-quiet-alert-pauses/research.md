# Research: Quiet Alert Pauses

Written 2026-12-26 with the spec, from reading RimWorld 1.7.5041 and the Isekai mods' code. Nothing here
has been tried in a running game yet. `/speckit.plan` extends this file.

## 1. What pauses the game on an ancient danger

- The map generator (`SymbolResolver_AncientTemple`) places a `RectTrigger` around the structure and a
  `SignalAction_Letter` with label key `LetterLabelAncientShrineWarning` and letter type `ThreatBig`.
- When a colonist comes near, `SignalAction_Letter.DoAction` calls `LetterStack.ReceiveLetter`.
- `LetterStack.ReceiveLetter(Letter, …)` plays the sound, then pauses if `Prefs.AutomaticPauseMode` is at
  or above the letter type's `pauseMode`, then adds the letter. `ThreatBig` has `MajorThreat`, which is
  also the option's default.
- **Conclusion:** the game's own automatic pause. Raids go through the same line with the same type, so
  neither the option nor the letter type can be changed to fix this.

## 2. What this means for the build

- The pause check has no extension point, so a Harmony patch is needed.
- The label key on `SignalAction_Letter` identifies the ancient danger in every language, and it's
  already in existing saves. The same class also sends other DLC threats (obelisk, insect lair and more),
  so the key must be checked, not only the class.
- The pause should be skipped for that one letter, not undone afterwards: `TickManager.Pause()` also
  records the speed before the pause, and undoing it could cancel a raid's pause from the same moment.
- If the pause is skipped, `ReceiveLetter` would go to its `forcedSlowdown` branch. `ThreatBig` doesn't
  set that; the plan must still make sure a quieted letter doesn't slow the game (FR-003).
- The exact patch point, and other mods that patch `ReceiveLetter`: see R1 and R2 below.

## 3. One by one, or find all alerts

| | One by one | Find all by itself |
|---|---|---|
| What identifies an alert | A key or text we check for each alert | Only the letter type and the finished title |
| Size | Small per alert once the first is in | Medium to large: learning alerts as they arrive, grouping titles that contain names, a longer options page |
| Risk | An alert we haven't added still pauses | Raids and ancient dangers share a type; a wrong group quiets a threat |

**Decision:** one by one. The sizes are estimates.

## 4. The Isekai monster hunt

- Isekai Creatures (Workshop 3757560461), `QuestPart_IsekaiCreatureQuestSpawn`, sends the letter when it
  places the creatures on a world-quest map. Label key `IsekaiCreatures.Quest.EngagedLetterLabel`
  (contains the quest title), text key `IsekaiCreatures.Quest.EngagedLetterText` (fixed text), type
  `ThreatBig`. It pauses through the same line in `ReceiveLetter`; that mod's own code doesn't pause.
- The fixed text identifies it in every language. The same class sends "Incoming" and "Raid" letters
  for attacks on the colony, with other keys. Those must keep pausing.
- **There are two pauses.** When a caravan enters a newly made site map the game calls
  `TickManager.Notify_GeneratedPotentiallyHostileMap`, which always pauses, whatever the option says. The
  creatures are placed on the map's first ticks after that, so the "Engaged" pause comes right after the
  player unpauses. Quieting the letter removes the second pause only (spec FR-011).
- The guild add-on (3718568958) and the main Isekai mod (3657580708) don't contain this letter.
- Testing it needs the main Isekai mod and Isekai Creatures in a test setup. An earlier setup took them
  from the Steam folder and they didn't load; check that first.

---

Added 2026-12-26 with the plan, from the same game version. Still from reading code: R1's check comes
first in the build.

## R1. Skipping the pause

**Decision:** two small patches that work together, both on the game's own methods.

1. `LetterStack.ReceiveLetter(Letter, string, int, bool)`, prefix and finalizer. The prefix asks whether
   this letter is a listed alert whose switch is off, and notes the answer for as long as the call lasts.
   The finalizer puts back the answer that was there before, also after an exception.
2. `TickManager.Pause()`, prefix. While a quieted letter is being received it skips the pause. At all
   other times it does nothing.

**Why this works:**
- The game still takes the "pause" branch, so it never reaches the `forcedSlowdown` branch (FR-003).
- The speed before the pause isn't touched, and a raid's own letter is a separate call that pauses (FR-004).
- Letters sent from inside another letter's call are judged on their own, because the earlier answer is
  put back. If our prefix is skipped by another mod, there is no quiet answer and the game pauses.
- The other overloads of `ReceiveLetter` all end in this one.

**Risk:** `Pause()` is short enough for the runtime to inline into its caller, which would bypass the
patch. `ReceiveLetter` is itself patched, so it should be compiled after `Pause()` is. Patch `Pause()`
first, and prove it in the running game in phase 2 before building on it.
**If it fails:** a transpiler on `ReceiveLetter` that swaps the one `Pause()` call for our own method.

**Result (2026-12-26, in the running game, task T010):** the patch works; `Pause()` isn't bypassed, so no
transpiler. US1.1 of `ancient-danger.feature` passed (the message arrived with the automatic pause on
"major threats", and the game kept running), and US2.1 of `other-alerts.feature` passed (a raid still
paused). Base test setup: this mod and what testing needs, no other authors' mods.

**Rejected:**
- Unpausing afterwards: could cancel a raid's pause and loses the earlier speed (section 2).
- Changing `Prefs.AutomaticPauseMode` during the call: it's the player's option (FR-008), and its getter
  has the same inlining risk.
- Changing the letter's type or the type's `pauseMode`: changes colour and sound, or is shared with raids.
- Transpiler first: narrower, but breaks more easily next to other mods that edit the same method.

## R2. Recognising the two alerts

**Ancient danger: by its source.** The title alone isn't safe: another mod's threat could also be called
"Ancient danger". A prefix and finalizer on `SignalAction_Letter.DoAction` note the action's
`letterLabelKey` while it runs. A letter received then is the ancient danger if the key is
`LetterLabelAncientShrineWarning`. The note is used up by the first letter, so a letter sent afterwards in
the same call isn't matched. The key is stored in saves, so existing colonies work.

**Monster hunt: by its text.** The letter's text equals `IsekaiCreatures.Quest.EngagedLetterText` in the
language in use. That text has no names in it and is a sentence of its own, so nothing else matches, and no
patch on the other mod is needed. The game capitalises the first letter of a letter's text, so compare
with the same change made. The title can't be used: it contains the quest's title.

**When it can't be recognised (FR-012):** at start-up, check that each patched method exists and that the
text key exists in the active language or in English (the key only when its mod is loaded). If not, log one
line and let that alert pause.

**Casino Waves warning (US6): by its source.** **Decision:** a prefix and finalizer on
`NightHorror.MapComponent_NightHorror.SendArrivalLetter`, found by name and only when `walter.nighthorror`
is loaded. A letter received while it runs is the warning; no reference to that mod's assembly.

- Inspected 2026-12-28: Night Horror - Casino Waves, Workshop 3797786332. Its `About.xml` gives no mod
  version and lists 1.5, 1.6 and 1.7. Read from the source files shipped with the mod, not checked against
  its DLL.
- The method is private, takes no arguments, is called when a map's component first starts counting days,
  and sends one `ThreatBig` letter with a fixed title and text written directly in the code.
- There is no translation key, and the title or text alone could be copied by another alert or change in an
  update, so the source is the safer mark.
- If the method is renamed or gone, FR-012 applies: one line is logged and the warning pauses.

## R3. Settings

The standard `Mod` and `ModSettings`. Only choices the player has made are stored, by the alert's id. An
alert without a stored choice uses its own default. Ids that aren't listed at the moment are kept, so a
choice for the monster hunt survives a session without that mod (FR-010).

## R4. Is Isekai Creatures loaded

Package id `Poupun.IsekaiCreaturesAddon`, needs `JellyCreative.IsekaiLeveling`. Look it up among the
active mods, ignoring the `_steam` ending. Both are in the Steam Workshop folder and list 1.7.

## R5. Tests

- A running game with a map is needed. Build a small test save from the steps, as Colonist Name Plates does,
  so no fixture has to be made by hand.
- The ancient danger: place the game's own trigger and letter action, as the map generator does, and walk
  a colonist into it. That is the real path without needing a generated structure.
- The monster hunt: a letter made from the other mod's own keys, in a test setup with both Isekai mods. A
  real hunt from start to finish goes to the customer's playtest as a manual check.
- Options page: open the game's mod options window and take screenshots.
