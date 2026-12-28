# Keep on Mining access mods: instructions for agents

Screen reader mods for **Keep on Mining!** (Steam 3769130) and **Keep on Mining! - Worlds** (Steam 4286550), both by EagleEye Games. Goal: a blind player starts either game,
plays it to its ending and uses every screen without sighted help. Read `STATUS.md` first, then `DECISIONS.md` (what the user decided; a local file, not in the public repository).

Playbook: the game-mod-* skills (game-mod-core first); no genre skill fits (incremental game with real-time rounds): base skills only. Tier: [managed]; navigation tier C
(the first game has controller navigation through Rewired, but the keyboard drives none of it, so the mod owns navigation in both).

## One framework, two mods
- `src/Framework` -> `KomAccess.Framework.dll`: everything that is the same. It references **no game assembly**. What it must know about a game it asks `GameHost` (and `IMiningField`).
- `src/KeepOnMining` -> `KeepOnMiningAccess.dll`, `src/Worlds` -> `KeepOnMiningWorldsAccess.dll`: one `Host` each, plus the screens only that game has.
- Why not one DLL: both games have classes with the same names and **different members** (`tools/similarity.py`: SkillTree 5 % common lines, RockMechanics 19 %, Tooltip 6 %). Save, audio, number format are the same.
- Both run Unity 6000.4.3f1, Mono, x64, so one framework build serves both. It is compiled against the first game's Unity assemblies.
- Deployed to `<game>/BepInEx/plugins/KomAccess/`: framework, the game's mod, prism.dll. Scaffold (Nav, Speech, Buffers, Log) came from `../clover`, the cue engine from `../ballpit`.
- Strings: `src/Framework/Lang/*.txt` plus each mod's own `Lang/*.txt`, merged at start; the mod's own file wins.

## How the games work (read in the code)
- Both put the mining hand at `Input.mousePosition` every frame. `Mining/VirtualPointer` answers that call while a round runs. Everything under the hand's circle is hit by itself.
- A round: `SetRockScreen` (first game) or `SetMiningSceen` (Worlds): `isInMiningSession`, `timeLeft`, `currentTime`. Rocks: `SpawnProjectiles.rockArray`, `RockMechanics`.
- Worlds hides the inner frame of a tooltip (`CheckToolTipOffScreen.OnEnable`) and shows it a moment later: read tooltips with `Tips.Lines`, which looks through it.
- Prices show their material only as a picture: `UiKit.Material` takes it from the sprite's name ("Gold coin_0", "Amberite bar_0", a book = talent points), a dark or locked one is not discovered yet.
- Upgrades: the hovered object's `Tooltip.OnPointerEnter` fills four labels of `LocalizationScript` (`skillTreeName_text`, `Desc`, `Price`, `Purchased`) and `currentHoverPrice`. The purchase uses the price
  and material of the **last hovered** upgrade: hover the item right before buying. The green or red of a price is painted a frame later, never read it.
- The material of a price is only a picture. `Tooltip` has bools `goldPrice`, `copperPrice`...: `Ui/Tips.cs` reads them by reflection in both games.
- First game: "silver" in object names is iron. Crafting = holding the right mouse button in `TheAnvil.Update`; `CraftMobileButton.isPressing` is the game's own stand-in for it.
- First game: the title screen lies over panels that are already active beneath it (`Host.Behind`).
- No leaderboards. Steam achievements. The first game's text library (I2) looks for translation updates at Google, and both games use Unity's connect service: that traffic is theirs, the mod adds none.
- Saves: `%USERPROFILE%/AppData/LocalLow/EagleEye Games/<game>/data.save*`, language and volumes in PlayerPrefs. **Both games' saves are the user's own since 2026-12-28**: never test on them; back them up before a test and put them back afterwards.

## Testing
- `python tools/kom.py kom1|worlds start [--fresh]`, `do "key down" ...`, `log`, `stop`. Commands: `src/Framework/Core/Dev.cs` and each Host's `DevCommand`. **Run both games in one step, in parallel.**
- `--fresh` moves the save that is there to `../kom-saves`: it is the user's, so put it back after the test. Check that no game is running before `start` or a deploy: the user may be playing. `stop` removes `steam_appid.txt`. Dumps of the UI: `re/dumps`, screenshots: `shots`. Decompiled code: `re/kom1`, `re/worlds` (never published).

## Languages and release
- Twelve languages (`tr` is only in Worlds, the mods have it in both). `python tools/check_lang.py` is the release check. The games' own words: `python tools/game_terms.py`, then `... find REGEX [LANG]`.
- Languages with cases put the amount after the name ("złoto: 2"), so that nothing has to agree. Russian and Polish have `_few` forms; Russian uses `_1` for 21, 31... too.
- Public repository: gomods1/keep_on_accessing. Commit with the GitHub no-reply address set in this clone, never with a private one.
- Steps: `installer/README.md`. One zip with one folder per game; the installers are entries 23 and 24 in `../installer/src/games.rs`.
