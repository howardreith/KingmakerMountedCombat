# Third part of the gate of Sprint 08C (C08C-1), beside Test-CavalierVerdict.ps1 and Test-CavalierVerdictRefusals.ps1: the same rules on what the lab really holds. The
# Sprint 04 milestone with its own frozen readers and deliberate changes of a copy, older charge and Tactician records, the genuine reader of the removal
# observer on a made record, a real gate log, and real incidents. It reads the lab and writes below its own temporary folder, beside checkouts of those
# readers' sources below the lab's analysis-cache. Nothing here starts the game, the launcher or a budget, and an older build never qualifies this class.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$LabRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $LabRoot) { $LabRoot = [IO.Path]::GetFullPath((Join-Path $repo '..\..')) }
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdict.ps1')
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdictFixture.ps1')
try {
    # ---- 1. Real evidence, read only and copied: the Sprint 04 milestone with its own frozen readers. An older build, so it can never qualify this class.
    $real = 'b6febe99821c49188c86e33c4e39487bd2088577'; $package = Join-Path $LabRoot 'artifacts\KingmakerMountedCombat-0.2.22-cav04-combined-b6febe99-diagnostic.zip.manifest.json'; $good = 'cav04-plan-mighty-l11-02'; $bad = 'cav04-plan-mighty-l11-01'
    if ((Test-Path -LiteralPath $package) -and (Invoke-KmcVerdictGit $repo @('cat-file','-e',($real + '^{commit}'))).code -eq 0 -and @($good, $bad | Where-Object { -not (Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $_))) }).Count -eq 0) {
        $manifest = Read-KmcVerdictJson $package; $launches = @(Read-KmcVerdictLaunches $LabRoot)
        $candidate = [pscustomobject]@{ commit = $real; reviewed = $real; dllSha256 = [string]$manifest.dllSha256; dllMvid = [string]$manifest.dllMvid; packageSha256 = [string]$manifest.packageSha256; packagePath = $package.Substring(0, $package.Length - 14); observerSha256 = $null; packagedAt = (ConvertTo-KmcVerdictTime $manifest.generatedAtUtc)
            plans = @(((Invoke-KmcVerdictGit $repo @('show',($real + ':scripts/runtime/cavalier-plans/manifest.json'))).lines -join "`n" | ConvertFrom-Json).plans) }
        $check = Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot $good) 'plan/mighty-l11' $candidate $LabRoot $false $launches
        foreach ($line in (@($check.wrong) + @($check.pending))) { Write-Output ('    real pass: ' + $line) }
        Check ($check.wrong.Count -eq 0 -and $check.pending.Count -eq 0) 'real evidence: the restored pass of cav04-plan-mighty-l11-02 is bound to its own build, launch, package and receipts'
        $old = Get-KmcVerdictAttempt $LabRoot $bad; $old.result = 'PASS'; $refused = Test-KmcVerdictRun $old 'plan/mighty-l11' $candidate $LabRoot $false $launches
        Check ((Find-Text $refused.wrong 'another build than the candidate') -and (Find-Text $refused.wrong 'ended it as failed, not as passed')) 'real evidence: the run whose last reader failed is refused as a pass, and as another build'
        Check ((Read-KmcVerdict (Read-KmcVerdictJson (Join-Path $LabRoot ('runtime-evidence\' + $bad + '\runtime-game-result.json'))) 'status') -ceq 'PASS') 'although its game record says PASS'
        Check (Find-Text (Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot $good) 'plan/supreme-l20' $candidate $LabRoot $false $launches).wrong 'did not play plan/supreme-l20') 'real evidence: a pass counts for its own plan only'
        # The same run in a lab of its own, for changes no reader of the real lab ever sees. Its paths follow, its hashes follow.
        $copy = Join-Path $temp 'real'; $from = $LabRoot.TrimEnd('\').Replace('\', '\\'); $to = $copy.Replace('\', '\\'); $folder = Join-Path $copy ('runtime-evidence\' + $good); $whole = @{}
        foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $good)) -File)) { $whole[$file.Name] = [IO.File]::ReadAllText($file.FullName).Replace($from, $to) }
        $producer = 'cav02-foundation-horse-01'; foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $producer)) -File -Filter '*.json')) { Write-Text (Join-Path $copy ('runtime-evidence\' + $producer + '\' + $file.Name)) ([IO.File]::ReadAllText($file.FullName)) }
        function Add-Copy([string]$Name, [scriptblock]$Change) {
            foreach ($leaf in $whole.Keys) { Write-Text (Join-Path $folder $leaf) $whole[$leaf] }
            $path = Join-Path $folder 'runtime-game-result.json'
            if ($null -ne $Change) { $value = Read-Own $path; & $Change $value $value.cavalierIsolatedCold.combatFixture.plan | Out-Null; Write-Text $path (ConvertTo-Json -InputObject $value -Depth 40) }
            $final = Join-Path $folder 'runtime-result.json'; $value = Read-Own $final; $value.gameResultSha256 = Get-KmcVerdictSha256 $path; Write-Text $final (ConvertTo-Json -InputObject $value -Depth 12)
            $ask = [pscustomobject]@{ runId = $good; key = 'copy ' + $Name }; Read-KmcVerdictAnswers @($ask) $candidate $copy $repo $KmcVerdictContractPath; return $script:KmcVerdictAnswers[$ask.key]
        }
        $ways = @($points | Where-Object { $_.id -cin @('Q04.eleven','Q04.miss','Q04.later') } | ForEach-Object { @(@($_.shown)[0]) | Select-Object -Skip 1 })
        $clean = Add-Copy 'unchanged' $null
        Check ($clean.accepted -eq $true -and $ways.Count -eq 5 -and @($ways | Where-Object { $_ -cnotin @($clean.passed) }).Count -eq 0) ('real readers accept the real sample and assert every case the contract names of it (' + @($clean.passed).Count + ' assertions)' + $(if ($clean.accepted -ne $true) { ': ' + $clean.failed[0] }))
        foreach ($row in @(@('the miss taken out of the executed steps', { param($j, $p) $p.steps = @($p.steps | Where-Object { $_.id -cnotlike '*miss*' }) }), @('no executed step at all', { param($j, $p) $p.steps = @() }), @('another actor', { param($j, $p) $p.units.rider.id = $p.units.main.id }), @('another order on the actor', { param($j, $p) $p.actors.rider.sheet.orders = @('Lion') }),
                @('another mode', { param($j, $p) $p.finish.mode.turnBased = $true }), @('another plan executed', { param($j, $p) $p.identity.name = 'supreme-l20' }), @('no assertion counted', { param($j, $p) $j.cavalierIsolatedCold.assertionPassCount = 0 }), @('another producer''s save', { param($j, $p) $j.cavalierIsolatedCold.combatFixture.sourceRun = 'cav02-foundation-horse-02' }))) {
            $answer = Add-Copy $row[0] $row[1]
            Check ($answer.accepted -ne $true -and @($answer.passed).Count -eq 0) ('real readers refuse it with ' + $row[0] + ': ' + ([string]@($answer.failed)[0] -replace '\s+', ' ').Substring(0, [Math]::Min(110, ([string]@($answer.failed)[0] -replace '\s+', ' ').Length)))
        }
        # The genuine reader of the game record is asked of every ordinary run, whatever else lies in its folder.
        $answer = Add-Copy 'another process' { param($j, $p) $j.processId = 1 }; Check ($answer.accepted -ne $true) ('real readers refuse another process: ' + ([string]@($answer.failed)[0] -replace '\s+', ' '))
        Write-Text (Join-Path $folder 'observer-result.json') '{}'; $answer = Add-Copy 'another process and a stray observer file' { param($j, $p) $j.processId = 1 }; [IO.File]::Delete((Join-Path $folder 'observer-result.json'))
        Check ($answer.accepted -ne $true -and (Find-Text @($answer.failed) 'a file of the removal observer')) 'and a stray file of the observer does not spare a run that reader'
        # The charge scenarios assert no names: the contract's observations on their real records.
        $strikes = @(@('cav02-strike-base-01','a delivered charge at level 3'),@('cav02-strike-low-01','a delivered charge at level 2'),@('cav02-strike-stop-01','a stopped charge'),@('cav02-strike-pounce-01','a Pounce after the charge strike'),@('cav02-strike-rider-02','the rider first in initiative'),@('cav02-strike-horse-01','the mount first in initiative'),@('cav02-strike-ranger-07','an ordinary rider'),@('cav03-tactician-life-02','life respec revoke'),@('cav03-banner-aura-01','edges straddle'))
        $asks = @($strikes | Where-Object { Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $_[0])) } | ForEach-Object { [pscustomobject]@{ runId = $_[0]; key = 'real ' + $_[0] } }); Read-KmcVerdictAnswers $asks $candidate $LabRoot $repo $KmcVerdictContractPath
        $silent = @($strikes | Where-Object { $_[1] -cnotin @(Read-KmcVerdictList $script:KmcVerdictAnswers['real ' + $_[0]] 'passed') } | ForEach-Object { $_[0] })
        Check ($silent.Count -eq 0) ('real readers and the contract''s observations name what nine older runs showed' + $(if ($silent.Count) { ': not ' + ($silent -join ', ') }))
        # The gate log of that build, from the lab: whole, and not when another build's log stands before it.
        $log = Join-Path $LabRoot 'analysis-cache\cavalier-weekend-20261218\runs\gate-04-b6febe99-1.log'; $older = Join-Path $LabRoot 'analysis-cache\cavalier-weekend-20261218\runs\gate-04-eaef83a5-1.log'
        if ((Test-Path -LiteralPath $log) -and (Test-Path -LiteralPath $older)) {
            $gate = Read-KmcVerdictGate ([IO.File]::ReadAllText($log)) $candidate $LabRoot
            Check ($gate.wrong -ceq '' -and $gate.focused.Count -eq 20 -and 'Test-CavalierMighty.ps1' -cin $gate.focused -and 'Test-CavalierCatalog.ps1' -cnotin $gate.focused) ('a real gate log is one whole invocation with its own steps' + $(if ($gate.wrong) { ': it ' + $gate.wrong }))
            Check ((Read-KmcVerdictGate ([IO.File]::ReadAllText($older) + "`r`n" + [IO.File]::ReadAllText($log)) $candidate $LabRoot).wrong -ceq 'is not one whole invocation of the gate') 'and it is refused behind the log of the build before'
        } else { Write-Output '    UNASSESSED the Sprint 04 gate logs are not on this machine; two checks did not run' }
    } else { Write-Output '    UNASSESSED the Sprint 04 evidence is not on this machine; its checks did not run' }

    # ---- 2. The genuine reader of the removal observer. No such run exists yet, so the record is made here, in the shape of its source, and only that reader
    # and the composition check are asked: they accept it whole, and refuse it with each thing they are there for changed.
    $origin = [string]@((Invoke-KmcVerdictGit $repo @('rev-parse','--verify','--quiet','34091de7^{commit}')).lines)[0]
    if ($origin) {
        $watch = Join-Path $temp 'observer'; $checkout = Join-Path $watch 'analysis-cache\source'; [void][IO.Directory]::CreateDirectory((Split-Path -Parent $checkout)); $ErrorActionPreference = 'Continue'
        $null = & git clone --quiet --shared --no-checkout -c core.longpaths=true $repo $checkout 2>&1; $null = & git -C $checkout -c advice.detachedHead=false checkout --quiet --detach $origin 2>&1; $ErrorActionPreference = 'Stop'
        Add-Type -AssemblyName System.IO.Compression; Add-Type -AssemblyName System.IO.Compression.FileSystem
        $saves = Join-Path $watch 'profile\Saved Games'; $areas = Join-Path $watch 'profile\Areas'; $kept = Join-Path $watch 'cleanup.zks'; $opened = Join-Path $saves 'Manual_2_KMC_CLEANUP.zks'; foreach ($path in @($saves, $areas)) { [void][IO.Directory]::CreateDirectory($path) }
        foreach ($pair in @(@($kept,'0'),@($opened,'1'))) { $zip = [IO.Compression.ZipFile]::Open($pair[0], [IO.Compression.ZipArchiveMode]::Create); try { foreach ($member in @(@('header.json',$pair[1]),@('party.json','p'))) { $writer = New-Object IO.StreamWriter($zip.CreateEntry($member[0]).Open()); $writer.Write($member[1]); $writer.Dispose() } } finally { $zip.Dispose() } }
        $seen = Join-Path $watch 'run'; $token = '5' * 64; $manual = [ordered]@{ internalName = 'KMC_CLEANUP'; fileName = 'Manual_2_KMC_CLEANUP.zks'; sha256 = (Get-KmcVerdictSha256 $kept); length = 1; lastWriteTimeUtcTicks = 1; gameId = 'e736da73-a287-4593-bf7e-1d651bb89bf3'; gameName = 'Baron'; area = 'c' * 32 }
        $names = @('no-KMC-directory-or-DLL-under-Mods','no-KMC-assembly-loaded-in-the-process','UMM-lists-the-observer-and-no-KMC-entry','no-KMC-Harmony-patch-owner','native-save-and-stash-paths-resolve-inside-the-owned-profile','cleanup-archive-bytes-are-exactly-the-prepared-ones','engine-reads-the-cleanup-archive-header-as-declared',
            'the-cleanup-archive-opened-its-own-campaign-and-area','the-world-holds-a-party-and-no-KMC-blueprint-unit','the-engine-raised-no-exception-while-loading-without-KMC','the-engine-logged-nothing-about-KMC-or-its-save-member','the-main-character-moved-through-ordinary-native-input-without-KMC')
        # One child process: composes the record from the made files with the genuine script, then asks the validator's own check about each change.
        $script = Join-Path $watch 'ask.ps1'; Write-Text $script @'
param($Reader, $Source, $Lab, $Run, $Kept, $Out)
$ErrorActionPreference = 'Stop'; . $Reader -Source $Source -LabRoot $Lab
$runtime = Join-Path $Source 'scripts\runtime'; $started = [pscustomobject]@{ kingmakerProcessId = 7; startedAtUtc = '2026-12-19T11:00:00.0000000+00:00' }; $scratch = $Out + '.scratch'; $game = Join-Path $Run 'runtime-game-result.json'; $path = Join-Path $Run 'observer-result.json'
$null = & (Join-Path $runtime 'Test-KmcObserverResult.ps1') -ObserverResultPath $path -RequestPath (Join-Path $Run 'runtime-request.json') -ObserverRequestPath (Join-Path $Run 'observer-request.json') -GameResultPath $game -ExpectedProcessId 7 -NotBeforeUtc $started.startedAtUtc -SourceArchivePath $Kept
$was = [IO.File]::ReadAllText($path); $composed = [IO.File]::ReadAllText($game)
function Ask([scriptblock]$Change, [bool]$Follow) {
    $value = $was | ConvertFrom-Json; & $Change $value | Out-Null; if ($null -ne $Change) { [IO.File]::WriteAllText($path, $(if ($Change.ToString().Trim()) { ConvertTo-Json -InputObject $value -Depth 20 } else { $was })) }
    $record = $composed | ConvertFrom-Json; if ($Follow) { $record.observerResultSha256 = Get-KmcSha256 $path }
    try { Assert-KmcVerdictObserved $runtime $Run $record $started $scratch; return 'accepted' } catch { return [string]$_.Exception.Message } finally { [IO.File]::WriteAllText($path, $was) }
}
$said = [ordered]@{ whole = (Ask { } $false); loaded = (Ask { param($r) $r.observations.absence.kmcAssemblyLoaded = $true } $false); follow = (Ask { param($r) $r.observations.absence.kmcAssemblyLoaded = $true } $true)
    check = (Ask { param($r) $r.checks = @($r.checks | Select-Object -Skip 1); $r.checkPassCount = 11 } $true); process = (Ask { param($r) $r.processId = 8 } $true); world = (Ask { param($r) $r.observations.movement.displacement = 4.0 } $true) }
[IO.File]::WriteAllText($Out, (ConvertTo-Json -InputObject $said))
'@
        Write-Json (Join-Path $seen 'runtime-request.json') ([ordered]@{ synthetic = $note; runId = 'cav08-removal-absent-01'; scenario = 'cavalier-removal-absent'; transactionToken = $token; branch = 'b'; commit = 'c' * 40; productVersion = '0.2.22'; dllSha256 = 'd' * 64; dllMvid = 'm'; cavalierCold = [ordered]@{ manual = $manual; mainId = 'main'; ownerId = 'hire-0'; pawOwnerId = 'hire-1' } })
        Write-Json (Join-Path $seen 'observer-request.json') ([ordered]@{ synthetic = $note; observer = [ordered]@{ version = '1' }; modsRoot = 'C:\Mods'; profileRoot = (Join-Path $watch 'profile') })
        Write-Json (Join-Path $seen 'observer-result.json') ([ordered]@{ schemaVersion = 1; evidenceKind = 'kmc-removal-observer'; runId = 'cav08-removal-absent-01'; transactionToken = $token; processId = 7; startedAtUtc = '2026-12-19T11:00:05.0000000+00:00'; completedAtUtc = '2026-12-19T11:01:00.0000000+00:00'; status = 'PASS'; observerVersion = '1'; observerAssembly = 'KmcRemovalObserver'
            requestSha256 = (Get-KmcVerdictSha256 (Join-Path $seen 'observer-request.json')); stage = 2; checks = @($names | ForEach-Object { [ordered]@{ name = $_; passed = $true } }); checkPassCount = 12; checkFailCount = 0; errors = @()
            observations = [ordered]@{ routing = [ordered]@{ savePath = $saves; stashFolder = $areas }; absence = [ordered]@{ kmcAssemblyLoaded = $false; kmcModsDirectoryPresent = $false; kmcModsDirectories = @(); kmcDllFiles = @(); kmcAssemblies = @(); kmcModEntries = @(); observerModEntryPresent = $true; kmcHarmonyOwners = @(); modsRoot = 'C:\Mods'; modDirectories = @('CallOfTheWild','KmcRemovalObserver') }
                descriptor = [ordered]@{ name = 'KMC_CLEANUP'; type = 'Manual'; gameId = $manual.gameId; gameName = $manual.gameName; area = $manual.area; fileName = $manual.fileName; path = $opened }; world = [ordered]@{ gameId = $manual.gameId; area = $manual.area; mode = 'Default'; party = 3; partyIds = @('main','hire-0','hire-1'); mainCharacter = 'main'; kmcBlueprintUnits = 0; kmcBlueprintUnitIds = @(); inCombat = $false }
                movement = [ordered]@{ mover = 'main'; displacement = 3.0; inCombat = $false; mode = 'Default' }; archive = [ordered]@{ path = $opened; fileName = $manual.fileName; sha256Before = $manual.sha256; sha256After = (Get-KmcVerdictSha256 $opened); changedOnDisk = $true; length = 1 }; log = [ordered]@{ loadWindowExceptions = 0; kmcRelated = @(); exceptions = 0; errors = 0 } } })
        $out = Join-Path $watch 'said.json'; $ErrorActionPreference = 'Continue'; $saved = $env:PSModulePath; $env:PSModulePath = $null
        $heard = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $script -Reader $KmcVerdictReaderPath -Source $checkout -Lab $watch -Run $seen -Kept $kept -Out $out 2>&1 | ForEach-Object { [string]$_ }); $env:PSModulePath = $saved; $ErrorActionPreference = 'Stop'
        $said = $(if (Test-Path -LiteralPath $out) { Read-Own $out } else { [pscustomobject]@{ whole = ($heard -join ' '); loaded = ''; follow = ''; check = ''; process = ''; world = '' } })
        Check ($said.whole -ceq 'accepted') ('the genuine observer reader composes the preserved record again' + $(if ($said.whole -cne 'accepted') { ': ' + $said.whole }))
        Check ($said.loaded -ceq 'the record was composed from other observer files') 'an observer result that does not belong to the record is refused'
        Check ($said.follow -cmatch 'genuinely absent') 'and one that saw the mod''s assembly loaded, although the record''s hash follows it'
        Check ($said.check -cmatch 'lacks its required check') 'an observer without a required check is refused'
        Check ($said.process -cmatch 'does not bind this run, process') 'another process is refused'
        Check ($said.world -ceq 'the observer''s files give another record than the preserved one') 'a record that differs from what the files give is refused'
    } else { Write-Output '    UNASSESSED the source of the removal observer''s reader (34091de7) is not in this repository; six checks did not run' }

    # ---- 3. Real incidents: three failed runs whose profile was recovered apart, and two old startup checks the contract names.
    $incidents = @('cav02-strike-save-02','cav02-strike-save-03','cav03-party-save-01'); $named = @($contract.resolved | ForEach-Object { [string]$_.runId })
    if (@($incidents + $named | Where-Object { -not (Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-state\run-transactions\' + $_ + '.json'))) }).Count -eq 0) {
        $owing = Join-Path $temp 'incidents'
        function Copy-Snapshot([string]$Run) { Write-Text (Join-Path $owing ('runtime-backups\profile-' + $Run + '\snapshot.json')) ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-backups\profile-' + $Run + '\snapshot.json')))) }
        foreach ($run in $incidents) { Copy-Snapshot $run }
        # Each digest of a recovery taken out, and exchanged for another: none of them settles the run.
        function Test-Digests([string]$Run) {
            $path = Join-Path $owing ('runtime-evidence\' + $Run + '\profile-recovery.json'); $was = [IO.File]::ReadAllText($path); $open = 0
            foreach ($name in @('snapshotSha256','paramsSha256','prefsSha256')) { foreach ($other in @($null, $c64)) {
                $value = $was | ConvertFrom-Json; if ($null -eq $other) { $value.PSObject.Properties.Remove($name) } else { $value.$name = $other }; Write-Json $path $value
                if (Find-Text (Get-KmcVerdictDebt $owing $Run) 'did not start from this run''s own snapshot and settings') { $open++ } } }
            Write-Text $path $was; return $open -eq 6 -and (Get-KmcVerdictDebt $owing $Run).Count -eq 0
        }
        foreach ($run in $incidents + $named) {
            foreach ($kind in @('run-transactions','transactions')) { Write-Text (Join-Path $owing ('runtime-state\' + $kind + '\' + $run + '.json')) ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-state\' + $kind + '\' + $run + '.json')))) }
            foreach ($leaf in @('runtime-request.json','orchestration.json','runtime-result.json','cavalier-display-start.json','profile-recovery.json','launcher-failure.json')) { $path = Join-Path $LabRoot ('runtime-evidence\' + $run + '\' + $leaf); if (Test-Path -LiteralPath $path) { Write-Text (Join-Path $owing ('runtime-evidence\' + $run + '\' + $leaf)) ([IO.File]::ReadAllText($path)) } }
        }
        Check (@($incidents | Where-Object { (Get-KmcVerdictDebt $owing $_).Count -ne 0 }).Count -eq 0) 'real incidents: a recovered profile settles the three failed runs'
        # One old launch stopped after staging and before any game. Its launcher wrote that down, so its two receipts settle it, and nothing less.
        $stopped = 'gunslinger-click-compat-smoke-140'; $failure = Join-Path $owing ('runtime-evidence\' + $stopped + '\launcher-failure.json'); $receipt = Join-Path $owing ('runtime-state\transactions\' + $stopped + '.json'); $was = @([IO.File]::ReadAllText($failure), [IO.File]::ReadAllText($receipt)); $settled = (Get-KmcVerdictDebt $owing $stopped).Count -eq 0
        [IO.File]::Delete($failure); $silent = (Get-KmcVerdictDebt $owing $stopped).Count -ne 0; Write-Text $failure $was[0]; [IO.File]::Delete($receipt); $unstaged = (Get-KmcVerdictDebt $owing $stopped).Count -ne 0; Write-Text $receipt $was[1]
        Check ($settled -and $silent -and $unstaged) 'real incidents: a launch that started no game is settled by its failure record and both receipts, and not without any of them'
        $first = Join-Path $owing ('runtime-evidence\' + $incidents[0]); $whole = @{}; foreach ($leaf in @('profile-recovery.json','cavalier-display-start.json','orchestration.json')) { $whole[$leaf] = [IO.File]::ReadAllText((Join-Path $first $leaf)) }
        $value = $whole['profile-recovery.json'] | ConvertFrom-Json; $value.snapshotSha256 = (Read-Own (Join-Path $owing ('runtime-evidence\' + $incidents[1] + '\profile-recovery.json'))).snapshotSha256; Write-Json (Join-Path $first 'profile-recovery.json') $value
        Check (Find-Text (Get-KmcVerdictDebt $owing $incidents[0]) 'did not start from this run''s own snapshot') 'real incidents: the first recovery with the snapshot of the second settles nothing'
        Write-Text (Join-Path $first 'profile-recovery.json') $whole['profile-recovery.json']; [IO.File]::Delete((Join-Path $first 'cavalier-display-start.json'))
        Check (Find-Text (Get-KmcVerdictDebt $owing $incidents[0]) 'its display receipt is missing') 'real incidents: nor does it when the display receipt is gone'
        Write-Text (Join-Path $first 'cavalier-display-start.json') $whole['cavalier-display-start.json']
        $moved = @{}; foreach ($kind in @('run-transactions','transactions')) { $path = Join-Path $owing ('runtime-state\' + $kind + '\' + $incidents[0] + '.json'); $moved[$path] = [IO.File]::ReadAllText($path); [IO.File]::Delete($path) }
        Check (Find-Text (Get-KmcVerdictDebt $owing $incidents[0]) 'its restoration receipts are missing') 'real incidents: nor does it without the two restoration receipts'
        foreach ($path in $moved.Keys) { Write-Text $path $moved[$path] }
        Check ((Get-KmcVerdictDebt $owing $incidents[0]).Count -eq 0) 'real incidents: put back as they were, the records settle it again'
        Check (Test-Digests $incidents[0]) 'real incidents: nor does it with any of its three digests missing or exchanged'
        $path = Join-Path $owing ('runtime-backups\profile-' + $incidents[0] + '\snapshot.json'); $was = [IO.File]::ReadAllText($path); [IO.File]::Delete($path)
        Check (Find-Text (Get-KmcVerdictDebt $owing $incidents[0]) 'own snapshot and settings') 'real incidents: nor does it without the snapshot itself'
        Write-Text $path $was
        # Runs from before the display receipt: their recovery is bound to the snapshot the lab kept.
        $older = @('cavalier-create-a7dcbad7-live-1','cavalier-paladin-ac422b9b-live-1','cavalier-publication-07eb49ba-live-1','cav02-create-ad04f4f1-1' | Where-Object { Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-backups\profile-' + $_ + '\snapshot.json')) })
        Check ($older.Count -ne 0 -and @($older | Where-Object { (Get-KmcVerdictDebt $LabRoot $_).Count -ne 0 }).Count -eq 0) ('real incidents: ' + $older.Count + ' older recoveries are of the snapshots the lab kept for them')
        if ($older.Count -ne 0) {
            foreach ($kind in @('run-transactions','transactions')) { Write-Text (Join-Path $owing ('runtime-state\' + $kind + '\' + $older[0] + '.json')) ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-state\' + $kind + '\' + $older[0] + '.json')))) }
            foreach ($leaf in @('runtime-request.json','orchestration.json','runtime-result.json','profile-recovery.json')) { Write-Text (Join-Path $owing ('runtime-evidence\' + $older[0] + '\' + $leaf)) ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-evidence\' + $older[0] + '\' + $leaf)))) }
            Copy-Snapshot $older[0]; Check (Test-Digests $older[0]) 'real incidents: and an older one settles nothing with any of its three digests missing or exchanged'
        }
        foreach ($run in $incidents) { [IO.File]::Delete((Join-Path $owing ('runtime-evidence\' + $run + '\profile-recovery.json'))) }
        Check (@($incidents | Where-Object { -not (Find-Text (Get-KmcVerdictDebt $owing $_) 'no recovery of this run is') }).Count -eq 0) 'real incidents: without that recovery each of them stays open, although its transaction says restored'
        $path = Join-Path $owing ('runtime-evidence\' + $incidents[0] + '\profile-recovery.json'); Write-Text $path ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-evidence\' + $incidents[1] + '\profile-recovery.json'))))
        Check ((Get-KmcVerdictDebt $owing $incidents[0]).Count -ne 0) 'real incidents: the recovery of another run settles nothing'
        Check (@($named | Where-Object { (Get-KmcVerdictDebt $owing $_ $contract.resolved).Count -ne 0 -or ($_ -cne $stopped -and (Get-KmcVerdictDebt $owing $_).Count -eq 0) }).Count -eq 0) ('old receipts without a settlement stand only by the contract''s own list: ' + ($named -join ', '))
        $path = Join-Path $owing ('runtime-state\run-transactions\' + $named[0] + '.json'); Write-Text $path ([IO.File]::ReadAllText($path) + "`n")
        Check ((Get-KmcVerdictDebt $owing $named[0] $contract.resolved).Count -ne 0) 'and only with their own bytes'
    } else { Write-Output '    UNASSESSED the incident receipts are not on this machine; five checks did not run' }
} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT EVIDENCE PASS=' + $script:pass + ' FAIL=' + $script:fail + '; older evidence replayed, and one record made here, no native qualification')
if ($script:fail -ne 0) { exit 1 }
