<#
.SYNOPSIS
  Build the dev-tools Windows player from the current tree (unless -NoBuild) and run one solo capture session with a
  capture driver, then print the verdict, the shots and the first layout findings.

.EXAMPLE
  # the acting player's side (here: the Assassin hunting), phone-style HUD
  powershell -File ".claude/skills/audit-feedback/scripts/build_and_capture.ps1" -Tag k13 -Perk Assassin_Spoiler -Driver '-cw_markshots -cw_touchhud'
  # the affected player's side on the SAME build: a Warrior against three Spoiler bots
  powershell -File ".claude/skills/audit-feedback/scripts/build_and_capture.ps1" -Tag k13v -NoBuild -Rounds 3 -Perk Warrior_Bully -BotPerks 'Assassin_Spoiler,Assassin_Spoiler,Assassin_Spoiler' -Driver '-cw_markshots -cw_touchhud'

.NOTES
  Takes 6 to 9 minutes with a build. Run it in the background and wait for the notification.
  It cannot overlap a batch test run or another build: both lock the project. It replaces Builds/Windows.
  Exit codes: 0 session verdict PASS, 1 FAIL (read the findings), 2 could not run, 3 build failed.
#>
param(
    [string]$Tag = 'cap',
    [int]$Rounds = 5,
    [int]$MaxMinutes = 8,
    [string]$Perk = 'Assassin_Spoiler',     # client1's kit (a ChickenSubclass name)
    [string]$BotPerks = '',                  # e.g. 'Assassin_Spoiler,Assassin_Spoiler,Assassin_Spoiler' ('-' rolls)
    [string]$Driver = '-cw_markshots -cw_touchhud',   # the capture driver and HUD mode for this feature
    [int]$Width = 1200,
    [int]$Height = 540,
    [switch]$NoBuild,
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Continue'
$repo = (git rev-parse --show-toplevel 2>$null)
if (-not $repo -or -not (Test-Path (Join-Path $repo 'ProjectSettings\ProjectVersion.txt'))) { throw 'Run this from inside the Unity project (the Cluck Wars repo).' }
$repo = (Resolve-Path $repo).Path
if (-not $OutDir) { $OutDir = Join-Path $env:TEMP "cw-feedback\$Tag" }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
Set-Location $repo
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { "CANNOT RUN: a Unity process is open"; exit 2 }
if (Get-Process -Name CluckWars -ErrorAction SilentlyContinue) { "CANNOT RUN: a game client is running"; exit 2 }
"head: $(git log --oneline -1)"

if (-not $NoBuild) {
    $version = (Select-String -Path 'ProjectSettings\ProjectVersion.txt' -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
    $unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
    $buildLog = Join-Path $OutDir 'build.log'
    $p = Start-Process $unity -ArgumentList @('-batchmode', '-quit', '-projectPath', '.', '-executeMethod', 'CluckWars.EditorTools.CluckWarsBuildMenu.BuildWindows', '-cwDevTools', '-logFile', "`"$buildLog`"") -PassThru -Wait
    "build exit=$($p.ExitCode)"
    Select-String -Path $buildLog -Pattern 'StandaloneWindows64 OK|Build Finished, Result|error CS|BuildInfo: build=' | Select-Object -Last 4 | ForEach-Object { $_.Line.Substring(0, [Math]::Min(220, $_.Line.Length)) }
    if ($p.ExitCode -ne 0) { "BUILD FAILED: read $buildLog"; exit 3 }
}

$scenario = @{ Mode = 'solo'; Rounds = $Rounds; MaxMinutes = $MaxMinutes; Perk = $Perk; Width = $Width; Height = $Height; ExtraArgs = $Driver }
if ($BotPerks) { $scenario.BotPerks = $BotPerks }
& .\tools\test-session\scenario-pc.ps1 @scenario 2>&1 | Select-Object -Last 8 | ForEach-Object { "$_".Substring(0, [Math]::Min(260, "$_".Length)) }
$code = $LASTEXITCODE
$S = (Get-ChildItem Captures -Directory | Where-Object { $_.Name -like 'session-*' } | Sort-Object Name | Select-Object -Last 1).FullName
"SESSION=$S"
"shots: " + ((Get-ChildItem "$S\shots" -ErrorAction SilentlyContinue).Name -join ' ')
Select-String -Path "$S\merged.log" -Pattern 'ui offender U|\[Error ?\]|Exception' | Select-Object -First 6 | ForEach-Object { $_.Line.Substring(0, [Math]::Min(280, $_.Line.Length)) }
"scenario exit=$code (0 = VERDICT PASS). Read the frames in $S\shots before calling anything verified."
exit ([int]($code -ne 0))
