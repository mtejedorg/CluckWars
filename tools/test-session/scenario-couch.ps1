<#
.SYNOPSIS
  Couch mode (feature/couch-tv) on one Windows PC: a TV SCREEN window plus player windows, all dev-tools EXEs.

.DESCRIPTION
  Every window is its own Fusion peer with its own Unity Services profile (cw_profile), so one PC plays a whole couch session.
  The TV window is bigger (1280x720 by default) so it reads like the shared screen. Players auto-play (cw_autoplay).
    tvhost   client1 = TV SCREEN hosts (cw_tv cw_autohost), client2 and client3 join with the code and play. With -CpuFill the
             host fills the empty corner with a bot at START. cw_autostart counts birds only, so START comes when both are in.
    tvjoin   client1 = a normal player host, client2 = TV SCREEN that joins by the code (JOIN A GAME), client3 = a second player.
             Shows that any online game takes a TV.
  Each run ends with stop.ps1 and verify.ps1 (-RequireUi:$false: the TV has no bird and no HUD), then the session folder is copied
  to Captures\couch-<date>\<Mode>. Check the logs for: "TV SCREEN chosen", "ScreenPlayer", no "Spawn refused", no Error lines.

.PARAMETER Mode        tvhost | tvjoin
.PARAMETER CpuFill     host sets CPU FILL (cw_cpufill): bots take the empty corners at START.
.PARAMETER Open        host sets OPEN TO ALL (cw_open).
.PARAMETER Rounds      extra rounds via PLAY AGAIN (cw_autoloop).
.PARAMETER MaxMinutes  hard stop.
#>
param(
    [ValidateSet('tvhost','tvjoin')][string]$Mode = 'tvhost',
    [switch]$CpuFill,
    [switch]$Open,
    [int]$Rounds = 1,
    [int]$MaxMinutes = 6,
    [int]$TvWidth = 1280, [int]$TvHeight = 720,
    [int]$Width = 640, [int]$Height = 360,
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\lib.ps1"
$root = $script:RepoRoot
$exe  = Join-Path $root 'Builds\Windows\CluckWars.exe'
if (-not (Test-Path $exe)) { throw "no Windows build at $exe (Cluck Wars / Build / Test Session, or BuildWindows with -cwDevTools)" }
if (-not $OutDir) { $OutDir = Join-Path $root ('Captures\couch-' + (Get-Date -Format 'yyyy-MM-dd')) }

Get-Process CluckWars -ErrorAction SilentlyContinue | Stop-Process -Force
& "$PSScriptRoot\start.ps1" -NoRecord | Out-Null
$S = (Get-ChildItem (Join-Path $root 'Captures') -Directory | Where-Object { $_.Name -like 'session-*' } | Sort-Object Name | Select-Object -Last 1).FullName
Write-Host "session: $S   mode: $Mode"

function Start-Exe([string]$name, [bool]$tv, [string[]]$extra) {
    $w = if ($tv) { $TvWidth } else { $Width }; $h = if ($tv) { $TvHeight } else { $Height }
    $a = @('-screen-fullscreen','0','-screen-width',"$w",'-screen-height',"$h",'-logFile',"`"$S\$name.log`"",'-cw_hud','-cw_profile',$name,
           '-cw_autoloop',"$Rounds") + $extra
    if (-not $tv) { $a += '-cw_autoplay' }
    Start-Process $exe -ArgumentList $a | Out-Null
}
function Wait-Code([string]$log) {
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep 2
        $m = Select-String -Path $log -Pattern 'AutoTest code=(\w+)' -ErrorAction SilentlyContinue | Select-Object -Last 1
        if ($m) { return $m.Matches[0].Groups[1].Value }
    }
    return $null
}

$hostOpts = @()
if ($CpuFill) { $hostOpts += '-cw_cpufill' }
if ($Open)    { $hostOpts += '-cw_open' }

if ($Mode -eq 'tvhost') {
    Start-Exe 'tv' $true (@('-cw_tv','-cw_autohost','-cw_autostart','2','-cw_autostart_timeout','90') + $hostOpts)
    $code = Wait-Code "$S\tv.log"
    if (-not $code) { throw 'the TV published no join code (see tv.log)' }
    Write-Host "join code: $code"
    Start-Exe 'client2' $false @('-cw_autojoin',$code,'-cw_class','Warrior')
    Start-Exe 'client3' $false @('-cw_autojoin',$code,'-cw_class','Speedy')
    $main = "$S\tv.log"
} else {
    Start-Exe 'client1' $false (@('-cw_autohost','-cw_class','Fatty','-cw_autostart','2','-cw_autostart_timeout','90') + $hostOpts)
    $code = Wait-Code "$S\client1.log"
    if (-not $code) { throw 'the host published no join code (see client1.log)' }
    Write-Host "join code: $code"
    Start-Exe 'tv' $true @('-cw_tv','-cw_autojoin',$code)
    Start-Sleep 6   # the screen first, so it is in before START
    Start-Exe 'client3' $false @('-cw_autojoin',$code,'-cw_class','Assassin')
    $main = "$S\client1.log"
}

$deadline = (Get-Date).AddMinutes($MaxMinutes)
while ((Get-Date) -lt $deadline) {
    Start-Sleep 5
    $ended = (Select-String -Path $main -Pattern 'Match ended' -ErrorAction SilentlyContinue | Measure-Object).Count
    $done  = (Select-String -Path $main -Pattern 'AutoTest loop done' -ErrorAction SilentlyContinue | Measure-Object).Count
    if ($done -gt 0 -or $ended -ge ($Rounds + 1)) { Start-Sleep 8; break }
}
Get-Process CluckWars -ErrorAction SilentlyContinue | Stop-Process -Force
& "$PSScriptRoot\stop.ps1" -Session $S | Out-Null
& "$PSScriptRoot\verify.ps1" -Session $S -RequireUi:$false
$verdict = $LASTEXITCODE
$label = $Mode + $(if ($CpuFill) { '-cpufill' } else { '' }) + $(if ($Open) { '-open' } else { '' })
New-Item -ItemType Directory -Force (Join-Path $OutDir $label) | Out-Null
Copy-Item (Join-Path $S '*') (Join-Path $OutDir $label) -Recurse -Force
Write-Host "copied to $(Join-Path $OutDir $label)"
Write-Host 'screen lines:'; Select-String -Path "$S\*.log" -Pattern 'TV SCREEN|ScreenPlayer|screen' -ErrorAction SilentlyContinue | Select-Object -First 20 | ForEach-Object { $_.Line }
exit $verdict
