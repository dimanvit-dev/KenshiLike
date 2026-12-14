# Integration pipeline for an agent copy (B: Systems/NPC, C: POI).
#
# Checks the feature branch, builds and smoke-tests the agent's copy, then merges it
# into the integrator copy, rebuilds, smoke-tests and pushes to origin/main.
# Idempotent: with nothing new on the feature branch it reports and exits 0.
#
#   powershell -ExecutionPolicy Bypass -File Tools\integrate_npc.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\integrate_npc.ps1 -DryRun
#   powershell -ExecutionPolicy Bypass -File Tools\integrate_npc.ps1 -Branch feature/poi `
#     -AgentB E:\kenshi\unity-poi -AgentExe KenshiLikeC.exe
#
# Exit code: 0 = merged (or nothing to do), 1 = rejected / red build, 2 = infrastructure problem.

param(
    [string]$Main = 'E:\kenshi\unity',
    [string]$AgentB = 'E:\kenshi\unity-npc',
    [string]$Branch = 'feature/npc',
    [string]$AgentExe = 'KenshiLikeB.exe',
    [string]$Remote = 'origin',
    [string]$MainBranch = 'main',
    [int]$SmokeSeconds = 20,
    [switch]$DryRun,
    [switch]$AllowForeign
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

function Step($text) { Write-Host "[integrate] $text" }
function Fail($text, [int]$code = 1) { Write-Host "[integrate] $text" -ForegroundColor Red; exit $code }

# Files owned by Agent A. Agent B may only touch them with a journal line, so any
# appearance here means a human must look before the automatic merge.
$protected = @(
    'SwordCombat.cs', 'PlayerController.cs', 'Samurai.cs', 'GameBootstrap.cs',
    'WorldGenerator.cs', 'SpawnDirector.cs', 'ControlsHint.cs', 'SaveSystem.cs',
    'Equipment.cs', 'Stats.cs', 'Healing.cs', 'AutoPilot.cs', 'Ambience.cs',
    'FootDust.cs', 'GameShaders.cs', 'ProceduralMesh.cs', 'SurfaceCodes.cs',
    'BigMapUI.cs', 'QuestData.cs', 'QuestLog.cs', 'QuestEditor.cs',
    'Minimap.cs', 'Cities.cs', 'Robot.cs', 'RobotScout.cs', 'RuinsBoss.cs',
    'BossBar.cs', 'BiomeNotice.cs', 'TraderMarker.cs', 'QuestSystem.cs',
    'Skills.cs', 'HealthBar.cs', 'GrassScatter.cs', 'SkyAndClouds.cs',
    'DamagePopup.cs', 'FactionRelations.cs', 'CraftingUI.cs', 'CraftingStations.cs',
    'Wounds.cs', 'Hunger.cs', 'Knockout.cs', 'Waypoint.cs', 'AGENT_B_PROMPT.md', 'AGENT_C_PROMPT.md'
)

# Shared docs: Agent B updates them by the project rules, so they only get a
# notice (a merge conflict there is resolved by hand, never silently).
$sharedDocs = @('README.md', 'TASKS.md', 'GAME_DESCRIPTION.md')

foreach ($p in @($Main, $AgentB)) {
    if (-not (Test-Path (Join-Path $p 'Assets'))) { Fail "FATAL: not a Unity project: $p" 2 }
}

function Invoke-Git([string]$repo, [string[]]$cmd, [switch]$Quiet) {
    # git пишет предупреждения в stderr (например, "multiple merge bases") — не роняем скрипт
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $out = & git -C $repo @cmd 2>&1
    $code = $LASTEXITCODE
    $ErrorActionPreference = $prev
    if (-not $Quiet -and $out) { $out | ForEach-Object { Write-Host $_ } }
    return @{ Out = $out; Code = $code }
}

# ---- 1. Fetch and locate the work -------------------------------------------------
Step "fetch $Remote in $AgentB"
Invoke-Git $AgentB @('fetch', $Remote, '--prune') -Quiet | Out-Null

$branchRef = "$Remote/$Branch"
$probe = Invoke-Git $AgentB @('rev-parse', '--verify', '--quiet', $branchRef) -Quiet
if ($probe.Code -ne 0) { Fail "FATAL: branch not found: $branchRef" 2 }

$commits = Invoke-Git $AgentB @('log', '--oneline', "$Remote/$MainBranch..$branchRef") -Quiet
$commitLines = @($commits.Out | Where-Object { $_ -and $_.ToString().Trim() -ne '' })
if ($commitLines.Count -eq 0) {
    Write-Host "[integrate] nothing to merge: $branchRef has no commits ahead of $Remote/$MainBranch"
    exit 0
}

Step "commits on $branchRef ($($commitLines.Count)):"
$commitLines | ForEach-Object { Write-Host "    $_" }

$changed = Invoke-Git $AgentB @('diff', '--name-only', "$Remote/$MainBranch...$branchRef") -Quiet
$changedFiles = @($changed.Out | Where-Object { $_ -and $_.ToString().Trim() -ne '' })
Step "changed files ($($changedFiles.Count)):"
$changedFiles | ForEach-Object { Write-Host "    $_" }

# ---- 2. Ownership guard -----------------------------------------------------------
$foreign = @()
$docs = @()
foreach ($f in $changedFiles) {
    $leaf = Split-Path $f -Leaf
    if ($protected -contains $leaf) { $foreign += $f }
    elseif ($sharedDocs -contains $leaf) { $docs += $f }
}
if ($docs.Count -gt 0) {
    Step "shared docs changed (resolve conflicts by hand if any):"
    $docs | ForEach-Object { Write-Host "    $_" -ForegroundColor Cyan }
}
if ($foreign.Count -gt 0) {
    Step "files owned by Agent A were touched:"
    $foreign | ForEach-Object { Write-Host "    $_" -ForegroundColor Yellow }
    if (-not $AllowForeign) {
        $journal = Invoke-Git $AgentB @('log', '--format=%s%n%b', "$Remote/$MainBranch..$branchRef") -Quiet
        $hasClaim = ($journal.Out -join "`n") -match 'беру\s'
        if (-not $hasClaim) {
            Fail "REJECTED: no 'беру <файл>' claim in the commit messages; review by hand or rerun with -AllowForeign"
        }
        Step "journal claim found in commit messages — continuing"
    }
}

if ($DryRun) {
    Step "dry run: stopping before build (re-run without -DryRun to integrate)"
    exit 0
}

# ---- 3. Build and smoke Agent B's copy --------------------------------------------
Step "build Agent B copy"
& powershell -ExecutionPolicy Bypass -File (Join-Path $Main 'Tools\build.ps1') `
    -Project $AgentB -Out (Join-Path $AgentB ('Build\' + $AgentExe)) | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { Fail "REJECTED: Agent B build failed (exit $LASTEXITCODE)" }

Step "smoke Agent B copy"
& powershell -ExecutionPolicy Bypass -File (Join-Path $Main 'Tools\smoke.ps1') `
    -Exe (Join-Path $AgentB ('Build\' + $AgentExe)) -Seconds $SmokeSeconds -Shot (Join-Path $AgentB 'Build\Screenshots\shot.png') |
    ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { Fail "REJECTED: Agent B smoke failed (exit $LASTEXITCODE)" }

# ---- 4. Merge into the integrator copy --------------------------------------------
$dirty = Invoke-Git $Main @('status', '--porcelain') -Quiet
if (@($dirty.Out | Where-Object { $_ -and $_.ToString().Trim() -ne '' }).Count -gt 0) {
    Fail "REJECTED: $Main has uncommitted changes; commit or stash them first"
}

$preMerge = (Invoke-Git $Main @('rev-parse', 'HEAD') -Quiet).Out.ToString().Trim()
Step "merge $branchRef into $MainBranch (base $preMerge)"
Invoke-Git $Main @('fetch', $Remote, '--prune') -Quiet | Out-Null

$first = ($commitLines[-1].ToString() -split ' ')[1]
foreach ($c in $commitLines) { Write-Host "    $_" }
$mergeMsg = "merge($Branch): Agent B — $($commitLines.Count) коммит(ов): $first"

$merge = Invoke-Git $Main @('merge', '--no-ff', $branchRef, '-m', $mergeMsg)
if ($merge.Code -ne 0) {
    Invoke-Git $Main @('merge', '--abort') -Quiet | Out-Null
    Fail "REJECTED: merge conflict; branch aborted, resolve manually"
}

# ---- 5. Rebuild and smoke the integrator copy -------------------------------------
Step "build integrator copy"
& powershell -ExecutionPolicy Bypass -File (Join-Path $Main 'Tools\build.ps1') | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) {
    Invoke-Git $Main @('reset', '--hard', $preMerge) -Quiet | Out-Null
    Fail "REJECTED: integrator build failed after merge; rolled back to $preMerge (work is safe on $branchRef)"
}

Step "smoke integrator copy"
& powershell -ExecutionPolicy Bypass -File (Join-Path $Main 'Tools\smoke.ps1') -Seconds $SmokeSeconds |
    ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) {
    Invoke-Git $Main @('reset', '--hard', $preMerge) -Quiet | Out-Null
    Fail "REJECTED: integrator smoke failed after merge; rolled back to $preMerge (work is safe on $branchRef)"
}

# ---- 6. Publish -------------------------------------------------------------------
Step "push $MainBranch"
Invoke-Git $Main @('push', $Remote, "HEAD:$MainBranch") | Out-Null
if ($LASTEXITCODE -ne 0) { Fail "merge kept locally, push failed (exit $LASTEXITCODE)" }

Step "fast-forward Agent B copy to $Remote/$MainBranch"
Invoke-Git $AgentB @('checkout', $MainBranch, '-q') -Quiet | Out-Null
Invoke-Git $AgentB @('fetch', $Remote, '--prune') -Quiet | Out-Null
Invoke-Git $AgentB @('merge', '--ff-only', "$Remote/$MainBranch") | Out-Null
Invoke-Git $AgentB @('checkout', $Branch, '-q') -Quiet | Out-Null

Write-Host "[integrate] merged and pushed:"
& git -C $Main log --oneline -1 | ForEach-Object { Write-Host "    $_" }
Write-Host "[integrate] screenshot: $(Join-Path $Main 'Build\Screenshots\shot.png')"
exit 0
