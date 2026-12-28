# Audio cues

One mapping, the same in both games. The field is flat and seen from above, and the player is the mining hand.
**Pan** = left or right of the hand. **Pitch** = closeness (higher = closer). **Muffled** = below the hand. **Timbre** = kind of rock.
Every cue sounds where its rock is, never where to go.

The three nearest rocks the hand does not touch are played one after another, 0.11 s apart; the pause between sweeps is 0.15 s (close) to 0.7 s (far).
While the hand rests and nothing changes, only the nearest one repeats, every 1.1 s. Rocks under the hand make no cue: the game's own hits are heard.

- rock: wood block with a wooden tock. Plain rock.
- ore: one kalimba note. Rock with some ore.
- full: two rising kalimba notes with a little metal. Rock full of ore; in Worlds also one with a gem.
- treasure: four rising kalimba notes with a jingle. Chest, artifact, the last chest of Worlds.
- edge: one knock on wood, panned to the side. The hand is at the edge of the screen.
- none: dull rubber thud. Space was pressed, but no rock is left outside the hand.
- tick: high wood block. Each of the last three seconds.

Space plays the cue of the rock it jumped to, high and centred. Sources: `tools/cues/cues.json`, rendered with
`genny-reloaded render tools/cues/cues.json` into `src/Framework/Cues` (48 kHz, mono, embedded in the framework).
Heard in ordinary play in the first game (2026-12-28), not yet in Worlds.
