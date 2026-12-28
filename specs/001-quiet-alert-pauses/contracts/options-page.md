# Contract: the options page

The game's standard mod options window, titled "Stop Bugging Me". The layout follows mockup round 1.

From top to bottom:
1. The question, in normal text.
2. The explanation, in grey.
3. A line.
4. One row per listed alert whose mod is loaded: its name on the left, the game's own tick or cross on the
   right. Clicking anywhere on the row switches it. Ancient danger comes first, then the Isekai one, then Casino Waves.
5. A line.
6. The closing sentence, in grey.

Tick = the alert may pause the game. Cross = it doesn't.

| Key | English text |
|---|---|
| `SBM_Title` | Stop Bugging Me |
| `SBM_Question` | Which alerts may pause the game? |
| `SBM_Explanation` | Green tick: the game pauses, as usual. Red cross: the message still comes up, but the game keeps running. |
| `SBM_AncientDanger` | Ancient danger discovered |
| `SBM_IsekaiHuntEngaged` | Isekai monster hunt: the creature notices you |
| `SBM_CasinoWarning` | Night Horrors: "Una sombra se acerca" warning |
| `SBM_Unlisted` | Alerts that aren't on this list pause as usual. |

A change counts at once. The game writes the settings file when the window closes.
