# Builds the release zip for both games: one folder per game, each laid out as that game's folder: BepInEx 5 (x64), the Release mod,
# prism.dll with its licences, the README. No game code or art is included, and the game folders are not touched.
# Staged in release\, zipped into dist\; neither is committed.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$version = ([xml](Get-Content (Join-Path $root "src\Directory.Build.props") -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if ((Get-Content (Join-Path $root "src\Framework\AccessPlugin.cs") -Raw) -notmatch ('Version = "' + [regex]::Escape($version) + '"')) { throw "AccessPlugin.cs and Directory.Build.props ($version) do not agree on the version" }
python (Join-Path $root "tools\check_lang.py"); if ($LASTEXITCODE -ne 0) { throw "Not every language is complete" }
$bepinex = Join-Path $root "vendor\BepInEx_win_x64_5.4.23.5.zip"
if ((Get-FileHash $bepinex -Algorithm SHA256).Hash -ne "82f9878551030f54657792c0740d9d51a09500eeae1fba21106b0c441e6732c4") { throw "BepInEx zip: wrong SHA-256" }
$prism = Join-Path $root "vendor\prism"
$stage = Join-Path $root "release"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$mods = @(
    @{ Folder = "Keep on Mining!"; Project = "KeepOnMining"; Dll = "KeepOnMiningAccess.dll" },
    @{ Folder = "Keep on Mining! - Worlds"; Project = "Worlds"; Dll = "KeepOnMiningWorldsAccess.dll" }
)
foreach ($m in $mods) {
    $proj = Join-Path $root "src\$($m.Project)"
    dotnet build (Join-Path $proj "$($m.Project).csproj") -c Release --no-incremental -nologo -v minimal "-p:NoDeploy=true"
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $($m.Project)" }
    $game = Join-Path $stage $m.Folder
    New-Item -ItemType Directory -Force $game | Out-Null
    Expand-Archive -Path $bepinex -DestinationPath $game
    Remove-Item (Join-Path $game "changelog.txt") -Force
    $plugin = Join-Path $game "BepInEx\plugins\KomAccess"
    New-Item -ItemType Directory -Force $plugin | Out-Null
    foreach ($name in $m.Dll, "KomAccess.Framework.dll") {
        $dll = Join-Path $proj "bin\Release\$name"
        # The test channel (Core/Dev.cs) reads this file; its name must not be in a release.
        $bytes = [IO.File]::ReadAllBytes($dll)
        foreach ($word in "dev-cmd.txt", "talentpoints") {
            if ([Text.Encoding]::Unicode.GetString($bytes).Contains($word) -or [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1).Contains($word)) { throw "$name holds test tools" }
        }
        Copy-Item $dll $plugin
    }
    Copy-Item (Join-Path $prism "prism.dll") $plugin
    Copy-Item (Join-Path $prism "NOTICE") (Join-Path $plugin "prism-NOTICE.txt")
    Copy-Item (Join-Path $prism "LICENSES") (Join-Path $plugin "prism-LICENSES") -Recurse
    Copy-Item (Join-Path $root "README.md") $plugin
}
$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force $dist | Out-Null
$zip = Join-Path $dist "KeepOnMiningAccess-v$version.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Get-ChildItem $stage -Force | Compress-Archive -DestinationPath $zip
Write-Output "Created $zip"
