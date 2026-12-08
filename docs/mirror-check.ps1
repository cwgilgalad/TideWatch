<#
.SYNOPSIS
  Read-only. Says whether this clone and GitHub hold the same branches and tags, and prints the
  command that would close each difference. It never pushes, deletes, merges or moves a ref.

.DESCRIPTION
  You asked (2026-11-25) for your laptop's TideWatch clone and the GitHub repo to mirror each
  other: the same branches, each at the same commit, and the same tags. This script fetches, then
  compares:

    branches  every refs/heads/* here against `git ls-remote --heads`, which asks GitHub directly
    tags      every refs/tags/* here against `git ls-remote --tags` (annotated tags compare by the
              tag object, so a tag that was re-made somewhere else shows up as different)

  Each difference is printed with the command that would resolve it. Nothing is run for you,
  because a mirror is only safe when every push is a fast-forward you agreed to. The opposite
  shortcut, `git push --mirror`, force-updates and DELETES refs on GitHub to match this clone. It
  is not used here and should not be used on this repo. See docs/LAPTOP-HANDOFF.md, section 6.

  It also mentions uncommitted changes and stashes, which neither side has because they are in no
  commit.

  Exit code: 0 when mirrored, 1 when anything differs, 2 when the check itself failed.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File docs\mirror-check.ps1

.NOTES
  Written for Windows PowerShell 5.1 and reviewed by hand. The cloud session that wrote it had no
  PowerShell, so it has not been run. If it trips over itself rather than over a real difference,
  paste the output into a Claude Code session in this folder.
#>
param(
    [string]$Remote = 'origin'
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)

# Run git and return its stdout lines. Windows PowerShell 5.1 turns a native tool's stderr into an
# error under 'Stop', and git writes progress there, so the exit code is the verdict instead.
function Invoke-Git([string[]]$GitArgs) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $out = & git @GitArgs 2>$null } finally { $ErrorActionPreference = $prev }
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') exited with $LASTEXITCODE" }
    return @($out | Where-Object { $_ })
}

# True when commit $Older is an ancestor of (or equal to) commit $Newer. Exit code 1 is an answer
# here, not a failure, so this does not go through Invoke-Git.
function Test-Ancestor([string]$Older, [string]$Newer) {
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & git merge-base --is-ancestor $Older $Newer 2>$null } finally { $ErrorActionPreference = $prev }
    return ($LASTEXITCODE -eq 0)
}

# Ref names are case-sensitive in git, so the maps are too. PowerShell's @{} is not.
function New-RefMap { return New-Object System.Collections.Hashtable ([StringComparer]::Ordinal) }

try {
    Write-Host "Fetching $Remote (with --prune and --tags)..."
    [void](Invoke-Git @('fetch', $Remote, '--prune', '--tags'))

    $localHeads = New-RefMap
    foreach ($line in (Invoke-Git @('for-each-ref', '--format=%(refname)%09%(objectname)', 'refs/heads'))) {
        $p = $line -split "`t"
        $localHeads[($p[0] -replace '^refs/heads/', '')] = $p[1]
    }
    $remoteHeads = New-RefMap
    foreach ($line in (Invoke-Git @('ls-remote', '--heads', $Remote))) {
        $p = $line -split "`t"
        $remoteHeads[($p[1] -replace '^refs/heads/', '')] = $p[0]
    }
    $localTags = New-RefMap
    foreach ($line in (Invoke-Git @('for-each-ref', '--format=%(refname)%09%(objectname)', 'refs/tags'))) {
        $p = $line -split "`t"
        $localTags[($p[0] -replace '^refs/tags/', '')] = $p[1]
    }
    $remoteTags = New-RefMap
    foreach ($line in (Invoke-Git @('ls-remote', '--tags', $Remote))) {
        $p = $line -split "`t"
        if ($p[1].EndsWith('^{}')) { continue }   # the peeled commit of an annotated tag
        $remoteTags[($p[1] -replace '^refs/tags/', '')] = $p[0]
    }
    $current = (Invoke-Git @('rev-parse', '--abbrev-ref', 'HEAD')) -join ''
    $dirty = Invoke-Git @('status', '--porcelain')
    $stashes = Invoke-Git @('stash', 'list')
}
catch {
    Write-Host "The check could not run: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'Nothing was changed.'
    exit 2
}

$diffs = New-Object System.Collections.Generic.List[string]

$branches = @(@($localHeads.Keys) + @($remoteHeads.Keys) | Sort-Object -Unique -CaseSensitive)
foreach ($b in $branches) {
    $l = $localHeads[$b]
    $r = $remoteHeads[$b]
    if ($l -and -not $r) {
        $diffs.Add("branch '$b' is only on this laptop. Finish and merge it, or delete it (git branch -d $b), or back it up: git push -u $Remote $b")
    }
    elseif ($r -and -not $l) {
        $diffs.Add("branch '$b' is only on GitHub. Bring it here (git switch $b), or, if its work is merged or abandoned: git push $Remote --delete $b")
    }
    elseif ($l -ne $r) {
        if (Test-Ancestor $r $l) {
            $diffs.Add("branch '$b' is AHEAD of GitHub. Push it: git push $Remote $b")
        }
        elseif (Test-Ancestor $l $r) {
            $diffs.Add("branch '$b' is BEHIND GitHub. Catch up: git switch $b; git merge --ff-only $Remote/$b")
        }
        else {
            $diffs.Add("branch '$b' has DIVERGED from GitHub. Merge, never force-push: git switch $b; git merge $Remote/$b; git push $Remote $b")
        }
    }
}

$tags = @(@($localTags.Keys) + @($remoteTags.Keys) | Sort-Object -Unique -CaseSensitive)
foreach ($t in $tags) {
    $l = $localTags[$t]
    $r = $remoteTags[$t]
    if ($l -and -not $r) {
        $diffs.Add("tag '$t' is only on this laptop. Push it: git push $Remote $t")
    }
    elseif ($r -and -not $l) {
        $diffs.Add("tag '$t' is only on GitHub. Fetch it: git fetch $Remote tag $t")
    }
    elseif ($l -ne $r) {
        $diffs.Add("tag '$t' points at something different on GitHub. Do not force either side; compare first: git show $t; git ls-remote --tags $Remote $t")
    }
}

Write-Host ''
Write-Host "On branch: $current"
if ($dirty.Count -gt 0) {
    Write-Host "Note: $($dirty.Count) uncommitted change(s). They are in no commit, so neither side has them." -ForegroundColor Yellow
}
if ($stashes.Count -gt 0) {
    Write-Host "Note: $($stashes.Count) stash entry(ies). Stashes are never pushed; GitHub will never have them." -ForegroundColor Yellow
}
Write-Host ''

if ($diffs.Count -eq 0) {
    Write-Host ("MIRRORED: {0} branch(es) and {1} tag(s), identical here and on GitHub." -f $localHeads.Count, $localTags.Count) -ForegroundColor Green
    exit 0
}

Write-Host ("NOT MIRRORED: {0} difference(s)." -f $diffs.Count) -ForegroundColor Yellow
foreach ($d in $diffs) { Write-Host "  - $d" }
Write-Host ''
Write-Host 'Nothing was changed. Run the commands you agree with, then run this again.'
exit 1
