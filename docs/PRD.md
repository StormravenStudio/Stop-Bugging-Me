# Stop Bugging Me — Product Requirements Document

**Status:** Approved by the customer on 2026-12-25.

_Draft, written 2026-12-25, widened the same day. Product level only: what the player experiences and why. Technical decisions belong in the specs. The customer likes the name (2026-12-25)._

## 1. Summary

A small personal mod that lets you choose which alerts are allowed to pause the game. The first version covers two: discovering an ancient danger and the Isekai monster hunt. The message and its sound still come up, so you know it's there, but the game keeps running at the speed you had. More kinds of alerts are added over time, each with its own on/off switch. It's made for your own use and isn't planned for the Workshop.

## 2. Goals

- Discovering an ancient danger doesn't interrupt play, and you still find out about it.
- You decide, alert by alert, what may pause the game.
- Adding another alert later is a small step.

## 3. Non-Goals (v1)

- No alerts other than ancient dangers and the Isekai monster hunt yet. Raids and everything else keep pausing the way they do now.
- No hiding or silencing of messages: only the pause changes.
- No change to ancient dangers themselves: what's inside, how they open, or what happens when you do.
- No Workshop release.

## 4. Target Platform & Dependencies

| Item | Decision |
|---|---|
| RimWorld version | 1.7 only (studio policy) |
| Hard dependency | Harmony (2026-12-26: checked, the mod needs it) |
| Soft dependency | None |
| DLC dependency | None required |

## 5. Core Mechanic

### 5.1 Today
A colonist comes across an ancient danger. A message comes up with a sound, and the game pauses.

### 5.2 With the mod
- The same message comes up, with the same sound.
- The game doesn't pause. It stays at the speed it was at.
- If the game was already paused, it stays paused.
- You can still click the message to jump to the spot, as now.

### 5.3 The options page
- A list of alerts, each with a switch for whether it may pause the game.
- In the first version the list has two entries, ancient dangers and the Isekai monster hunt, and both start with their pause switched off. The monster hunt is listed only when Isekai Creatures is installed. _(Owner's decision, 2026-12-26; not yet seen or approved by the customer.)_
- The page has a short explanation, one row per alert with the game's tick or cross, and a closing line saying that alerts not on the list pause as usual. _(Owner's decision, 2026-12-26; not yet seen or approved by the customer.)_
- Every alert added later starts out pausing as it does now, until you switch it off, unless you asked for that one to stop. So an update never changes how your game behaves by itself.

### 5.4 Everything else
- Every other event pauses, or doesn't, exactly as your game is set up now.
- If a raid or another threat arrives at the same moment, that one still pauses the game.
- If you open the ancient danger and something comes out, any pause that causes stays as it is now.

## 6. Starter Content (v1)

| Alert | Pause at the start |
|---|---|
| Ancient danger discovered | Off |
| Isekai monster hunt: the creature notices you (only with Isekai Creatures) | Off |

_The monster hunt entry is the owner's decision (2026-12-26), not yet seen or approved by the customer. Only the "Engaged" pause goes: the pause when the caravan arrives on the hunt map stays, and so do Isekai Creatures' raid alerts. Isekai Creatures needs Isekai Leveling; this mod requires neither._

## 7. Compatibility

- It can be added to a save you're already playing, and taken out again, without problems.
- It should work alongside a large mod list.

## 8. Success Criteria

- Loads cleanly with no errors in the dev console.
- Discovering an ancient danger shows the message, plays the sound, and leaves the game running at the same speed.
- With the switch turned back on, it pauses again as before.
- A raid still pauses the game the way it did before.
- Adding or removing the mod in an existing save causes no errors.

## 9. Open Questions

- **What causes the pause?** It may be the game's own automatic pause option or another mod. We check that first. If it's another mod, we report back before building.
- **How does the list grow?** Either we add alerts one at a time, or the mod finds all the kinds of alerts by itself, those from other mods included, and makes the list from them. We size both before building. If the second is about as quick, it can go into the first version.
- **The Isekai monster hunt (now in v1, see the 2026-12-26 entry below):** which of the Isekai mods causes the pause, and can it be switched off from our side? The customer thinks it's Creatures, maybe the Adventure Guild. We check, and we don't change those mods. If it turns out to be easy, it can go into the first version. We decide.

**Assumptions we're running with (flag any you disagree with):**
- Only the discovery message is changed. Anything that happens when you open the ancient danger still pauses as it does now.

## 10. Out of Scope / Future Considerations

- **Isekai monster hunts** (customer, 2026-12-25): on a quest to hunt down a monster, the game pauses when the caravan arrives and the creature spots it. No pause there, please. Now in v1 by the owner's decision of 2026-12-26 (below). Because the customer asked for it, its pause starts switched off.
- **More alerts in the list,** added one at a time or found automatically (we suggested it, 2026-12-25).
- 2026-12-25: Request received and clarified with the customer, who asked for it as a quick personal mod for ancient dangers only, not for the Workshop.
- 2026-12-25: Approved by the customer, with the options page and the wider scope. It starts once the Aetheric Wonders test build is out.
- 2026-12-26: **Owner's decision, not yet seen or approved by the customer:** build it all now with the owner's defaults. The Isekai monster hunt goes into the first version. Only the pause when the creature notices you ("Engaged") is removed; the pause when the caravan arrives stays, although the customer's request (section 10) named both moments. Both alerts start with their pause off, and the options page follows mockup round 1. The customer still tries the mod before it counts as finished. Where sections 1, 3, 4, 9 and 10 describe only ancient dangers in the first version, this entry is newer.
- 2026-12-27: Added after the first test version, at the customer's request: with Night Horrors: Casino Waves installed, its "Una sombra se acerca" warning on a new map no longer pauses the game. It is a third entry on the list, starting with its pause off; that mod's other messages are unchanged. Where sections 1, 3, 5.3 and 6 count two alerts, this entry is newer.
