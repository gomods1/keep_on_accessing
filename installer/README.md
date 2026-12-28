# Installers

`KeepOnMiningAccessibilityInstaller.exe` and `KeepOnMiningWorldsAccessibilityInstaller.exe` are attached to every GitHub release. Each finds its game through Steam (with a Browse
fallback), downloads the latest release zip of this repository, extracts the folder of its game into the game folder, checks that every file landed, records the installed version, and
uninstalls cleanly. They work with a screen reader, and `--cli` gives a terminal flow.

They are built from the shared installer codebase of the accessibility mods (one `Game` entry per game in `src/games.rs`, entry points `src/bin/keeponmining.rs` and
`src/bin/keeponminingworlds.rs`). They read the release list at run time, so they only need rebuilding when the zip's layout or the uninstall list changes.

## Making a release

1. Set the version in `src/Directory.Build.props` and `src/Framework/AccessPlugin.cs`, and commit.
2. `pwsh ./package.ps1` (PowerShell 7) checks that all twelve languages are complete and writes `dist/KeepOnMiningAccess-vX.Y.Z.zip` with one folder per game, `Keep on Mining!` and
   `Keep on Mining! - Worlds`, each laid out as that game's folder: BepInEx 5.4.23.5 x64, the mod, `prism.dll` with its licences, the README.
   `vendor/` must hold `BepInEx_win_x64_5.4.23.5.zip`, the same unpacked in `bepinex/`, and Prism in `prism/`.
3. `git tag vX.Y.Z`, `git push origin main vX.Y.Z`, then `gh release create` with the zip and both installers.

The mods are built against the games' own DLLs, which may not be redistributed, so releases are built locally rather than in CI. The installers
take the first `.zip` of a release and the folder of their game in it (`Game.zip_prefix`): attach exactly one zip, and keep the folder names.
