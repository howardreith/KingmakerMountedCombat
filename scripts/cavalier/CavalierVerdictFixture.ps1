# Sprint 08C: the synthetic set that the gates of the verdict corrupt. Dot-sourced by Test-CavalierVerdict.ps1 and Test-CavalierVerdictRefusals.ps1 inside
# their own try, after $repo, $LabRoot and the rules are there. VALIDATOR TEST ONLY: no game ran, and every file says so.
#
# $complete below is the whole ledger of the production contract. Its runs, launches, receipts, package, reviews and gate log are made here, in a
# lab and a source repository of their own under $temp. Its plans are the real ones.
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Find-Text($List, [string]$Pattern) { return @($List | Where-Object { $_ -cmatch $Pattern }).Count -ne 0 }
function Get-Text([string]$Text) { return (Get-KmcVerdictHash ([Text.Encoding]::UTF8.GetBytes($Text))) }

# A plan's own text, as merged into this tree, else from the commit the contract names for it. Never from the contract.
function Get-PlanText([string]$Name) {
    $path = Join-Path $repo ('scripts\runtime\cavalier-plans\' + $Name + '.json'); if (Test-Path -LiteralPath $path) { return [IO.File]::ReadAllText($path) }
    $found = Get-KmcVerdictFact $repo @('show',([string](Read-KmcVerdict $contract ('plans.' + $Name)) + ':scripts/runtime/cavalier-plans/' + $Name + '.json')); if ($found.code -ne 0) { throw ('The plan ' + $Name + ' cannot be read at the commit the contract names.') }
    return ($found.lines -join "`n")
}
$contract = Get-KmcVerdictContract; $points = @($contract.points)
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-verdict-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)); $lab = Join-Path $temp 'lab'; $source = Join-Path $temp 'source'
$utf8 = New-Object Text.UTF8Encoding($false); $note = 'VALIDATOR TEST ONLY, no game ran'; $b64 = 'b' * 64; $c64 = 'c' * 64
function Write-Text([string]$Path, [string]$Text) { [void][IO.Directory]::CreateDirectory((Split-Path -Parent $Path)); [IO.File]::WriteAllText($Path, $Text, $utf8) }
function Write-Json([string]$Path, $Value) { Write-Text $Path (ConvertTo-Json -InputObject $Value -Depth 12) }
function Write-ReviewEvents([string]$Folder, [string]$Answer) {
    $rows = @(
        @{ type = 'turn.started' }
        @{ type = 'item.completed'; item = @{ type = 'agent_message'; phase = 'commentary'; text = 'Checking the change' } }
        @{ type = 'item.completed'; item = @{ type = 'agent_message'; phase = 'final_answer'; text = $Answer } }
        @{ type = 'turn.completed' }
    )
    Write-Text (Join-Path $Folder 'events.jsonl') (($rows | ForEach-Object { ConvertTo-Json -InputObject $_ -Compress -Depth 5 }) -join "`n")
}
function Invoke-SourceGit([string[]]$Arguments) {
    $result = Invoke-KmcVerdictGit $source (@('-c','user.name=validator test','-c','user.email=validator@example.invalid','-c','commit.gpgsign=false','-c','core.autocrlf=false') + $Arguments)
    if ($result.code -ne 0) { throw ('The synthetic source failed: git ' + ($Arguments -join ' ')) }
    return $result.lines
}
function New-SourceCommit([string]$Message) { [void](Invoke-SourceGit @('add','-A')); [void](Invoke-SourceGit @('commit','--quiet','-m',$Message)); return [string](Invoke-SourceGit @('rev-parse','HEAD')) }
function New-Package([string]$Name, [string]$Commit, [byte[]]$Dll) {
    Add-Type -AssemblyName System.IO.Compression; Add-Type -AssemblyName System.IO.Compression.FileSystem
    $path = Join-Path $lab ('artifacts\' + $Name + '.zip'); [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path)); $files = [ordered]@{ 'KingmakerMountedCombat/Info.json' = $utf8.GetBytes('{"note":"' + $note + '"}'); $KmcVerdictDllEntry = $Dll; 'KingmakerMountedCombat/OPEN-GAME-LICENSE.txt' = $utf8.GetBytes('license') }
    if ($Name -ceq 'synthetic-observer') {
        $files = [ordered]@{ 'KmcRemovalObserver/Info.json' = $files['KingmakerMountedCombat/Info.json']; 'KmcRemovalObserver/KmcRemovalObserver.dll' = $Dll }
    }
    if (Test-Path -LiteralPath $path) { [IO.File]::Delete($path) }
    $zip = [IO.Compression.ZipFile]::Open($path, [IO.Compression.ZipArchiveMode]::Create)
    try { foreach ($key in $files.Keys) { $stream = $zip.CreateEntry($key).Open(); try { $stream.Write($files[$key], 0, $files[$key].Length) } finally { $stream.Dispose() } } } finally { $zip.Dispose() }
    Write-Json ($path + '.manifest.json') ([ordered]@{ synthetic = $note; generatedAtUtc = '2026-12-19T10:00:00.0000000Z'; commit = $Commit; branch = 'codex/mounted-combat-cavalier-sprint08-' + $Commit.Substring(0,8); worktreeClean = $true; qualificationEligible = $true; packagePath = 'X:\elsewhere\' + $Name + '.zip'; packageSha256 = (Get-KmcVerdictSha256 $path)
        dllSha256 = (Get-KmcVerdictHash $Dll); dllMvid = 'synthetic-mvid'; entries = @($files.Keys | ForEach-Object { [ordered]@{ path = $_; sha256 = (Get-KmcVerdictHash $files[$_]) } }) })
    return [ordered]@{ packageManifest = 'artifacts/' + $Name + '.zip.manifest.json'; packageManifestSha256 = (Get-KmcVerdictSha256 ($path + '.manifest.json')); packageSha256 = (Get-KmcVerdictSha256 $path) }
}
function Get-RunPath([string]$Run, [string]$Leaf) { return (Join-Path $lab ('runtime-evidence\' + $Run + '\' + $Leaf)) }
function Get-ReceiptPath([string]$Run, [string]$Kind = 'run-transactions') { return (Join-Path $lab ('runtime-state\' + $Kind + '\' + $Run + '.json')) }
function Get-RunName([string]$Selection) {
    if ($Selection -ceq 'plan/lion-keep') { return 'cav08-plan-lion-keep-07' }
    if ($Selection -ceq 'plan/mark-save') { return 'cav08-plan-mark-save-01' }
    if ($Selection -ceq 'mark/reload') { return 'cav08-mark-cold-01' }
    if ($Selection -ceq 'plan/peace-mark') { return 'cav08-plan-peace-mark-01' }
    if ($Selection -ceq 'peace/reload') { return 'cav08-peace-cold-01' }
    if ($Selection -ceq 'transfer/reload') { return 'cav08-transfer-cold-01' }
    if ($Selection -ceq 'lion/reload') { return 'cav08-lion-cold-07' }
    if ($Selection -ceq 'cavalier-mammoth-save') { return 'cav08-mammoth-save-01' }
    if ($Selection -ceq 'cavalier-mammoth-cold') { return 'cav08-mammoth-cold-01' }
    if ($Selection -ceq 'plan/own-save') { return 'cav08-plan-own-save-15' }
    if ($Selection -ceq 'cavalier-own-cold') { return 'cav08-own-cold-29' }
    return ('synthetic-' + $Selection.Replace('/', '-') + '-01')
}
$budgetPath = Join-Path $lab 'runtime-state\workflow-budgets\synthetic-budget.json'; $script:entries = New-Object Collections.Generic.List[object]
function Write-Budget { Write-Json $budgetPath ([ordered]@{ synthetic = $note; budgetId = 'synthetic-budget'; entries = $script:entries.ToArray() }) }
function Add-Launch([string]$Selection, [string]$Run, [string]$Status, [DateTimeOffset]$Started, [string]$Id = '') {
    $id = $(if ($Id) { $Id } else { 'synthetic-budget:' + $Run }); $key = $(if ($Selection -clike 'plan/*') { 'cavalier-plan/' + $Selection.Substring(5) } else { $Selection + '/-' })
    $script:entries.Add([ordered]@{ entryId = $id; kind = 'native'; selection = $key + '/launch/' + $Run; launch = $true; batchId = ('synthetic-budget:group' + [Math]::Floor($script:entries.Count / 2)); batchKey = $key; status = $Status; startedUtc = $Started.AddSeconds(-30).ToString('o'); endedUtc = $Started.AddSeconds(25).ToString('o') }); return $id
}
function New-Composed([string]$Run) { return [ordered]@{ observerResultSha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'observer-result.json')); observerRequestSha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'observer-request.json')); archiveMembers = [ordered]@{ sourcePath = 'X:\lab\cleanup.zks' } } }
# What the launcher photographs of the profile under its lock: the two settings, with their digests.
$prefs = '[{"name":"synthetic","kind":"DWord","value":1}]'
function Get-SnapshotPath([string]$Run) { return (Join-Path $lab ('runtime-backups\profile-' + $Run + '\snapshot.json')) }
function Get-OwnerPath([string]$Run) { return (Join-Path $lab ('runtime-staging\persistence-' + $Run + '\owner.json')) }
function Write-Snapshot([string]$Run) { Write-Json (Get-SnapshotPath $Run) ([ordered]@{ synthetic = $note; runId = $Run; token = (Get-Text $Run); paramsSha256 = $b64; playerPrefsJson = $prefs; profileDigest = (Get-Text 'one and the same profile') }) }
# One run in the shape the launcher leaves behind. What its stand-in reader will assert is in "shown", by name.
function New-SyntheticRun([string]$Selection, [string]$Run, [string]$Status, [string]$When, $Names) {
    $isPlan = $Selection -clike 'plan/*'; $token = Get-Text $Run; $errors = @(if ($Status -cne 'PASS') { 'a synthetic failure' }); $started = [DateTimeOffset]$When; $scenario = $(if ($isPlan) { 'cavalier-plan' } else { $Selection })
    $head = [ordered]@{ synthetic = $note; schemaVersion = 1; runId = $Run; scenario = $scenario; commit = $script:commit; dllSha256 = $script:dll; dllMvid = 'synthetic-mvid'; transactionToken = $token }
    $request = [ordered]@{ branch = 'codex/mounted-combat-cavalier-sprint08-' + $script:commit.Substring(0,8) }; foreach ($key in $head.Keys) { $request[$key] = $head[$key] }
    if ($isPlan) { $request.cavalierPlan = [ordered]@{ name = $Selection.Substring(5); sha256 = (Get-Text $Selection) } }
    $lion = $Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark' -or $Run -cmatch '^cav08-(lion|mark|peace)-cold-'
    if ($lion) {
        $saveId = $Run.Replace('lion-cold','plan-lion-keep').Replace('mark-cold','plan-mark-save').Replace('peace-cold','plan-peace-mark')
        $manual = [ordered]@{ fileName = 'Manual_2_KMC_CAV_OWN.zks'; sha256 = (Get-Text ("Manual " + $saveId)); length = 88 }
    }
    if ($Run -cin 'cav08-lion-cold-05','cav08-lion-cold-06','cav08-lion-cold-07','cav08-lion-cold-08','cav08-lion-cold-09','cav08-lion-cold-10','cav08-lion-cold-11','cav08-mark-cold-01','cav08-peace-cold-01') { $request.cavalierCold = [ordered]@{ producerRunId = $saveId; manual = $manual } }
    elseif ($Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark') {
        $minimal = Test-KmcVerdictMinimalOwn $Run
        $foundation = [ordered]@{ fileName='Manual_1_KMC_CAV.zks'; length=$(if ($minimal) { 568520 } else { 573828 })
            sha256=$(if ($minimal) { '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a' } else { 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba' }) }
        $request.cavalierCold = [ordered]@{ producerRunId = $(if ($minimal) { 'cav08-minimal-horse-02' } else { 'cav02-foundation-horse-01' }); manual=$foundation }
    }
    elseif ($Selection -ceq 'cavalier-mammoth-cold') { $request.cavalierCold = [ordered]@{ producerRunId = $Run.Replace('mammoth-cold','mammoth-save') } }
    elseif ($Selection -ceq 'cavalier-own-cold') {
        $request.cavalierCold = [ordered]@{ producerRunId = $(if ($Run -cin 'cav08-own-cold-27','cav08-own-cold-28') { 'cav08-plan-own-save-14' }
            elseif ($Run -cin 'cav08-own-cold-29','cav08-own-cold-30') { 'cav08-plan-own-save-15' }
            elseif ($Run -cin 'cav08-own-cold-31','cav08-own-cold-32') { 'cav08-plan-own-save-16' }
            elseif ($Run -cin 'cav08-own-cold-33','cav08-own-cold-34') { 'cav08-plan-own-save-17' }
            elseif ($Run -cin 'cav08-own-cold-19','cav08-own-cold-20') { 'cav08-plan-own-save-10' } elseif ($Run -cin 'cav08-own-cold-21','cav08-own-cold-22') { 'cav08-plan-own-save-11' } elseif ($Run -cin 'cav08-own-cold-23','cav08-own-cold-24') { 'cav08-plan-own-save-12' } elseif ($Run -cin 'cav08-own-cold-25','cav08-own-cold-26') { 'cav08-plan-own-save-13' } elseif ($Run -cin 'cav08-own-cold-09','cav08-own-cold-10') { 'cav08-plan-own-save-05' } elseif ($Run -cin 'cav08-own-cold-07','cav08-own-cold-08') { 'cav08-plan-own-save-04' } elseif ($Run -cin 'cav08-own-cold-05','cav08-own-cold-06') { 'cav08-plan-own-save-03' } elseif ($Run -cin 'cav08-own-cold-02','cav08-own-cold-04') { 'cav08-plan-own-save-02' } else { 'cav08-plan-own-save-15' }) }
    }
    if ($Selection -ceq 'plan/own-save') {
        $request.cavalierCold = [ordered]@{ producerRunId = $(if ($Run -cin 'cav08-plan-own-save-03','cav08-plan-own-save-05','cav08-plan-own-save-10','cav08-plan-own-save-12','cav08-plan-own-save-14','cav08-plan-own-save-16') { 'cav08-minimal-horse-02' } else { 'cav02-foundation-horse-01' }) }
    }
    if ($Selection -cin 'cavalier-public-cold','cavalier-removal','cavalier-removal-absent') {
        $parent = if ($Selection -ceq 'cavalier-removal-absent') { 'cavalier-removal' } else { 'cavalier-public-create' }
        $request.cavalierCold = [ordered]@{ producerRunId = (Get-RunName $parent) }
    }
    Write-Json (Get-RunPath $Run 'runtime-request.json') $request
    Write-Snapshot $Run
    # A game that ended before the removal observer had written anything leaves the observer's request and no record at all.
    $lost = $Selection -ceq 'cavalier-removal-absent' -and $Status -cne 'PASS'
    if ($Status -cne 'PASS') { Write-Json (Get-RunPath $Run 'launcher-failure.json') ([ordered]@{ synthetic = $note; runId = $Run; scenario = $scenario; failedAtUtc = $started.AddSeconds(15).ToString('o'); launchIssued = $true; errors = $errors }) }
    $record = $head + [ordered]@{ status = $Status; errors = $errors; processId = 7; cavalierIsolatedCold = [ordered]@{ steps = @('one','two'); shown = @($Names | ForEach-Object { [ordered]@{ name = [string]$_; held = $true } }) } }
    if ($Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark') { $record.cavalierIsolatedCold.combatFixture = [ordered]@{ checkpoint = [ordered]@{ manual = $manual } } }
    if ($Selection -ceq 'cavalier-removal-absent') {
        # The stand-in observer's two files, and the record its reader composes from them.
        Write-Json (Get-RunPath $Run 'observer-request.json') ([ordered]@{ synthetic = $note; runId = $Run; transactionToken = $token; observer = [ordered]@{ packageSha256 = $script:observerHash } })
        if (-not $lost) { Write-Json (Get-RunPath $Run 'observer-result.json') ([ordered]@{ synthetic = $note; runId = $Run; transactionToken = $token; processId = 7; status = $Status; errors = $errors; kmcAssemblyLoaded = $false; checks = @('no mod folder','no assembly'); record = $record }); $record = $record + (New-Composed $Run) }
    }
    if (-not $lost) { Write-Json (Get-RunPath $Run 'runtime-game-result.json') $record }
    Write-Json (Get-RunPath $Run 'runtime-result.json') ($head + [ordered]@{ status = $Status; startedAtUtc = $started.ToString('o'); completedAtUtc = $started.AddSeconds(20).ToString('o'); modsRestored = $true; saveProtectionPassed = $true; gameResultSha256 = $(if (-not $lost) { Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-game-result.json') }); errors = $errors })
    # The old Paladin scenario has no declared run IDs, so its launcher writes no display receipt.
    if ($Selection -cne 'cavalier-isolated-paladin') { Write-Json (Get-RunPath $Run 'cavalier-display-start.json') ([ordered]@{ synthetic = $note; runId = $Run; token = $token; scenario = $scenario; commit = $script:commit; dll = $script:dll; requestHash = (Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-request.json')); snapshotHash = (Get-KmcVerdictSha256 (Get-SnapshotPath $Run)); prefsHash = (Get-Text $prefs) }) }
    Write-Json (Get-RunPath $Run 'orchestration.json') ([ordered]@{ synthetic = $note; cavalierDisplayReceiptSha256 = $(if ($Selection -cne 'cavalier-isolated-paladin') { Get-KmcVerdictSha256 (Get-RunPath $Run 'cavalier-display-start.json') }); runId = $Run; scenario = $scenario; status = $Status; stage = 'restored'; startedAtUtc = $started.ToString('o'); combinedTransactionState = 'X:\lab\runtime-state\run-transactions\' + $Run + '.json'; kingmakerProcessId = 7; completedAtUtc = $started.AddSeconds(20).ToString('o') })
    Write-Json (Get-RunPath $Run 'cavalier-profile-settled.json') ([ordered]@{ synthetic = $note; runId = $Run; profileRestoredAndVerified = $true })
    Write-Json (Get-RunPath $Run 'profile-cache-changes.json') ([ordered]@{ synthetic = $note; runId = $Run; snapshotProfileDigest = (Get-Text 'one and the same profile'); acceptedNativeCacheChanges = @(); profileBytesRestoredExactly = $true })
    $savedGames = @(
        if ($Selection -cin 'plan/lion-keep','plan/mark-save','plan/peace-mark') { [ordered]@{ name=$foundation.fileName; directory=$false; sha256=$foundation.sha256; length=$foundation.length } }
        if ($lion) { [ordered]@{ name=$manual.fileName; directory=$false; sha256=$manual.sha256; length=$manual.length } }
    )
    Write-Json (Get-RunPath $Run 'isolated-campaign-root.json') ([ordered]@{ synthetic = $note; runId = $Run; root = 'X:\lab\runtime-staging\persistence-' + $Run; savedGames = $savedGames; unexpectedLeaves = @() })
    $rewrite = [ordered]@{ runId = $Run; scenario = $scenario; path = 'another mod''s list'; restoredSha256 = $b64; quarantinedSha256 = $c64 }; Write-Json (Get-RunPath $Run 'startup-smoke-quarantined-write.json') $rewrite
    $observer = $Selection -ceq 'cavalier-removal-absent'; $base = $Selection -ceq 'cavalier-public-base' -or $Run -cin 'cav08-plan-own-save-03','cav08-own-cold-05','cav08-own-cold-06','cav08-plan-own-save-05','cav08-own-cold-09','cav08-own-cold-10','cav08-plan-own-save-10','cav08-own-cold-19','cav08-own-cold-20','cav08-plan-own-save-12','cav08-own-cold-23','cav08-own-cold-24','cav08-plan-lion-keep-06','cav08-lion-cold-06',
        'cav08-plan-own-save-14','cav08-own-cold-27','cav08-own-cold-28','cav08-plan-own-save-16','cav08-own-cold-31','cav08-own-cold-32',
        'cav08-plan-lion-keep-08','cav08-lion-cold-08','cav08-plan-lion-keep-10','cav08-lion-cold-10'
    if (-not $observer) {
        $mods = @([ordered]@{ id='KingmakerMountedCombat';enabled=$true;active=$true })
        $assemblies = @([ordered]@{ name='KingmakerMountedCombat';fullName='KingmakerMountedCombat, Version=0.1.0.0, Culture=neutral, PublicKeyToken=null';dynamic=$false;location='X:\lab\candidate';mvid='synthetic-mvid';sha256=$script:dll })
        if (!$base) {
            $mods += [ordered]@{ id='CallOfTheWild';enabled=$true;active=$true }
            $assemblies += [ordered]@{ name='CallOfTheWild';fullName='CallOfTheWild, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null';dynamic=$false;location='X:\lab\extra';mvid='8caab254-aacf-4811-8093-44b9184e6e53';sha256='4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915' }
        }
        Write-Json (Get-RunPath $Run 'runtime-loader-inventory.json') ([ordered]@{ synthetic = $note; runId = $Run; scenario = $scenario; commit = $script:commit; dllSha256 = $script:dll; dllMvid = 'synthetic-mvid'; status = 'PASS'; observations = [ordered]@{ modEntries = $mods; loadedAssemblies = $assemblies; capturedInNativeProcess = $true; processId = 7 }; errors = @() })
        Write-Json (Get-RunPath $Run 'runtime-artifacts.json') ([ordered]@{ synthetic = $note; runId = $Run; scenario = $scenario; artifacts = @([ordered]@{ relativePath = 'runtime-loader-inventory.json'; sha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-loader-inventory.json')) }) })
    }
    Write-Json (Get-ReceiptPath $Run) ([ordered]@{ synthetic = $note; runId = $Run; token = $token; phase = 'restored'; preparedAtUtc = $started.AddSeconds(2).ToString('o'); restoredAtUtc = $started.AddSeconds(18).ToString('o'); modsDigestBefore = $b64; saveInventoryDigestBefore = $c64; restoredModsDigest = $b64; restoredSaveInventoryDigest = $c64
        modsRestored = $true; saveProtectionPassed = $true; baselineImmutable = $true; workingRestored = $true; saveWriteAllowlistPassed = $true; restorationErrors = @(); startupSmokeScenario = $scenario; startupSmokeRewrite = $rewrite })
    Write-Json (Get-ReceiptPath $Run 'transactions') ([ordered]@{ synthetic = $note; runId = $Run; token = $token; phase = 'restored'; preparedAtUtc = $started.AddSeconds(3).ToString('o'); restoredAtUtc = $started.AddSeconds(17).ToString('o'); packageSha256 = $(if ($observer) { $script:observerHash } else { $script:packageHash }); beforeDigest = $b64; restoredDigest = $b64; stagingMode = $(if ($base) { 'base-game-only-kmc' } elseif ($observer) { 'live-clone-minus-kmc-plus-observer' } else { 'live-clone-plus-kmc-overlay' }) })
    if ($base) {
        $digest = Get-Text 'the loader''s files'; Write-Json (Get-RunPath $Run 'base-game-isolation-admission.json') ([ordered]@{ synthetic = $note; runId = $Run; transactionToken = $token; stagingMode = 'base-game-only-kmc'; dependencies = [ordered]@{ dependencyDigest = $digest } })
        $proof = [ordered]@{ synthetic = $note; runId = $Run; stagingMode = 'base-game-only-kmc'; dependencyDigest = $digest; runtimeLoaderInventorySha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-loader-inventory.json')); transactionStateSha256 = (Get-KmcVerdictSha256 (Get-ReceiptPath $Run 'transactions')) }
        foreach ($name in @('stageVerified','dependenciesUnchanged','processExited','modsRestored','saveProtectionPassed','gameReportedPass','nativeInventoryObserved','nativeCompatibilityQualified')) { $proof[$name] = $true }; Write-Json (Get-RunPath $Run 'base-game-isolation-result.json') $proof
    }
    Write-Json (Get-OwnerPath $Run) ([ordered]@{ synthetic = $note; runId = $Run; transactionToken = $token; scenario = $scenario; packageSha256 = $script:packageHash; dllSha256 = $script:dll })
    Set-Written $Run $started.AddSeconds(19)
}
# Files are written when the run says so, not when this test makes them.
function Set-Written([string]$Run, [DateTimeOffset]$At) {
    foreach ($path in @(Get-ChildItem -LiteralPath (Get-RunPath $Run '') -Recurse -File | ForEach-Object { $_.FullName }) + @((Get-ReceiptPath $Run), (Get-ReceiptPath $Run 'transactions') | Where-Object { Test-Path -LiteralPath $_ })) { [IO.File]::SetLastWriteTimeUtc($path, $At.UtcDateTime) }
    foreach ($file in @((Get-SnapshotPath $Run), (Get-OwnerPath $Run))) { if (Test-Path -LiteralPath $file) { $folder = Split-Path -Parent $file; [IO.File]::SetLastWriteTimeUtc($file, $At.UtcDateTime); [IO.Directory]::SetCreationTimeUtc($folder, $At.UtcDateTime); [IO.Directory]::SetLastWriteTimeUtc($folder, $At.UtcDateTime) } }
}

$undo = New-Object Collections.Generic.List[object]; $kept = $null
function Save-Before([string]$Path) { $undo.Add(@($Path, $(if (Test-Path -LiteralPath $Path) { [IO.File]::ReadAllBytes($Path) } else { $null }), $(if (Test-Path -LiteralPath $Path) { [IO.File]::GetLastWriteTimeUtc($Path) }))) }
function Read-Own([string]$Path) { return ([IO.File]::ReadAllText($Path) | ConvertFrom-Json) }
function Edit-Json([string]$Path, [scriptblock]$Change) { Save-Before $Path; $value = Read-Own $Path; & $Change $value | Out-Null; Write-Json $Path $value }
# The ledger's own hashes follow the changed files, so that only the content is left to give it away.
function Set-Sealed($Book, [string]$Run) {
    foreach ($case in $Book.cases) { foreach ($attempt in @($case.attempts)) { $native = $(if ($case.selection -clike 'manual/*') { $attempt.guard } else { $attempt }); if ($native.runId -ceq $Run) { $fresh = Get-KmcVerdictAttempt $lab $Run; foreach ($name in @('files','transactionSha256','stagingSha256')) { $native.$name = $fresh.$name } } } }
}
function Edit-Run($Book, [string]$Run, [string]$Leaf, [scriptblock]$Change) {
    Edit-Json (Get-RunPath $Run $Leaf) $Change
    if ($Leaf -ceq 'runtime-game-result.json') { $hash = Get-KmcVerdictSha256 (Get-RunPath $Run $Leaf); Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.gameResultSha256 = $hash } }
    Set-Sealed $Book $Run
}
function Edit-Receipt($Book, [string]$Run, [scriptblock]$Change, [string]$Kind = 'run-transactions') { Edit-Json (Get-ReceiptPath $Run $Kind) $Change; Set-Sealed $Book $Run }
function Edit-Budget([scriptblock]$Change) { Edit-Json $budgetPath $Change }
function Get-Entry($Budget, [string]$Run) { return @($Budget.entries | Where-Object { $_.selection.EndsWith('/launch/' + $Run) })[0] }
function Get-Case($Book, [string]$Selection) { return @($Book.cases | Where-Object { $_.selection -ceq $Selection })[0] }
function Remove-Run([string]$Run) { foreach ($path in @(@(if (Test-Path -LiteralPath (Get-RunPath $Run '')) { Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File | ForEach-Object { $_.FullName } }) + (Get-ReceiptPath $Run) + (Get-ReceiptPath $Run 'transactions') + (Get-SnapshotPath $Run) + (Get-OwnerPath $Run))) { if (Test-Path -LiteralPath $path) { Save-Before $path; [IO.File]::Delete($path) } }; foreach ($folder in @((Get-RunPath $Run ''), (Split-Path -Parent (Get-SnapshotPath $Run)), (Split-Path -Parent (Get-OwnerPath $Run)))) { if (Test-Path -LiteralPath $folder) { [IO.Directory]::Delete($folder) } } }
function Remove-Launch([string]$Run) { Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { -not $_.selection.EndsWith('/launch/' + $Run) }) } }
function Set-Unrun($Book, [string]$Selection) { $case = Get-Case $Book $Selection; $case.status = 'NOT RUN'; $case.attempts = @(); $case.next = 'Run it.'; Remove-Run (Get-RunName $Selection); Remove-Launch (Get-RunName $Selection) }
# A further run beside the set, with its launch; everything of it goes with the undo.
function Add-Run($Book, [string]$Selection, [string]$Run, [string]$Status, [string]$When, $Names) {
    Save-Before $budgetPath; $count = $script:entries.Count
    $id = Add-Launch $Selection $Run $(if ($Status -ceq 'PASS') { 'completed' } else { 'failed' }) ([DateTimeOffset]$When)
    $budget = Read-Own $budgetPath
    # These mutations append to the temporary ledger. The baseline list always has the same length.
    $script:entries[$count].batchId = 'synthetic-budget:followup' + [Math]::Floor($budget.entries.Count / 2)
    $budget.entries = @($budget.entries) + @($script:entries[$count])
    $script:entries.RemoveAt($count); Write-Json $budgetPath $budget
    New-SyntheticRun $Selection $Run $Status $When $Names
    foreach ($file in @(Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File)) { $undo.Add(@($file.FullName, $null)) }; $undo.Add(@((Get-SnapshotPath $Run), $null)); $undo.Add(@((Get-OwnerPath $Run), $null)); foreach ($kind in @('run-transactions','transactions')) { $undo.Add(@((Get-ReceiptPath $Run $kind), $null)) }
    $attempt = Get-KmcVerdictAttempt $lab $Run; if ($Status -cne 'PASS') { $attempt.cause = 'a synthetic failure' }; return $attempt
}
# A launch that started no game. As "Before" it failed under the lock on a changed display, as its launcher really leaves that: two errors, the second
# from looking for the run's own save root that it had not made yet, the profile settled, no request and no receipt. Otherwise it had staged its
# package, and its request was refused: both receipts, the request, and no orchestration.
function Add-Unstarted($Book, [string]$Selection, [string]$Run, [string]$When, [switch]$Before) {
    $null = Add-Run $Book $Selection $Run 'FAIL' $When @(); $first = $(if ($Before) { 'Unsupported Cavalier display at preflight or launch (mode 1920x1080, logical 1536x864, remote False).' } else { 'Runtime request branch is outside the KMC prefix.' })
    foreach ($leaf in @('orchestration.json','runtime-game-result.json','cavalier-display-start.json','observer-request.json','runtime-artifacts.json','runtime-loader-inventory.json') + $(if ($Before) { @('runtime-request.json') } else { @() })) { [IO.File]::Delete((Get-RunPath $Run $leaf)) }
    if ($Before) { foreach ($kind in @('run-transactions','transactions')) { [IO.File]::Delete((Get-ReceiptPath $Run $kind)) }; [IO.File]::Delete((Get-OwnerPath $Run)) }
    $root = 'X:\lab\runtime-staging\persistence-' + $Run + '\Saved Games'; $errors = @($first) + @(if ($Before) { "Isolated cold root inventory failed: Cannot find path '$root' because it does not exist." })
    Edit-Json (Get-RunPath $Run 'launcher-failure.json') { param($j) $j.launchIssued = $false; $j.errors = @($first) }; Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.errors = $errors; $j.gameResultSha256 = $null }
    $late = Get-KmcVerdictAttempt $lab $Run; $late.cause = $first; return $late
}
# A start that Steam refused: the display receipt was written, no process was found, both transactions and the profile are back.
function Add-Unattributed($Book, [string]$Selection, [string]$Run, [string]$When) {
    $null = Add-Run $Book $Selection $Run 'FAIL' $When @(); $errors = @('This command cannot be run due to the error: the system cannot find the file specified.'); foreach ($leaf in @('runtime-game-result.json','runtime-artifacts.json','runtime-loader-inventory.json')) { [IO.File]::Delete((Get-RunPath $Run $leaf)) }
    Edit-Json (Get-RunPath $Run 'launcher-failure.json') { param($j) $j.launchIssued = $false; $j.errors = $errors }; Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.errors = $errors; $j.gameResultSha256 = $null }; Edit-Json (Get-RunPath $Run 'orchestration.json') { param($j) foreach ($name in @('kingmakerProcessId','cavalierDisplayReceiptSha256')) { $j.PSObject.Properties.Remove($name) } }
    $late = Get-KmcVerdictAttempt $lab $Run; $late.cause = $errors[0]; return $late
}
function New-Recovery([string]$Run, [string]$When) { return [ordered]@{ synthetic = $note; runId = $Run; status = 'PASS'; mode = 'after-transaction-recovery'; recoveredAtUtc = $When; snapshotSha256 = (Get-KmcVerdictSha256 (Get-SnapshotPath $Run)); paramsSha256 = $b64; prefsSha256 = (Get-Text $prefs); nativeScenarioStatus = 'FAIL'; protectedSavesUnchanged = $true; foreignModsUnchanged = $true; gameAbsent = $true; lockReleased = $true; acceptedNativeCacheChanges = @() } }
# The recovery of a run that could not settle its own profile, in the order of the real one: blocked at the launcher's end, never settled, then put
# back from the run's own snapshot before anything else was launched.
function Add-Recovery([string]$Run, [string]$When) {
    Edit-Json (Get-RunPath $Run 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.saveProtectionPassed = $false }
    $path = Get-RunPath $Run 'cavalier-profile-settled.json'; Save-Before $path; [IO.File]::Delete($path); $path = Get-RunPath $Run 'profile-recovery.json'; Save-Before $path
    Write-Json $path (New-Recovery $Run $When)
}
# A run of an older package with the same DLL, from before the candidate's own.
function Add-Older($Book, [string]$Selection, [string]$Run) {
    $now = @($script:commit, $script:packageHash); $script:commit = 'e' * 40; $script:packageHash = 'd' * 64
    try { return (Add-Run $Book $Selection $Run 'PASS' '2026-12-18T12:00:00Z' @()) } finally { $script:commit = $now[0]; $script:packageHash = $now[1] }
}
function New-History($Attempt, [string]$Selection, [string]$Dll) { return [pscustomobject]@{ runId = $Attempt.runId; entry = $Attempt.entry; selection = $Selection; result = $Attempt.result; commit = 'e' * 40; dllSha256 = $Dll; gameResultSha256 = $Attempt.files.'runtime-game-result.json'; note = 'an older build' } }
# A run of an older build under this ID, listed as history, and after it a launch on the candidate that was refused because the ID was taken.
function Add-Earlier($Book, [string]$Selection, [string]$Run) {
    $now = @($script:commit, $script:dll); $script:commit = 'e' * 40; $script:dll = 'e' * 64
    try { $old = Add-Run $Book $Selection $Run 'PASS' '2026-12-18T12:00:00Z' @() } finally { $script:commit = $now[0]; $script:dll = $now[1] }
    $Book.earlier = @($Book.earlier) + @([pscustomobject]@{ runId = $Run; entry = $old.entry; selection = $Selection; result = 'PASS'; commit = 'e' * 40; dllSha256 = 'e' * 64; gameResultSha256 = $old.files.'runtime-game-result.json'; note = 'an older build' })
    $key = $(if ($Selection -clike 'plan/*') { 'cavalier-plan/' + $Selection.Substring(5) } else { $Selection + '/-' })
    Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:reused'; kind = 'native'; selection = $key + '/launch/' + $Run; launch = $true; batchId = 'synthetic-budget:other'; batchKey = $key; status = 'failed'; startedUtc = '2026-12-19T10:10:00Z'; endedUtc = '2026-12-19T10:10:09Z' }) }
    return [pscustomobject]@{ runId = $Run; entry = 'synthetic-budget:reused'; result = 'FAIL'; refused = $true; cause = 'its run ID was taken by a run of an older build' }
}
function Undo-All { for ($i = $undo.Count - 1; $i -ge 0; $i--) { if ($null -eq $undo[$i][1]) { if (Test-Path -LiteralPath $undo[$i][0]) { [IO.File]::Delete($undo[$i][0]) } } else { [void][IO.Directory]::CreateDirectory((Split-Path -Parent $undo[$i][0])); [IO.File]::WriteAllBytes($undo[$i][0], $undo[$i][1]); [IO.File]::SetLastWriteTimeUtc($undo[$i][0], $undo[$i][2]); if ((Split-Path -Leaf $undo[$i][0]) -cin @('snapshot.json','owner.json')) { $folder = Split-Path -Parent $undo[$i][0]; [IO.Directory]::SetCreationTimeUtc($folder, $undo[$i][2]); [IO.Directory]::SetLastWriteTimeUtc($folder, $undo[$i][2]) } } }; $undo.Clear(); foreach ($name in @('runtime-backups','runtime-evidence','runtime-staging')) { $place = Join-Path $lab $name; if (Test-Path -LiteralPath $place) { foreach ($folder in @(Get-ChildItem -LiteralPath $place -Directory | Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Recurse -File).Count -eq 0 })) { Remove-Item -LiteralPath $folder.FullName -Recurse } } } }
function Get-Book { return ($script:text | ConvertFrom-Json) }
# The author still claims a release; the verdict must be HOLD, for the expected reason.
function Refuse([string]$Name, [string]$Pattern, [scriptblock]$Change) {
    $book = Get-Book; & $Change $book | Out-Null
    $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    $said = @($verdict.refusals) + @($verdict.gaps)
    Check ($verdict.recommendation -ceq 'HOLD' -and (Find-Text $said $Pattern) -and (Find-Text $verdict.refusals 'but its evidence gives "HOLD"')) ('refused: ' + $Name)
    if (-not (Find-Text $said $Pattern)) { foreach ($line in ($said | Select-Object -First 4)) { Write-Output ('        said: ' + $line) } }
}

# The set itself, made in the scope and inside the try of the gate that uses it: . $NewSet
$NewSet = {
    # The contract's points that nothing can show yet each get a stand-in of their own, and the play sheet a stand-in for the missing session. The
    # owner's merges are not in this source, so each child is accepted by its own line of one stand-in review.
    $stand = Read-Own $KmcVerdictContractPath; $stand.manualSession = 'synthetic-manual-session'; $stand.merges = [pscustomobject]@{}
    foreach ($point in @($stand.points)) { if (@($point.shown).Count -eq 0) { $point.shown = @(, @(('plan/synthetic-' + ([string]$point.path + '-' + [string]$point.order).ToLowerInvariant().Replace('!', 'no')), ('case ' + $point.id + ' stand-in'))) } }
    foreach ($row in @($stand.observations)) { $row.checks = @([pscustomobject]@{ at = 'cavalierIsolatedCold.shown[name=' + $row.name + '].held'; is = $true }) }
    $full = Join-Path $lab 'contract.json'; Write-Json $full $stand; $selections = @(Get-KmcVerdictSelections $stand)
    $wanted = @{}; $builds = @{}; $modes = @{}
    foreach ($selection in $selections) { $wanted[$selection] = @(); $builds[$selection] = @(); $modes[$selection] = @($false) }
    $wanted['plan/mark-save'] = @('save','case Q11.mark each rider pays for a distinct Challenge on the one persistent enemy',
        'case Q02.twenty a mounted level 20 rider saves with the same animal')
    $wanted['plan/peace-mark'] = @('save','case Q11.mark each rider pays one use for a Challenge before any fight',
        'case Q11.mark the save at peace keeps both marks, their spent uses and the mounted pair')
    foreach ($point in @($stand.points)) { foreach ($way in @($point.shown)) { $parts = @($way); $selection = [string]$parts[0]; $wanted[$selection] += @($parts | Select-Object -Skip 1 | Where-Object { $_ -cnotin $wanted[$selection] })
        $build = [ordered]@{ order = $(if ($point.order -ceq '-') { 'Sword' } elseif ($point.order -clike '!*') { 'Lion' } else { [string]$point.order }) }; if ($point.path -ceq 'Gendarme') { $build.archetype = 'Archetype.Gendarme' }; $builds[$selection] += $build; if ($point.mode -ceq 'TB') { $modes[$selection] = @($false, $true) } } }
    # The stand-in source: the switch, the plans of the stand-in runs, and readers of the same names that assert what a record holds by name.
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) ("class Switch`n{`n" + ($KmcVerdictSwitchLine -f 'false') + "`n}`n")
    # The plans with a name of their own come from the commits the contract names for them, whole: their cases, actors and modes are theirs and not
    # the contract's. So the complete set passes only if every case the contract asks for is really in its plan.
    $plans = @($selections | Where-Object { $_ -clike 'plan/*' })
    foreach ($selection in @($plans | Where-Object { $null -ne (Read-KmcVerdict $contract ('plans.' + $_.Substring(5))) })) {
        $plan = Get-PlanText $selection.Substring(5); $wanted[$selection] = @('identity','hires','steps','arithmetic') + @(($plan | ConvertFrom-Json).cases | ForEach-Object { 'case ' + $_ }); Write-Text (Join-Path $source ('scripts\runtime\cavalier-plans\' + $selection.Substring(5) + '.json')) $plan
    }
    foreach ($selection in @($plans | Where-Object { $null -eq (Read-KmcVerdict $contract ('plans.' + $_.Substring(5))) })) { $actors = [ordered]@{}; $n = 0; foreach ($build in $builds[$selection]) { $n++; $actors['a' + $n] = $build }; $steps = @(foreach ($turns in $modes[$selection]) { [ordered]@{ do = 'mode'; turnBased = $turns } })
        Write-Json (Join-Path $source ('scripts\runtime\cavalier-plans\' + $selection.Substring(5) + '.json')) ([ordered]@{ synthetic = $note; name = $selection.Substring(5); actors = $actors; cases = @($wanted[$selection] | Where-Object { $_ -clike 'case *' } | ForEach-Object { $_.Substring(5) }); steps = $steps }) }
    $planRows = foreach ($selection in $plans) {
        $first = Get-RunName $selection
        $runs = @($first, ($first -replace '01$', '02'))
        if ($selection -ceq 'plan/lion-keep') {
            $runs = @('cav08-plan-lion-keep-01','cav08-plan-lion-keep-03','cav08-plan-lion-keep-04','cav08-plan-lion-keep-05','cav08-plan-lion-keep-06','cav08-plan-lion-keep-07',
                'cav08-plan-lion-keep-08','cav08-plan-lion-keep-09','cav08-plan-lion-keep-10','cav08-plan-lion-keep-11')
        } elseif ($selection -ceq 'plan/own-save') {
            $runs += 'cav08-plan-own-save-03','cav08-plan-own-save-04','cav08-plan-own-save-05','cav08-plan-own-save-10','cav08-plan-own-save-11','cav08-plan-own-save-12','cav08-plan-own-save-13',
                'cav08-plan-own-save-14','cav08-plan-own-save-15','cav08-plan-own-save-16','cav08-plan-own-save-17'
        }
        [ordered]@{ name = $selection.Substring(5); sha256 = (Get-Text $selection); runs = $runs }
    }
    Write-Json (Join-Path $source 'scripts\runtime\cavalier-plans\manifest.json') ([ordered]@{ schema = 1; plans = @($planRows) })
    Write-Text (Join-Path $source 'scripts\runtime\RuntimeHarness.Common.ps1') ("# $note`nfunction Read-KmcJson([string]`$Path) { return ([IO.File]::ReadAllText(`$Path) | ConvertFrom-Json) }`nfunction Get-KmcSha256([string]`$Path) { return (Get-FileHash -Algorithm SHA256 -LiteralPath `$Path).Hash.ToLowerInvariant() }`n")
    Write-Text (Join-Path $source 'scripts\runtime\Test-KmcObserverResult.ps1') ("# $note`nparam(`$ObserverResultPath,`$RequestPath,`$ObserverRequestPath,`$GameResultPath,[int]`$ExpectedProcessId,`$NotBeforeUtc,`$SourceArchivePath)`n. (Join-Path `$PSScriptRoot 'RuntimeHarness.Common.ps1')`n`$result = Read-KmcJson `$ObserverResultPath`nif (`$result.processId -ne `$ExpectedProcessId -or @(`$result.checks).Count -ne 2 -or `$result.kmcAssemblyLoaded -ne `$false) { throw 'The stand-in observer reader refuses the observer.' }`n" +
        "`$game = `$result.record; foreach (`$row in @(@('observerResultSha256',(Get-KmcSha256 `$ObserverResultPath)),@('observerRequestSha256',(Get-KmcSha256 `$ObserverRequestPath)),@('archiveMembers',[pscustomobject]@{ sourcePath = `$SourceArchivePath }))) { `$game | Add-Member -NotePropertyName `$row[0] -NotePropertyValue `$row[1] }`n[IO.File]::WriteAllText(`$GameResultPath, (ConvertTo-Json -InputObject `$game -Depth 20))`n")
    Write-Text (Join-Path $source 'scripts\runtime\Test-RuntimeGameResult.ps1') ("# $note`nparam(`$GameResultPath,`$RequestPath,`$FingerprintPath,[int]`$ExpectedProcessId,`$NotBeforeUtc,[switch]`$RequirePass,`$PackagePath)`n`$game = [IO.File]::ReadAllText(`$GameResultPath) | ConvertFrom-Json`nif (`$game.status -cne 'PASS' -or `$game.processId -ne `$ExpectedProcessId) { throw 'The stand-in reader of the game record refuses it.' }`n")
    Write-Text (Join-Path $source 'scripts\runtime\Test-RuntimeResult.ps1') ("# $note`nparam(`$ResultPath,`$RequestPath,`$PackagePath)`nif (([IO.File]::ReadAllText(`$ResultPath) | ConvertFrom-Json).status -cne 'PASS') { throw 'The stand-in reader of the launcher record refuses it.' }`n")
    Write-Text (Join-Path $source 'scripts\runtime\CavalierCombatFixture.ps1') ("# $note`nfunction Assert-StandIn(`$Cold) { if (@(`$Cold.steps).Count -eq 0) { throw 'The stand-in plan holds no executed step.' }; `$bad = @(`$Cold.shown | Where-Object { `$_.held -ne `$true }); if (`$bad.Count) { throw ('The stand-in assertion failed: ' + `$bad[0].name) }; return ,@(`$Cold.shown | ForEach-Object { `$_.name }) }`n" +
        ((@('Assert-KmcCavalierPlanEvidence','Assert-KmcCavalierTacticianEvidence','Assert-KmcCavalierTacticianLifeEvidence','Assert-KmcCavalierBannerEvidence') | ForEach-Object { 'function ' + $_ + '($Request, $Cold, [switch]$PassThru) { return (Assert-StandIn $Cold) }' }) -join "`n") + "`n")
    [void](Invoke-SourceGit @('init','--quiet')); $reviewed = New-SourceCommit 'reviewed'
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) ("class Switch`n{`n" + ($KmcVerdictSwitchLine -f 'true') + "`n}`n"); $script:commit = New-SourceCommit 'switch'
    $tree = [string](Invoke-SourceGit @('rev-parse','HEAD^{tree}')); $foreign = [string](Invoke-SourceGit @('commit-tree',$tree,'-m','unrelated'))

    $dllBytes = $utf8.GetBytes($note); $script:dll = Get-KmcVerdictHash $dllBytes; $package = New-Package 'synthetic' $script:commit $dllBytes; $script:packageHash = $package.packageSha256
    $observer = New-Package 'synthetic-observer' $script:commit ($utf8.GetBytes('observer, ' + $note)); $script:observerHash = $observer.packageSha256
    $minute = 0
    $cases = foreach ($selection in @($selections | Sort-Object { $_ -cin 'cavalier-own-cold','lion/reload','mark/reload','peace/reload','transfer/reload','cavalier-mammoth-cold' }, { $_ -cne 'cavalier-public-create' }, { $_ })) {
        $run = Get-RunName $selection; $minute++; $when = ([DateTimeOffset]'2026-12-19T11:00:00Z').AddMinutes($minute); $manual = $selection -clike 'manual/*'; $native = $(if ($manual) { 'synthetic-manual-session' } else { $selection })
        if ($selection -cin 'lion/reload','mark/reload','peace/reload','transfer/reload') { $native = 'cavalier-own-cold' }
        [void](Add-Launch $native $run 'completed' $when); New-SyntheticRun $native $run 'PASS' $when.ToString('o') $wanted[$selection]; Write-Budget; $attempt = Get-KmcVerdictAttempt $lab $run
        if ($manual) {
            $record = 'play/' + $run + '.json'; $session = 'play-synthetic-' + $selection.Substring(7).ToLowerInvariant()
            Write-Json (Join-Path $lab $record) ([ordered]@{ synthetic = $note; schema = 'kmc-cavalier-play-2'; step = $selection.Substring(7); session = $session; guardRunId = $run; player = 'nobody'; dllSha256 = $script:dll; packageSha256 = $script:packageHash; mods = @('KingmakerMountedCombat'); mode = 'real time'; save = 'of the session''s own root'
                observations = @($wanted[$selection] | ForEach-Object { [ordered]@{ name = $_; expected = 'synthetic'; seen = 'synthetic'; result = 'PASS' } }) })
            $attempt = [ordered]@{ session = $session; result = 'PASS'; cause = $null; record = $record; recordSha256 = (Get-KmcVerdictSha256 (Join-Path $lab $record)); guard = $attempt }
        }
        $attempts = @($attempt)
        $extra = @(switch -CaseSensitive ($selection) {
            'cavalier-own-cold' { 'cav08-own-cold-30','cav08-own-cold-05','cav08-own-cold-06' }
            'plan/own-save' { 'cav08-plan-own-save-03' }
            'lion/reload' { 'cav08-lion-cold-06' }
            'plan/lion-keep' { 'cav08-plan-lion-keep-06' }
        })
        foreach ($run in $extra) {
            $minute++
            $when = $when.AddMinutes(1)
            [void](Add-Launch $native $run 'completed' $when); New-SyntheticRun $native $run 'PASS' $when.ToString('o') $wanted[$selection]; Write-Budget
            $attempts += Get-KmcVerdictAttempt $lab $run
        }
        [ordered]@{ selection = $selection; status = 'PASS'; attempts = $attempts; blocked = $null; next = $null }
    }
    $gateSteps = @('build','FAST components','FAST Validate-Source.ps1') + @($stand.gates | ForEach-Object { 'FOCUSED ' + $_ }) + @('CANDIDATE Test-Harness.ps1','CANDIDATE Test-PairedActivationContracts.ps1','CANDIDATE Test-RuntimeArtifactManifestContract.ps1','CANDIDATE assembly Kingmaker'); $gateId = 'synthetic-budget:gate'; $gateSelection = 'Candidate: ' + ($gateSteps -join ', ')
    $script:entries.Add([ordered]@{ entryId = $gateId; kind = 'tier'; selection = $gateSelection; launch = $false; status = 'completed'; startedUtc = '2026-12-19T09:30:00Z'; endedUtc = '2026-12-19T09:40:00Z' }); Write-Budget
    $gateText = (@(('Workflow budget: admitted tier "' + $gateSelection + '" as ' + $gateId + '; budget synthetic-budget: ' + $note)) + @($gateSteps | ForEach-Object { '    PASS something of ' + $_; 'PASS ' + $_ + ' (1.0s)' }) + @(('Workflow budget: completed ' + $gateId + '; budget synthetic-budget'), ('TIER CANDIDATE PASS=' + $gateSteps.Count + ' FAIL=0 (1.0 min)'), ('DLL=' + $script:dll.ToUpperInvariant() + ' SIZE=1'), ('GATE-EXIT=0 ELAPSED-MIN=1 HEAD=' + $script:commit))) -join "`r`n"
    $gateLog = Join-Path $lab 'logs\gate.log'; Write-Text $gateLog $gateText
    $reviewFolder = Join-Path $lab 'reviews\all'; Write-Json (Join-Path $reviewFolder 'run.json') ([ordered]@{ synthetic = $note; candidate = $reviewed; snapshotHead = $reviewed; snapshotDirtyEntries = 0; exit = 0; resultPresent = $true }); Write-Text (Join-Path $reviewFolder 'review.md') ("## VERDICT`n`n" + (@(@($stand.children) + @('COMBINED') + @($stand.issues.PSObject.Properties | ForEach-Object { Read-KmcVerdictList $_.Value 'accepts' }) | Sort-Object -Unique | ForEach-Object { '**VERDICT ' + $_ + ': ACCEPT**' }) -join "`n"))
    Write-ReviewEvents $reviewFolder ([IO.File]::ReadAllText((Join-Path $reviewFolder 'review.md')))
    $receipt = [ordered]@{ receipt = 'reviews/all'; reviewSha256 = (Get-KmcVerdictSha256 (Join-Path $reviewFolder 'review.md')); runSha256 = (Get-KmcVerdictSha256 (Join-Path $reviewFolder 'run.json')) }
    $script:text = [ordered]@{ schema = 'kmc-cavalier-verdict-2'; purpose = 'validator-test'; recommendation = $KmcVerdictComplete
        candidate = [ordered]@{ state = 'frozen'; reviewedCommit = $reviewed; commit = $script:commit; tree = $tree; dllSha256 = $script:dll; dllMvid = 'synthetic-mvid'; packageManifest = $package.packageManifest; packageManifestSha256 = $package.packageManifestSha256; packageSha256 = $package.packageSha256; observer = $observer }
        regression = [ordered]@{ log = 'logs/gate.log'; logSha256 = (Get-KmcVerdictSha256 $gateLog) }; cases = @($cases); uncovered = @(); earlier = @()
        reviews = @(@($stand.children) + @('COMBINED') | ForEach-Object { [ordered]@{ child = $_; verdict = 'accepted'; commit = $reviewed; receipt = $receipt.receipt; reviewSha256 = $receipt.reviewSha256; runSha256 = $receipt.runSha256; next = $null } })
        issues = @($stand.issues.PSObject.Properties | ForEach-Object { [ordered]@{ id = $_.Name; level = [string]$_.Value.level; status = $(if ($_.Value.level -ceq 'blocking') { 'closed' } else { 'open' }); text = 'a synthetic issue'
            resolution = @(Read-KmcVerdictList $_.Value 'accepts' | ForEach-Object { [ordered]@{ subject = $_; commit = $reviewed; receipt = $receipt.receipt; reviewSha256 = $receipt.reviewSha256; runSha256 = $receipt.runSha256 } }) } }) } | ConvertTo-Json -Depth 12

}
