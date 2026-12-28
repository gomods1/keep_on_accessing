# Status

## Current state (2026-12-28, session 2)
- Version 0.1.0 of both mods, released on 2026-12-28: https://github.com/gomods1/keep_on_accessing/releases/tag/v0.1.0 (one zip for both games, one installer each).
- Game builds: Keep on Mining! 27510345 (Assembly-CSharp 1689600 bytes), Worlds 26291668 (2072064 bytes). BepInEx 5.4.23.5, Prism in `vendor/prism`.
- All twelve languages complete (`tools/check_lang.py`), loaded without errors in Worlds. English and Spanish are the only ones a speaker has heard.
- Verified in the running games with keys only, reading the speech log: see SCREENS.md. Both games from the title to the end of their endings; the endings were reached with test commands, not by playing there.
- First ordinary play of the first game on 2026-12-28 (13 minutes, PLAYTEST.md): no error or warning in the log.
- **First game: tested by the user on 2026-12-28, who marked its review and playtest as done.** Worlds: one round played on the same day; the user will test it further.
- Not done: a review by an agent that did not build the mods, for either game.
- In both game folders now: the release build, installed with the public installers (every file compared with the package). The mod language is "auto" in both: it follows the game.
- Saves: both games' saves are the user's own. Test saves: `../kom-saves`.

## Next steps
1. The user's test of Worlds, then what players report in the issues of the repository.
2. The "written, not tested" and "missing" lists in SCREENS.md.
3. Gamepad: the mods read the keyboard only.
4. A new release: `installer/README.md`.
