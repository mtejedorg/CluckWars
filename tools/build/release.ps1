<#
.SYNOPSIS
  Promotes an approved release candidate to a release: run on `main` right after the merge from `develop`.
  Creates the final tag `v<semver>+<build>` (the candidate's name without `-rc`) on HEAD.

.EXAMPLE
  tools\build\release.ps1 -Candidate "v0.1-rc+26476131"

.NOTES
  Only for a merge Maestro has asked for, after he approved the candidate. It refuses unless HEAD is on `main`, the
  candidate tag exists and `main`'s files are identical to the candidate's, so the release tag always names the state
  that was built and tested. It tags locally and prints the push command; pushing stays a deliberate step.
  Exit codes: 0 tagged, 1 refused.
#>
param([Parameter(Mandatory = $true)][string]$Candidate)
$ErrorActionPreference = 'Continue'
if ($Candidate -notmatch '^(v.+)-rc(\+\d+)$') { Write-Host "[release] REFUSED: '$Candidate' is not v<semver>-rc+<build>"; exit 1 }
$final = $Matches[1] + $Matches[2]
if ((git branch --show-current) -ne 'main') { Write-Host '[release] REFUSED: not on main'; exit 1 }
if (-not (git tag -l $Candidate)) { Write-Host "[release] REFUSED: no tag $Candidate"; exit 1 }
if (git tag -l $final) { Write-Host "[release] REFUSED: $final already exists"; exit 1 }
git diff --quiet $Candidate HEAD
if ($LASTEXITCODE -ne 0) { Write-Host "[release] REFUSED: main differs from $Candidate (the release must be what was tested)"; exit 1 }
git tag $final HEAD
Write-Host "[release] tagged $(git rev-parse --short HEAD) as $final (local; push with: git push origin `"$final`")"
exit 0
