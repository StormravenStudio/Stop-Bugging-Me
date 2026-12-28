# Contract: the custom test steps

The steps `Pickle/Features/` uses that Pickle doesn't ship. The text must match exactly; the
Given/When/Then keyword doesn't matter. Files are under `Pickle/Steps/`.

## Rules for every step

- All game access is inside `OnMain(...)`, and nothing touches the game after an `await`
  (`_studio/templates/pickle-steps/README.md`, rule 3). Waiting is polling with real frames.
- A step that waits for something fails when it times out, and says the speed, pause state, option and
  letters on the stack.
- Alerts arrive through the game (contracts/test-hooks.md). No step calls `TickManager.Pause()`, the
  mod's patches, or sets the mod's patch state.
- Test patches that only observe are allowed, but **none on `LetterStack.ReceiveLetter` or
  `TickManager`**: it would recompile those methods and could hide the inlining problem (research.md, R1).
- "Running" means all of: `CurTimeSpeed` is the given speed, `Paused` is false, and `TicksGame` goes up
  over a few real frames. The game must tick by itself: never use `DoSingleTick` here.
- "Paused" means `TickManager.Paused` (this includes a window that forces a pause).
- "Arrived" means a new letter of that kind since the step that sent it (or since the colony loaded), seen
  in the letter stack or the archive.
- After every scenario, passed or failed: close the windows the steps opened; then put back the automatic
  pause option (`Prefs.AutomaticPauseMode`), the live switches, and the settings file byte for byte (or
  delete it if there was none). Close the windows first: closing the options window writes the file.

## Harness.cs: load and log checks

| Step | Does or checks |
|---|---|
| `the text key {string} exists` | `key.CanTranslate()` |
| `no errors involving Stop Bugging Me were logged while the game started` | No start-up error whose message or stack involves this mod |
| `no warnings involving Stop Bugging Me were logged while the game started` | The same for warnings; list the others with a count (as Colonist Name Plates does) |

## TestMap.cs

| Step | Does or checks |
|---|---|
| `a fresh quiet test colony is loaded` | Builds the test save if missing or out of date, then loads it. Every time a fresh load, so nothing carries over. Timeout 600 s |

The test colony must have:
- a small flat map with no fog over the test area, built by the code and never saved over;
- at least 2 healthy colonists who can walk, near the middle;
- no storyteller incidents, quests or other events that could send a letter or pause by themselves, and
  no hostile pawns;
- clear, reachable room for 10 ancient danger triggers that don't overlap, each far enough from the
  colonists and each other that one walk sets off one trigger;
- a hostile faction, so a raid incident can fire;
- normal speed allowed, the game loaded and paused with no letters on the stack.

Trigger positions are chosen by the steps. No ancient danger is in the save itself.

## AncientDangerSteps.cs

The trigger is the game's own `RectTrigger` with a `SignalAction_Letter` that has the same signal tag,
label key, text key and letter def as `SymbolResolver_AncientTemple` gives them (label key
`LetterLabelAncientShrineWarning`, `ThreatBig`). Read the text key from the game's code.

| Step | Does or checks |
|---|---|
| `an undiscovered ancient danger is on the map` | Places one trigger |
| `{int} undiscovered ancient dangers are on the map` | Places that many in total (including one the Background already placed, if any) |
| `a colonist walks up to the ancient danger` | Orders a colonist into the trigger while the game runs by itself; waits until its letter arrives. Fails if the game is paused when the step starts |
| `a colonist walks up to the next ancient danger` | The same for the next trigger not yet set off |
| `an ancient danger is discovered` | Sends the trigger's own signal (`Find.SignalManager`), so `SignalAction_Letter.DoAction` runs. Works while paused |
| `colonists discover the ancient dangers one after another, and the game keeps running at speed {int} each time` | For every untriggered one: walk in, wait for its letter, check "running" at that speed |
| `colonists discover the ancient dangers one after another, and the game pauses each time` | For every untriggered one: check running, walk in, wait for its letter, check "paused", unpause |
| `{int} ancient danger messages have arrived` | Exactly that many since the colony loaded |
| `the ancient danger message has arrived` | At least one new one |
| `the ancient danger message has the game's own title, text, colour and sound` | Label equals the translated label key; text equals the translated text key (first letter capitalised, as the game does); def is `ThreatBig`, so its colour; `ThreatBig.arriveSound` was asked to play once for it (observe the sound call) |
| `the ancient danger message is in the message history` | It is in `Find.Archive` and in the letter stack |
| `the camera is looking far away from the ancient danger` | Moves the view at least 50 cells away and confirms it got there |
| `the player opens the ancient danger message` | The letter's own `OpenLetter()`; waits for its window |
| `the player chooses to jump to the location` | Picks the window's own jump option (the game's translated label), as a click would; waits for the window to close |
| `the view is at the ancient danger` | The camera is within 10 cells of that trigger |

## PauseSteps.cs

`{string}` for the option is `never`, `major threats`, `any threat` or `any letter`.

| Step | Does or checks |
|---|---|
| `the automatic pause option is set to {string}` | Notes the old value once, sets `Prefs.AutomaticPauseMode`, reads it back |
| `the automatic pause option is still {string}` | `Prefs.AutomaticPauseMode` equals it |
| `the game is running at speed {int}` | Sets the speed (1, 2 or 3), then confirms "running". Setup fails if it isn't |
| `the game is still running at speed {int}` | Changes nothing; checks "running" at that speed |
| `the game is paused by the player` | Sets the pause as the space bar does (`TogglePaused`) |
| `the player unpauses the game` | `TogglePaused`; setup fails if the game wasn't paused or a window forces the pause |
| `the game is paused` | "Paused" |
| `the game is not being forced to normal speed` | `TickManager.slower.ForcedNormalSpeed` is false |
| `the game is forcing normal speed because enemies are near` | `slower.SignalForceNormalSpeed()`; confirms it is forced |
| `the game is still forcing normal speed` | Forced normal speed is still on |
| `a raid arrives` | Fires `RaidEnemy` with its worker's `TryExecute`, with small fixed points; requires true |
| `the raid message has arrived` | A new hostile-raid letter of a major threat kind |
| `an ancient danger discovery and a raid arrive in the same moment, the ancient danger first` | In one `OnMain` call, no ticks between: the trigger's signal, then the raid |
| `an ancient danger discovery and a raid arrive in the same moment, the raid first` | The same, raid first |
| `a major threat message that is not on the list arrives` | `ReceiveLetter` with its own label and text, `ThreatBig` |
| `a major threat message titled like an ancient danger arrives from another source` | `ReceiveLetter` with label `"LetterLabelAncientShrineWarning".Translate()`, other text, `ThreatBig`, not through a `SignalAction_Letter` |
| `a map trigger of the game's own sends a different major threat` | A `SignalAction_Letter` with another existing label key and `ThreatBig`, set off by its signal |
| `a major threat message with an engaged title and different text arrives` | `ReceiveLetter` with the other mod's `EngagedLetterLabel`, our own text, `ThreatBig` |
| `a major threat message with the warning's title arrives from elsewhere` | `ReceiveLetter` with label `Una sombra se acerca`, our own text, `ThreatBig`, not through the Casino Waves method |
| `the unlisted threat message has arrived` | The letter sent by one of the five steps above is new in the stack |
| `a good news message arrives` | `ReceiveLetter`, `PositiveEvent` |
| `the good news message has arrived` | It is in the stack |
| `the game makes its pause for a newly made hostile map` | Calls the game's `Find.TickManager.Notify_GeneratedPotentiallyHostileMap()` |

## OptionsSteps.cs

`{string}` for a row is the alert's name key; for a switch it is the alert's id. `{word}` is `tick` or
`cross`, or `on` or `off`.

| Step | Does or checks |
|---|---|
| `the mod has no saved choices, as on a fresh install` | Keeps a copy of the settings file, deletes it, and leaves the live settings with no stored choice (see the note below) |
| `the player opens the mod's options` | `Find.WindowStack.Add(new Dialog_ModSettings(mod))`; waits until it has drawn |
| `the player closes the mod's options` | Removes the window the normal way, so the game writes the file |
| `the options page lists {int} alert(s)` | That many rows were drawn, and `AlertList.Shown` has the same number |
| `the options page shows {string} with a {word}` | The window drew a row with that translated name, ticked (may pause) or crossed |
| `the options page lists {string} first` | It is the topmost row |
| `the options page shows the question {string}, the explanation {string} and the closing line {string} around the rows` | All three translated texts were drawn, the first two above the rows in that order, the third below |
| `the player clicks the {string} row` | Clicks the row the way a player does and lets it redraw. It must go through the page's own code, never `SetMayPause`. A test patch on the game's widget the page uses is fine (as Aetheric Wonders' `SettingsSteps` does) |
| `the player has switched the pause for {string} {word}` | `SetMayPause(AlertList.ById(id), value)`, also for an alert that isn't shown |
| `the alert {string} starts with its pause switched off` | `AlertList.ById(id).PausesByDefault` is false |
| `the mod options are saved and read back from disk` | `mod.WriteSettings()`, then `LoadedModManager.ReadModSettings<StopBuggingMeSettings>` into a new object, kept for the next step |
| `the settings read from disk have {string} switched {word}` | `MayPause` on that new object |

**Note:** for "as on a fresh install" the step empties `StopBuggingMeSettings.choices` by reflection, as
contracts/test-hooks.md allows. No code is added to the mod for it.

## SaveSteps.cs

| Step | Does or checks |
|---|---|
| `the test colony is saved as a save made without the mod, and loaded` | Saves under a scenario name, removes this mod's entry from the save's mod list, checks the file has nothing else of ours, loads it, checks the triggers are still there and undiscovered, deletes the file |
| `the game saved now holds nothing of Stop Bugging Me beyond the mod list` | Saves under a scenario name; outside the mod list in `meta`, the file has no `stopbuggingme`, `StopBuggingMe` or `SBM_`; deletes it |
| `the game is saved and loaded again` | Save, load, delete the file; no errors while loading |

## IsekaiSteps.cs

No reference to the other mod's assembly. Each step requires the text keys to exist (setup fails
otherwise), passes the quest title as the `TITLE` argument, gives the letter a place on the map, and uses
**the same letter def the other mod uses for that letter** (check its code).

| Step | Does or checks |
|---|---|
| `Isekai Creatures announces that the creature has noticed you` | `ReceiveLetter` with `IsekaiCreatures.Quest.EngagedLetterLabel` and `EngagedLetterText` |
| `Isekai Creatures announces an incoming raid` | The same with `IncomingRaidLetterLabel` and `IncomingRaidLetterText` |
| `Isekai Creatures announces a raid` | The same with `RaidLetterLabel` and `RaidLetterText` |
| `the creature's message has arrived as the other mod wrote it, with its sound` | New letter whose title and text are the translated ones, its def unchanged, its arrive sound asked to play once |
| `the other mod's incoming raid message has arrived` | New letter with that title and text |
| `the other mod's raid message has arrived` | New letter with that title and text |

## CasinoSteps.cs, and one more step in OptionsSteps.cs

No reference to the other mod's assembly; its type and method are found by reflection (setup fails if
either is missing).

| Step | Does or checks |
|---|---|
| `Casino Waves sends its arrival warning` | In one `OnMain` call: notes the letters there are, clears the observed sounds, then invokes the private, argument-less `SendArrivalLetter()` of `NightHorror.MapComponent_NightHorror` on the current map's component |
| `the Casino Waves warning has arrived as the other mod wrote it, with its sound` | Exactly one letter titled `Una sombra se acerca` that wasn't there before the trigger; def `ThreatBig`, text not empty; `ThreatBig.arriveSound` asked to play once. Letters from before the trigger are ignored |
| `the options page lists {string} below {string}` | (OptionsSteps.cs) The first row was drawn lower than the second |

The other mod also sends the warning on the first tick of a map its component hasn't seen
(`startDayAbs == -1`). The test colony is ticked while it is built, so that should be over before it
is saved; no step may rely on it.

**Casino Waves' own load errors** (`CasinoLoadErrors.cs`, not a step). That mod logs an error from its
`ExposeData` on every load of a save, which would fail every scenario that loads the colony. Before any save is
loaded the steps put a prefix on `Verse.Log.Error` that, only when `walter.nighthorror` is active, drops
exactly these three messages and logs a plain message saying it was ignored as the other mod's:

- `Cannot fill dictionary because there are no values. label=corpseRemovalTick`
- `Cannot fill dictionary because there are no values. label=monsterCorpseRemovalTick`
- `Cannot fill dictionary because there are no keys. label=currentBosses`

Every other error, this mod's included, still fails the scenario. The shipped mod has no such patch.
RimLogging has its own prefix on `Log.Error` that does the logging, so ours has the highest priority, and the
same filter also sits on RimLogging's `LogHooks.OnError`. The steps log one line saying what they patched.

## Pickle's own steps relied on

- `mod {string} is loaded`, `mod {string} is not loaded`
- `mod {string} loads after {string}`
- `no errors were logged`
- `no errors were logged while the game started`
- `I take a screenshot {string}` (if it fails off the main thread after a save has loaded, write an
  `OnMain` version under a different wording)

## Tags and the two runs

- `@requires:Poupun.IsekaiCreaturesAddon` is Pickle's own tag. It matches a loaded mod by name or package
  ID; when none matches, the scenario is reported **skipped**, not failed. `@isekai` is our label, used to
  filter.
- `@requires:walter.nighthorror` and `@casino` work the same way for Night Horrors: Casino Waves.
- Normal run (`run-tests.ps1 -Mod StopBuggingMe`): the Isekai and Casino scenarios show as skipped. That is
  expected: Isekai 8 in `isekai-hunt.feature`, 1 in `loads-cleanly.feature`, 3 in `looks.feature`; Casino 6 in
  `casino-warning.feature`, 1 in `loads-cleanly.feature`, 2 in `looks.feature`; so 21.
- Casino run (`-SaveDataFolder <setup> -Filter @casino`, Casino Waves without Isekai Creatures): those 9
  run, and **skipped must be 0**.
- Isekai run (`-SaveDataFolder <setup> -Filter @isekai`): the 12 Isekai scenarios counted above run, and
  **skipped must be 0**.
  Don't run the whole suite there: the one-alert scenarios in `options.feature` and `looks.feature`
  expect Isekai Creatures to be absent, and would fail.
- No scenario is `@wip`. A step that isn't written yet fails its scenario, so filter by feature file while
  building phase by phase.

## Needed early, for T010

`ancient-danger.feature` US1.1 and `other-alerts.feature` US2.1 need these before phase 3: the test colony,
the option and speed steps, `an undiscovered ancient danger is on the map`,
`a colonist walks up to the ancient danger`, `the ancient danger message has arrived`, `a raid arrives`,
`the raid message has arrived`, `the game is paused`, `the game is not being forced to normal speed`, and
`the mod has no saved choices, as on a fresh install`.
