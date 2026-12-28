# Stop Bugging Me: the Casino Waves warning (28 December 2026)

## What we're building
The warning you sent us, "Una sombra se acerca" from Night Horrors: Casino Waves, no longer pauses the game. The message and its sound still come up, and the game keeps running.

It has its own switch on the mod's options page, below "Ancient danger discovered". The switch is only listed when you play with Casino Waves, and it starts with a red cross (no pause).

## What we tested today
We ran the automatic tests inside the game, with and without Casino Waves: the warning arrives without pausing, its switch turns the pause back on, and a raid right after it still pauses. The tests from the first version passed again, and we checked the options page on screenshots.

We sent the warning on its own in our tests. We did not set up camp on a new map and wait for it to happen, so that one is for you to try.

## Issues we found (and fixed)
In our test game, Casino Waves wrote three errors of its own to the game's log when a save was loaded. We saw them with our mod switched on and did not check without it. You may see them in your log too.

## Decisions made today
- The game's own pause when you arrive on a map is still there. Only the Casino Waves warning is quieted. If you want the arrival pause gone too, tell us.

## Where this leaves Stop Bugging Me
A new test version is ready for you. We still need your verdict on it, including whether ancient dangers and the monster hunt behave the way you want.
