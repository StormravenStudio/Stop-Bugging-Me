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
- To settle in the plan: the exact patch point, and how it behaves when other mods patch `ReceiveLetter`.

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
