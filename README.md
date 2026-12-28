# Keep on Accessing

Screen reader mods for **Keep on Mining!** and **Keep on Mining! - Worlds** by EagleEye Games (Steam, Windows). Both games by keyboard, speech and sound: the menus, the skill tree, talents,
the anvil, the mines, the market, the worlds, artifacts, and the mining rounds themselves, where you hear the rocks around your hand.
It speaks through your screen reader (NVDA, JAWS and others) or, without one, through the Windows voices, in every language of the games: English, French, Italian, German, Spanish, Japanese,
Korean, Polish, Brazilian Portuguese, Russian, Simplified Chinese and, in Worlds, Turkish.

There is one mod for each game. You need only the one for the game you own; with both games, install both.

## Install

1. Close the game.
2. Download the installer for your game from the [latest release](https://github.com/gomods1/keep_on_accessing/releases/latest) and run it:
   - Keep on Mining!: `KeepOnMiningAccessibilityInstaller.exe`
   - Keep on Mining! - Worlds: `KeepOnMiningWorldsAccessibilityInstaller.exe`

   It finds the game through Steam, installs the mod and updates it later. It works with a screen reader.
3. Start the game from Steam as always. After a few seconds you hear the name of the game, "access mod", the version and "loaded".

Without the installer: the zip of the same release holds one folder per game. Copy **what is inside** the folder of your game into the game's own folder, the one with the game's exe.
In Steam: Manage, Browse local files.

To remove the mod, run the installer again and choose Uninstall, or delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and the folder `BepInEx` from the game folder.
Your saves do not depend on the mod. If you have other BepInEx mods, delete only `BepInEx\plugins\KomAccess`: they need the rest.

## Keys, the same in both games

- Tab and Shift+Tab: next and previous section. Up and Down: items. Home and End: first and last item.
- Enter: activate. Left and Right: change a value. Backspace: close a window.
- Ctrl+Up and Ctrl+Down: details of the focused item, such as what an upgrade does. Ctrl+Left and Ctrl+Right: other lists (events, status, help).
- M: what you own. F1: help. F2: repeat. F4: accessibility settings. Escape: the game's settings.

## Mining

- Hold the arrows to glide the hand. Rocks under it are hit by themselves.
- Space: jump to the nearest rock the hand does not touch yet.
- T: time left. R: rocks left. O: what this round has brought. Backspace: end the round.
- You hear the three nearest rocks, one after another. Left or right is where they are, higher is closer, muffled is below the hand. The sound tells the kind of rock:
  - a wooden tock: a plain rock
  - one note: a rock with some ore
  - two rising notes: a rock full of ore, in Worlds also one with a gem
  - four rising notes with a jingle: a chest, an artifact
- A knock on wood is the edge of the screen. A dull thud means that Space found no rock. The last three seconds tick.
- All of these can be played in the sound guide, in the accessibility settings (F4). Hand speed and the volume of the sounds are there too.

## Assists

- **Auto-mining** (off by default, in the accessibility settings): the hand goes to rocks by itself. It plays the round for you.
- Space, the jump key, is always available. A mouse player has nothing like it.

Nothing else changes: not the rules, the prices or the speed.

## Good to know

- This is an early version. Both mods were tested from the title to the endings, but the endings were reached with test commands and not by playing all the way. Keep on Mining! has also been tested in ordinary play, Worlds not yet.
- The mod reads the keyboard only. A gamepad does what it does without the mod.
- In the first game, the effects of potions, flowers and signs during a round and the roll of the D100 are not announced yet. In Worlds, the events of single worlds (cactus, clouds, halo) make no sound yet.
- No native speaker has checked the translations other than English and Spanish.
- Made for the Steam versions of December 2026. After an update of the game the mod says that it does not know this version; most things usually still work.
- Something is wrong? Please open an [issue](https://github.com/gomods1/keep_on_accessing/issues). `KomAccess-speech.log` in `BepInEx\plugins\KomAccess` and `LogOutput.log` in `BepInEx` show what happened.

## For developers

`src/Framework` is everything the two mods share and knows no game assembly; `src/KeepOnMining` and `src/Worlds` hold what only that game has. Start with `CLAUDE.md`.
Building needs both games and a `vendor` folder with BepInEx 5.4.23.5 (x64) and Prism; `package.ps1` builds the release zip. See `installer/README.md`.

## Thanks

Speech: [Prism](https://github.com/ethindp/prism). Loader: [BepInEx](https://github.com/BepInEx/BepInEx). The games are by EagleEye Games; these mods are not affiliated with their makers.
