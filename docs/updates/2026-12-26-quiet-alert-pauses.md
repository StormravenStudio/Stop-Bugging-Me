# Stop Bugging Me: the first test version (26 December 2026)

## What we're building
A small mod that lets you choose which alerts may pause the game. The message and its sound still come up, but the game keeps running at the speed you had.

This first version covers:
- Finding an ancient danger.
- The Isekai monster hunt message that says the creature has noticed you ("Engaged"), if you play with Isekai Creatures.

Both start with their pause switched off. You can switch either one back on in the mod's options. Every other alert, raids included, pauses as usual.

## What we tested today
We ran the automatic tests inside the game: finding ancient dangers, raids arriving at the same moment, the options page, adding the mod to a game already running and taking it out again, and the game set to another language. The monster hunt message was tested with the Isekai mods loaded. We also ran the tests again alongside two other mods that touch the same parts of the game. Everything passed.

The monster hunt was tested with the hunt's message on its own, not with a whole hunt from start to finish. That one is for you to try.

## Issues we found (and fixed)
No problems showed up in how the mod behaves. A few small points from the code check were tidied up.

## Decisions made today
These are defaults we picked so we could get going, so change anything you'd like different:
- On a monster hunt, only the "Engaged" pause is gone. The pause when your caravan arrives on the map is still there.
- The options page is the one in the rough picture we sent: a green tick means the game pauses, a red cross means it keeps running.

## Where this leaves Stop Bugging Me
The test version is ready for you. Once you're happy with it, it's finished: this mod is just for you, so there's no public release.
