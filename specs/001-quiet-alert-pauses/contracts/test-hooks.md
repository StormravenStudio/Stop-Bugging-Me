# Contract: what the tests may use from the mod

The steps project references the mod's assembly. It uses these public members and nothing else of ours:

| Member | Use |
|---|---|
| `AlertList.Shown` | The alerts the options page lists now, in order |
| `AlertList.ById(string)` | One alert |
| `ListedAlert.Id`, `NameKey`, `PausesByDefault` | Checks on the list |
| `StopBuggingMeMod.Settings` | The settings in use |
| `StopBuggingMeSettings.MayPause(ListedAlert)` | Read a switch |
| `StopBuggingMeSettings.SetMayPause(ListedAlert, bool)` | Change a switch, exactly as the page does |

One exception: to stand for a fresh install, a step may empty `StopBuggingMeSettings.choices` by reflection.

Rules for the steps:
- Alerts arrive through the game: the real trigger for an ancient danger, a real raid incident, and letters
  through `LetterStack.ReceiveLetter`. Steps never call our patches or set the patches' state.
- The game's speed and pause are read from `TickManager`, the player's option from `Prefs`.
- Steps put back every setting and game option they changed, also when a scenario fails.
- The mod itself contains no code that exists only for tests.
