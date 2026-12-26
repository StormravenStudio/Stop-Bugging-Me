# Quickstart: checking Quiet Alert Pauses

## Build and run

```powershell
dotnet build E:/RimWorldDev/StopBuggingMe/Source
dotnet build E:/RimWorldDev/StopBuggingMe/Pickle/Steps
powershell -ExecutionPolicy Bypass -File E:/RimWorldDev/_studio/scripts/run-tests.ps1 -Mod StopBuggingMe
```

Needed in the mod list: Harmony, RimLogging, Pickle and this mod. The monster hunt scenarios also need Isekai
Leveling and Isekai Creatures; they run in their own test setup, with `-SaveDataFolder`, and carry the tag
`@isekai`. The other scenarios run without those mods.

## What is checked where

| Spec | Feature file | Setup |
|---|---|---|
| US1, 1-5; several dangers; SC-001 | `ancient-danger.feature` | base |
| US2, 1-5; "any letter" option; forced normal speed | `other-alerts.feature` | base |
| US3, 1-5; SC-002 | `options.feature` | base |
| US4, 1-4 | `isekai-hunt.feature` | Isekai |
| US4, 5 | `loads-cleanly.feature`, `options.feature` | base |
| US5, 1 | `existing-save.feature` | base |
| US5, 3; SC-006 | `loads-cleanly.feature` | base and Isekai |
| The options page's looks | `looks.feature` | base and Isekai |

US3.4 (a switch survives a restart) is checked by writing the settings and reading them back from the
file.

## By hand

1. **Removing the mod (US5, 2).** Save with the mod, take it out, load: no errors about missing content, and
   an ancient danger pauses again. The dev side does this before the playtest.
2. **A real monster hunt (US4).** Take the quest, travel there, unpause after arriving: "Engaged" comes up
   and the game keeps running. Goes into the customer's playtest.
3. **Another language.** Switch the game to another language and discover an ancient danger: no pause. The
   dev side does this before the playtest.
4. **A real ancient danger** on a generated map, in the customer's own game. Goes into the playtest.
