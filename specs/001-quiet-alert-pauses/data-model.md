# Data Model: Quiet Alert Pauses

Nothing here is stored in a save.

## ListedAlert

One entry of the list in `AlertList`. Fixed in code.

| Field | Meaning |
|---|---|
| `Id` | Fixed name used in the settings file. Never changes once the customer has the mod |
| `NameKey` | Translation key of its name on the options page |
| `PausesByDefault` | Whether it may pause before the player has chosen |
| `RequiredPackageId` | The mod it comes from, or none for the game itself |
| `Matches(letter, sourceLabelKey)` | Whether an arriving letter is this alert (research.md, R2) |

| Id | Default | Needs | Recognised by |
|---|---|---|---|
| `AncientDanger` | off | - | the source's label key, `LetterLabelAncientShrineWarning` |
| `IsekaiHuntEngaged` | off | `Poupun.IsekaiCreaturesAddon` | the text, `IsekaiCreatures.Quest.EngagedLetterText` |
| `CasinoWarning` | off | `walter.nighthorror` | the source, `NightHorror.MapComponent_NightHorror.SendArrivalLetter` |

**Rules**
- An alert whose mod isn't loaded is not shown and never matches (FR-010).
- An alert that failed its start-up check never matches, so it pauses (FR-012). It stays on the page.
- An alert added later has `PausesByDefault` on, unless the customer asked for it to stop (FR-006).

## StopBuggingMeSettings

| Field | Meaning |
|---|---|
| `choices` | Alert id to on/off: only what the player has changed |

- `MayPause(alert)`: the stored choice, otherwise the alert's default.
- Ids that aren't in the list right now are loaded and saved again unchanged.
- A missing or empty settings file gives the defaults.

## State while a letter arrives

Two values, main thread only, in `PausePatches`:

| Value | Set by | Cleared by |
|---|---|---|
| Source label key | `DoAction` starts | the first letter received, or `DoAction` ends |
| Quieting now | `ReceiveLetter` starts: a listed alert matches and may not pause | `ReceiveLetter` ends: back to the earlier value |

`Pause()` is skipped only while "quieting now" is true.
