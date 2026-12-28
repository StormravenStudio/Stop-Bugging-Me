# Feature Specification: Quiet Alert Pauses

**Feature Branch**: `001-quiet-alert-pauses`

**Created**: 2026-12-26

**Status**: Ready to build (owner's decision, 2026-12-26; the customer has not reviewed the scenarios yet)

**Input**: `docs/PRD.md` (approved by the customer on 2026-12-25): a small personal mod that lets the
player choose which alerts are allowed to pause the game, starting with the discovery of an ancient
danger. Findings behind this spec: [research.md](research.md).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Discovering an ancient danger doesn't stop play (Priority: P1)

A colonist walks up to an ancient danger. The "Ancient danger" message comes up with its sound, as
always, and the game carries on at the speed the player had chosen.

**Why this priority**: It's the reason the mod exists. The customer calls it the biggest annoyance,
because ancient dangers are everywhere.

**Independent Test**: With only this story built, send a colonist up to an undiscovered ancient danger
and check the message, the sound and the game speed.

**Acceptance Scenarios**:

1. **Given** the game is running at normal speed and the mod is as installed, **When** a colonist
   discovers an ancient danger, **Then** the "Ancient danger" message arrives and the game is still
   running at normal speed.
2. **Given** the game is running at the fastest normal speed setting (speed 3), **When** a colonist
   discovers an ancient danger, **Then** the message arrives and the speed setting is still 3.
3. **Given** the mod is as installed, **When** a colonist discovers an ancient danger, **Then** the
   message has the same title, text, colour and sound as without the mod.
4. **Given** an "Ancient danger" message has arrived without a pause, **When** the player opens it and
   chooses to jump to the location, **Then** the view moves to the ancient danger, as without the mod.
5. **Given** the game is paused, **When** an "Ancient danger" message arrives, **Then** the game stays
   paused.

---

### User Story 2 - Everything else still pauses (Priority: P1)

A raid, or any other alert the mod doesn't list, pauses the game exactly as the player's own game
options say.

**Why this priority**: A raid that no longer pauses can cost the player a colony. The first story is
only safe to ship together with this one.

**Independent Test**: With the mod as installed, trigger a raid and check that the game pauses.

**Acceptance Scenarios**:

1. **Given** the game's automatic pause option is set to major threats and the game is running,
   **When** a raid arrives, **Then** the game pauses.
2. **Given** the same option and a running game, **When** an ancient danger is discovered and a raid
   arrives at the same moment, in either order, **Then** both messages arrive and the game is paused.
3. **Given** an ancient danger was discovered earlier without a pause, **When** a raid arrives later,
   **Then** the game pauses.
4. **Given** the same option and a running game, **When** another major threat message that is not on
   the mod's list arrives, **Then** the game pauses.
5. **Given** the mod is installed, **When** alerts arrive and the options page is used, **Then** the
   player's own automatic pause option in the game's settings is unchanged.

---

### User Story 3 - The player decides, alert by alert (Priority: P2)

In the mod's options the player finds a list of alerts, each with a switch that says whether it may
pause the game. "Ancient danger discovered" starts switched off.

**Why this priority**: The mod is useful without it, but the switch is the approved way to undo the
change, and later alerts are added to this list.

**Independent Test**: Open the options page, switch the ancient danger pause on, discover an ancient
danger and check that the game pauses.

**Acceptance Scenarios**:

1. **Given** a fresh install, **When** the player opens the mod's options, **Then** the list shows
   "Ancient danger discovered" with its pause switched off.
2. **Given** the player has switched the ancient danger pause on, the automatic pause option is set to
   major threats and the game is running, **When** a colonist discovers an ancient danger, **Then**
   the game pauses.
3. **Given** the player has switched it on and then off again, **When** a colonist discovers an ancient
   danger, **Then** the game does not pause; no restart is needed for either change.
4. **Given** the player has changed a switch, **When** the game is closed and started again, **Then**
   the switch is as the player left it.
5. **Given** the player's automatic pause option is set to never pause, **When** an alert arrives whose
   switch is on, **Then** the game does not pause: a switch allows the usual pause, it never adds one.

---

### User Story 4 - An Isekai monster hunt doesn't pause when the creature notices you (Priority: P3)

For players of Isekai Creatures: on a quest to hunt down a monster, the caravan reaches the map, the
creature notices it, and the "Engaged: …" message comes up. The game no longer pauses for it.

**Why this priority**: The customer asked for it as the next alert, and the PRD allows it in the first
version if it's easy, which it is (see Clarifications). It can be left out without touching the others.

**Independent Test**: With Isekai Creatures loaded, let its "Engaged" message arrive in a running game
and check that the game keeps running; without that mod, check that nothing is different.

**Acceptance Scenarios**:

1. **Given** Isekai Creatures is loaded, the mod is as installed and the game is running on the hunt
   map, **When** the "Engaged" message arrives, **Then** the message and its sound come as usual and
   the game keeps its speed.
2. **Given** Isekai Creatures is loaded and the player has switched this alert's pause on, **When** the
   "Engaged" message arrives, **Then** the game pauses as it does without the mod.
3. **Given** Isekai Creatures is loaded and the mod is as installed, **When** that mod announces a raid
   on the colony ("Incoming: …" or "Raid: …"), **Then** the game pauses as it does without the mod.
4. **Given** Isekai Creatures is loaded, **When** the player opens the mod's options, **Then** the
   list also shows the monster hunt alert, with its pause switched off.
5. **Given** Isekai Creatures is not loaded, **When** the game starts and the player opens the mod's
   options, **Then** there are no errors and the list shows only the ancient danger alert.

---

### User Story 5 - Safe to add and to remove (Priority: P2)

The player adds the mod to a colony that is already running, or takes it out again.

**Why this priority**: The customer will add it to a game already in progress.

**Independent Test**: Load an existing save with the mod added, save, remove the mod and load again.

**Acceptance Scenarios**:

1. **Given** a save made without the mod that has an undiscovered ancient danger, **When** it is loaded
   with the mod and a colonist discovers the danger, **Then** the message arrives without a pause.
2. **Given** a save made with the mod, **When** it is loaded without the mod, **Then** there are no
   errors about missing content and an ancient danger pauses the game again.
3. **Given** the mod and what it requires are loaded, **When** the game reaches the main menu, **Then**
   the log has no errors or warnings from this mod.

### User Story 6 - The Casino Waves warning on a new map doesn't pause (Priority: P2)

For players of Night Horrors: Casino Waves: on a new map (a settled camp, any map that mod hasn't seen
yet) its red warning "Una sombra se acerca" comes up, in Spanish in every language. The game no longer
pauses for it. Added after the first test version, at the customer's request (change request C1).

**Acceptance Scenarios**:

1. **Given** Casino Waves is loaded, the mod is as installed and the game is running, **When** that
   mod sends its warning, **Then** the message and its sound come as usual and the game keeps its speed.
2. **Given** the player has switched this alert's pause on, **When** the warning is sent, **Then** the
   game pauses as it does without the mod.
3. **Given** Casino Waves is loaded and the mod is as installed, **When** another major threat message
   arrives, including one with the same title sent some other way, **Then** the game pauses.
4. **Given** Casino Waves is loaded, **When** the player opens the mod's options, **Then** the list
   shows the warning, with its pause switched off.
5. **Given** Casino Waves is not loaded, **When** the game starts and the player opens the options,
   **Then** there are no errors and the warning is not listed.

---

### Edge Cases

- **Something comes out of the ancient danger.** Its own alert is a separate one and pauses as before.
- **Opening a message** pauses the game while its window is open. That is the game's normal behaviour
  for every message and stays.
- **The game forces normal speed for a while** when enemies are close. That is not a pause and stays;
  the player's speed setting is not changed by it.
- **Several ancient dangers** discovered one after another: none of them pauses.
- **Another mod's ancient dangers** (for example on caravan maps): quieted when they use the game's own
  "Ancient danger" alert. A mod's own, different alert is not on the list and pauses as before.
- **Another language**: an alert is recognised in every language the game runs in, not by its English words.
- **An alert can't be recognised**, for example after an update of the game or the other mod: it pauses
  as normal. If the mod can tell at start-up, it logs that once.
- **Automatic pause set to "any letter"**: listed alerts whose switch is off don't pause there either.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Discovering an ancient danger MUST NOT pause the game while that alert's switch is off.
- **FR-002**: A quieted alert MUST keep its message, text, colour, sound, place in the message list and
  history, and its jump to the location.
- **FR-003**: A quieted alert MUST leave the game speed as it was, including a game that is paused.
- **FR-004**: Every alert that is not on the list, or whose switch is on, MUST pause or not pause
  exactly as it would without the mod, also when it arrives together with a quieted one.
- **FR-005**: The mod MUST have an options page that lists its alerts by name, each with its own switch
  for whether it may pause the game, and that makes clear which way the switch works.
- **FR-006**: The ancient danger and monster hunt alerts MUST start with their pause switched off. Any
  alert added later MUST start with its pause on, unless the customer asked for that one to stop.
- **FR-007**: A changed switch MUST take effect at once, and MUST be kept between game sessions and
  updates of the mod.
- **FR-008**: The mod MUST NOT change the player's own game options.
- **FR-009**: When Isekai Creatures is loaded, its "Engaged" alert MUST be on the list and follow
  FR-001 to FR-004. Its other alerts MUST NOT be affected.
- **FR-010**: When Isekai Creatures is not loaded, its alert MUST NOT be listed, nothing about it may be
  logged as an error, and a choice made earlier MUST be kept for when it is loaded again.
- **FR-011**: The pause the game itself makes when a caravan enters a newly made map MUST stay as it is.
  On a monster hunt that means the pause on arrival stays and only the later "Engaged" pause goes (a
  default, see Clarifications).
- **FR-012**: An alert that can't be recognised MUST pause as normal, with one log line at most.
- **FR-013**: The mod MUST NOT store anything in a save, and MUST be safe to add to and remove from a
  game in progress.
- **FR-014**: Adding another alert later MUST NOT need a change to the alerts already on the list.
- **FR-015**: When Night Horrors: Casino Waves (`walter.nighthorror`) is loaded, its new-map warning
  MUST be on the list, start with its pause off (the customer asked for it) and follow FR-001 to
  FR-004 and FR-007. It MUST be recognised by being sent from that mod's warning code, not by its
  title. That mod's other messages (the blinking orb) MUST NOT be affected.
- **FR-016**: When Casino Waves is not loaded, FR-010 applies to its alert the same way. If it is loaded
  and its warning code can't be found, FR-012 applies.

### Key Entities

- **Listed alert**: a kind of alert the mod knows. It has a name on the options page, a way to recognise
  it, whether its pause starts on or off, and, for an alert from another mod, which mod it needs.
- **Player's choice**: for each listed alert, whether it may pause the game. Kept with the mod's
  settings, not in the save.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Discovering an ancient danger pauses the game 0 times out of 10 with the mod as installed,
  and the message arrives 10 times out of 10.
- **SC-002**: With the switch on, it pauses every time, as without the mod.
- **SC-003**: Raids pause the game in 100% of tests in which they paused it without the mod, including
  those where a quieted alert arrives at the same moment.
- **SC-004**: The player can find and change an alert's switch in under 30 seconds, without a restart.
- **SC-005**: Adding the mod to an existing save, and removing it again, gives 0 errors.
- **SC-006**: The mod adds 0 errors and 0 warnings to the log at start-up, with and without Isekai
  Creatures.

## Assumptions

- The player's automatic pause option is on its default (major threats) or stricter. If it's set to
  never pause, nothing pauses today and the mod has nothing to do.
- Only the discovery alert is quieted. What happens when the danger is opened is unchanged (PRD section 9,
  accepted by the customer).
- RimWorld 1.7 only. Harmony is required; no DLC and no other mod is.
- The options page is the game's standard mod options window, so the feature has no art.
- The mod is personal: it is delivered as an unlisted test item and has no public release.

## Clarifications

### Session 2026-12-26 (the PRD's open questions, settled by the dev side)

- Q: What causes the ancient danger pause? → A: The game itself. The discovery message is a "major
  threat" alert, and the game's automatic pause option pauses for those by default, raids included. No
  other mod is needed to explain it, so there's no reason to stop before building.
- Q: Does the list grow one alert at a time, or does the mod find all alerts by itself? → A: One at a
  time. The game gives an alert only a broad type and a finished title, not a kind: ancient dangers and
  raids have the same type. A list by type would quiet raids too, and a list by title breaks on titles
  with names in them. Finding everything by itself would be the larger part of the work, and the risk is
  a threat quieted by mistake.
- Q: Which Isekai mod pauses the monster hunt, and can we switch it off from our side? → A: Isekai
  Creatures sends the "Engaged" alert, the same way the game sends its own; not the guild add-on. It can
  be quieted without touching that mod, and it's a small addition, so it goes into the first version as
  its own story (User Story 4).

### Session 2026-12-26 (the owner's decision to build with the defaults)

The owner decided to build all of it now, without waiting for the customer's reply. These are the owner's
defaults, **not the customer's approval**. If the customer later wants something different, it's taken in
then, and the customer still tries the mod before it counts as finished.

- Q: Are the scenarios right? → A: Build user stories 1 to 5 and the edge cases as written.
- Q: On a monster hunt the game pauses twice, as the caravan enters the map and when the creature notices
  it. Which goes? → A: Only the second ("Engaged"). The arrival pause stays (FR-011).
- Q: What does the options page look like? → A: As in mockup round 1: a short explanation, one row per
  alert with the game's tick or cross, and a closing line saying that alerts not on the list pause as
  usual. Both alerts start with their pause off. The exact text is in `contracts/options-page.md`.
- The arrival pause and the page's wording must stay easy to change.

### Session 2026-12-26 (technical points raised while writing the tests, settled by the dev side)

- Q: Is a threat quieted when another mod gives it the title "Ancient danger" but sends it its own way? →
  A: No, it pauses. Only the game's own map trigger for ancient dangers counts, so that a mistake ends in a
  pause (research.md, R2).
- Q: Must the mod log every alert it fails to recognise? → A: Only what it can see at start-up: a missing
  game method or a missing text. An alert that changed in another way looks like any other alert; it
  pauses, and nothing is logged.

### Session 2026-12-27 (change request C1, after the first test version)

- Q: What pauses on a new map? → A: Two different things. Casino Waves' warning is a "major threat"
  message the game pauses for; the mod itself never pauses. The game's own pause on arriving at a newly
  made map is separate and stays (FR-011) unless the customer says otherwise.
- The owner decided to build it into this version. The row on the options page reads
  `Night Horrors: "Una sombra se acerca" warning`, after the two existing rows, same layout.
