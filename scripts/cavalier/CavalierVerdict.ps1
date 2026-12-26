# Sprint 08C: the rules of the Cavalier qualification ledger (docs/missions/cavalier/SPRINT-08C-LEDGER.json). Dot-sourced by
# scripts/Test-CavalierVerdict.ps1. It reads the ledger, the lab's evidence and git, and starts nothing but git and the candidate's own readers
# (Read-CavalierVerdictRuns.ps1). It writes nothing but a checkout of the candidate's source below the lab's analysis-cache, removed afterwards.
#
# A ledger claims, the evidence decides. A claim the evidence does not carry is a refusal and makes the ledger invalid. An honest lack is a gap
# and means HOLD. Without a refusal and a gap the answer is "COMPLETE: READY FOR INDEPENDENT REVIEW": the evidence is whole and fits together. That is
# no recommendation. Whether the Cavalier is good enough is decided by the independent review of the frozen evidence and by the owner, never here.
#
# What it protects against: stale, foreign, incomplete, lost or contradictory evidence, and mistakes in the ledger. What it does not claim: to find
# out somebody who deliberately forges several records of this lab and their hashes so that they agree. The lab's records are not signed, and who can
# write them all can write them consistently.
#
# What must have been seen is in cavalier-verdict-contract.json, a point a line. Each quotes the charter's setup and pass signal (Q01 to Q12, and
# C12 for the twelve pairs of path and order) and names what shows it: "shown" is a list of ways, each a selection (plan/<name>, manual/<step> or
# a scenario) and the assertions of that run's frozen reader that must all have passed there. No way: nothing written so far can show the
# point, and the ledger names the gap under "uncovered". Whoever writes a new plan adds it here, in a reviewed change.
$KmcVerdictContractPath = Join-Path $PSScriptRoot 'cavalier-verdict-contract.json'
$KmcVerdictReaderPath = Join-Path $PSScriptRoot 'Read-CavalierVerdictRuns.ps1'
$KmcVerdictStates = @('PASS','FAIL','BLOCKED','NOT RUN')
$KmcVerdictCauses = @('permission','fixture','time','technical')
$KmcVerdictSwitchFile = 'src/KingmakerMountedCombat/Integration/CavalierClassService.cs'
$KmcVerdictSwitchLine = '        internal static readonly bool OfferedInOrdinaryPlay = {0};'
$KmcVerdictDllEntry = 'KingmakerMountedCombat/KingmakerMountedCombat.dll'
# The one scenario whose evidence is the removal observer's: the start without the mod.
$KmcVerdictObserved = 'cavalier-removal-absent'; $KmcVerdictObserverFiles = @('observer-request.json','observer-result.json')
# Every record a rule reads about a passing run: which runs leave it, what ties it to that run, and what it must say of itself. That it exists is never
# enough. Every row is asked of every pass. "launch" is each of them; "mod" is each with the mod in the game (all but the start without it); "display"
# is each but the old Paladin scenario; "base" is the minimal installation; "absent" is the start without the mod; "rewrite" is each whose combined
# receipt says that the launcher put a file back. "beside" lies outside the evidence folder and belongs to every launch.
$KmcVerdictFiles = @(
    @('runtime-request.json', 'launch', 'run, build, scenario or plan, transaction; its hash is in the display receipt', 'it has no outcome'),
    @('runtime-game-result.json', 'launch', 'run, build, transaction; its hash is in the launcher''s result', 'PASS, no error; the candidate''s own reader accepts it again'),
    @('runtime-result.json', 'launch', 'run, build, transaction, start', 'PASS, no error, Mods and saves put back; the candidate''s own reader accepts it again'),
    @('orchestration.json', 'launch', 'run, scenario, start, combined receipt, process', 'PASS, restored, no error of the launcher'),
    @('cavalier-profile-settled.json', 'launch', 'run', 'the profile restored and verified'),
    @('profile-cache-changes.json', 'launch', 'run; the digest of its profile snapshot', 'every byte as before, or each accepted change listed'),
    @('isolated-campaign-root.json', 'launch', 'run; its own save root', 'no save in it that should not be there'),
    @('cavalier-display-start.json', 'display', 'run, transaction, scenario, build, request, snapshot; its hash is in the orchestration', 'it has no outcome'),
    @('startup-smoke-quarantined-write.json', 'rewrite', 'the same record as in the combined receipt', 'it has no outcome'),
    @('runtime-artifacts.json', 'mod', 'run, scenario; lists every file of the game with its hash', 'it has no outcome'),
    @('runtime-loader-inventory.json', 'mod', 'run, scenario, build, process; its hash is in the list of the game''s files', 'PASS, no error, taken inside the game''s process'),
    @('base-game-isolation-admission.json', 'base', 'run, transaction; the same dependencies as in the result', 'the minimal way of staging'),
    @('base-game-isolation-result.json', 'base', 'run; the hashes of the loader inventory and of the staging receipt', 'the minimal way of staging, and all eight proofs true'),
    @('observer-request.json', 'absent', 'run, transaction, observer package; its hash is in the composed record', 'it has no outcome'),
    @('observer-result.json', 'absent', 'run, transaction, process; its hash is in the composed record', 'PASS, no error; the candidate''s own reader composes the record again'),
    @('combined receipt', 'beside', 'run, transaction, scenario; prepared within the launch', 'restored, every flag true, no error, Mods and saves as before'),
    @('staging receipt', 'beside', 'run, transaction, package; prepared within the launch', 'restored, the Mods folder as before, the way of staging of its kind'),
    @('profile snapshot', 'beside', 'run, transaction', 'its digest is the one that was compared at the end'),
    @('staging owner record', 'beside', 'run, transaction, scenario, package, DLL', 'it has no outcome'))
# Besides those: the budget entry says completed, with start, end and batch; a review's run record ended in order on a clean snapshot; launcher-failure.json
# and profile-recovery.json are records of a failure, and a pass has neither.
function Test-KmcVerdictMinimalOwn([string]$Run) {
    return $Run -cin 'cav08-plan-own-save-03','cav08-own-cold-05','cav08-own-cold-06','cav08-plan-own-save-05','cav08-own-cold-09','cav08-own-cold-10',
        'cav08-plan-own-save-10','cav08-own-cold-19','cav08-own-cold-20','cav08-plan-lion-keep-04','cav08-lion-cold-04',
        'cav08-plan-own-save-12','cav08-own-cold-23','cav08-own-cold-24','cav08-plan-lion-keep-06','cav08-lion-cold-06',
        'cav08-plan-own-save-14','cav08-own-cold-27','cav08-own-cold-28','cav08-plan-lion-keep-08','cav08-lion-cold-08',
        'cav08-plan-own-save-16','cav08-own-cold-31','cav08-own-cold-32','cav08-plan-lion-keep-10','cav08-lion-cold-10'
}
function Get-KmcVerdictNeeds([string]$Selection, [bool]$Rewrite, [string]$Run = '') {
    $kinds = @('launch') + @(if ($Selection -cne 'cavalier-isolated-paladin') { 'display' }) + @(if ($Selection -ceq $KmcVerdictObserved) { 'absent' } else { 'mod' }) + @(if ($Selection -ceq 'cavalier-public-base' -or (Test-KmcVerdictMinimalOwn $Run)) { 'base' }) + @(if ($Rewrite) { 'rewrite' })
    foreach ($row in $KmcVerdictFiles) { if ($row[1] -cin $kinds) { $row[0] } }
}
# Every evidence file whose name a rule looks for. Windows takes another spelling for the same file, so one is refused instead of overlooked.
$KmcVerdictLeaves = @($KmcVerdictFiles | Where-Object { $_[1] -cne 'beside' } | ForEach-Object { $_[0] }) + @('launcher-failure.json','profile-recovery.json')
# A run ID as the launcher and the game take it. Only what Windows cannot keep as the name of a folder is left out: nothing but dots, or a dot at the end.
$KmcVerdictRunId = '^[A-Za-z0-9._-]{0,119}[A-Za-z0-9_-]$'
# A text that somebody still has to write: the field begins with such a note, is nothing else, or has one in capitals. A word of a finished sentence is none.
function Test-KmcVerdictUnwritten([string]$Text) {
    return $Text -match '^\W*(to be filled( in)?|to be written|to fill in|fill (this|it|me) in|tbd|todo)\b' -or $Text -match '^\W*(placeholder|\?+|\.\.\.|x{3,})\W*$' -or $Text -cmatch '\b(TO BE FILLED|TO FILL IN|TBD|TODO)\b'
}
$KmcVerdictComplete = 'COMPLETE: READY FOR INDEPENDENT REVIEW'
$KmcVerdictChecked = @(
    'Every point of the contract is shown by named assertions of the candidate''s own readers about a passing run, or it is open.'
    'The candidate is the reviewed source with the public switch and nothing else, and every run had its package staged.'
    'Every launch since the package is listed with its outcome, and everything else that lies in the lab belongs to a listed run, another build or the time before.'
    'Every run has put back the Mods folder, the saves and the profile, or was recovered from its own snapshot.'
    'The Candidate gate ran whole on this commit, every child has a preserved acceptance in the candidate, the combined source too, and no blocking issue is open.')
$KmcVerdictBeyond = @(
    'Whether the contract asks the right questions and the readers measure the right thing.'
    'Whether somebody forged several records and their hashes so that they agree.'
    'A launch or a loss that left no trace at all: no budget entry, no file, no folder.'
    'What a person sees and feels when playing, and other machines, mods and versions than those of the runs.'
    'Whether the Cavalier should be published. That is for the independent review and the owner.')
# What the readers said, by the bytes they read: one process answers for many runs, and an unchanged run is not read twice.
$script:KmcVerdictLab = $null; $script:KmcVerdictAnswers = @{}; $script:KmcVerdictSources = @{}; $script:KmcVerdictFacts = @{}

function Get-KmcVerdictContract([string]$Path = $KmcVerdictContractPath) { return (Read-KmcVerdictJson $Path) }
# Neither pair adds to the matrix. Require a completed save and a later
# independent load. Keep each failed attempt, even in a subsequent batch.
function Test-KmcVerdictControls($Held, $Refusals, $Gaps, [switch]$Comparison) {
    if ($Comparison) {
        $label = 'Mammoth'
        $write = 'cavalier-mammoth-save'; $read = 'cavalier-mammoth-cold'
        $pairs = @{ 'cav08-mammoth-save-01'='cav08-mammoth-cold-01'; 'cav08-mammoth-save-02'='cav08-mammoth-cold-02'
            'cav08-mammoth-save-03'='cav08-mammoth-cold-03'; 'cav08-mammoth-save-04'='cav08-mammoth-cold-04' }
    } else {
        $label = 'Lion'
        $write = 'plan/lion-keep'; $read = 'lion/reload'
        $pairs = @{ 'cav08-plan-lion-keep-03'='cav08-lion-cold-03'; 'cav08-plan-lion-keep-04'='cav08-lion-cold-04'; 'cav08-plan-lion-keep-05'='cav08-lion-cold-05'; 'cav08-plan-lion-keep-06'='cav08-lion-cold-06'; 'cav08-plan-lion-keep-07'='cav08-lion-cold-07'
            'cav08-plan-lion-keep-08'='cav08-lion-cold-08'; 'cav08-plan-lion-keep-09'='cav08-lion-cold-09'
            'cav08-plan-lion-keep-10'='cav08-lion-cold-10'; 'cav08-plan-lion-keep-11'='cav08-lion-cold-11' }
    }
    $writers = @($Held[$write] | Where-Object { $null -ne $_ })
    $loads = @($Held[$read] | Where-Object { $null -ne $_ })
    foreach ($group in @(@{rows=$writers; allowed=$pairs.Keys},@{rows=$loads; allowed=$pairs.Values})) {
        $seen = @{}
        foreach ($item in $group.rows) {
            if ($item.runId -cnotin $group.allowed -or $seen.ContainsKey($item.runId)) {
                $Refusals.Add("Unknown or duplicate $label control identity.")
                return
            }
            $seen[$item.runId]=$true
        }
    }
    foreach ($item in $writers) {
        if ($item.result -cne 'PASS') { continue }
        $foundation = if ($Comparison) { '' } elseif (Test-KmcVerdictMinimalOwn $item.runId) { 'cav08-minimal-horse-02' } else { 'cav02-foundation-horse-01' }
        if ($item.producer -cne $foundation) { $Refusals.Add("Wrong foundation for the $label control.") }
    }
    # The last attempt of the selection can belong to either installation.
    # Keep failures and superseded writers in their own profile, even if a
    # complete pair in the other profile ran later.
    $profiles = if ($Comparison) { 'mod-present' } else { 'minimal','mod-present' }
    foreach ($profile in $profiles) {
        $minimal = $profile -ceq 'minimal'
        $saved = @($writers | Where-Object { (Test-KmcVerdictMinimalOwn $_.runId) -eq $minimal } | Sort-Object { $_.started })
        $loaded = @($loads | Where-Object { (Test-KmcVerdictMinimalOwn $_.runId) -eq $minimal } | Sort-Object { $_.started })
        if (!$saved.Count -or $saved[-1].result -cne 'PASS' -or !$loaded.Count -or $loaded[-1].result -cne 'PASS' -or
            $pairs[$saved[-1].runId] -cne $loaded[-1].runId) {
            $Gaps.Add("$label cold retention is unproved ($profile). Qualify the latest $write and its own $read.")
        }
        if ($Comparison -and $loaded.Count -and $loaded[-1].result -ceq 'PASS') {
            $present = @($Held['plan/own-save'] | Where-Object { $null -ne $_ -and !(Test-KmcVerdictMinimalOwn $_.runId) } | Sort-Object { $_.started })
            if (!$present.Count -or $present[-1].result -cne 'PASS' -or $present[-1].inventory -cne $loaded[-1].inventory) {
                $Gaps.Add('The non-Cavalier comparison needs a matching mod-present OWN writer and roster.')
            }
        }
    }
    foreach ($load in $loads) {
        $prior = @($writers | Where-Object { $pairs[$_.runId] -ceq $load.runId })
        if ($prior.Count -ne 1 -or $prior[0].result -cne 'PASS' -or !$prior[0].ended -or $prior[0].ended -ge $load.started -or
            ($load.result -ceq 'PASS' -and ($load.producer -cne $prior[0].runId -or $load.inventory -cnotmatch '^[a-f0-9]{64}$' -or $load.inventory -cne $prior[0].inventory -or
             (!$Comparison -and (!$load.lionManual -or $load.lionManual -cne $prior[0].lionManual))))) {
            $Refusals.Add("Missing prior matching $label producer.")
        }
    }
}
function Test-KmcVerdictLionControls($Held, $Refusals, $Gaps) { Test-KmcVerdictControls $Held $Refusals $Gaps }

function Get-KmcVerdictSelections($Contract) {
    # The producer has no matrix point by itself. The cold runs depend on its exact passing save.
    $named = @($Contract.points | ForEach-Object { foreach ($way in @($_.shown)) { [string]@($way)[0] } })
    if ('cavalier-own-cold' -cin $named) { $named += 'plan/own-save','plan/lion-keep','lion/reload','cavalier-mammoth-save','cavalier-mammoth-cold' }
    if ('mark/reload' -cin $named) { $named += 'plan/mark-save' }
    if ('peace/reload' -cin $named) { $named += 'plan/peace-mark' }
    if ('transfer/reload' -cin $named) { $named += 'plan/own-save' }
    return @($named | Sort-Object -Unique)
}

# The area transfer loads the save of its one listed mod-present OWN writer, which must have passed on the same package and mods and
# have ended before the load began. A later writer may stand beside it, but the latest one must have passed too, with the same mods.
function Test-KmcTransferVerdictPair($Held) {
    $saved = @($Held['plan/own-save'] | Where-Object { $null -ne $_ -and !(Test-KmcVerdictMinimalOwn $_.runId) } | Sort-Object { $_.started })
    $loaded = @($Held['transfer/reload'] | Where-Object { $null -ne $_ } | Sort-Object { $_.started })
    if (!$saved.Count -or !$loaded.Count) { return $false }
    $cold = $loaded[-1]
    $wanted = @{ 'cav08-transfer-cold-01'='cav08-plan-own-save-15'; 'cav08-transfer-cold-02'='cav08-plan-own-save-17' }[[string]$cold.runId]
    $source = @($saved | Where-Object { $_.runId -ceq $wanted })
    if ($source.Count -ne 1) { return $false }
    $prior = $source[0]
    return $null -ne $wanted -and $cold.result -ceq 'PASS' -and $prior.result -ceq 'PASS' -and $saved[-1].result -ceq 'PASS' -and
        $cold.producer -ceq $wanted -and $null -ne $prior.ended -and $prior.ended -lt $cold.started -and
        $prior.inventory -cmatch '^[0-9a-f]{64}\z' -and $cold.inventory -ceq $prior.inventory -and $saved[-1].inventory -ceq $prior.inventory
}

# Quiet names the pair that paid, saved and loaded at peace.
function Test-KmcPaidVerdictPair($Held, [switch]$Quiet) {
    $plan = if ($Quiet) { 'peace-mark' } else { 'mark-save' }; $load = if ($Quiet) { 'peace' } else { 'mark' }
    $ids = if ($Quiet) { '^cav08-peace-cold-0[12]\z' } else { '^cav08-mark-cold-0[1-4]\z' }
    $proofs = if ($Quiet) { 'save','case Q11.mark each rider pays one use for a Challenge before any fight',
            'case Q11.mark the save at peace keeps both marks, their spent uses and the mounted pair' }
        else { 'save','case Q11.mark each rider pays for a distinct Challenge on the one persistent enemy',
            'case Q02.twenty a mounted level 20 rider saves with the same animal' }
    $saved = @($Held["plan/$plan"] | Where-Object { $null -ne $_ } | Sort-Object { $_.started })
    $loaded = @($Held["$load/reload"] | Where-Object { $null -ne $_ } | Sort-Object { $_.started })
    if (!$saved.Count -or !$loaded.Count) { return $false }
    $all = @(($saved + $loaded) | Sort-Object { $_.started })
    for ($n = 1; $n -lt $all.Count; $n++) {
        if ($all[$n-1].started -ge $all[$n].started) { return $false }
    }
    foreach ($cold in $loaded) {
        if ($cold.runId -cnotmatch $ids) { return $false }
        if ($cold.result -cne 'PASS') { continue }
        $source = @($saved | Where-Object { $_.started -lt $cold.started })
        if (!$source.Count) { return $false }
        $prior = $source[-1]
        $shown = @(Read-KmcVerdictList ([pscustomobject]$prior) 'shown')
        foreach ($proof in $proofs) {
            if (@($shown | Where-Object { $_ -ceq $proof }).Count -ne 1) { return $false }
        }
        if ($prior.result -cne 'PASS' -or $prior.producer -cne 'cav02-foundation-horse-01' -or
            $prior.runId -cne $cold.runId.Replace("$load-cold","plan-$plan") -or $cold.producer -cne $prior.runId -or
            $null -eq $prior.ended -or $prior.ended -ge $cold.started -or $prior.inventory -cnotmatch '^[0-9a-f]{64}\z' -or
            $cold.inventory -cne $prior.inventory -or !$prior.lionManual -or $prior.lionManual -cne $cold.lionManual) { return $false }
    }
    return $saved[-1].result -ceq 'PASS' -and $loaded[-1].result -ceq 'PASS' -and $loaded[-1].producer -ceq $saved[-1].runId
}

# ---- Small readers. A missing property reads as nothing, and nothing never speaks for a run: every rule names what must be there, two missing values
# are not equal, and what cannot be told stays open.
# Keep the JSON scalar intact. Pipeline enumeration of [true] must never turn it into true.
function Test-KmcVerdictTrue($Value,[string]$Path) {
    foreach ($key in $Path.Split('.')) {
        if ($null -eq $Value -or $Value -isnot [psobject] -or $Value -is [array]) { return $false }
        $property = $Value.PSObject.Properties[$key]
        if ($null -eq $property -or $property.Name -cne $key) { return $false }
        $Value = $property.Value
    }
    return $Value -is [bool] -and $Value
}
function Read-KmcVerdict($Value, [string]$Path) {
    foreach ($name in $Path.Split('.')) {
        if ($null -eq $Value -or $Value -isnot [psobject]) { return $null }
        $member = $Value.PSObject.Properties[$name]
        if ($null -eq $member) { return $null }
        $Value = $member.Value
    }
    return $Value
}
function Read-KmcVerdictList($Value, [string]$Path) { @(Read-KmcVerdict $Value $Path) | Where-Object { $null -ne $_ } }
# An empty list that is really there. A record that leaves its errors out does not say that it had none.
function Test-KmcVerdictNone($Value, [string]$Name) { $member = $(if ($null -ne $Value) { $Value.PSObject.Properties[$Name] }); return $null -ne $member -and $member.Value -is [array] -and $member.Value.Count -eq 0 }
function Test-KmcVerdictBlank($Value) { return [string]::IsNullOrWhiteSpace([string]$Value) }
# The same bytes are read once; what comes back is shared and never changed.
function Read-KmcVerdictJson([string]$Path) {
    $bytes = [IO.File]::ReadAllBytes($Path); $key = 'json|' + (Get-KmcVerdictHash $bytes)
    if (-not $script:KmcVerdictFacts.ContainsKey($key)) { $script:KmcVerdictFacts[$key] = (New-Object Text.UTF8Encoding($false)).GetString($bytes).TrimStart([char]0xFEFF) | ConvertFrom-Json }
    return $script:KmcVerdictFacts[$key]
}
# Windows' own SHA-256: the managed one takes seven times as long, and a game record has most of a megabyte.
function Get-KmcVerdictHash([byte[]]$Bytes) { $sha = [Security.Cryptography.SHA256Cng]::new(); try { return [BitConverter]::ToString($sha.ComputeHash($Bytes)).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() } }
function Get-KmcVerdictSha256([string]$Path) { return (Get-KmcVerdictHash ([IO.File]::ReadAllBytes($Path))) }
# A path in the ledger is relative to the lab and stays inside it.
function Resolve-KmcVerdictPath([string]$LabRoot, [string]$Relative) {
    if ([string]::IsNullOrWhiteSpace($Relative) -or [IO.Path]::IsPathRooted($Relative) -or $Relative -match '(^|[\\/])\.\.([\\/]|$)') { return $null }
    return [IO.Path]::GetFullPath((Join-Path $LabRoot $Relative))
}
function Test-KmcVerdictFile([string]$Path, $Sha256) { return (-not [string]::IsNullOrEmpty($Path) -and (Test-Path -LiteralPath $Path -PathType Leaf) -and (Get-KmcVerdictSha256 $Path) -ceq [string]$Sha256) }
function Invoke-KmcVerdictGit([string]$RepoRoot, [string[]]$Arguments) {
    $ErrorActionPreference = 'Continue'
    $lines = @(& git -C $RepoRoot @Arguments 2>$null | ForEach-Object { [string]$_ })
    return [pscustomobject]@{ code = $LASTEXITCODE; lines = $lines }
}
# A question about fixed commits has one answer, so it is asked once.
function Get-KmcVerdictFact([string]$RepoRoot, [string[]]$Arguments) {
    $key = $RepoRoot + '|' + ($Arguments -join '|')
    if (-not $script:KmcVerdictFacts.ContainsKey($key)) { $script:KmcVerdictFacts[$key] = Invoke-KmcVerdictGit $RepoRoot $Arguments }
    return $script:KmcVerdictFacts[$key]
}
function Test-KmcVerdictAncestor([string]$RepoRoot, [string]$Older, [string]$Newer) { return (Get-KmcVerdictFact $RepoRoot @('merge-base','--is-ancestor',$Older,$Newer)).code -eq 0 }
# Git says "no" with 1; any other failure is no answer.
function Test-KmcVerdictOutside([string]$RepoRoot, [string]$Older, [string]$Newer) { return (Get-KmcVerdictFact $RepoRoot @('merge-base','--is-ancestor',$Older,$Newer)).code -eq 1 }
function ConvertTo-KmcVerdictTime($Value) {
    $time = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse([string]$Value, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$time)) { return $time }
    return $null
}
# The worst state first: a failure is never hidden by a pass beside it.
function Select-KmcVerdictState([string[]]$Found, [string[]]$Order) { foreach ($name in $Order) { if ($name -cin $Found) { return $name } }; return 'NOT RUN' }

# ---- Launches. The launcher opens one entry of a workflow budget before anything else and closes it after its last reader: "completed" is its
# PASS, everything else is not. A result file written before that last reader is never the outcome.
function Resolve-KmcVerdictAutomatic($Launch, [string]$LabRoot) {
    # The launcher names its directory only after admission. Never bind by directory order or by time alone.
    $root = Join-Path $LabRoot 'runtime-evidence'
    if ($null -eq $Launch.started -or $null -eq $Launch.ended -or -not (Test-Path -LiteralPath $root -PathType Container)) { return }
    $scenario = ($Launch.batchKey -split '/')[0]
    foreach ($dir in Get-ChildItem -LiteralPath $root -Directory -Force) {
        if ($dir.Name -cnotmatch ('^([0-9]{8}T[0-9]{13}Z)-' + [regex]::Escape($scenario) + '$')) { continue }
        $stamp = [DateTimeOffset]::MinValue
        if (-not [DateTimeOffset]::TryParseExact($Matches[1], 'yyyyMMddTHHmmssfffffffZ', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$stamp) -or
            $stamp -lt $Launch.started -or $stamp -gt $Launch.ended) { continue }
        $id = $dir.Name
        $result = Join-Path $dir.FullName 'runtime-result.json'
        $receipt = Join-Path $LabRoot ('runtime-state\run-transactions\' + $id + '.json')
        if (-not (Test-Path -LiteralPath $result -PathType Leaf) -or -not (Test-Path -LiteralPath $receipt -PathType Leaf)) { continue }
        $r = Read-KmcVerdictJson $result
        $tx = Read-KmcVerdictJson $receipt
        $start = ConvertTo-KmcVerdictTime (Read-KmcVerdict $r 'startedAtUtc')
        $prepared = ConvertTo-KmcVerdictTime (Read-KmcVerdict $tx 'preparedAtUtc')
        $completed = ConvertTo-KmcVerdictTime (Read-KmcVerdict $r 'completedAtUtc')
        if ($null -eq $start -or $null -eq $prepared -or $null -eq $completed -or
            $stamp -gt $start -or $start -gt $prepared -or $prepared -gt $completed -or $completed -gt $Launch.ended) { continue }
        if ((Read-KmcVerdict $r 'runId') -ceq $id -and (Read-KmcVerdict $tx 'runId') -ceq $id -and
            (Read-KmcVerdict $r 'scenario') -ceq $scenario -and (Read-KmcVerdict $tx 'startupSmokeScenario') -ceq $scenario -and
            -not (Test-KmcVerdictBlank (Read-KmcVerdict $tx 'token')) -and (Read-KmcVerdict $tx 'token') -ceq (Read-KmcVerdict $r 'transactionToken')) { $id }
    }
}
function Read-KmcVerdictLaunches([string]$LabRoot) {
    $folder = Join-Path $LabRoot 'runtime-state\workflow-budgets'
    foreach ($file in @(if (Test-Path -LiteralPath $folder) { Get-ChildItem -LiteralPath $folder -Filter '*.json' -File })) {
        $budget = Read-KmcVerdictJson $file.FullName; $unread = { param($Id, $What) [pscustomobject]@{ entryId = [string]$Id; budget = $file.BaseName; runId = $What; status = 'unreadable'; selection = ''; started = $null; ended = $null } }
        $rows = $(if ($null -ne $budget) { $budget.PSObject.Properties['entries'] }); if ($null -eq $rows -or $rows.Value -isnot [array]) { & $unread '' '(no entries)'; continue }
        foreach ($entry in $rows.Value) {
            if ($null -eq $entry) { & $unread '' '(an empty entry)'; continue }
            # An entry is passed over only if all of it says that it is no launch: its flag, its kind, its selection and its batch.
            $flag = Read-KmcVerdict $entry 'launch'; $kind = [string](Read-KmcVerdict $entry 'kind'); $text = [string](Read-KmcVerdict $entry 'selection'); $cut = $text.LastIndexOf('/launch/'); $id = [string](Read-KmcVerdict $entry 'entryId'); $batch = [string](Read-KmcVerdict $entry 'batchKey')
            if ($flag -is [bool] -and -not $flag -and $cut -lt 0 -and -not $batch -and (Test-KmcVerdictBlank (Read-KmcVerdict $entry 'batchId')) -and ($kind -cin @('tier','other') -or ($kind -ceq 'native' -and $text -clike '*/whatif/*'))) { continue }
            if ($flag -isnot [bool] -or -not $flag -or $cut -lt 1 -or (Test-KmcVerdictBlank $id) -or $kind -cne 'native' -or $batch -cne $text.Substring(0, $cut)) { & $unread $id ('(' + $text + ')'); continue }
            $key = $batch
            if ($key -like 'cavalier-*' -and $key -cnotmatch '\Acavalier-(?:plan/[a-z0-9-]+|(?!plan/)[a-z0-9-]+/-)\z') {
                & $unread $id '(noncanonical Cavalier selection)'; continue
            }
            $launch = [pscustomobject]@{ entryId = $id; budget = $file.BaseName; runId = $text.Substring($cut + 8); status = [string](Read-KmcVerdict $entry 'status')
                batchId = (Read-KmcVerdict $entry 'batchId'); batchKey = $key; automatic = ($text.Substring($cut + 8) -ceq 'auto')
                selection = $(if ($key -clike 'cavalier-plan/*') { 'plan/' + $key.Substring(14) } else { ($key -split '/')[0] })
                started = (ConvertTo-KmcVerdictTime (Read-KmcVerdict $entry 'startedUtc')); ended = (ConvertTo-KmcVerdictTime (Read-KmcVerdict $entry 'endedUtc')) }
            if ($launch.automatic) {
                $named = @(Resolve-KmcVerdictAutomatic $launch $LabRoot)
                if ($named.Count -ne 1) { & $unread $id '(unresolved automatic run)'; continue }
                $launch.runId = $named[0]
            }
            $launch
        }
    }
}
function Test-KmcVerdictBatches($Launches, $Candidate, $Refusals) {
    if ($null -eq $Candidate) { return }
    $batches = @{}
    foreach ($item in $Launches) {
        if ($item.status -ceq 'unreadable') { continue }
        $current = $null -eq $item.ended -or $item.ended -ge $Candidate.packagedAt -or $null -eq $item.started -or $item.started -ge $Candidate.packagedAt
        if ($item.batchId -isnot [string] -or $item.batchId -cnotmatch '\A[A-Za-z0-9][A-Za-z0-9._:-]{0,79}\z') {
            if ($current) { $Refusals.Add($item.entryId + ' lacks a valid batch ID.') }
            continue
        }
        $name = $item.batchId
        if (-not $batches.ContainsKey($name)) { $batches[$name] = @{ keys = @{}; active = $false } }
        $group = $batches[$name]
        $group.active = $group.active -or $current
        $group.keys[$item.batchKey]++
        if ($current -and $item.automatic) {
            $same = @($Launches | Where-Object { $_.runId -ceq $item.runId -and $_.ended -ge $item.started -and $_.started -le $item.ended })
            if ($same.Count -ne 1) { $Refusals.Add('Ambiguous automatic launch ' + $item.runId) }
        }
    }
    foreach ($name in $batches.Keys) {
        $group = $batches[$name]
        if (-not $group.active) { continue }
        if ($group.keys.Count -gt 5) { $Refusals.Add('More than five selections in batch ' + $name) }
        foreach ($key in $group.keys.Keys) {
            if ($group.keys[$key] -gt 2) { $Refusals.Add('More than two attempts for ' + $key + ' in batch ' + $name) }
        }
    }
}
# A run ID can be used again, by a launch that is then refused. So a record belongs to a launch by its own time, never by the ID it lies under.
function Test-KmcVerdictWithin($Launch, $Text) {
    $time = ConvertTo-KmcVerdictTime $Text
    return $null -ne $time -and $null -ne $Launch.started -and $null -ne $Launch.ended -and $time -ge $Launch.started -and $time -le $Launch.ended
}
# A launch that failed before its transactions has no orchestration; then its result, or else its failure record, says when it was.
function Get-KmcVerdictBegun([string]$LabRoot, [string]$Run) {
    foreach ($row in @(@('orchestration.json','startedAtUtc'),@('runtime-result.json','startedAtUtc'),@('launcher-failure.json','failedAtUtc'))) {
        $path = Join-Path $LabRoot ('runtime-evidence\' + $Run + '\' + $row[0]); if (Test-Path -LiteralPath $path -PathType Leaf) { return (Read-KmcVerdict (Read-KmcVerdictJson $path) $row[1]) }
    }
}
# Whether every record of a run names its DLL, and none the candidate's. Without a record nobody knows.
function Get-KmcVerdictNamed([string]$LabRoot, [string]$Run) {
    $places = @('runtime-request.json','runtime-result.json','runtime-game-result.json' | ForEach-Object { Join-Path $LabRoot ('runtime-evidence\' + $Run + '\' + $_) }) + @(Join-Path $LabRoot ('runtime-staging\persistence-' + $Run + '\owner.json'))
    foreach ($path in $places) { if (Test-Path -LiteralPath $path -PathType Leaf) { [string](Read-KmcVerdict (Read-KmcVerdictJson $path) 'dllSha256') } }
}
function Test-KmcVerdictOther([string]$LabRoot, [string]$Run, [string]$Dll) {
    $named = @(Get-KmcVerdictNamed $LabRoot $Run); return $named.Count -ne 0 -and @($named | Where-Object { $_ -cnotmatch '^[0-9a-f]{64}$' -or $_ -ceq $Dll }).Count -eq 0
}
# A run has up to four folders: its own name below runtime-backups and runtime-staging, and there "profile-" and "persistence-" before it. A run ID may
# begin like that itself, so what lies inside decides, and then whether a run of the whole name left anything else.
function Get-KmcVerdictOwner([string]$LabRoot, $Item) {
    $name = $Item.Name; $short = $name -replace '^(profile|persistence)-', ''; if ($short -ceq $name) { return $name }
    if (@('snapshot.json','Params.xml','owner.json','Saved Games' | Where-Object { Test-Path -LiteralPath (Join-Path $Item.FullName $_) }).Count -ne 0) { return $short }
    return $(if (@(('runtime-evidence\' + $name), ('runtime-state\run-transactions\' + $name + '.json'), ('runtime-state\transactions\' + $name + '.json') | Where-Object { Test-Path -LiteralPath (Join-Path $LabRoot $_) }).Count -ne 0) { $name } else { $short })
}
# The inventory of the lab: everything that a launch leaves there, each with the run ID it lies under, whatever it is called. The files of the
# evidence and the receipts of every kind have the time they were written, the staging and backup folders the last time they were made or changed.
function Get-KmcVerdictInventory([string]$LabRoot, [string]$Run = '') {
    # While one ledger is judged, the lab is looked at once.
    if ($Run -and $null -ne $script:KmcVerdictLab) { if ($script:KmcVerdictLab.ContainsKey($Run)) { $script:KmcVerdictLab[$Run] }; return }
    $row = { param($Id, $Item, $Kind) $time = $Item.LastWriteTimeUtc; if ($Item -is [IO.DirectoryInfo] -and $Item.CreationTimeUtc -gt $time) { $time = $Item.CreationTimeUtc }; [pscustomobject]@{ run = $Id; path = $Item.FullName; at = [DateTimeOffset]::new($time); kind = $Kind } }
    $items = { param($Place, $Filter) $folder = [IO.DirectoryInfo]::new((Join-Path $LabRoot $Place)); if ($folder.Exists) { $folder.GetFileSystemInfos($Filter) } }
    foreach ($item in @(& $items 'runtime-evidence' $(if ($Run) { $Run } else { '*' }))) { $files = @(if ($item -is [IO.DirectoryInfo]) { $item.GetFiles('*', [IO.SearchOption]::AllDirectories) }); if ($files.Count -eq 0) { $files = @($item) }; foreach ($file in $files) { & $row $item.Name $file 'evidence' } }
    foreach ($place in @(& $items 'runtime-state' '*' | Where-Object { $_ -is [IO.DirectoryInfo] -and $_.Name -ine 'workflow-budgets' })) { foreach ($item in @(& $items ('runtime-state\' + $place.Name) $(if ($Run) { $Run + '.*' } else { '*' }))) { $id = [IO.Path]::GetFileNameWithoutExtension($item.Name); if (-not $Run -or $id -ieq $Run) { & $row $id $item 'receipt' } } }
    foreach ($place in @('runtime-backups','runtime-staging')) { foreach ($item in @(& $items $place ('*' + $Run))) { $id = Get-KmcVerdictOwner $LabRoot $item; if (-not $Run -or $id -ieq $Run) { & $row $id $item 'folder' } } }
}
# A run of an older package whose DLL has the same bytes, for example after a correction of scripts only: its launch was over before the candidate's
# package was built, and it staged another one. It is history and earns nothing, and it is settled like any other.
function Test-KmcVerdictOlder([string]$LabRoot, [string]$Run, $Candidate, $Launches) {
    $begun = Get-KmcVerdictBegun $LabRoot $Run; $launch = @($Launches | Where-Object { $_.runId -ceq $Run -and (Test-KmcVerdictWithin $_ $begun) }); $staged = Join-Path $LabRoot ('runtime-state\transactions\' + $Run + '.json'); $owner = Join-Path $LabRoot ('runtime-staging\persistence-' + $Run + '\owner.json')
    if ($launch.Count -ne 1 -or $launch[0].ended -ge $Candidate.packagedAt -or -not (Test-Path -LiteralPath $staged -PathType Leaf)) { return $false }
    $packages = @([string](Read-KmcVerdict (Read-KmcVerdictJson $staged) 'packageSha256')) + @(if (Test-Path -LiteralPath $owner -PathType Leaf) { [string](Read-KmcVerdict (Read-KmcVerdictJson $owner) 'packageSha256') })
    return @($packages | Where-Object { $_ -cnotmatch '^[0-9a-f]{64}$' -or $_ -cin @($Candidate.packageSha256, $Candidate.observerSha256) }).Count -eq 0
}
# Why a launch may have left something behind, although the ledger says that it was refused before it touched anything. Nothing under its run ID is
# one proof. The other is that all of it belongs to another launch with the same ID: that launch has its own entry and records, every trace was
# written after it began and outside the refused one, and no file names another run or transaction.
function Test-KmcVerdictRefused([string]$LabRoot, [string]$Run, $Launch, $Launches) {
    $traces = @(Get-KmcVerdictInventory $LabRoot $Run); if ($traces.Count -eq 0) { return '' }
    $say = { param($Trace) $(if ($Trace.kind -ceq 'receipt') { 'it opened a transaction, so it was not refused before one: ' } else { 'it left evidence, so it was not refused before its transaction: ' }) + (Split-Path -Leaf $Trace.path) }
    $begun = Get-KmcVerdictBegun $LabRoot $Run; $owner = @($Launches | Where-Object { $_.runId -ceq $Run -and $_.entryId -cne $Launch.entryId -and (Test-KmcVerdictWithin $_ $begun) })
    $combined = Join-Path $LabRoot ('runtime-state\run-transactions\' + $Run + '.json'); $token = $(if (Test-Path -LiteralPath $combined -PathType Leaf) { [string](Read-KmcVerdict (Read-KmcVerdictJson $combined) 'token') })
    if ($owner.Count -ne 1 -or $null -eq $Launch.started -or $null -eq $Launch.ended -or (Test-KmcVerdictBlank $token)) { return (& $say (@($traces | Sort-Object { $_.kind -cne 'receipt' })[0])) }
    foreach ($trace in $traces) {
        $mine = $trace.at -lt $owner[0].started -or ($Launch.started -gt $owner[0].started -and $trace.at -ge $Launch.started) -or ($trace.at -ge $Launch.started -and $trace.at -le $Launch.ended)
        if (-not $mine -and $trace.path -clike '*.json') {
            $record = $(try { Read-KmcVerdictJson $trace.path } catch { $null }); if ((Read-KmcVerdict $record 'runId') -cne $Run) { $mine = $true }
            foreach ($name in @('transactionToken','token')) { $other = Read-KmcVerdict $record $name; if ($null -ne $other -and $other -cne $token) { $mine = $true } }
        }
        if ($mine) { return (& $say $trace) }
    }
    return ''
}

# What the ledger says about one run, read from the lab: for filling the ledger in (Test-CavalierVerdict.ps1 -DescribeRun).
function Get-KmcVerdictAttempt([string]$LabRoot, [string]$RunId, $Launches = $null) {
    if ($null -eq $Launches) { $Launches = @(Read-KmcVerdictLaunches $LabRoot) }
    $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $RunId; $files = [ordered]@{}; $started = $null; $result = $null
    if (Test-Path -LiteralPath $folder) {
        foreach ($file in @(Get-ChildItem -LiteralPath $folder -Recurse -File -Force | Sort-Object FullName)) { $files[$file.FullName.Substring($folder.Length + 1).Replace('\','/')] = Get-KmcVerdictSha256 $file.FullName }
        $started = ConvertTo-KmcVerdictTime (Get-KmcVerdictBegun $LabRoot $RunId)
        if ($files.Contains('runtime-result.json')) { $result = [string](Read-KmcVerdict (Read-KmcVerdictJson (Join-Path $folder 'runtime-result.json')) 'status') }
    }
    $entry = @($Launches | Where-Object { $_.runId -ceq $RunId -and ($null -eq $started -or ($null -ne $_.started -and $_.started -le $started -and ($null -eq $_.ended -or $_.ended -ge $started))) }) | Select-Object -Last 1
    $hash = { param($Path) $(if (Test-Path -LiteralPath $Path) { Get-KmcVerdictSha256 $Path } else { $null }) }
    return [pscustomobject][ordered]@{ runId = $RunId; entry = $(if ($null -ne $entry) { $entry.entryId } else { $null }); result = $(if ($result -ceq 'PASS' -and $null -ne $entry -and $entry.status -ceq 'completed') { 'PASS' } else { 'FAIL' }); cause = $null
        files = [pscustomobject]$files; transactionSha256 = (& $hash (Join-Path $LabRoot ('runtime-state\run-transactions\' + $RunId + '.json'))); stagingSha256 = (& $hash (Join-Path $LabRoot ('runtime-state\transactions\' + $RunId + '.json'))) }
}

# ---- Restoration. What a run that touched the saves, the Mods folder or the profile still owes, whatever its verdict was. Nothing owed is: the
# combined receipt restored, with both digests as before; the staging receipt restored; and either the launcher's own settlement or the separate
# recovery of the profile from this run's own snapshot, which keeps the failed verdict. Nothing else settles a run, except an exact receipt the
# contract names, and that only in what the contract says of it: "receipt" for its combined receipt, "ending" for its end. The launcher photographs the profile of every Cavalier launch before it opens a transaction, so each of them owes its settlement;
# only a run whose own records all name another scenario does without.
#
# A launch that left evidence and lacks a receipt stays open, also one that failed under its lock before it opened a transaction, for example on a
# changed display. Its folder cannot prove that no receipt was lost, so the ledger lists it as a failure and the verdict stays HOLD.
# Replay only changes whose admission can be proved from the preserved receipt
# and snapshot. A newly empty cache needs timing proof absent from this schema.
function Test-KmcVerdictCache($Cache, $Snapshot, [switch]$Recovery) {
    try {
        if ($Cache -isnot [pscustomobject] -or $Cache.acceptedNativeCacheChanges -isnot [array]) { return $false }
        $rows = $Cache.acceptedNativeCacheChanges
        if (!$Recovery -and ($Cache.profileBytesRestoredExactly -isnot [bool] -or $Cache.profileBytesRestoredExactly -ne ($rows.Count -eq 0))) { return $false }
        if ($rows.Count -eq 0) { return $true }
        if ($Snapshot.inventory.entries -isnot [array] -or $Snapshot.profile -isnot [string] -or !$Snapshot.profile) { return $false }
        if (!$Recovery -and ($Cache.policy -isnot [string] -or $Cache.policy -cne 'native-achievement-cache-settled-size' -or
            $Cache.profileRoot -isnot [string] -or $Cache.profileRoot -cne $Snapshot.profile)) { return $false }
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $hash = '^[0-9a-f]{64}\z'
        foreach ($row in $rows) {
            if ($row -isnot [pscustomobject] -or $row.path -isnot [string] -or !$seen.Add($row.path) -or
                $row.change -isnot [string] -or $row.length -isnot [int] -and $row.length -isnot [long] -or $row.length -lt 0 -or
                $row.beforeSha256 -isnot [string] -or $row.afterSha256 -isnot [string]) { return $false }
            $old = @($Snapshot.inventory.entries | Where-Object { [string]::Equals($_.path,$row.path,[StringComparison]::OrdinalIgnoreCase) })
            $achievement = $row.path -cmatch '^achievements\.dat[^/\\.\x00-\x1f:]{0,11}\z'
            $analytics = $row.path -cmatch '^Unity/[0-9a-f-]{36}/Analytics/ArchivedEvents/[0-9]{1,20}\.[0-9a-f]{1,16}(/[a-z])?\z'
            if (!$achievement -and !$analytics) { return $false }
            $directory = $analytics -and $row.path -cnotmatch '/[a-z]\z'
            $kind = if ($directory) { 'directory' } else { 'file' }
            if ($directory -and $row.length -ne 0) { return $false }
            if ($row.change -ceq 'created') {
                if ($old.Count -ne 0 -or $row.beforeSha256.Length -ne 0 -or ($achievement -and $row.length -ne 12288)) { return $false }
            } else {
                if ($old.Count -ne 1 -or ![string]::Equals($old[0].path,$row.path,[StringComparison]::Ordinal) -or $old[0].kind -cne $kind -or
                    $old[0].length -ne $row.length -or [string]$old[0].sha256 -cne $row.beforeSha256 -or
                    (!$directory -and $row.beforeSha256 -cnotmatch $hash)) { return $false }
                if ($analytics) {
                    if ($row.change -cne 'dispatched' -or $row.afterSha256.Length) { return $false }
                    continue
                }
                if ($row.change -cne 'rewritten' -or $row.afterSha256 -ceq $row.beforeSha256) { return $false }
            }
            if ($directory) { if ($row.afterSha256.Length) { return $false } }
            elseif ($row.afterSha256 -cnotmatch $hash) { return $false }
        }
        return $true
    } catch { return $false }
}

function Get-KmcVerdictDebt([string]$LabRoot, [string]$Run, $Resolved = @()) {
    $debt = New-Object Collections.Generic.List[string]; $combined = Join-Path $LabRoot ('runtime-state\run-transactions\' + $Run + '.json'); $staged = Join-Path $LabRoot ('runtime-state\transactions\' + $Run + '.json')
    $folder = Join-Path $LabRoot ('runtime-evidence\' + $Run); $kept = Join-Path $LabRoot ('runtime-backups\profile-' + $Run + '\snapshot.json')
    $doc = @{}; foreach ($leaf in @('runtime-request.json','orchestration.json','runtime-result.json','cavalier-profile-settled.json','cavalier-display-start.json','profile-recovery.json','launcher-failure.json')) { $path = Join-Path $folder $leaf; $doc[$leaf] = $(if (Test-Path -LiteralPath $path -PathType Leaf) { Read-KmcVerdictJson $path }) }
    $settled = $doc['cavalier-profile-settled.json']; $settles = (Read-KmcVerdict $settled 'runId') -ceq $Run -and (Test-KmcVerdictTrue $settled 'profileRestoredAndVerified')
    $here = @(Get-KmcVerdictInventory $LabRoot $Run); foreach ($item in $here) { if ($item.run -cne $Run) { $debt.Add('it has ' + (Split-Path -Leaf $item.path) + ', which spells its run ID in another way') } }
    if (-not (Test-Path -LiteralPath $combined -PathType Leaf)) {
        if ($here.Count -ne 0) { $debt.Add('its restoration receipts are missing') }
        return ,$debt
    }
    $waived = @($Resolved | Where-Object { [string](Read-KmcVerdict $_ 'runId') -ceq $Run -and [string](Read-KmcVerdict $_ 'transactionSha256') -ceq (Get-KmcVerdictSha256 $combined) } | ForEach-Object { Read-KmcVerdictList $_ 'waives' })
    $receipt = Read-KmcVerdictJson $combined; $mods = [string](Read-KmcVerdict $receipt 'modsDigestBefore'); $saves = [string](Read-KmcVerdict $receipt 'saveInventoryDigestBefore')
    $open = @('modsRestored','saveProtectionPassed','baselineImmutable','workingRestored','saveWriteAllowlistPassed' | Where-Object { !(Test-KmcVerdictTrue $receipt $_) })
    if ((Read-KmcVerdict $receipt 'runId') -cne $Run -or (Test-KmcVerdictBlank (Read-KmcVerdict $receipt 'token'))) { $debt.Add('its restoration is not complete') }
    elseif ('receipt' -cnotin $waived -and ((Read-KmcVerdict $receipt 'phase') -cne 'restored' -or $open.Count -ne 0 -or -not (Test-KmcVerdictNone $receipt 'restorationErrors'))) { $debt.Add('its restoration is not complete') }
    if ($mods -ceq '' -or [string](Read-KmcVerdict $receipt 'restoredModsDigest') -cne $mods -or $saves -ceq '' -or [string](Read-KmcVerdict $receipt 'restoredSaveInventoryDigest') -cne $saves) { $debt.Add('the restored mods or saves differ from those before the run') }
    $staging = $(if (Test-Path -LiteralPath $staged -PathType Leaf) { Read-KmcVerdictJson $staged })
    if ((Read-KmcVerdict $staging 'runId') -cne $Run -or (Read-KmcVerdict $staging 'token') -cne (Read-KmcVerdict $receipt 'token') -or (Read-KmcVerdict $staging 'phase') -cne 'restored' -or (Test-KmcVerdictBlank (Read-KmcVerdict $staging 'beforeDigest')) -or (Read-KmcVerdict $staging 'beforeDigest') -cne $mods -or (Read-KmcVerdict $staging 'restoredDigest') -cne $mods) { $debt.Add('its staging receipt does not show the Mods folder put back') }
    # The photograph of the profile is of this run and transaction. Its digest alone says nothing: the profile is the same before every run.
    if (Test-Path -LiteralPath $kept -PathType Leaf) { $photo = Read-KmcVerdictJson $kept; if ((Read-KmcVerdict $photo 'runId') -cne $Run -or (Read-KmcVerdict $photo 'token') -cne (Read-KmcVerdict $receipt 'token')) { $debt.Add('its profile snapshot is of another run or transaction') } }
    # A receipt of any further kind is open too. Only a save-backed run has a Working-save receipt, and it must be restored like the others.
    foreach ($item in @($here | Where-Object { $_.kind -ceq 'receipt' -and $_.path -ine $combined -and $_.path -ine $staged })) {
        $place = Split-Path -Leaf (Split-Path -Parent $item.path); $further = $(if ($place -ceq 'save-transactions' -and [string](Read-KmcVerdict $receipt 'mode') -clike 'save-backed-*') { Read-KmcVerdictJson $item.path })
        if ((Read-KmcVerdict $further 'runId') -cne $Run -or (Read-KmcVerdict $further 'token') -cne (Read-KmcVerdict $receipt 'token') -or (Read-KmcVerdict $further 'phase') -cne 'restored') { $debt.Add('it has a receipt in ' + $place + ' that this run never owns, or that is not restored') }
    }
    $orchestration = $doc['orchestration.json']; $result = $doc['runtime-result.json']; $recovery = $doc['profile-recovery.json']; $display = $doc['cavalier-display-start.json']
    # The owner record of the staged profile is of this run, transaction, scenario and build.
    $ownerPath = Join-Path $LabRoot ('runtime-staging\persistence-' + $Run + '\owner.json')
    if (Test-Path -LiteralPath $ownerPath -PathType Leaf) {
        $owner = Read-KmcVerdictJson $ownerPath; $speaks = $(if ($null -ne $doc['runtime-request.json']) { $doc['runtime-request.json'] } else { $result })
        if ((Read-KmcVerdict $owner 'runId') -cne $Run -or (Read-KmcVerdict $owner 'transactionToken') -cne (Read-KmcVerdict $receipt 'token') -or (Read-KmcVerdict $owner 'scenario') -cne (Read-KmcVerdict $speaks 'scenario') -or (Read-KmcVerdict $owner 'dllSha256') -cne (Read-KmcVerdict $speaks 'dllSha256')) { $debt.Add('the owner record of its staging is of another run, transaction, scenario or build') }
    }
    # The launcher writes the display receipt just before it starts the game, of its request, transaction and profile snapshot, and names it in the
    # orchestration once it has the game's process. So a receipt that nothing names stands only where no process was found.
    $shown = [string](Read-KmcVerdict $orchestration 'cavalierDisplayReceiptSha256'); $displayPath = Join-Path $folder 'cavalier-display-start.json'; $touched = $shown -ne '' -or $null -ne $display
    $named = $(if ($shown -ne '') { Test-KmcVerdictFile $displayPath $shown } else { Test-KmcVerdictBlank (Read-KmcVerdict $orchestration 'kingmakerProcessId') })
    $bound = -not $touched -or ($named -and (Read-KmcVerdict $display 'runId') -ceq $Run -and (Read-KmcVerdict $display 'token') -ceq (Read-KmcVerdict $receipt 'token') -and (Test-KmcVerdictFile (Join-Path $folder 'runtime-request.json') (Read-KmcVerdict $display 'requestHash')) -and (Test-KmcVerdictFile $kept (Read-KmcVerdict $display 'snapshotHash')))
    if (-not $bound) { $debt.Add('its display receipt is missing, or is not the one of its orchestration, request and snapshot') }
    if ($null -ne $recovery -and $null -ne $settled) { $debt.Add('it has a settlement and a recovery, and one excludes the other') }
    # A launch that staged its package and then started no game has no orchestration. Its launcher's failure record says so, its result is of the same
    # transaction, and its profile is settled.
    $failure = $doc['launcher-failure.json']; $issued = Read-KmcVerdict $failure 'launchIssued'
    $unstarted = $null -eq $orchestration -and -not $touched -and (Read-KmcVerdict $failure 'runId') -ceq $Run -and $issued -is [bool] -and -not $issued -and
        (Read-KmcVerdict $result 'runId') -ceq $Run -and -not (Test-KmcVerdictBlank (Read-KmcVerdict $result 'transactionToken')) -and @($receipt, $staging | Where-Object { (Read-KmcVerdict $_ 'token') -cne (Read-KmcVerdict $result 'transactionToken') }).Count -eq 0 -and
        (Test-KmcVerdictTrue $result 'modsRestored') -and (Test-KmcVerdictTrue $result 'saveProtectionPassed') -and $settles -and
        @('runtime-game-result.json','observer-result.json' | Where-Object { Test-Path -LiteralPath (Join-Path $folder $_) }).Count -eq 0
    $scenes = @(@((Read-KmcVerdict $receipt 'startupSmokeScenario')) + @($doc['runtime-request.json'], $result, $orchestration | Where-Object { $null -ne $_ } | ForEach-Object { [string](Read-KmcVerdict $_ 'scenario') }) | Where-Object { $null -ne $_ })
    $owes = $touched -or $scenes.Count -eq 0 -or @($scenes | Where-Object { $_ -ceq '' -or $_ -clike 'cavalier-*' }).Count -ne 0
    $ordinary = $unstarted -or ((Read-KmcVerdict $orchestration 'runId') -ceq $Run -and (Read-KmcVerdict $orchestration 'stage') -ceq 'restored' -and (Read-KmcVerdict $result 'runId') -ceq $Run -and (Test-KmcVerdictTrue $result 'modsRestored') -and (Test-KmcVerdictTrue $result 'saveProtectionPassed') -and
        ($settles -or -not $owes))
    if ($ordinary -and $owes) {
        $path = Join-Path $folder 'profile-cache-changes.json'
        $cache = $(if (Test-Path -LiteralPath $path -PathType Leaf) { Read-KmcVerdictJson $path })
        $basis = $(if (Test-Path -LiteralPath $kept -PathType Leaf) { Read-KmcVerdictJson $kept })
        if ($cache -isnot [pscustomobject] -or $basis -isnot [pscustomobject] -or
            (Read-KmcVerdict $cache 'runId') -cne $Run -or (Read-KmcVerdict $basis 'runId') -cne $Run -or
            (Read-KmcVerdict $basis 'token') -cne (Read-KmcVerdict $receipt 'token') -or
            (Read-KmcVerdict $basis 'profileDigest') -cnotmatch '^[0-9a-f]{64}\z' -or
            (Read-KmcVerdict $cache 'snapshotProfileDigest') -cne (Read-KmcVerdict $basis 'profileDigest') -or
            !(Test-KmcVerdictCache $cache $basis)) { $debt.Add('its settlement has unverified native cache changes') }
    }
    if (-not $ordinary -and 'ending' -cnotin $waived) {
        # The recovery must have put back what this run had found: the snapshot the lab kept for it, with both settings in it, and with a display
        # receipt also the snapshot and the preferences that one names. Its tool takes no run that has settled.
        $digest = @{}; foreach ($name in @('snapshotSha256','paramsSha256','prefsSha256')) { $digest[$name] = [string](Read-KmcVerdict $recovery $name) }
        $saved = $(if (Test-KmcVerdictFile $kept $digest.snapshotSha256) { Read-KmcVerdictJson $kept })
        $original = $null -ne $saved -and (Read-KmcVerdict $saved 'runId') -ceq $Run -and (Read-KmcVerdict $saved 'token') -ceq (Read-KmcVerdict $receipt 'token') -and @($digest.Values | Where-Object { $_ -cnotmatch '^[0-9a-f]{64}$' }).Count -eq 0 -and
            [string](Read-KmcVerdict $saved 'paramsSha256') -ceq $digest.paramsSha256 -and (Get-KmcVerdictHash ([Text.Encoding]::UTF8.GetBytes([string](Read-KmcVerdict $saved 'playerPrefsJson')))) -ceq $digest.prefsSha256 -and
            (-not $touched -or ($bound -and $digest.snapshotSha256 -ceq [string](Read-KmcVerdict $display 'snapshotHash') -and $digest.prefsSha256 -ceq [string](Read-KmcVerdict $display 'prefsHash')))
        $at = ConvertTo-KmcVerdictTime (Read-KmcVerdict $recovery 'recoveredAtUtc'); $after = @((Read-KmcVerdict $orchestration 'completedAtUtc'), (Read-KmcVerdict $receipt 'restoredAtUtc') | ForEach-Object { ConvertTo-KmcVerdictTime $_ })
        $held = @('protectedSavesUnchanged','foreignModsUnchanged','gameAbsent','lockReleased' | Where-Object { !(Test-KmcVerdictTrue $recovery $_) })
        if ($null -ne $settled -or (Read-KmcVerdict $orchestration 'runId') -cne $Run -or (Read-KmcVerdict $recovery 'runId') -cne $Run -or (Read-KmcVerdict $recovery 'status') -cne 'PASS' -or (Read-KmcVerdict $recovery 'mode') -cne 'after-transaction-recovery' -or (Read-KmcVerdict $recovery 'nativeScenarioStatus') -cne 'FAIL' -or
            $held.Count -ne 0 -or $null -eq $at -or @($after | Where-Object { $null -eq $_ -or $_ -gt $at }).Count -ne 0) { $debt.Add('its profile, saves or mods are not recorded as put back, and no recovery of this run is') }
        elseif (-not $original) { $debt.Add('its recovery did not start from this run''s own snapshot and settings') }
        elseif (!(Test-KmcVerdictCache $recovery $saved -Recovery)) { $debt.Add('its recovery has unverified native cache changes') }
    }
    return ,$debt
}

# ---- One native launch against the candidate. Returns what is wrong with the claim, and what its restoration still owes.
# Match the actual two loader configurations on DATA. A retained mod, disabled mod or
# different assembly, including a plugin with no UMM entry, invalidates the comparison.
# Identity hashes below cover the ordinal-sorted file-backed rows except the candidate
# (separately bound). Controls: cav08-public-base-01 and cav08-plan-own-save-01.
function Get-KmcVerdictOwnInventory($Loader,$Candidate,[bool]$Minimal,[bool]$ValidatorTest) {
    $expected = @('KingmakerMountedCombat')
    if (!$Minimal) {
        $expected += 'CallOfTheWild'
        if (!$ValidatorTest) { $expected += @('BagOfTricks','BetterVendors','CheatMenu','CraftMagicItems','EddicKingmakerRespec','KingmakerBuffPlanner','KingmakerBugfixes','KingmakerDiceRoller','KingmakerGunslinger','KingmakerLastAzlantiPreserver','ProperFlanking2','RacesUnleashed','SkipIntro','TweakOrTreat','ZFavoredClass') }
    }
    $observed = $Loader.observations
    if ($observed.modEntries -isnot [array] -or $observed.loadedAssemblies -isnot [array] -or
        $observed.modEntries.Count -ne $expected.Count) { throw 'mod roster' }
    $mods = @{}
    foreach ($entry in $observed.modEntries) {
        if ($entry.id -isnot [string] -or $entry.id -cnotin $expected -or $mods.ContainsKey($entry.id) -or
            !(Test-KmcVerdictTrue $entry 'active') -or !(Test-KmcVerdictTrue $entry 'enabled')) { throw 'disabled, unknown or duplicate mod' }
        $mods[$entry.id] = $true
    }
    $keys = New-Object Collections.Generic.List[string]
    $dlls = @{}
    foreach ($a in $observed.loadedAssemblies) {
        if ($a.name -isnot [string] -or $a.fullName -isnot [string] -or !$a.fullName.StartsWith($a.name + ', ',[StringComparison]::Ordinal) -or
            $a.dynamic -isnot [bool] -or $a.name -match '[|\r\n]' -or $a.fullName -match '[|\r\n]') { throw 'assembly shape' }
        if ($a.dynamic) {
            if ($a.fullName -cne 'Microsoft.GeneratedCode, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null' -or $null -ne $a.sha256 -or $null -ne $a.mvid -or $null -ne $a.location) { throw 'dynamic assembly' }
            continue
        }
        if ($dlls.ContainsKey($a.name)) { throw 'duplicate assembly' }
        $dlls[$a.name] = $true
        if ($a.name -ceq 'HarmonySharedState') {
            if ($a.fullName -cne 'HarmonySharedState, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null' -or $null -ne $a.sha256 -or $a.location -cne '' -or
                $a.mvid -isnot [string] -or $a.mvid -cnotmatch '^[0-9a-f-]{36}$') { throw 'shared state' }
            continue
        }
        if ($a.sha256 -isnot [string] -or $a.sha256 -cnotmatch '^[0-9a-f]{64}$' -or $a.mvid -isnot [string] -or
            $a.location -isnot [string] -or !$a.location -or (!$ValidatorTest -and $a.mvid -cnotmatch '^[0-9a-f-]{36}$')) { throw 'file identity' }
        if ($a.name -ceq 'KingmakerMountedCombat') {
            if ($a.sha256 -cne $Candidate.dllSha256 -or $a.mvid -cne $Candidate.dllMvid -or
                $a.fullName -cne 'KingmakerMountedCombat, Version=0.1.0.0, Culture=neutral, PublicKeyToken=null') { throw 'loaded candidate' }
        } else {
            if ($a.name -ceq 'CallOfTheWild' -and ($Minimal -or $a.mvid -cne '8caab254-aacf-4811-8093-44b9184e6e53' -or
                $a.sha256 -cne '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915')) { throw 'CallOfTheWild identity' }
            $keys.Add(($a.name,$a.fullName,$a.mvid,$a.sha256 -join '|'))
        }
    }
    foreach ($id in $expected) {
        $name = if ($id -ceq 'ProperFlanking2') { 'ProperFlanking20' } else { $id }
        if (!$dlls.ContainsKey($name)) { throw 'missing assembly' }
    }
    $keys.Sort([StringComparer]::Ordinal)
    $hash = Get-KmcVerdictHash ([Text.Encoding]::UTF8.GetBytes(($keys -join [char]10)))
    if (!$ValidatorTest) {
        $known = if ($Minimal) { '811d916333577895d6a66ff055e4233b434e1a59695d5e3d6402efbf57576065' } else { '45d94a00fe2d5f2bb472b285b65812b9dbf142f0a8ca050cb746e52f88ce943f' }
        if (!$dlls.ContainsKey('HarmonySharedState') -or $hash -cne $known) { throw 'unmatched native assembly set' }
    }
    return $hash
}
# Each side has its own inventory of the isolated save folder. Bind the writer's
# actual checkpoint and the cold request to these two independent receipts.
# The candidate's own readers also verify the foundation, archive and package.
function Get-KmcVerdictLionManual($Manual, $Root, [string]$Leaf = 'Manual_2_KMC_CAV_OWN.zks') {
    if ($Manual -isnot [pscustomobject] -or $Manual.fileName -isnot [string] -or $Manual.fileName -cne $leaf -or
        $Manual.sha256 -isnot [string] -or $Manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
        ($Manual.length -isnot [int] -and $Manual.length -isnot [long]) -or $Manual.length -le 0 -or
        $Root.savedGames -isnot [array]) { throw 'Missing or invalid Lion Manual.' }
    $files = @($Root.savedGames | Where-Object { $_.name -eq $leaf })
    if ($files.Count -ne 1 -or $files[0].name -isnot [string] -or $files[0].name -cne $leaf -or
        $files[0].directory -isnot [bool] -or $files[0].directory -or
        $files[0].sha256 -isnot [string] -or $files[0].sha256 -cne $Manual.sha256 -or
        ($files[0].length -isnot [int] -and $files[0].length -isnot [long]) -or
        $files[0].length -ne $Manual.length) { throw 'Lion Manual differs from the isolated save inventory.' }
    return $Manual.sha256 + '/' + $Manual.length
}
function New-KmcVerdictCheck { return [pscustomobject]@{ wrong = (New-Object Collections.Generic.List[string]); pending = (New-Object Collections.Generic.List[string]); started = $null; ended = $null; key = $null; producer = $null; inventory = $null; lionManual = $null } }
# The same claim about the same bytes, launch and candidate gets the same answer, so it is judged once.
function Test-KmcVerdictRun($Attempt, [string]$Selection, $Candidate, [string]$LabRoot, [bool]$ValidatorTest, $Launches) {
    $run = [string](Read-KmcVerdict $Attempt 'runId'); $actual = $(if ($run -cmatch $KmcVerdictRunId) { Get-KmcVerdictAttempt $LabRoot $run $Launches })
    $launch = @($Launches | Where-Object { $_.entryId -cne '' -and $_.entryId -ceq [string](Read-KmcVerdict $Attempt 'entry') })
    $refused = $(if ((Read-KmcVerdict $Attempt 'refused') -eq $true -and $null -ne $actual -and $launch.Count -eq 1) { Test-KmcVerdictRefused $LabRoot $run $launch[0] $Launches })
    $around = @(if ($null -ne $actual) { Get-KmcVerdictInventory $LabRoot $run | Where-Object { $_.kind -cne 'evidence' } | ForEach-Object { $_.path + '|' + $_.at.Ticks; foreach ($file in @($_.path, (Join-Path $_.path 'snapshot.json'), (Join-Path $_.path 'owner.json'))) { if (Test-Path -LiteralPath $file -PathType Leaf) { Get-KmcVerdictSha256 $file } } } })
    $key = 'run|' + (ConvertTo-Json -InputObject @($Attempt, $Selection, $actual, $launch, $refused, $around, $Candidate.commit, (Read-KmcVerdict $Candidate 'branch'), $Candidate.packageSha256, $Candidate.observerSha256, $ValidatorTest) -Depth 5 -Compress)
    if (-not $script:KmcVerdictFacts.ContainsKey($key)) { $script:KmcVerdictFacts[$key] = Measure-KmcVerdictRun $Attempt $Selection $Candidate $LabRoot $ValidatorTest $launch $actual $refused }
    return $script:KmcVerdictFacts[$key]
}
function Measure-KmcVerdictRun($Attempt, [string]$Selection, $Candidate, [string]$LabRoot, [bool]$ValidatorTest, $Launch, $Actual, [string]$Refused) {
    $outcome = New-KmcVerdictCheck; $wrong = $outcome.wrong
    $run = [string](Read-KmcVerdict $Attempt 'runId'); $claimed = [string](Read-KmcVerdict $Attempt 'result')
    if ($run -cnotmatch $KmcVerdictRunId) { $wrong.Add('it names no run'); return $outcome }
    if ($claimed -cnotin @('PASS','FAIL')) { $wrong.Add('its result is neither PASS nor FAIL') }
    if ($claimed -ceq 'FAIL' -and (Test-KmcVerdictBlank (Read-KmcVerdict $Attempt 'cause'))) { $wrong.Add('a failed attempt needs its cause') }
    # The launch: exactly one entry of a budget, of this selection and run, and its last word.
    $launch = @($Launch); if ($launch.Count -ne 1) { $wrong.Add('no workflow budget holds its launch'); return $outcome }
    $launch = $launch[0]; $outcome.started = $launch.started; $outcome.ended = $launch.ended
    if ($launch.runId -cne $run -or $launch.selection -cne $Selection) { $wrong.Add('its launch is of ' + $launch.selection + ', ' + $launch.runId) }
    if ($null -eq $launch.started -or $launch.started -lt $Candidate.packagedAt) { $wrong.Add('it started before the package was built') }
    if ($launch.status -cnotin @('completed','failed','interrupted')) { $wrong.Add('its launch is still "' + $launch.status + '"') }
    elseif ($claimed -ceq 'PASS' -and $launch.status -cne 'completed') { $wrong.Add('the launcher ended it as ' + $launch.status + ', not as passed') }
    elseif ($claimed -ceq 'FAIL' -and $launch.status -ceq 'completed') { $wrong.Add('the launcher ended it as passed, not as failed') }
    $folder = Join-Path (Join-Path $LabRoot 'runtime-evidence') $run; $combined = Join-Path $LabRoot ('runtime-state\run-transactions\' + $run + '.json'); $staged = Join-Path $LabRoot ('runtime-state\transactions\' + $run + '.json')
    # A launch refused before its transaction (the Steam check, a late allowance) leaves its entry and nothing else of its own.
    if ((Read-KmcVerdict $Attempt 'refused') -eq $true) {
        if ($claimed -cne 'FAIL' -or $launch.status -cne 'failed') { $wrong.Add('a refused launch is a failed attempt') }
        if ($Refused) { $wrong.Add($Refused) }
        return $outcome
    }
    if (-not (Test-Path -LiteralPath $folder -PathType Container)) { $wrong.Add('its evidence folder is missing'); return $outcome }
    # The whole folder is bound: every file, its bytes, and nothing beside them.
    $listed = Read-KmcVerdict $Attempt 'files'
    $listedNames = @(if ($null -ne $listed) { $listed.PSObject.Properties | ForEach-Object { $_.Name } }); $names = @($actual.files.PSObject.Properties | ForEach-Object { $_.Name })
    foreach ($name in $names) { if ($name -cnotin $listedNames) { $wrong.Add('the ledger does not list its file ' + $name) } elseif ([string]$listed.$name -cne [string]$actual.files.$name) { $wrong.Add('its file ' + $name + ' is not the one the ledger hashed') } }
    foreach ($name in $names) { if ($name -in $KmcVerdictLeaves -and $name -cnotin $KmcVerdictLeaves) { $wrong.Add('its file ' + $name + ' is spelled in another way than the launcher writes it') } }
    foreach ($name in $listedNames) { if ($name -cnotin $names) { $wrong.Add('its file ' + $name + ' is gone') } }
    foreach ($pair in @(@('transactionSha256','restoration'),@('stagingSha256','staging'))) { if ([string](Read-KmcVerdict $Attempt $pair[0]) -cne [string]$actual.($pair[0])) { $wrong.Add('its ' + $pair[1] + ' receipt is not the one the ledger hashed') } }
    $outcome.key = $run + '|' + $actual.transactionSha256 + '|' + (@($names | ForEach-Object { $_ + '=' + $actual.files.$_ }) -join '|')
    $observed = $Selection -ceq $KmcVerdictObserved; $doc = @{}
    $sum = $(if (Test-Path -LiteralPath $combined -PathType Leaf) { Read-KmcVerdictJson $combined }); $needs = @(Get-KmcVerdictNeeds $Selection ($null -ne (Read-KmcVerdict $sum 'startupSmokeRewrite')) $run)
    foreach ($name in $needs) { if ($name -cnotin $names) { if ($claimed -ceq 'PASS') { $wrong.Add('a pass needs its ' + $name) } } elseif ($name -cne 'observer-result.json') { $doc[$name] = Read-KmcVerdictJson (Join-Path $folder $name) } }
    if (-not $observed -and @($names | Where-Object { $_ -cin $KmcVerdictObserverFiles }).Count -ne 0) { $wrong.Add('it holds a file of the removal observer, which did not watch this run') }
    $request = $doc['runtime-request.json']; $result = $doc['runtime-result.json']; $game = $doc['runtime-game-result.json']; $orchestration = $doc['orchestration.json']
    $outcome.producer = [string](Read-KmcVerdict $request 'cavalierCold.producerRunId')
    $staging = $(if (Test-Path -LiteralPath $staged -PathType Leaf) { Read-KmcVerdictJson $staged }); $receipts = @($staging, $sum | Where-Object { $null -ne $_ })
    if (-not (Test-KmcVerdictWithin $launch (Get-KmcVerdictBegun $LabRoot $run)) -or @($receipts | Where-Object { -not (Test-KmcVerdictWithin $launch (Read-KmcVerdict $_ 'preparedAtUtc')) }).Count -ne 0) { $wrong.Add('its evidence is not of this launch') }
    foreach ($text in (Get-KmcVerdictDebt $LabRoot $run)) { $outcome.pending.Add($text) }
    if ($claimed -ceq 'PASS') {
        # Failed launches can be recovered later. A successful admission includes both
        # restores and both completion records, all after their respective starts.
        $start = ConvertTo-KmcVerdictTime (Read-KmcVerdict $result 'startedAtUtc')
        $last = $start
        foreach ($receipt in @($sum,$staging)) {
            $when = Read-KmcVerdict $receipt 'preparedAtUtc'
            $time = ConvertTo-KmcVerdictTime $when
            if (!(Test-KmcVerdictWithin $launch $when) -or $time -lt $last) { $wrong.Add('invalid preparation order') }
            $last = $time
        }
        foreach ($receipt in @($staging,$sum)) {
            $when = Read-KmcVerdict $receipt 'restoredAtUtc'
            $time = ConvertTo-KmcVerdictTime $when
            if (!(Test-KmcVerdictWithin $launch $when) -or $time -lt $last) { $wrong.Add('restoration outside admission or out of order') }
            $last = $time
        }
        foreach ($record in @($result,$orchestration)) {
            $when = Read-KmcVerdict $record 'completedAtUtc'
            if (!(Test-KmcVerdictWithin $launch $when) -or (ConvertTo-KmcVerdictTime $when) -lt $last -or
                !(Test-KmcVerdictWithin $launch (Read-KmcVerdict $record 'startedAtUtc')) -or
                (ConvertTo-KmcVerdictTime (Read-KmcVerdict $record 'startedAtUtc')) -gt (ConvertTo-KmcVerdictTime (Read-KmcVerdict $sum 'preparedAtUtc'))) {
                $wrong.Add('completion outside admission or out of order')
            }
        }
    }
    $synthetic = $run -clike 'synthetic-*' -or @($doc.Values | Where-Object { $null -ne $_.PSObject.Properties['synthetic'] }).Count -ne 0
    if ($synthetic -ne $ValidatorTest) { $wrong.Add($(if ($synthetic) { 'it is a synthetic sample, not a run of the game' } else { 'a validator test takes no real run' })) }
    if ($null -ne $request -and ((Test-KmcVerdictBlank (Read-KmcVerdict $Candidate 'branch')) -or (Read-KmcVerdict $request 'branch') -cne $Candidate.branch)) { $wrong.Add('the request is not of the candidate branch') }
    # Who ran: one run, commit and DLL in every record, and they are the candidate's.
    foreach ($name in @('runtime-request.json','runtime-result.json','runtime-game-result.json')) {
        $record = $doc[$name]; if ($null -eq $record) { continue }
        if ((Read-KmcVerdict $record 'runId') -cne $run) { $wrong.Add($name + ' belongs to another run') }
        if ((Read-KmcVerdict $record 'commit') -cne $Candidate.commit -or (Read-KmcVerdict $record 'dllSha256') -cne $Candidate.dllSha256 -or (Read-KmcVerdict $record 'dllMvid') -cne $Candidate.dllMvid) { $wrong.Add($name + ' is of another build than the candidate') }
        if ($null -ne $request -and ((Read-KmcVerdict $record 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or (Read-KmcVerdict $record 'transactionToken') -cne (Read-KmcVerdict $request 'transactionToken'))) { $wrong.Add($name + ' is not of the request beside it') }
    }
    $judged = [string](Read-KmcVerdict $result 'gameResultSha256')
    if ($judged -and $null -eq $game) { $wrong.Add('the game record its launcher judged is gone') }
    if ($null -ne $game -and $null -ne $result -and ($judged -or $claimed -ceq 'PASS') -and $judged -cne [string]$actual.files.'runtime-game-result.json') { $wrong.Add('the launcher judged another game record') }
    # The request is written before the orchestration, the display receipt and the game, so none of them stands without it.
    if ($null -eq $request -and @($names | Where-Object { $_ -cin @('orchestration.json','cavalier-display-start.json','runtime-game-result.json') + $KmcVerdictObserverFiles }).Count -ne 0) { $wrong.Add('its request is missing beside records that follow it') }
    if ('profile-recovery.json' -cin $names -and ($claimed -ceq 'PASS' -or $launch.status -ceq 'completed')) { $wrong.Add('a run that passed has no recovery of its profile') }
    # Whose transaction it was, and what it staged: the package itself, not only a DLL of the same bytes. The start without the mod stages the observer
    # beside the removal. The result names the transaction too, so a missing request excuses nothing.
    $token = [string](Read-KmcVerdict $(if ($null -ne $request) { $request } else { $result }) 'transactionToken'); $package = [string]$(if ($observed) { $Candidate.observerSha256 } else { $Candidate.packageSha256 })
    if (($null -ne $request -or $receipts.Count -ne 0) -and $token -cnotmatch '^[0-9a-f]{64}$') { $wrong.Add('its records do not name its transaction') }
    foreach ($receipt in $receipts) { if ((Read-KmcVerdict $receipt 'runId') -cne $run -or (Read-KmcVerdict $receipt 'token') -cne $token) { $wrong.Add('its restoration receipt belongs to another run') } }
    if ($observed -and -not $package) { $wrong.Add('the ledger names no observer package of the candidate') }
    elseif ($null -ne $staging -and [string](Read-KmcVerdict $staging 'packageSha256') -cne $package) { $wrong.Add($(if ($observed) { 'it staged another observer package than the candidate''s' } else { 'it staged another package than the candidate''s' })) }
    # The staged profile has its owner record, of the candidate's own package also where the observer was staged.
    $ownerPath = Join-Path $LabRoot ('runtime-staging\persistence-' + $run + '\owner.json'); $owner = $(if (Test-Path -LiteralPath $ownerPath -PathType Leaf) { Read-KmcVerdictJson $ownerPath })
    if ($null -ne $staging -and ([string](Read-KmcVerdict $owner 'packageSha256') -cne $Candidate.packageSha256 -or [string](Read-KmcVerdict $owner 'dllSha256') -cne $Candidate.dllSha256)) { $wrong.Add('the owner record of its staging is missing or of another package') }
    # A launch that failed before it wrote its request: there is nothing more to compare, and what it owes is in the debt above.
    if ($null -eq $request) {
        if ($claimed -ceq 'PASS') { $wrong.Add('it has no request to show what ran') }
        elseif ($null -ne $result -and (Read-KmcVerdict $result 'scenario') -cne $(if ($Selection -clike 'plan/*') { 'cavalier-plan' } else { $Selection })) { $wrong.Add('it did not run ' + $Selection) }
        elseif ($Selection -clike 'plan/*' -and @($Candidate.plans | Where-Object { [string](Read-KmcVerdict $_ 'name') -ceq $Selection.Substring(5) -and $run -cin @(Read-KmcVerdictList $_ 'runs') }).Count -ne 1) { $wrong.Add('the candidate''s plan list does not declare this run') }
        return $outcome
    }
    $begun = ConvertTo-KmcVerdictTime (Read-KmcVerdict $orchestration 'startedAtUtc')
    if ($null -ne $orchestration -and ((Read-KmcVerdict $orchestration 'runId') -cne $run -or (Read-KmcVerdict $orchestration 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or ([string](Read-KmcVerdict $orchestration 'combinedTransactionState') -split '[\\/]')[-1] -cne ($run + '.json') -or
        $null -eq $begun -or ($null -ne $result -and (Read-KmcVerdict $orchestration 'startedAtUtc') -cne (Read-KmcVerdict $result 'startedAtUtc')))) { $wrong.Add('orchestration.json is of another run') }
    $of = { param($Name) $file = $actual.files.PSObject.Properties[$Name]; $(if ($null -ne $file) { [string]$file.Value } else { 'missing' }) }
    if ($observed) {
        # A game that ended before its observer wrote anything leaves no record to compose. That can only be a failure, with its reason in the launcher's
        # own records, and it shows nothing.
        $watch = $doc['observer-request.json']
        if ($null -ne $watch -and ((Read-KmcVerdict $watch 'runId') -cne $run -or (Read-KmcVerdict $watch 'transactionToken') -cne (Read-KmcVerdict $request 'transactionToken') -or [string](Read-KmcVerdict $watch 'observer.packageSha256') -cne $package)) { $wrong.Add('its observer request is of another run or observer package') }
        if ($claimed -ceq 'PASS' -or $null -ne $game) {
            if ($null -eq $watch -or [string](Read-KmcVerdict $game 'observerRequestSha256') -cne (& $of 'observer-request.json') -or [string](Read-KmcVerdict $game 'observerResultSha256') -cne (& $of 'observer-result.json')) { $wrong.Add('its record was not composed from the observer''s two files beside it') }
        } elseif (($null -eq $watch -and 'observer-result.json' -cin $names) -or (Read-KmcVerdict $result 'status') -cne 'FAIL' -or @(Read-KmcVerdictList $result 'errors').Count -eq 0) { $wrong.Add('it has no composed record, and its launcher recorded no failure') }
    }
    # What ran: the declared scenario, or the plan text that the candidate's own source lists for this run.
    if ($Selection -clike 'plan/*') {
        $plan = $Selection.Substring(5); $row = @($Candidate.plans | Where-Object { [string](Read-KmcVerdict $_ 'name') -ceq $plan })
        if ((Read-KmcVerdict $request 'scenario') -cne 'cavalier-plan' -or (Read-KmcVerdict $request 'cavalierPlan.name') -cne $plan) { $wrong.Add('it did not play ' + $Selection) }
        elseif ($row.Count -ne 1) { $wrong.Add('the candidate has no plan ' + $plan) }
        elseif ([string](Read-KmcVerdict $row[0] 'sha256') -cnotmatch '^[0-9a-f]{64}$' -or [string](Read-KmcVerdict $row[0] 'sha256') -cne [string](Read-KmcVerdict $request 'cavalierPlan.sha256')) { $wrong.Add('its plan text is not the candidate''s') }
        elseif ($run -cnotin @(Read-KmcVerdictList $row[0] 'runs')) { $wrong.Add('the candidate''s plan list does not declare this run') }
    } elseif ((Read-KmcVerdict $request 'scenario') -cne $Selection) { $wrong.Add('it did not run ' + $Selection) }
    # The files beside those, each tied to this very run as the table above says.
    if ($claimed -ceq 'PASS') {
        $process = [string](Read-KmcVerdict $orchestration 'kingmakerProcessId'); $cache = $doc['profile-cache-changes.json']; $root = $doc['isolated-campaign-root.json']; $rewrite = $doc['startup-smoke-quarantined-write.json']
        $snapshot = Join-Path $LabRoot ('runtime-backups\profile-' + $run + '\snapshot.json'); $digest = [string](Read-KmcVerdict $(if (Test-Path -LiteralPath $snapshot -PathType Leaf) { Read-KmcVerdictJson $snapshot }) 'profileDigest')
        if ($null -ne $cache -and ((Read-KmcVerdict $cache 'runId') -cne $run -or $digest -cnotmatch '^[0-9a-f]{64}$' -or (Read-KmcVerdict $cache 'snapshotProfileDigest') -cne $digest)) { $wrong.Add('profile-cache-changes.json is not of this run and its snapshot') }
        if ($null -ne $cache -and !(Test-KmcVerdictTrue $cache 'profileBytesRestoredExactly') -and @(Read-KmcVerdictList $cache 'acceptedNativeCacheChanges').Count -eq 0) { $wrong.Add('profile-cache-changes.json says neither that every byte is back nor what changed') }
        if ($null -ne $cache -and (!(Test-Path -LiteralPath $snapshot -PathType Leaf) -or !(Test-KmcVerdictCache $cache (Read-KmcVerdictJson $snapshot)))) { $wrong.Add('profile-cache-changes.json has unverified native cache changes') }
        if ($null -ne $root -and ((Read-KmcVerdict $root 'runId') -cne $run -or ([string](Read-KmcVerdict $root 'root') -split '[\\/]')[-1] -cne ('persistence-' + $run) -or -not (Test-KmcVerdictNone $root 'unexpectedLeaves'))) { $wrong.Add('isolated-campaign-root.json is not of this run, or lists a save it should not hold') }
        if ($null -ne $rewrite -and (ConvertTo-Json -InputObject $rewrite -Depth 6 -Compress) -cne (ConvertTo-Json -InputObject (Read-KmcVerdict $sum 'startupSmokeRewrite') -Depth 6 -Compress)) { $wrong.Add('startup-smoke-quarantined-write.json is not the record in its combined receipt') }
        $made = $doc['runtime-artifacts.json']; $loader = $doc['runtime-loader-inventory.json']
        if ($null -ne $made) {
            $rows = @(Read-KmcVerdictList $made 'artifacts')
            if ((Read-KmcVerdict $made 'runId') -cne $run -or (Read-KmcVerdict $made 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or @($rows | Where-Object { (Read-KmcVerdict $_ 'relativePath') -ceq 'runtime-loader-inventory.json' }).Count -ne 1 -or
                @($rows | Where-Object { (& $of ([string](Read-KmcVerdict $_ 'relativePath')).Replace('\','/')) -cne [string](Read-KmcVerdict $_ 'sha256') }).Count -ne 0) { $wrong.Add('runtime-artifacts.json is not the list of this run''s own files') }
        }
        if ($null -ne $loader -and ((Read-KmcVerdict $loader 'runId') -cne $run -or (Read-KmcVerdict $loader 'commit') -cne $Candidate.commit -or (Read-KmcVerdict $loader 'dllSha256') -cne $Candidate.dllSha256 -or (Read-KmcVerdict $loader 'dllMvid') -cne $Candidate.dllMvid -or (Read-KmcVerdict $loader 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or $process -ceq '' -or [string](Read-KmcVerdict $loader 'observations.processId') -cne $process)) { $wrong.Add('runtime-loader-inventory.json is not of this run and its process') }
        if ($null -ne $loader -and ((Read-KmcVerdict $loader 'status') -cne 'PASS' -or -not (Test-KmcVerdictNone $loader 'errors') -or !(Test-KmcVerdictTrue $loader 'observations.capturedInNativeProcess'))) { $wrong.Add('runtime-loader-inventory.json does not say that it was taken whole, inside the game') }
        if ($claimed -ceq 'PASS' -and $Selection -cin 'plan/own-save','plan/lion-keep','plan/mark-save','plan/peace-mark','plan/partner-cover','plan/cotw-charge','cavalier-own-cold','cavalier-mammoth-save','cavalier-mammoth-cold') {
            try { $outcome.inventory = Get-KmcVerdictOwnInventory $loader $Candidate (Test-KmcVerdictMinimalOwn $run) $ValidatorTest }
            catch { $wrong.Add('OWN loader inventory refused: ' + $_.Exception.Message) }
        }
        if ($Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark' -or ($Selection -ceq 'cavalier-own-cold' -and $run -cmatch '^cav08-(lion|mark|peace)-cold-')) {
            try {
                if ($Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark') {
                    $foundation = Get-KmcVerdictLionManual $request.cavalierCold.manual $root 'Manual_1_KMC_CAV.zks'
                    $expected = if (Test-KmcVerdictMinimalOwn $run) { '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a/568520' }
                                else { 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba/573828' }
                    if ($root.savedGames.Count -ne 2 -or $foundation -cne $expected) { throw 'Wrong retained Lion foundation or leaf count.' }
                    $manual = $game.cavalierIsolatedCold.combatFixture.checkpoint.manual
                } else {
                    if ($root.savedGames.Count -ne 1) { throw 'Wrong Lion reload leaf count.' }
                    $manual = $request.cavalierCold.manual
                }
                $outcome.lionManual = Get-KmcVerdictLionManual $manual $root
            } catch { $wrong.Add('Lion custody refused: ' + $_.Exception.Message) }
        }
        $display = $doc['cavalier-display-start.json']; if ($null -ne $display -and ((Read-KmcVerdict $display 'scenario') -cne (Read-KmcVerdict $request 'scenario') -or (Read-KmcVerdict $display 'commit') -cne $Candidate.commit -or (Read-KmcVerdict $display 'dll') -cne $Candidate.dllSha256)) { $wrong.Add('cavalier-display-start.json is of another scenario or build') }
        if ($observed -and 'observer-result.json' -cin $names) { $saw = Read-KmcVerdictJson (Join-Path $folder 'observer-result.json'); if ((Read-KmcVerdict $saw 'runId') -cne $run -or (Read-KmcVerdict $saw 'transactionToken') -cne $token -or [string](Read-KmcVerdict $saw 'processId') -cne $process -or (Read-KmcVerdict $saw 'status') -cne 'PASS' -or -not (Test-KmcVerdictNone $saw 'errors')) { $wrong.Add('observer-result.json is not a pass of this run') } }
        if ('launcher-failure.json' -cin $names -or @(Read-KmcVerdictList $orchestration 'launcherErrors').Count -ne 0) { $wrong.Add('its launcher recorded a failure') }
        if ((Read-KmcVerdict $sum 'startupSmokeScenario') -cne (Read-KmcVerdict $request 'scenario')) { $wrong.Add('its combined receipt is of another scenario') }
        if ((Read-KmcVerdict $staging 'stagingMode') -cne $(if ($observed) { 'live-clone-minus-kmc-plus-observer' } elseif ($Selection -ceq 'cavalier-public-base' -or (Test-KmcVerdictMinimalOwn $Run)) { 'base-game-only-kmc' } else { 'live-clone-plus-kmc-overlay' })) { $wrong.Add('its staging receipt is of another way of staging') }
        $admission = $doc['base-game-isolation-admission.json']; $isolation = $doc['base-game-isolation-result.json']; $depends = [string](Read-KmcVerdict $isolation 'dependencyDigest')
        if (Test-KmcVerdictMinimalOwn $run) {
            foreach ($record in $admission,$isolation,$staging) {
                if ($null -ne $record -and $record.PSObject.Properties['retainedDependencies']) { $wrong.Add('minimal OWN cannot retain dependencies') }
            }
        }
        if ($null -ne $admission -and ((Read-KmcVerdict $admission 'runId') -cne $run -or (Read-KmcVerdict $admission 'transactionToken') -cne $token -or (Read-KmcVerdict $admission 'stagingMode') -cne 'base-game-only-kmc' -or $depends -ceq '' -or [string](Read-KmcVerdict $admission 'dependencies.dependencyDigest') -cne $depends)) { $wrong.Add('base-game-isolation-admission.json is not of this run and its result') }
        if ($null -ne $isolation -and ((Read-KmcVerdict $isolation 'runId') -cne $run -or (Read-KmcVerdict $isolation 'stagingMode') -cne 'base-game-only-kmc' -or
            [string](Read-KmcVerdict $isolation 'runtimeLoaderInventorySha256') -cne (& $of 'runtime-loader-inventory.json') -or [string](Read-KmcVerdict $isolation 'transactionStateSha256') -cne [string]$actual.stagingSha256 -or
            @('stageVerified','dependenciesUnchanged','processExited','modsRestored','saveProtectionPassed','gameReportedPass','nativeInventoryObserved','nativeCompatibilityQualified' | Where-Object { !(Test-KmcVerdictTrue $isolation $_) }).Count -ne 0)) { $wrong.Add('base-game-isolation-result.json does not prove the minimal installation of this run') }
    }
    # Once the game had a process, the launcher has its display proof. Only the old Paladin scenario has no declared run IDs, and so none.
    $attributed = -not (Test-KmcVerdictBlank (Read-KmcVerdict $orchestration 'kingmakerProcessId')); if ($claimed -ceq 'PASS' -and -not $attributed) { $wrong.Add('its orchestration names no process of the game') }
    if ($attributed -and (Test-KmcVerdictBlank (Read-KmcVerdict $orchestration 'cavalierDisplayReceiptSha256')) -and $Selection -cne 'cavalier-isolated-paladin') { $wrong.Add('its game started without a display proof') }
    if ($claimed -ceq 'PASS' -and ((Read-KmcVerdict $result 'status') -cne 'PASS' -or (Read-KmcVerdict $orchestration 'status') -cne 'PASS' -or (Read-KmcVerdict $game 'status') -cne 'PASS' -or -not (Test-KmcVerdictNone $game 'errors') -or -not (Test-KmcVerdictNone $result 'errors'))) { $wrong.Add('its records hold a failure, or do not say that they hold none') }
    return $outcome
}

# ---- One step of the play sheet. A person's session is no run: it has its own name, and it counts only inside a guarded session that kept every
# save of the player's out of reach, with that session's own launch, evidence and restoration. The contract names the tool; today there is none.
function Test-KmcVerdictPlay($Attempt, [string]$Selection, $Candidate, [string]$LabRoot, [bool]$ValidatorTest, $Launches, $Guard) {
    $outcome = New-KmcVerdictCheck; $wrong = $outcome.wrong
    $claimed = [string](Read-KmcVerdict $Attempt 'result'); $path = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $Attempt 'record'))
    if (Test-KmcVerdictBlank $Guard) { $wrong.Add('no guarded manual session exists, and outside one nothing a person played on the candidate counts'); return $outcome }
    if ([string](Read-KmcVerdict $Attempt 'session') -cnotmatch '^play-[a-z0-9][a-z0-9-]{2,60}$') { $wrong.Add('it names no session of its own') }
    if ($claimed -cnotin @('PASS','FAIL')) { $wrong.Add('its result is neither PASS nor FAIL') }
    if ($claimed -ceq 'FAIL' -and (Test-KmcVerdictBlank (Read-KmcVerdict $Attempt 'cause'))) { $wrong.Add('a failed attempt needs its cause') }
    $run = Read-KmcVerdict $Attempt 'guard'
    if ($null -eq $run) { $wrong.Add('it names no guarded session'); return $outcome }
    $check = Test-KmcVerdictRun $run ([string]$Guard) $Candidate $LabRoot $ValidatorTest $Launches
    foreach ($text in $check.wrong) { $wrong.Add('its guarded session: ' + $text) }; foreach ($text in $check.pending) { $outcome.pending.Add($text) }
    if ((Read-KmcVerdict $run 'result') -cne 'PASS') { $wrong.Add('its guarded session did not end in order') }
    $outcome.started = $check.started
    if ([string]::IsNullOrEmpty($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)) { $wrong.Add('its play record is missing'); return $outcome }
    if (-not (Test-KmcVerdictFile $path (Read-KmcVerdict $Attempt 'recordSha256'))) { $wrong.Add('its play record is not the one the ledger hashed') }
    $record = Read-KmcVerdictJson $path
    if (($null -ne $record.PSObject.Properties['synthetic']) -ne $ValidatorTest) { $wrong.Add('a synthetic play record and a real one were exchanged') }
    if ((Read-KmcVerdict $record 'schema') -cne 'kmc-cavalier-play-2' -or ('manual/' + [string](Read-KmcVerdict $record 'step')) -cne $Selection) { $wrong.Add('its play record is of another step') }
    if ((Read-KmcVerdict $record 'session') -cne (Read-KmcVerdict $Attempt 'session') -or (Read-KmcVerdict $record 'guardRunId') -cne (Read-KmcVerdict $run 'runId')) { $wrong.Add('its play record is of another session') }
    if ((Read-KmcVerdict $record 'dllSha256') -cne $Candidate.dllSha256 -or (Read-KmcVerdict $record 'packageSha256') -cne $Candidate.packageSha256) { $wrong.Add('it was played on another build than the candidate') }
    foreach ($name in @('player','mode','save')) { if (Test-KmcVerdictBlank (Read-KmcVerdict $record $name)) { $wrong.Add('its play record leaves out "' + $name + '"') } }
    $seen = @(Read-KmcVerdictList $record 'observations')
    if (@(Read-KmcVerdictList $record 'mods').Count -eq 0 -or $seen.Count -eq 0 -or @($seen | Where-Object { $row = $_; @('name','expected','seen' | Where-Object { Test-KmcVerdictBlank (Read-KmcVerdict $row $_) }).Count -ne 0 -or (Read-KmcVerdict $row 'result') -cnotin @('PASS','FAIL') }).Count -ne 0) { $wrong.Add('its play record names no mods, or an observation without what was expected, seen and judged') }
    if ($claimed -cne $(if (@($seen | Where-Object { (Read-KmcVerdict $_ 'result') -cne 'PASS' }).Count -eq 0) { 'PASS' } else { 'FAIL' })) { $wrong.Add('the player''s observations do not give ' + $claimed) }
    $outcome | Add-Member -NotePropertyName shown -NotePropertyValue @($seen | Where-Object { (Read-KmcVerdict $_ 'result') -ceq 'PASS' } | ForEach-Object { [string]$_.name })
    return $outcome
}

# ---- The candidate: one commit whose only change is the public switch, on the reviewed source, and the package built from it.
function Read-KmcVerdictPackage($Given, [string]$LabRoot, [string]$What, $Refusals) {
    $manifestPath = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $Given 'packageManifest'))
    if (-not (Test-KmcVerdictFile $manifestPath (Read-KmcVerdict $Given 'packageManifestSha256'))) { $Refusals.Add('The ' + $What + ' manifest is missing or is not the one the ledger hashed.'); return $null }
    $manifest = Read-KmcVerdictJson $manifestPath; $package = Join-Path (Split-Path -Parent $manifestPath) ([string](Read-KmcVerdict $manifest 'packagePath') -split '[\\/]')[-1]
    if ((Read-KmcVerdict $manifest 'packageSha256') -cne (Read-KmcVerdict $Given 'packageSha256') -or -not (Test-KmcVerdictFile $package (Read-KmcVerdict $Given 'packageSha256'))) { $Refusals.Add('The ' + $What + ' itself is missing or has other bytes.'); return $null }
    # The archive's own files, opened and hashed: exactly the ones its manifest lists.
    $mod = if ($What -ceq 'observer package') { 'KmcRemovalObserver' } else { 'KingmakerMountedCombat' }
    $dllPath = "$mod/$mod.dll"
    $allowed = @("$mod/Info.json", $dllPath) + $(if ($mod -ceq 'KingmakerMountedCombat') { @("$mod/OPEN-GAME-LICENSE.txt") } else { @() })
    $invalid = 'The ' + $What + ' does not hold the files its manifest lists.'
    foreach ($flag in 'worktreeClean','qualificationEligible') {
        $value = Read-KmcVerdict $manifest $flag
        if ($value -isnot [bool] -or !$value) { $Refusals.Add('The ' + $What + ' was not built clean from the candidate.'); return $null }
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem; $inside = @{}; $length = $null
    try {
        $zip = [IO.Compression.ZipFile]::OpenRead($package)
        try {
            foreach ($entry in $zip.Entries) {
                $name = $entry.FullName.Replace('\','/')
                if ($name -cnotin $allowed -or $inside.ContainsKey($name)) { $Refusals.Add($invalid); return $null }
                $stream = $entry.Open(); $copy = New-Object IO.MemoryStream
                try {
                    $stream.CopyTo($copy)
                    $inside[$name] = Get-KmcVerdictHash $copy.ToArray()
                    if ($name -ceq $dllPath) { $length = $copy.Length }
                } finally { $copy.Dispose(); $stream.Dispose() }
            }
        } finally { $zip.Dispose() }
    } catch { $Refusals.Add('The ' + $What + ' is no archive.'); return $null }
    $rows = @(Read-KmcVerdictList $manifest 'entries')
    if ($rows.Count -ne $allowed.Count -or $inside.Count -ne $allowed.Count -or
        $inside[$dllPath] -cne (Read-KmcVerdict $manifest 'dllSha256')) { $Refusals.Add($invalid); return $null }
    foreach ($name in $allowed) {
        $match = @($rows | Where-Object { (Read-KmcVerdict $_ 'path') -ceq $name })
        if ($match.Count -ne 1 -or $inside[$name] -cne (Read-KmcVerdict $match[0] 'sha256')) { $Refusals.Add($invalid); return $null }
    }
    return [pscustomobject]@{ manifest = $manifest; path = $package; inside = $inside; dllLength = $length }
}
function Read-KmcVerdictCandidate($Ledger, [string]$LabRoot, [string]$RepoRoot, $Refusals, $Gaps) {
    $given = Read-KmcVerdict $Ledger 'candidate'; $state = [string](Read-KmcVerdict $given 'state')
    if ($state -ceq 'not frozen') { $Gaps.Add('The candidate is not frozen. Next: name its commit, tree, DLL and package.'); return $null }
    if ($state -cne 'frozen') { $Refusals.Add('The candidate is neither frozen nor declared as not frozen.'); return $null }
    $before = $Refusals.Count
    foreach ($name in @('commit','tree','reviewedCommit')) { if ([string](Read-KmcVerdict $given $name) -cnotmatch '^[0-9a-f]{40}$') { $Refusals.Add('The candidate has no ' + $name + '.') } }
    foreach ($name in @('dllSha256','packageSha256','packageManifestSha256')) { if ([string](Read-KmcVerdict $given $name) -cnotmatch '^[0-9a-f]{64}$') { $Refusals.Add('The candidate has no ' + $name + '.') } }
    if (Test-KmcVerdictBlank (Read-KmcVerdict $given 'dllMvid')) { $Refusals.Add('The candidate has no dllMvid.') }
    if ($Refusals.Count -ne $before) { return $null }
    $commit = [string]$given.commit; $reviewed = [string]$given.reviewedCommit
    $tree = Invoke-KmcVerdictGit $RepoRoot @('rev-parse','--verify','--quiet',($commit + '^{tree}'))
    if ($tree.code -ne 0 -or $tree.lines[0] -cne [string]$given.tree) { $Refusals.Add('The candidate''s source tree is not the one of its commit.') }
    # The one line and nothing else, as Assert-KmcPublicCandidate asks before a public run.
    $parents = Invoke-KmcVerdictGit $RepoRoot @('rev-list','--parents','-n','1',$commit)
    $changed = @((Invoke-KmcVerdictGit $RepoRoot @('diff','--no-ext-diff','--no-textconv','--no-renames','--raw',$reviewed,$commit)).lines)
    $lines = @((Invoke-KmcVerdictGit $RepoRoot @('diff','--no-ext-diff','--no-textconv','--no-renames','-U0',$reviewed,$commit)).lines | Where-Object { $_ -cmatch '^[-+]' -and $_ -cnotmatch '^(--- a/|\+\+\+ b/)' } | ForEach-Object { $_.TrimEnd("`r") })
    if ($parents.code -ne 0 -or $parents.lines[0] -cne ($commit + ' ' + $reviewed) -or $changed.Count -ne 1 -or $changed[0] -cnotmatch ('^:100644 100644 [0-9a-f]+ [0-9a-f]+ M\t' + [regex]::Escape($KmcVerdictSwitchFile) + '$') -or
        $lines.Count -ne 2 -or $lines[0] -cne ('-' + ($KmcVerdictSwitchLine -f 'false')) -or $lines[1] -cne ('+' + ($KmcVerdictSwitchLine -f 'true'))) { $Refusals.Add('The candidate is not the reviewed source with the public switch and nothing else.') }
    $alias = 'codex/mounted-combat-cavalier-sprint08-' + $commit.Substring(0,8)
    $package = Read-KmcVerdictPackage $given $LabRoot 'package' $Refusals; $packagedAt = ConvertTo-KmcVerdictTime (Read-KmcVerdict $package 'manifest.generatedAtUtc')
    if ($null -ne $package) {
        if ((Read-KmcVerdict $package.manifest 'branch') -cne $alias) { $Refusals.Add('The package has no matching candidate branch.') }
        $other = @(@('commit','dllSha256','dllMvid') | Where-Object { [string](Read-KmcVerdict $package.manifest $_) -cne [string](Read-KmcVerdict $given $_) })
        if ($other.Count -ne 0 -or $package.inside[$KmcVerdictDllEntry] -cne [string]$given.dllSha256 -or (Read-KmcVerdict $package.manifest 'worktreeClean') -ne $true -or (Read-KmcVerdict $package.manifest 'qualificationEligible') -ne $true -or $null -eq $packagedAt) { $Refusals.Add('The package was not built clean from the candidate.') }
    }
    $observer = Read-KmcVerdict $given 'observer'; $observerSha256 = $null
    if ($null -ne $observer) { $other = Read-KmcVerdictPackage $observer $LabRoot 'observer package' $Refusals; if ($null -ne $other) { if ((Read-KmcVerdict $other.manifest 'commit') -cne $commit) { $Refusals.Add('The observer package is of another commit.') } elseif ((Read-KmcVerdict $other.manifest 'branch') -cne $alias) { $Refusals.Add('The observer package has no matching candidate branch.') } else { $observerSha256 = [string]$observer.packageSha256 } } }
    if ($Refusals.Count -ne $before) { return $null }
    $plans = Invoke-KmcVerdictGit $RepoRoot @('show',($commit + ':scripts/runtime/cavalier-plans/manifest.json'))
    return [pscustomobject]@{ commit = $commit; reviewed = $reviewed; branch = $alias; dllSha256 = [string]$given.dllSha256; dllMvid = [string]$given.dllMvid; packageSha256 = [string]$given.packageSha256; packagePath = $package.path; dllLength = $package.dllLength; observerSha256 = $observerSha256; packagedAt = $packagedAt
        plans = @(if ($plans.code -eq 0) { Read-KmcVerdictList ($plans.lines -join "`n" | ConvertFrom-Json) 'plans' }) }
}

# ---- The frozen readers. The candidate's source is checked out once, two folders below the lab, where its readers expect to be, and one process of
# its own asks them about all runs that claim a pass. Returns the answers by run key; a run without an accepting answer shows nothing.
function Read-KmcVerdictAnswers($Asks, $Candidate, [string]$LabRoot, [string]$RepoRoot, [string]$ContractPath) {
    $open = @($Asks | Where-Object { -not $script:KmcVerdictAnswers.ContainsKey($_.key) })
    if ($open.Count -eq 0) { return }
    $name = $LabRoot + '|' + $Candidate.commit
    if (-not $script:KmcVerdictSources.ContainsKey($name)) {
        $source = Join-Path $LabRoot ('analysis-cache\cavalier-verdict-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)); $script:KmcVerdictSources[$name] = $source
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $source)); $ErrorActionPreference = 'Continue'
        $null = & git clone --quiet --shared --no-checkout -c core.longpaths=true $RepoRoot $source 2>&1; $cloned = $LASTEXITCODE; $null = & git -C $source -c advice.detachedHead=false checkout --quiet --detach $Candidate.commit 2>&1; $taken = $LASTEXITCODE; $ErrorActionPreference = 'Stop'
        if ($cloned -ne 0 -or $taken -ne 0) { throw 'The candidate''s source could not be checked out for its own readers.' }
    }
    # Every time: the commit, and not one file changed, missing or added.
    $source = $script:KmcVerdictSources[$name]; $head = Invoke-KmcVerdictGit $source @('rev-parse','HEAD'); $changed = Invoke-KmcVerdictGit $source @('status','--porcelain','--untracked-files=all','--ignored')
    if ($head.code -ne 0 -or $head.lines -cnotcontains $Candidate.commit -or $changed.code -ne 0 -or $changed.lines.Count -ne 0) { throw 'The checkout of the candidate''s readers is not the candidate''s source.' }
     $ask = $source + '-ask.json'; $answer = $source + '-answer.json'
    [IO.File]::WriteAllText($ask, (ConvertTo-Json -InputObject ([ordered]@{ packagePath = $Candidate.packagePath; runs = @($open | ForEach-Object { [ordered]@{ runId = $_.runId; key = $_.key } }) }) -Depth 4))
    try {
        $saved = $env:PSModulePath; $env:PSModulePath = $null; $ErrorActionPreference = 'Continue'
        $said = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $KmcVerdictReaderPath -Source $source -LabRoot $LabRoot -ContractPath $ContractPath -AskPath $ask -AnswerPath $answer 2>&1 | ForEach-Object { [string]$_ })
        $ErrorActionPreference = 'Stop'; $env:PSModulePath = $saved
        if (-not (Test-Path -LiteralPath $answer)) { throw ('The candidate''s readers could not be asked: ' + (@($said | Select-Object -Last 3) -join ' ')) }
        foreach ($row in @((Read-KmcVerdictJson $answer).answers)) { $script:KmcVerdictAnswers[[string]$row.key] = $row }
    } finally { $env:PSModulePath = $saved; foreach ($path in @($ask, $answer)) { if (Test-Path -LiteralPath $path) { [IO.File]::Delete($path) } } }
}
function Clear-KmcVerdictSources {
    foreach ($path in @($script:KmcVerdictSources.Values)) { if (Test-Path -LiteralPath $path) { Get-ChildItem -LiteralPath $path -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $path -Recurse -Force } }
    $script:KmcVerdictSources = @{}
}
# Whether the plan of a way has what the point asks for: the case by name, an actor of that path and order (also one it retrains into), the mode.
# Commit, point and way are fixed, so the answer is too.
function Test-KmcVerdictWay($Point, $Way, [string]$Commit, [string]$RepoRoot) {
    $selection = [string]@($Way)[0]; if ($selection -cnotlike 'plan/*') { return '' }
    $key = 'way|' + (@($RepoRoot, $Commit, $Point.path, $Point.order, $Point.mode) + @($Way) -join '|'); if (-not $script:KmcVerdictFacts.ContainsKey($key)) { $script:KmcVerdictFacts[$key] = Measure-KmcVerdictWay $Point $Way $selection $Commit $RepoRoot }
    return $script:KmcVerdictFacts[$key]
}
function Measure-KmcVerdictWay($Point, $Way, [string]$Selection, [string]$Commit, [string]$RepoRoot) {
    $text = Get-KmcVerdictFact $RepoRoot @('show',($Commit + ':scripts/runtime/cavalier-plans/' + $selection.Substring(5) + '.json'))
    if ($text.code -ne 0) { return $Commit.Substring(0, 8) + ' has no ' + $selection }
    return (Test-KmcVerdictPlan $Point $Way ($text.lines -join "`n" | ConvertFrom-Json))
}
function Test-KmcVerdictPlan($Point, $Way, $Plan) {
    $selection = [string]@($Way)[0]; $cases = @(Read-KmcVerdictList $plan 'cases'); $steps = @(Read-KmcVerdictList $plan 'steps')
    foreach ($name in @(@($Way) | Select-Object -Skip 1 | Where-Object { $_ -clike 'case *' })) { if ($name.Substring(5) -cnotin $cases) { return $selection + ' has no such case: ' + $name.Substring(5) } }
    $builds = @($plan.actors.PSObject.Properties | ForEach-Object { $_.Value }) + @($steps | Where-Object { (Read-KmcVerdict $_ 'do') -ceq 'retrain' -and (Read-KmcVerdict $_ 'class') -ceq 'Cavalier' })
    $fits = @($builds | Where-Object { $order = [string](Read-KmcVerdict $_ 'order'); $path = $(if ((Read-KmcVerdict $_ 'archetype') -ceq 'Archetype.Gendarme') { 'Gendarme' } else { 'base' })
        ($Point.path -ceq '-' -or $Point.path -ceq $path) -and ($Point.order -ceq '-' -or $Point.order -ceq $order -or ([string]$Point.order -clike '!*' -and $Point.order -cne ('!' + $order))) })
    if ($fits.Count -eq 0) { return $selection + ' has no ' + $Point.path + ' ' + $Point.order }
    if ($Point.mode -cne '-' -and @($steps | Where-Object { (Read-KmcVerdict $_ 'do') -ceq 'mode' -and (Read-KmcVerdict $_ 'turnBased') -eq ($Point.mode -ceq 'TB') }).Count -eq 0) { return $selection + ' is not played in this mode' }
    return ''
}

# ---- One Candidate gate, whole: a single invocation of the tier, admitted, with every step it selected passed, closed, and its DLL and commit.
function Read-KmcVerdictGate([string]$Text, $Candidate, [string]$LabRoot, [switch]$Supplement) {
    $rows = @($Text -split "`r?`n" | Where-Object { $_ -ne '' }); $place = { param($Pattern) @(for ($i = 0; $i -lt $rows.Count; $i++) { if ($rows[$i] -cmatch $Pattern) { $i } }) }
    $admitted = @(& $place '^Workflow budget: admitted '); $closed = @(& $place '^Workflow budget: completed '); $tier = @(& $place '^TIER '); $dll = @(& $place '^DLL='); $exit = @(& $place '^GATE-EXIT=')
    if ($admitted.Count -ne 1 -or $closed.Count -ne 1 -or $tier.Count -ne 1 -or $dll.Count -ne 1 -or $exit.Count -ne 1 -or $exit[0] -ne $rows.Count - 1 -or -not ($admitted[0] -lt $closed[0] -and $closed[0] -lt $tier[0] -and $tier[0] -lt $dll[0] -and $dll[0] -lt $exit[0])) { return [pscustomobject]@{ wrong = 'is not one whole invocation of the gate'; focused = @() } }
    if ($rows[$admitted[0]] -cnotmatch '^Workflow budget: admitted tier "((?:Candidate|Fast): (.+))" as ([^ ;]+);') { return [pscustomobject]@{ wrong = 'is not a Candidate gate'; focused = @() } }
    $selection = $Matches[1]; $steps = @($Matches[2] -split ', '); $entryId = $Matches[3]; $wrong = ''
    $isCandidate = $selection.StartsWith('Candidate: ', [StringComparison]::Ordinal)
    $tierName = if ($isCandidate) { 'CANDIDATE' } else { 'FAST' }
    $required = @('build','FAST components','FAST Validate-Source.ps1')
    if ($isCandidate) {
        $required += @('CANDIDATE Test-Harness.ps1','CANDIDATE Test-PairedActivationContracts.ps1','CANDIDATE Test-RuntimeArtifactManifestContract.ps1','CANDIDATE assembly Kingmaker')
    } elseif (-not $Supplement) { return [pscustomobject]@{ wrong = 'is not a Candidate gate'; focused = @() } }
    if (@($required | Where-Object { $_ -cnotin $steps }).Count -or @($steps | Group-Object | Where-Object Count -gt 1).Count) {
        return [pscustomobject]@{ wrong = 'lacks a required build, built-in check or Kingmaker target, or repeats a step'; focused = @() }
    }
    $passed = @(foreach ($index in (& $place '^PASS (build|reuse check|FAST |FOCUSED |CANDIDATE )')) { if ($index -gt $admitted[0] -and $index -lt $closed[0]) { $rows[$index].Substring(5) -creplace ' \([0-9.]+s\)$', '' } })
    if ((@($passed | Sort-Object) -join '|') -cne (@($steps | Sort-Object) -join '|') -or $rows[$tier[0]] -cnotmatch ('^TIER ' + $tierName + ' PASS=' + $steps.Count + ' FAIL=0 ') -or @(& $place '^FAIL').Count -ne 0) { $wrong = 'does not show every selected step passed' }
    elseif ($rows[$closed[0]] -cnotlike ('Workflow budget: completed ' + $entryId + ';*')) { $wrong = 'closes another invocation' }
    elseif ($rows[$exit[0]] -cnotmatch ('^GATE-EXIT=0 .*HEAD=' + $Candidate.commit + '$') -or $rows[$dll[0]] -cnotmatch ('^DLL=' + $Candidate.dllSha256.ToUpperInvariant() + ' ')) { $wrong = 'is not a passed Candidate gate of this commit and DLL' }
    else {
        $budget = Join-Path $LabRoot ('runtime-state\workflow-budgets\' + ($entryId -split ':')[0] + '.json')
        $entry = @(if (Test-Path -LiteralPath $budget) { Read-KmcVerdictList (Read-KmcVerdictJson $budget) 'entries' | Where-Object { (Read-KmcVerdict $_ 'entryId') -ceq $entryId -and (Read-KmcVerdict $_ 'kind') -ceq 'tier' } })
        if ($entry.Count -ne 1 -or (Read-KmcVerdict $entry[0] 'status') -cne 'completed' -or (Read-KmcVerdict $entry[0] 'selection') -cne $selection) { $wrong = 'has no completed entry in its workflow budget' }
    }
    return [pscustomobject]@{ wrong = $wrong; entryId = $entryId; focused = @($steps | Where-Object { $_ -clike 'FOCUSED *' } | ForEach-Object { $_.Substring(8) }) }
}

# ---- A preserved disposition. A reviewer's folder: his text with "VERDICT <subject>: ACCEPT", for that subject whole, and the record of the commit he
# was given. A verdict on a part of it ("08B BATCH 1") is not one on the subject.
function Read-KmcVerdictFinalAnswer([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return }
    $key = 'messages|' + (Get-KmcVerdictSha256 $Path)
    if (-not $script:KmcVerdictFacts.ContainsKey($key)) {
        $answer = $null; $done = $false; $started = $false; $thread = $false
        try {
            foreach ($line in [IO.File]::ReadAllLines($Path, [Text.UTF8Encoding]::new($false, $true))) {
                $event = ConvertFrom-Json -InputObject $line -ErrorAction Stop
                if ($done -or -not $line.TrimStart().StartsWith('{') -or $event -is [array] -or $event.type -isnot [string] -or
                    $event.type -cnotin 'thread.started','turn.started','item.started','item.updated','item.completed','turn.completed') { return }
                if ($event.type -clike 'item.*' -and ($event.item -is [array] -or $event.item.type -isnot [string] -or
                    $event.item.type -cnotin 'command_execution','tool_call','agent_message','reasoning','todo_list','mcp_tool_call','web_search','file_change')) { return }
                if (-not $started -and $event.type -cnotin 'thread.started','turn.started') { return }
                if ($event.type -ceq 'thread.started') { if ($started -or $thread) { return }; $thread = $true }
                if ($event.type -ceq 'turn.started') { if ($started) { return }; $started = $true }
                # The CLI distinguishes progress messages from the final answer. Even an
                # exact copy of the receipt in commentary cannot speak for the reviewer.
                if ($null -ne $answer -and $event.type -cne 'turn.completed') { return }
                if ($event.type -clike 'item.*' -and $event.item.type -ceq 'agent_message') {
                    if ($event.type -cne 'item.completed' -or $event.item.phase -isnot [string] -or
                        $event.item.phase -cnotin 'commentary','final_answer' -or $event.item.text -isnot [string]) { return }
                    if ($event.item.phase -ceq 'final_answer') { $answer = $event.item.text }
                }
                if ($event.type -ceq 'turn.completed') { $done = $true }
            }
        } catch { return }
        if (-not $started -or -not $done -or $answer -isnot [string]) { return }
        $script:KmcVerdictFacts[$key] = $answer
    }
    return $script:KmcVerdictFacts[$key]
}
function Test-KmcVerdictDisposition([string]$Text, [string]$Subject, [hashtable]$All = @{}) {
    # New decisions are a complete machine-readable answer. Keep rationale in the companion
    # review notes. Never scan arbitrary prose for a token that happens to look like acceptance.
    $lines = $Text -split '\n'
    if ($lines[0] -cne '## VERDICT') { return $false }
    $decisions = @{}
    foreach ($line in @($lines | Select-Object -Skip 1)) {
        if ($line -ceq '') { continue }
        $plain = $line.TrimEnd()
        if ($plain -cmatch '^\*\*(.+)\*\*$') { $plain = $Matches[1] }
        if ($plain -cnotmatch '^VERDICT (0[1-8][ABC]|PLANS 0[567]|OWN|BREADTH|COMBINED): (ACCEPT(?: WITH FINDINGS)?|CHANGES REQUIRED|HOLD)$') { return $false }
        if ($decisions.ContainsKey($Matches[1])) { return $false }
        $decisions[$Matches[1]] = $Matches[2]
    }
    foreach ($key in $decisions.Keys) { $All[$key] = $decisions[$key] -cin 'ACCEPT','ACCEPT WITH FINDINGS' }
    return $All[$Subject] -eq $true
}
function Test-KmcVerdictHistoricalReceipt($Receipt, [string]$Subject) {
    # Legacy free-form reports were individually inspected. Bind only that subject on that
    # snapshot to both immutable files. Always verify the reviewer event stream as well.
    if ($null -eq $script:KmcHistoricalReviews) { $script:KmcHistoricalReviews = @((Get-KmcVerdictContract).acceptedHistory) }
    foreach ($pin in $script:KmcHistoricalReviews) {
        if ($pin.subject -ceq $Subject -and $pin.commit -ceq (Read-KmcVerdict $Receipt 'commit') -and
            $pin.reviewSha256 -ceq (Read-KmcVerdict $Receipt 'reviewSha256') -and $pin.runSha256 -ceq (Read-KmcVerdict $Receipt 'runSha256')) { return $true }
    }
    return $false
}
$script:KmcHistoricalReviews = $null
function Test-KmcVerdictReceipt($Receipt, [string]$Subject, [string]$LabRoot, [hashtable]$Seen = @{}) {
    $commit = [string](Read-KmcVerdict $Receipt 'commit'); $folder = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $Receipt 'receipt'))
    if ($commit -cnotmatch '^[0-9a-f]{40}$') { return 'an acceptance needs its commit' }
    if ([string]::IsNullOrEmpty($folder) -or -not (Test-KmcVerdictFile (Join-Path $folder 'review.md') (Read-KmcVerdict $Receipt 'reviewSha256')) -or -not (Test-KmcVerdictFile (Join-Path $folder 'run.json') (Read-KmcVerdict $Receipt 'runSha256'))) { return 'its receipt is missing or is not the one the ledger hashed' }
    $run = Read-KmcVerdictJson (Join-Path $folder 'run.json')
    # A one-element JSON array would otherwise be unwrapped by the pipeline.
    if (![IO.File]::ReadAllText((Join-Path $folder 'run.json')).TrimStart().StartsWith('{')) { return 'its receipt has ambiguous fields' }
    $types = @{candidate=[string]; snapshotHead=[string]; snapshotDirtyEntries=[int]; exit=[int]; resultPresent=[bool]}
    foreach ($key in $types.Keys) {
        $member = $run.PSObject.Properties[$key]
        if ($null -eq $member -or $member.Name -cne $key -or $member.Value -isnot $types[$key]) { return 'its receipt has ambiguous fields' }
    }
    if ($run.candidate -cne $commit -or $run.snapshotHead -cne $commit -or $run.snapshotDirtyEntries -ne 0 -or !$run.resultPresent) { return 'its receipt is of another commit' }
    if ($run.exit -ne 0) { return 'its receipt does not say that the review ended in order' }
    $report = [IO.File]::ReadAllText((Join-Path $folder 'review.md')).Replace([Environment]::NewLine, [string][char]10).TrimEnd([char]10)
    $answer = Read-KmcVerdictFinalAnswer (Join-Path $folder 'events.jsonl')
    if ($null -eq $answer -or $answer.Replace([Environment]::NewLine, [string][char]10).TrimEnd([char]10) -cne $report) { return 'its receipt differs from the final reviewer message' }
    $all = @{}
    if (-not (Test-KmcVerdictDisposition $report $Subject $all)) {
        if (-not (Test-KmcVerdictHistoricalReceipt $Receipt $Subject)) { return 'its receipt does not accept ' + $Subject }
        $all = @{ $Subject = $true }
    }
    # Include every explicit decision in each cited report, even those used to substantiate a
    # different child or issue. Different commits can legitimately have different decisions.
    foreach ($name in $all.Keys) {
        $key = $commit + '|' + $name
        if ($Seen.ContainsKey($key) -and $Seen[$key] -ne $all[$name]) { return 'contradictory decisions for ' + $name + ' at ' + $commit }
        $Seen[$key] = $all[$name]
    }
    return ''
}
# A child of Sprints 01 to 03 was accepted by the merge with which the owner took it into main. The contract names that merge and that commit for
# that child, so the merge of one child never speaks for another.
function Test-KmcVerdictReview($Review, [string]$Child, $Contract, [string]$LabRoot, [string]$RepoRoot, [hashtable]$Seen = @{}) {
    $pinned = Read-KmcVerdict $Contract ('merges.' + $Child)
    if ($null -eq $pinned) { return $(if (Test-KmcVerdictBlank (Read-KmcVerdict $Review 'merge')) { Test-KmcVerdictReceipt $Review $Child $LabRoot $Seen } else { 'a merge is no acceptance of it; it needs its own review' }) }
    $commit = [string]$pinned.commit; $merge = [string]$pinned.merge
    if ([string](Read-KmcVerdict $Review 'commit') -cne $commit -or [string](Read-KmcVerdict $Review 'merge') -cne $merge) { return 'its merge or commit is not the one the contract names' }
    $parents = Get-KmcVerdictFact $RepoRoot @('rev-list','--parents','-n','1',$merge); $ids = @(if ($parents.code -eq 0) { $parents.lines[0] -split ' ' })
    $main = @('refs/remotes/origin/main','refs/heads/main' | ForEach-Object { $head = Get-KmcVerdictFact $RepoRoot @('rev-parse','--verify','--quiet',$_); if ($head.code -eq 0) { [string]$head.lines[0] } })
    if ($ids.Count -ne 3 -or @($main | Where-Object { Test-KmcVerdictAncestor $RepoRoot $merge $_ }).Count -eq 0 -or -not (Test-KmcVerdictAncestor $RepoRoot $commit $ids[2]) -or -not (Test-KmcVerdictOutside $RepoRoot $commit $ids[1])) { return 'its merge did not bring the reviewed commit into main' }
    return ''
}
# Why an issue is not closed yet, by the condition the contract sets for it: the named verdicts, each with its own receipt and inside the candidate,
# or a size. An issue without a condition stays open.
function Test-KmcVerdictClosure($Issue, $Rule, $Candidate, [string]$LabRoot, [string]$RepoRoot, [hashtable]$Seen = @{}) {
    $below = Read-KmcVerdict $Rule 'dllBelow'; $subjects = @(Read-KmcVerdictList $Rule 'accepts')
    if ($null -ne $below) { return $(if ($null -eq (Read-KmcVerdict $Candidate 'dllLength')) { 'no candidate shows its size' } elseif ($Candidate.dllLength -ge [long]$below) { 'the packaged DLL has ' + $Candidate.dllLength + ' bytes' } else { '' }) }
    if ($subjects.Count -eq 0) { return 'the contract sets no condition that closes it' }
    $given = @(Read-KmcVerdictList $Issue 'resolution')
    foreach ($subject in $subjects) {
        $receipt = @($given | Where-Object { [string](Read-KmcVerdict $_ 'subject') -ceq $subject }); if ($receipt.Count -ne 1) { return 'it needs the acceptance of ' + $subject }
        $bad = Test-KmcVerdictReceipt $receipt[0] $subject $LabRoot $Seen; if ($bad) { return $subject + ': ' + $bad }
        if ($null -ne $Candidate -and -not (Test-KmcVerdictAncestor $RepoRoot ([string]$receipt[0].commit) $Candidate.commit)) { return $subject + ': its accepted commit is not in the candidate' }
    }
    return ''
}

# ---- The whole ledger.
function Get-KmcVerdict($Ledger, [string]$LabRoot, [string]$RepoRoot, [switch]$ValidatorTest, [string]$ContractPath = $KmcVerdictContractPath) {
    $script:KmcVerdictLab = $null; $left = @{}; foreach ($item in @(Get-KmcVerdictInventory $LabRoot)) { if (-not $left.ContainsKey($item.run)) { $left[$item.run] = New-Object Collections.Generic.List[object] }; $left[$item.run].Add($item) }
    $script:KmcVerdictLab = $left
    try { return (Measure-KmcVerdict $Ledger $LabRoot $RepoRoot $ValidatorTest $ContractPath $left) } finally { $script:KmcVerdictLab = $null }
}
function Measure-KmcVerdict($Ledger, [string]$LabRoot, [string]$RepoRoot, [bool]$ValidatorTest, [string]$ContractPath, $Left) {
    $refusals = New-Object Collections.Generic.List[string]; $gaps = New-Object Collections.Generic.List[string]
    if ($ContractPath -cne $KmcVerdictContractPath -and -not $ValidatorTest) { throw 'Only a validator test may bring its own contract.' }
    $contract = Get-KmcVerdictContract $ContractPath; $points = @($contract.points)
    if ((Read-KmcVerdict $Ledger 'schema') -cne 'kmc-cavalier-verdict-2') { $refusals.Add('This is not a Cavalier qualification ledger of schema 2.') }
    if ((Read-KmcVerdict $Ledger 'purpose') -cne $(if ($ValidatorTest) { 'validator-test' } else { 'qualification' })) { $refusals.Add('A validator test and a qualification ledger are never exchanged.') }
    # The fields that somebody fills in.
    $texts = @(foreach ($case in @(Read-KmcVerdictList $Ledger 'cases')) { Read-KmcVerdict $case 'next'; Read-KmcVerdict $case 'blocked.reason'; foreach ($attempt in @(Read-KmcVerdictList $case 'attempts')) { Read-KmcVerdict $attempt 'cause'; Read-KmcVerdict $attempt 'guard.cause' } }) +
        @(foreach ($entry in @(Read-KmcVerdictList $Ledger 'uncovered') + @(Read-KmcVerdictList $Ledger 'earlier') + @(Read-KmcVerdictList $Ledger 'reviews') + @(Read-KmcVerdictList $Ledger 'issues')) { foreach ($name in @('reason','next','note','text','cause')) { Read-KmcVerdict $entry $name } })
    foreach ($text in @($texts | Where-Object { $null -ne $_ -and (Test-KmcVerdictUnwritten ([string]$_)) } | Sort-Object -Unique)) { $refusals.Add('The ledger still holds a text that is to be written: "' + $text + '".') }
    $candidate = Read-KmcVerdictCandidate $Ledger $LabRoot $RepoRoot $refusals $gaps; $launches = @(Read-KmcVerdictLaunches $LabRoot)
    Test-KmcVerdictBatches $launches $candidate $refusals

    # Cases: one for each selection of the contract, with every attempt on this candidate.
    $cases = @(Read-KmcVerdictList $Ledger 'cases'); $selections = @(Get-KmcVerdictSelections $contract); $state = @{}; $next = @{}; $why = @{}; $shown = @{}; $held = @{}
    $entries = New-Object Collections.Generic.List[string]; $listedRuns = New-Object Collections.Generic.List[string]; $sessions = New-Object Collections.Generic.List[string]
    if ($cases.Count -eq 0) { $refusals.Add('The ledger holds no cases.') }
    foreach ($selection in $selections) { if (@($cases | Where-Object { [string](Read-KmcVerdict $_ 'selection') -ceq $selection }).Count -ne 1) { $refusals.Add('The ledger does not have exactly one case ' + $selection + '.') } }
    foreach ($case in $cases) {
        $selection = [string](Read-KmcVerdict $case 'selection')
        if ($selection -cnotin $selections) { $refusals.Add('The contract knows no selection "' + $selection + '".'); continue }
        $held[$selection] = @(foreach ($attempt in @(Read-KmcVerdictList $case 'attempts')) {
            $manual = $selection -clike 'manual/*'; $claimed = [string](Read-KmcVerdict $attempt 'result'); $native = $(if ($manual) { Read-KmcVerdict $attempt 'guard' } else { $attempt }); $run = [string](Read-KmcVerdict $native 'runId'); $sound = $true
            $name = $selection + ', ' + $(if ($manual) { [string](Read-KmcVerdict $attempt 'session') } else { $run }) + ': '
            if ($manual) { if ([string](Read-KmcVerdict $attempt 'session') -cin $sessions) { $refusals.Add($name + 'one session is listed twice.'); $sound = $false }; $sessions.Add([string](Read-KmcVerdict $attempt 'session')) }
            if ($null -ne $native) {
                $entry = [string](Read-KmcVerdict $native 'entry'); if ($entry -cin $entries) { $refusals.Add($name + 'one launch is listed twice.'); $sound = $false }; $entries.Add($entry)
                if ((Read-KmcVerdict $native 'refused') -ne $true) { if ($run -in $listedRuns) { $refusals.Add($name + 'one run is listed twice.'); $sound = $false }; $listedRuns.Add($run) }
            }
            if ($null -eq $candidate) { $refusals.Add($name + 'an attempt without a sound candidate proves nothing.'); continue }
            $scenarioSelection = if ($selection -cin 'lion/reload','mark/reload','peace/reload','transfer/reload') { 'cavalier-own-cold' } else { $selection }
            if ($selection -ceq 'mark/reload' -and $run -cnotmatch '^cav08-mark-cold-0[1-4]\z') {
                $refusals.Add($name + 'not a paid mark reload.'); $sound = $false
            }
            if ($selection -ceq 'peace/reload' -and $run -cnotmatch '^cav08-peace-cold-0[12]\z') {
                $refusals.Add($name + 'not a reload of marks paid at peace.'); $sound = $false
            }
            if ($selection -ceq 'transfer/reload' -and $run -cnotmatch '^cav08-transfer-cold-0[12]\z') {
                $refusals.Add($name + 'not a mounted area transfer.'); $sound = $false
            }
            if ($selection -ceq 'cavalier-own-cold' -and $run -cnotmatch '^cav08-own-cold-(0[1-9]|10|19|2[0-9]|3[0-4])$') {
                $refusals.Add($name + 'not a scored ownership run.'); $sound = $false
            }
            $check = $(if ($manual) { Test-KmcVerdictPlay $attempt $selection $candidate $LabRoot $ValidatorTest $launches (Read-KmcVerdict $contract 'manualSession') } else { Test-KmcVerdictRun $attempt $scenarioSelection $candidate $LabRoot $ValidatorTest $launches })
            foreach ($text in $check.wrong) { $refusals.Add($name + $text + '.'); $sound = $false }
            foreach ($text in $check.pending) { $gaps.Add('Restoration of ' + $run + ': ' + $text + '. Next: finish or recover the restoration before any other run.'); $sound = $false }
            [pscustomobject]@{ name = $name; runId = $run; result = $(if ($claimed -ceq 'PASS' -and -not $sound) { 'NOT RUN' } else { $claimed }); started = $(if ($null -eq $check.started) { [DateTimeOffset]::MinValue } else { $check.started }); ended = $check.ended; key = $check.key; shown = @(Read-KmcVerdictList $check 'shown'); manual = $manual; inventory = (Read-KmcVerdict $check 'inventory'); producer = (Read-KmcVerdict $check 'producer'); lionManual = (Read-KmcVerdict $check 'lionManual') }
        })
    }
    # What the passes really showed, asked of the candidate's own readers.
    $asks = @($held.Values | ForEach-Object { $_ } | Where-Object { -not $_.manual -and $_.result -ceq 'PASS' })
    if ($asks.Count -ne 0) { Read-KmcVerdictAnswers $asks $candidate $LabRoot $RepoRoot $ContractPath }
    foreach ($ask in $asks) {
        $answer = $script:KmcVerdictAnswers[$ask.key]
        if ((Read-KmcVerdict $answer 'accepted') -ne $true) { $ask.result = 'NOT RUN'; $refusals.Add($ask.name + 'the candidate''s own reader refuses its evidence: ' + ((@(Read-KmcVerdictList $answer 'failed') -join '; ') -replace '\.$', '') + '.') } else { $ask.shown = @(Read-KmcVerdictList $answer 'passed') }
    }
    foreach ($case in $cases) {
        $selection = [string](Read-KmcVerdict $case 'selection'); if (-not $held.ContainsKey($selection)) { continue }
        $declared = [string](Read-KmcVerdict $case 'status'); $step = [string](Read-KmcVerdict $case 'next'); $attempts = @($held[$selection])
        # The last attempt on the candidate decides. Without one the case is blocked, with its cause, or was not run.
        $blocked = Read-KmcVerdict $case 'blocked'; $computed = 'NOT RUN'; $shown[$selection] = @()
        if ($attempts.Count -ne 0) {
            # Neither input order nor a later attempt in another mode can settle a tie.
            # Check the entire selection before using any profile or mode subset.
            $starts = @{}
            foreach ($attempt in $attempts) { $starts[$attempt.started.UtcDateTime.Ticks] = $true }
            if ($starts.Count -ne $attempts.Count) {
                $refusals.Add($selection + ': ambiguous launch chronology. Two attempts have the same start time.')
            } else {
                $last = @($attempts | Sort-Object started)[-1]
                $computed = $last.result
                if ($computed -ceq 'PASS') { $shown[$selection] = $last.shown }
            }
        }
        elseif ($null -ne $blocked) {
            $computed = 'BLOCKED'
            if ([string](Read-KmcVerdict $blocked 'cause') -cnotin $KmcVerdictCauses -or (Test-KmcVerdictBlank (Read-KmcVerdict $blocked 'reason'))) { $refusals.Add($selection + ': a blocked case needs its cause and reason.') }
        }
        if ($declared -cnotin $KmcVerdictStates) { $refusals.Add($selection + ': "' + $declared + '" is no status.') }
        elseif ($declared -cne $computed) { $refusals.Add($selection + ': declared ' + $declared + ', but the evidence gives ' + $computed + '.') }
        if ($computed -cne 'PASS' -and (Test-KmcVerdictBlank $step)) { $refusals.Add($selection + ': without a pass it needs its next step.') }
        $state[$selection] = $computed; $next[$selection] = $step; $why[$selection] = $(if ($computed -ceq 'BLOCKED') { [string](Read-KmcVerdict $blocked 'reason') } else { '' })
    }

    Test-KmcVerdictLionControls $held $refusals $gaps
    Test-KmcVerdictControls $held $refusals $gaps -Comparison
    if ($state['mark/reload'] -ceq 'PASS' -and ($state['plan/mark-save'] -cne 'PASS' -or !(Test-KmcPaidVerdictPair $held))) {
        $refusals.Add('The paid mark cold load does not follow its latest passing writer with the same Manual and inventory.')
        $shown['mark/reload'] = @()
    }
    if ($state['peace/reload'] -ceq 'PASS' -and ($state['plan/peace-mark'] -cne 'PASS' -or !(Test-KmcPaidVerdictPair $held -Quiet))) {
        $refusals.Add('The cold load of the marks paid at peace does not follow its latest passing writer with the same Manual and inventory.')
        $shown['peace/reload'] = @()
    }
    if ($state['transfer/reload'] -ceq 'PASS' -and !(Test-KmcTransferVerdictPair $held)) {
        $refusals.Add('The mounted area transfer does not follow its own passing mod-present OWN writer with the same inventory, or the latest such writer failed or had other mods.')
        $shown['transfer/reload'] = @()
    }
    if ($state['plan/mark-save'] -ceq 'FAIL') {
        foreach ($table in $state,$why,$next) { $table['mark/reload'] = $table['plan/mark-save'] }
    }
    if ($state['plan/peace-mark'] -ceq 'FAIL') {
        foreach ($table in $state,$why,$next) { $table['peace/reload'] = $table['plan/peace-mark'] }
    }
    # PRE is the earlier fixture, independent of the new saves. Check REM before its consumer.
    foreach ($consumer in 'cavalier-public-cold','cavalier-removal','cavalier-removal-absent') {
        $source = if ($consumer -ceq 'cavalier-removal-absent') { 'cavalier-removal' } else { 'cavalier-public-create' }
        foreach ($cold in @($held[$consumer] | Where-Object { $null -ne $_ -and $_.result -ceq 'PASS' })) {
            if ((Test-KmcVerdictBlank $cold.producer) -or @($held[$source] | Where-Object {
                $null -ne $_ -and $_.runId -ceq $cold.producer -and $_.result -ceq 'PASS' -and $null -ne $_.ended -and $_.ended -lt $cold.started
            }).Count -ne 1) {
                $refusals.Add($cold.runId + ': missing prior qualified ' + $source + ' producer ' + $cold.producer + '.')
                $cold.result = 'NOT RUN'
                $shown[$consumer] = @()
            }
        }
    }
    # The launcher fixes the producer and mode for each cold ID (Test-KmcOwnPair). A passing
    # consumer cannot substitute for its producer or for the other mode.
    if ($state['cavalier-own-cold'] -ceq 'PASS') {
        if ($state['plan/own-save'] -cne 'PASS') {
            $gaps.Add('OWN producer has no current pass. Next: resolve the failing or missing save.')
            $shown['cavalier-own-cold'] = @()
        }
        $runs = @($held['cavalier-own-cold'])
        $writers = @{}
        # The first matched controls and the separate freeze share the same four
        # requirements. The latest writer and both latest loads must agree.
        foreach ($suffix in '(?:0[127]|21|25|29|33)','(?:0[348]|22|26|30|34)','(?:0[59]|19|23|27|31)','(?:06|10|20|24|28|32)') {
            $mode = @($runs | Where-Object { $_.runId -cmatch ('^cav08-own-cold-' + $suffix + '$') } | Sort-Object started)
            if (-not $mode.Count -or $mode[-1].result -cne 'PASS') {
                $gaps.Add('OWN needs both real-time and turn-based cold passes for each profile. Next: run ' + $suffix + ' from its qualified producer.')
                $shown['cavalier-own-cold'] = @()
                continue
            }
            $last = $mode[-1]
            $profile = [string](Test-KmcVerdictMinimalOwn $last.runId)
            if ($writers.ContainsKey($profile) -and $writers[$profile] -cne $last.producer) {
                $refusals.Add('The two OWN modes do not use the same writer in their profile.')
                $shown['cavalier-own-cold'] = @()
            }
            $latest = @($held['plan/own-save'] | Where-Object { [string](Test-KmcVerdictMinimalOwn $_.runId) -ceq $profile } | Sort-Object started)
            if (!$latest.Count -or $latest[-1].result -cne 'PASS' -or $latest[-1].runId -cne $last.producer) {
                $gaps.Add('The latest OWN writer for this profile needs both cold modes. Next: qualify the writer and both of its loads.')
                $shown['cavalier-own-cold'] = @()
            }
            $writers[$profile] = $last.producer
            $shown['cavalier-own-cold'] = @($shown['cavalier-own-cold'] | Where-Object { $_ -cin $last.shown })
        }
        foreach ($cold in @($runs | Where-Object { $_.result -ceq 'PASS' })) {
            if ($cold.runId -cnotmatch '^cav08-own-cold-(0[1-9]|10|19|2[0-9]|3[0-4])$') { $refusals.Add('Unknown OWN cold identity.'); continue }
            $n = [int]$Matches[1]
            $writerId = if ($n -ge 19) { [int][Math]::Ceiling($n / 2.0) } else { @(1,2,1,2,3,3,4,4,5,5)[$n - 1] }
            $producer = 'cav08-plan-own-save-{0:00}' -f $writerId
            $foundation = if (Test-KmcVerdictMinimalOwn $producer) { 'cav08-minimal-horse-02' } else { 'cav02-foundation-horse-01' }
            if ($cold.producer -cne $producer -or
                @($held['plan/own-save'] | Where-Object { $_.runId -ceq $producer -and $_.producer -ceq $foundation -and $cold.inventory -cmatch '^[0-9a-f]{64}$' -and $_.inventory -ceq $cold.inventory -and $_.result -ceq 'PASS' -and $null -ne $_.ended -and $_.ended -lt $cold.started }).Count -ne 1) {
                $refusals.Add($cold.runId + ': missing prior qualified producer ' + $producer + '.')
                $shown['cavalier-own-cold'] = @()
            }
        }
    }
    # Points and rows. A way shows its point only when its run passed and its reader passed every assertion the way names.
    $uncovered = @{}; foreach ($entry in @(Read-KmcVerdictList $Ledger 'uncovered')) { $uncovered[[string](Read-KmcVerdict $entry 'point')] = $entry }
    foreach ($name in $uncovered.Keys) { if (@($points | Where-Object { $_.id -ceq $name -and @($_.shown).Count -eq 0 }).Count -ne 1) { $refusals.Add('"' + $name + '" is no uncovered point of the contract.') } }
    $judged = @(foreach ($point in $points) {
        $status = 'NOT RUN'; $step = ''; $reason = ''
        if (@($point.shown).Count -eq 0) {
            $entry = $uncovered[$point.id]
            if ([string](Read-KmcVerdict $entry 'cause') -cnotin $KmcVerdictCauses -or (Test-KmcVerdictBlank (Read-KmcVerdict $entry 'reason')) -or (Test-KmcVerdictBlank (Read-KmcVerdict $entry 'next'))) { $refusals.Add($point.id + ': nothing can show it yet, and the ledger does not say why and what comes next.') }
            else { $status = 'BLOCKED'; $step = [string]$entry.next; $reason = [string]$entry.reason }
        } else {
            $ways = @(foreach ($way in @($point.shown)) {
                $selection = [string]@($way)[0]; $wants = @(@($way) | Select-Object -Skip 1); $now = $(if ($state.ContainsKey($selection)) { [string]$state[$selection] } else { 'NOT RUN' }); $said = [string]$why[$selection]; $then = [string]$next[$selection]
                if ($wants.Count -eq 0) { $refusals.Add($point.id + ': the contract names no assertion for ' + $selection + '.'); $now = 'NOT RUN' }
                if ($now -ceq 'PASS') {
                    $lacks = @($wants | Where-Object { $_ -cnotin $shown[$selection] }); $unfit = Test-KmcVerdictWay $point $way $candidate.commit $RepoRoot
                    if ($lacks.Count -ne 0 -or $unfit) { $now = 'NOT RUN'; $said = $(if ($unfit) { 'This way does not fit: ' + $unfit + '.' } else { 'The reader of ' + $selection + ' did not assert "' + $lacks[0] + '".' }); $then = 'Run or correct the selection that asserts it.' }
                }
                [pscustomobject]@{ status = $now; reason = $said; next = $then }
            })
            $status = Select-KmcVerdictState @($ways | ForEach-Object { $_.status }) @('FAIL','PASS','BLOCKED'); $way = @($ways | Where-Object { $_.status -ceq $status })[0]
            if ($status -cne 'PASS' -and $null -ne $way) { $step = $way.next; $reason = $way.reason }
        }
        if ($status -cne 'PASS') {
            $where = @($(if ($point.control) { 'negative control' }), ((@($point.path, $point.order) | Where-Object { $_ -cne '-' }) -join ' '), @{ RT = 'real time'; TB = 'turn-based'; '-' = '' }[[string]$point.mode], $point.what) | Where-Object { $_ }
            $gaps.Add($point.id + ' (' + ($where -join ', ') + '): ' + $status + '. ' + $(if ($reason) { $reason + ' ' }) + 'Next: ' + $step)
        }
        [pscustomobject]@{ id = [string]$point.id; row = ([string]$point.id -split '\.')[0]; control = [bool]$point.control; status = $status }
    })
    $rows = @(foreach ($group in ($judged | Group-Object row)) {
        $found = @($group.Group | ForEach-Object { $_.status }); $missing = @($found | Where-Object { $_ -cne 'PASS' })
        [pscustomobject]@{ row = $group.Name; status = $(if ($missing.Count -eq 0) { 'PASS' } else { Select-KmcVerdictState $missing @('FAIL','BLOCKED') }); passed = $found.Count - $missing.Count; of = $found.Count }
    })

    # Runs of earlier builds are history: listed, checked, never counted.
    foreach ($entry in @(Read-KmcVerdictList $Ledger 'earlier')) {
        $run = [string](Read-KmcVerdict $entry 'runId'); $path = Join-Path $LabRoot ('runtime-evidence\' + $run + '\runtime-result.json'); $id = [string](Read-KmcVerdict $entry 'entry')
        if ($run -in $listedRuns -or $id -cin $entries) { $refusals.Add($run + ': one run is listed twice.') }
        $listedRuns.Add($run); $entries.Add($id)
        if ($null -ne $candidate -and [string](Read-KmcVerdict $entry 'dllSha256') -ceq $candidate.dllSha256 -and -not (Test-KmcVerdictOlder $LabRoot $run $candidate $launches)) { $refusals.Add($run + ': a run of the candidate belongs to its case, not to history.') }
        $launch = @($launches | Where-Object { $_.entryId -ceq $id }); if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or $launch.Count -ne 1) { $gaps.Add('Earlier run ' + $run + ' cannot be checked: its evidence or its launch is not here.'); continue }
        $record = Read-KmcVerdictJson $path; $word = $(if ((Read-KmcVerdict $record 'status') -ceq 'PASS' -and $launch[0].status -ceq 'completed' -and -not (Test-Path -LiteralPath (Join-Path (Split-Path -Parent $path) 'profile-recovery.json'))) { 'PASS' } else { 'FAIL' })
        if ((Read-KmcVerdict $entry 'result') -cne $word -or $launch[0].runId -cne $run -or $launch[0].selection -cne (Read-KmcVerdict $entry 'selection') -or -not (Test-KmcVerdictWithin $launch[0] (Read-KmcVerdict $record 'startedAtUtc'))) { $refusals.Add($run + ': the ledger''s result is not the recorded one.') }
        if ([string](Read-KmcVerdict $record 'dllSha256') -cnotmatch '^[0-9a-f]{64}$' -or [string](Read-KmcVerdict $record 'commit') -cnotmatch '^[0-9a-f]{40}$') { $refusals.Add($run + ': its record does not say which build it was.') }
        foreach ($name in @('commit','dllSha256','gameResultSha256')) { if ([string](Read-KmcVerdict $entry $name) -cne [string](Read-KmcVerdict $record $name)) { $refusals.Add($run + ': the ledger''s ' + $name + ' is not the recorded one.') } }
        foreach ($text in (Get-KmcVerdictDebt $LabRoot $run $contract.resolved)) { $gaps.Add('Restoration of ' + $run + ': ' + $text + '. Next: recover it first.') }
    }
    # Every launch since the package was built is listed, whatever it showed, unless the records of that very launch name another build.
    if ($null -ne $candidate) {
        foreach ($launch in @($launches | Where-Object { $_.entryId -cnotin $entries -and ($null -eq $_.started -or $_.started -ge $candidate.packagedAt) })) {
            if ($launch.status -cne 'unreadable' -and (Test-KmcVerdictWithin $launch (Get-KmcVerdictBegun $LabRoot $launch.runId)) -and (Test-KmcVerdictOther $LabRoot $launch.runId $candidate.dllSha256)) { continue }
            $gaps.Add('Launch ' + $launch.runId + ' of budget ' + $launch.budget + ' (' + $launch.status + ') is not listed. Next: add it to its case with its result and cause.')
        }
    }
    # And from the other side: whatever lies in the lab belongs to one listed run. What does not must show that it is of another build or older than the
    # package, and it is settled all the same if it has a receipt, if a launch left it as evidence, or if it is younger than the package.
    foreach ($name in @('runtime-state\workflow-budgets','runtime-state\run-transactions','runtime-state\transactions','runtime-evidence')) { if (-not (Test-Path -LiteralPath (Join-Path $LabRoot $name) -PathType Container)) { $gaps.Add('The lab has no ' + $name + ', so nobody knows what ran. Next: name the right lab.') } }
    foreach ($file in @(if (Test-Path -LiteralPath (Join-Path $LabRoot 'runtime-state')) { Get-ChildItem -LiteralPath (Join-Path $LabRoot 'runtime-state') -File -Force })) { $gaps.Add('The lab holds a live transaction: ' + $file.Name + '. Next: let it end or recover it.') }
    # A run ID in another spelling is the same run to Windows, and its settlement below says that the spellings differ.
    foreach ($run in @($Left.Keys | Sort-Object)) {
        if ($run -in $listedRuns) { continue }
        $late = $null -ne $candidate -and @($left[$run] | Where-Object { $_.at -ge $candidate.packagedAt }).Count -ne 0; $kinds = @($left[$run] | ForEach-Object { $_.kind })
        if ($null -ne $candidate -and (($late -and -not (Test-KmcVerdictOther $LabRoot $run $candidate.dllSha256)) -or $candidate.dllSha256 -cin @(Get-KmcVerdictNamed $LabRoot $run)) -and -not (Test-KmcVerdictOlder $LabRoot $run $candidate $launches)) { $gaps.Add('Run ' + $run + ' is not listed, and its records do not show that it was of another build than the candidate. Next: add it to its case with its result.') }
        if ($late -or 'receipt' -cin $kinds -or ('evidence' -cin $kinds -and $run -in @($launches | ForEach-Object { $_.runId }))) { foreach ($text in (Get-KmcVerdictDebt $LabRoot $run $contract.resolved)) { $gaps.Add('Restoration of ' + $run + ' is pending: ' + $text + '. Next: recover it first.') } }
    }

    # The offline gate on the candidate, the reviews and the known faults.
    $log = Read-KmcVerdict $Ledger 'regression.log'
    if ($null -eq $log) { $gaps.Add('The Candidate gate on the candidate is not recorded. Next: run it on the frozen commit and name its log.') }
    elseif (-not (Test-KmcVerdictFile (Resolve-KmcVerdictPath $LabRoot ([string]$log)) (Read-KmcVerdict $Ledger 'regression.logSha256'))) { $refusals.Add('The gate log is missing or is not the one the ledger hashed.') }
    elseif ($null -ne $candidate) {
        $gate = Read-KmcVerdictGate ([IO.File]::ReadAllText((Resolve-KmcVerdictPath $LabRoot ([string]$log)))) $candidate $LabRoot
        if ($gate.wrong) { $refusals.Add('The gate log ' + $gate.wrong + '.') }
        else {
            # The 30-minute workflow ceiling applies to each invocation. Keep a full Candidate
            # and bind each additional focused block to its own admission and the exact same build.
            $seenGates = @($gate.entryId); $coverage = @($gate.focused)
            foreach ($extra in @(Read-KmcVerdictList $Ledger 'regression.supplements')) {
                $path = Resolve-KmcVerdictPath $LabRoot ([string](Read-KmcVerdict $extra 'log'))
                if (-not (Test-KmcVerdictFile $path (Read-KmcVerdict $extra 'logSha256'))) { $refusals.Add('A supplementary log is missing or changed.'); continue }
                $more = Read-KmcVerdictGate ([IO.File]::ReadAllText($path)) $candidate $LabRoot -Supplement
                if ($more.wrong) { $refusals.Add('The supplementary log ' + $more.wrong + '.'); continue }
                if ($more.entryId -in $seenGates) { $refusals.Add('Duplicate gate admission.'); continue }
                $seenGates += $more.entryId; $coverage += @($more.focused)
            }
            foreach ($name in @($contract.gates)) { if ($name -cnotin $coverage) { $gaps.Add('The Candidate gate did not include ' + $name + '. Next: run it on the candidate.') } }
        }
    }
    $seenDecisions = @{}
    $reviews = @(Read-KmcVerdictList $Ledger 'reviews'); $whole = $false
    foreach ($child in @($contract.children) + @('COMBINED')) {
        $review = @($reviews | Where-Object { [string](Read-KmcVerdict $_ 'child') -ceq $child })
        if ($child -ceq 'COMBINED' -and $review.Count -eq 0) { continue }
        if ($review.Count -ne 1) { $refusals.Add('The ledger does not have exactly one review entry for ' + $child + '.'); continue }
        if ((Read-KmcVerdict $review[0] 'verdict') -cne 'accepted') { $gaps.Add('Child ' + $child + ' is not accepted by its reviewer. Next: ' + [string](Read-KmcVerdict $review[0] 'next')); continue }
        $bad = $(if ($child -ceq 'COMBINED') { Test-KmcVerdictReceipt $review[0] $child $LabRoot $seenDecisions } else { Test-KmcVerdictReview $review[0] $child $contract $LabRoot $RepoRoot $seenDecisions })
        if ($bad) { $refusals.Add('Child ' + $child + ': ' + $bad + '.') }
        elseif ($null -ne $candidate) {
            if (-not (Test-KmcVerdictAncestor $RepoRoot ([string]$review[0].commit) $candidate.reviewed)) { $refusals.Add('Child ' + $child + ': its reviewed commit is not in the candidate.') }
            elseif ($child -ceq 'COMBINED' -and [string]$review[0].commit -ceq $candidate.reviewed) { $whole = $true }
        }
    }
    if ($null -ne $candidate -and -not $whole) { $gaps.Add('No reviewer accepted the combined source under the switch, ' + $candidate.reviewed.Substring(0, 8) + '. Next: have that exact commit reviewed as COMBINED.') }
    $issues = @(Read-KmcVerdictList $Ledger 'issues')
    foreach ($name in @($contract.issues.PSObject.Properties | ForEach-Object { $_.Name })) { if (@($issues | Where-Object { [string](Read-KmcVerdict $_ 'id') -ceq $name -and [string](Read-KmcVerdict $_ 'level') -ceq [string]$contract.issues.$name.level }).Count -ne 1) { $refusals.Add('Issue ' + $name + ' is missing from the ledger or has another weight.') } }
    foreach ($issue in $issues) {
        $id = [string](Read-KmcVerdict $issue 'id'); $level = [string](Read-KmcVerdict $issue 'level'); $open = [string](Read-KmcVerdict $issue 'status')
        if ($level -cnotin @('blocking','known') -or $open -cnotin @('open','closed') -or (Test-KmcVerdictBlank (Read-KmcVerdict $issue 'text'))) { $refusals.Add('Issue "' + $id + '" is not described.') }
        elseif ($open -ceq 'closed') { $bad = Test-KmcVerdictClosure $issue (Read-KmcVerdict $contract ('issues.' + $id)) $candidate $LabRoot $RepoRoot $seenDecisions; if ($bad) { $refusals.Add('Issue ' + $id + ' is not closed: ' + $bad + '.') } }
        elseif ($level -ceq 'blocking') { $gaps.Add('Open blocking issue ' + $id + ': ' + [string]$issue.text) }
    }

    if ($null -ne $candidate) {
        foreach ($key in $seenDecisions.Keys) {
            if ($key.StartsWith($candidate.reviewed + '|') -and !$seenDecisions[$key]) {
                $refusals.Add('Explicit rejection on the reviewed source for ' + $key.Substring(41) + '.')
            }
        }
    }
    $recommendation = $(if ($refusals.Count -eq 0 -and $gaps.Count -eq 0) { $KmcVerdictComplete } else { 'HOLD' }); $declared = [string](Read-KmcVerdict $Ledger 'recommendation')
    if ($declared -cne $recommendation) { $refusals.Add('The ledger claims "' + $declared + '", but its evidence gives "' + $recommendation + '".'); $recommendation = 'HOLD' }
    return [pscustomobject]@{ recommendation = $recommendation; label = $(if ($ValidatorTest) { 'VALIDATOR TEST ONLY: ' } else { '' }) + $recommendation; checked = $KmcVerdictChecked; beyond = $KmcVerdictBeyond; refusals = $refusals; gaps = $gaps; cases = $state; points = $judged; rows = $rows }
}
