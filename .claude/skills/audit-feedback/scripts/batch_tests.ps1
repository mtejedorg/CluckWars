<#
.SYNOPSIS
  Run the EditMode suite in batch mode with the Editor closed, wait for it, and print the verdict.
  One call replaces the "start Unity, poll for the XML, grep the log" dance every agent used to rewrite.

.EXAMPLE
  powershell -File ".claude/skills/audit-feedback/scripts/batch_tests.ps1" -Tag k10 -MinTotal 3850
  powershell -File ".claude/skills/audit-feedback/scripts/batch_tests.ps1" -Tag k10 -Filter MarkScreenEffectTests

.NOTES
  Exit codes: 0 green, 1 red (failed tests, compile errors, too few tests), 2 could not run (Unity or a client is open).
  A failed compile makes the runner pass on STALE assemblies, so the log is checked before the XML is believed.
#>
param(
    [string]$Tag = 'run',
    [int]$MinTotal = 0,                 # the baseline count; the run must reach it (0 = do not check)
    [string]$Filter = '',               # optional -testFilter (class or method name); a filtered run is never a gate
    [int]$TimeoutMinutes = 20,
    [string]$OutDir = ''
)
$ErrorActionPreference = 'Stop'
$repo = (git rev-parse --show-toplevel 2>$null)
if (-not $repo -or -not (Test-Path (Join-Path $repo 'ProjectSettings\ProjectVersion.txt'))) { throw 'Run this from inside the Unity project (the Cluck Wars repo).' }
$repo = (Resolve-Path $repo).Path
if (-not $OutDir) { $OutDir = Join-Path $env:TEMP "cw-feedback\$Tag" }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { "CANNOT RUN: a Unity process is open (close the Editor, or wait for the other batch run)"; exit 2 }
if (Get-Process -Name CluckWars -ErrorAction SilentlyContinue) { "CANNOT RUN: a game client is running"; exit 2 }

$version = (Select-String -Path (Join-Path $repo 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { "CANNOT RUN: Unity $version not found at $unity"; exit 2 }

$stamp = Get-Date -Format 'HHmmss'
$xml = Join-Path $OutDir "tests-$stamp.xml"
$log = Join-Path $OutDir "tests-$stamp.log"
# No -quit and no -nographics: the runner exits by itself, and the real-render tests need a graphics device.
$unityArgs = @('-runTests', '-batchmode', '-projectPath', "`"$repo`"", '-testPlatform', 'EditMode', '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
if ($Filter) { $unityArgs += @('-testFilter', $Filter) }

"head: $(git -C $repo log --oneline -1)"
"running EditMode$(if ($Filter) { " (filter $Filter)" }) -> $xml"
$p = Start-Process $unity -ArgumentList $unityArgs -PassThru
$deadline = (Get-Date).AddMinutes($TimeoutMinutes)
while (-not $p.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep -Seconds 5 }
if (-not $p.HasExited) { "TIMEOUT after $TimeoutMinutes min: Unity (pid $($p.Id)) is still running; the log is $log"; exit 1 }

$compile = @()
if (Test-Path $log) { $compile = @(Select-String -Path $log -Pattern 'error CS\d+|Shader error in' | Select-Object -First 8) }
if ($compile.Count -gt 0) {
    "RED: compile errors (a run after a failed compile uses stale assemblies, so its counts mean nothing)"
    $compile | ForEach-Object { '  ' + $_.Line.Substring(0, [Math]::Min(240, $_.Line.Length)) }
    exit 1
}
if (-not (Test-Path $xml)) { "RED: no result file was written (exit code $($p.ExitCode)); read the end of $log"; exit 1 }

[xml]$doc = Get-Content $xml
$run = $doc.'test-run'
"total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped) inconclusive=$($run.inconclusive)"
"result file: $xml"
$failed = @($doc.SelectNodes("//test-case[@result='Failed']"))
if ($failed.Count -gt 0) {
    "failed tests:"
    $failed | Select-Object -First 20 | ForEach-Object { "  $($_.fullname)" }
    if ($failed.Count -eq 1 -and $failed[0].fullname -like '*RealRender_DimColdRed_DoWhatTheRulesSay*') {
        "  note: this one is the known render-state flake (BL-127). Re-run once; report both results."
    }
}
$red = ([int]$run.failed -gt 0) -or ($MinTotal -gt 0 -and -not $Filter -and [int]$run.total -lt $MinTotal)
if ($MinTotal -gt 0 -and -not $Filter -and [int]$run.total -lt $MinTotal) { "RED: $($run.total) tests ran, the baseline is $MinTotal (tests went missing)" }
if ($Filter) { "note: a filtered run is for iterating; the gate is the full suite" }
if ($red) { "VERDICT: RED"; exit 1 }
"VERDICT: GREEN"
exit 0
