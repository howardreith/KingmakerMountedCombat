# Second part of the gate of Sprint 08C (C08C-1), beside Test-CavalierVerdict.ps1 and Test-CavalierVerdictEvidence.ps1: the same complete synthetic set with its evidence,
# launches, restoration, played steps and observer corrupted, one at a time. Where a file changes, the ledger's hashes follow it unless the case is the
# hash itself, so that only the content is left to give it away. It writes below its own temporary folder and starts no game, launcher or budget.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$LabRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $LabRoot) { $LabRoot = [IO.Path]::GetFullPath((Join-Path $repo '..\..')) }
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdict.ps1')
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdictFixture.ps1')
try {
    . $NewSet
    $complete = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($complete.label -ceq 'VALIDATOR TEST ONLY: CONSIDER FOR RELEASE') 'the complete synthetic set passes before it is corrupted'
    $one = 'plan/mighty-l11'; $run = Get-RunName $one
    # What a pass shows: the named assertion in that run, never the run's own PASS.
    Refuse 'a passed run whose reader did not assert the control' '^Q04\.miss \(negative control.*did not assert "case C04A-2 a miss' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cnotlike '*a miss attempts*' }) } }
    Refuse 'a passed run with a failed assertion inside' 'own reader refuses its evidence: The stand-in assertion failed' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown[0].held = $false } }
    Refuse 'a passed run without an executed step' 'own reader refuses its evidence: The stand-in plan holds no executed step' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.steps = @() } }
    Refuse 'a passed run that asserted nothing' 'own reader refuses its evidence: its reader asserted nothing' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @() } }
    Refuse 'a passed scenario without the observation' '^Q01\.switch \(Gendarme Paw.*did not assert "the order changed and changed back"' { param($b) Edit-Run $b (Get-RunName 'cavalier-public-create') 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cne 'the order changed and changed back' }) } }
    Refuse 'a played step without the observation' '^Q01\.skills .*did not assert "the skills of both"' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.observations = @($j.observations | Where-Object { $_.name -cne 'the skills of both' }) }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    # The evidence itself.
    Refuse 'a changed evidence file' 'runtime-game-result\.json is not the one the ledger hashed' { param($b) Edit-Json (Get-RunPath $run 'runtime-game-result.json') { param($j) $j.errors = @('late') } }
    Refuse 'an extra evidence file' 'does not list its file late\.json' { param($b) Save-Before (Get-RunPath $run 'late.json'); Write-Text (Get-RunPath $run 'late.json') '{}' }
    Refuse 'a missing evidence file' 'orchestration\.json is gone' { param($b) Save-Before (Get-RunPath $run 'orchestration.json'); [IO.File]::Delete((Get-RunPath $run 'orchestration.json')) }
    Refuse 'a missing evidence folder' 'is gone|evidence folder is missing' { param($b) Remove-Run $run }
    Refuse 'an older build''s pass' 'of another build than the candidate' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json')) { Edit-Run $b $run $leaf { param($j) $j.commit = $reviewed; $j.dllSha256 = $b64 } } }
    Refuse 'an older build behind a new request' 'runtime-game-result\.json is of another build' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.dllSha256 = $b64 } }
    Refuse 'foreign evidence' 'belongs to another run' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.runId = 'synthetic-other-01' } }
    Refuse 'a game record of another request' 'not of the request beside it' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.transactionToken = $b64 } }
    Refuse 'the orchestration record of another run' 'orchestration\.json is of another run' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.runId = 'synthetic-other-01' } }
    Refuse 'a later start on a foreign orchestration record' 'orchestration\.json is of another run' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.startedAtUtc = '2026-12-19T23:00:00.0000000Z' } }
    Refuse 'another plan text' 'plan text is not the candidate' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.sha256 = $b64 } }
    Refuse 'another plan' 'did not play plan/mighty-l11' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.name = 'supreme-l20' } }
    Refuse 'a run the plan list does not declare' 'does not declare this run' { param($b) (Get-Case $b $one).attempts = @((Get-Case $b $one).attempts) + @(Add-Run $b $one 'synthetic-undeclared-01' 'PASS' '2026-12-19T15:00:00Z' $wanted[$one]) }
    Refuse 'another scenario' 'did not run cavalier-removal' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json','orchestration.json')) { Edit-Run $b (Get-RunName 'cavalier-removal') $leaf { param($j) $j.scenario = 'cavalier-public-cold' } } }
    Refuse 'a pass over a failed game record' 'its records hold a failure' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.status = 'FAIL' } }
    Refuse 'a verdict over another game record' 'judged another game record' { param($b) Edit-Json (Get-RunPath $run 'runtime-result.json') { param($j) $j.gameResultSha256 = $b64 }; Set-Sealed $b $run }
    # The launch and its outcome.
    Refuse 'a PASS result file after which the last reader failed' 'the launcher ended it as failed, not as passed' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'failed' } }
    Refuse 'a launch that still runs' 'its launch is still "running"' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'running' } }
    Refuse 'a pass without a launch in any budget' 'no workflow budget holds its launch' { param($b) Edit-Budget { param($j) $j.entries = @() } }
    Refuse 'the launch of another selection' 'its launch is of plan/supreme-l20' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).selection = 'cavalier-plan/supreme-l20/launch/' + $run } }
    Refuse 'a launch from before the package' 'started before the package was built' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).startedUtc = '2026-12-19T09:59:59Z' } }
    Refuse 'evidence from another launch' 'evidence is not of this launch' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).endedUtc = (Get-Entry $j $run).startedUtc } }
    Refuse 'one run for two cases' 'one launch is listed twice' { param($b) (Get-Case $b 'plan/supreme-l20').attempts = @((Get-Case $b $one).attempts) }
    Refuse 'a failed attempt that nobody listed' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()) }
    Refuse 'the same attempt hidden behind the name of a played session' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()); (Get-Case $b 'manual/M1').attempts[0].session = 'synthetic-plan-mighty-l11-02' }
    Refuse 'a launch that left no evidence' 'Launch synthetic-lost-01 of budget synthetic-budget \(failed\) is not listed' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:lost'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/launch/synthetic-lost-01'; launch = $true; status = 'failed'; startedUtc = '2026-12-19T15:00:00Z'; endedUtc = '2026-12-19T15:01:00Z' }) } }
    Refuse 'a refusal claimed for a launch that had opened its transaction' 'it opened a transaction, so it was not refused before one' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @(); (Get-Case $b $one).attempts = @([pscustomobject]@{ runId = $late.runId; entry = $late.entry; result = 'FAIL'; refused = $true; cause = 'called a refusal' }) + @((Get-Case $b $one).attempts) }
    Refuse 'a refusal that hides under an older run''s ID' 'Launch synthetic-plan-mighty-l11-00 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Earlier $b $one 'synthetic-plan-mighty-l11-00') }
    Refuse 'the evidence of an older run claimed for that launch' 'its evidence is not of this launch' { param($b) $late = Add-Earlier $b $one 'synthetic-plan-mighty-l11-00'; $old = $b.earlier[0]; $b.earlier = @(); $claim = Get-KmcVerdictAttempt $lab 'synthetic-plan-mighty-l11-00'; $claim.entry = $late.entry; $claim.cause = 'called a failure of the new launch'; $claim.result = 'FAIL'; (Get-Case $b $one).attempts = @($claim) + @((Get-Case $b $one).attempts) }
    # Restoration, whatever the verdict was.
    Refuse 'a pending restoration' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.phase = 'launched' } }
    Refuse 'equal digests beside an unresolved restoration error' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.restorationErrors = @('a synthetic error') } }
    Refuse 'restored saves that differ' 'differ from those before the run' { param($b) Edit-Receipt $b $run { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'a Mods folder not put back' 'does not show the Mods folder put back' { param($b) Edit-Receipt $b $run { param($j) $j.restoredDigest = $c64 } 'transactions' }
    Refuse 'no restoration receipt' 'its restoration receipts are missing' { param($b) Save-Before (Get-ReceiptPath $run); [IO.File]::Delete((Get-ReceiptPath $run)); Set-Sealed $b $run }
    Refuse 'a failed attempt without either receipt before a passing one' 'Restoration of synthetic-plan-mighty-l11-02: it had opened its transactions, and its restoration receipts are missing' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $late.runId 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; foreach ($kind in @('run-transactions','transactions')) { [IO.File]::Delete((Get-ReceiptPath $late.runId $kind)) }; $fresh = Get-KmcVerdictAttempt $lab $late.runId; foreach ($name in @('files','transactionSha256','stagingSha256')) { $late.$name = $fresh.$name }; (Get-Case $b $one).attempts = @($late) + @((Get-Case $b $one).attempts) }
    Refuse 'a settlement marker that is gone' 'not recorded as put back, and no recovery' { param($b) $path = Get-RunPath $run 'cavalier-profile-settled.json'; Save-Before $path; [IO.File]::Delete($path); Set-Sealed $b $run }
    Refuse 'the display receipt and the settlement gone together' 'its display receipt is missing or is not the one its orchestration names' { param($b) foreach ($leaf in @('cavalier-display-start.json','cavalier-profile-settled.json')) { $path = Get-RunPath $run $leaf; Save-Before $path; [IO.File]::Delete($path) }; Set-Sealed $b $run }
    Refuse 'the receipt of another run' 'receipt belongs to another run' { param($b) Edit-Receipt $b $run { param($j) $j.token = $b64 } }
    Refuse 'a profile not put back' 'not recorded as put back, and no recovery' { param($b) Edit-Run $b $run 'cavalier-profile-settled.json' { param($j) $j.profileRestoredAndVerified = $false } }
    Refuse 'a failed attempt without settlement before a passing one' 'Restoration of synthetic-plan-mighty-l11-02: its profile' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $late.runId 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; $late.files = (Get-KmcVerdictAttempt $lab $late.runId).files; (Get-Case $b $one).attempts = @($late) + @((Get-Case $b $one).attempts) }
    Refuse 'another run''s restoration still pending' 'Restoration of synthetic-stranger-01 is pending' { param($b) $path = Get-ReceiptPath 'synthetic-stranger-01'; Save-Before $path; Write-Json $path ([ordered]@{ runId = 'synthetic-stranger-01'; phase = 'launched' }) }
    Refuse 'a live transaction' 'holds a live transaction' { param($b) $path = Join-Path $lab 'runtime-state\active-transaction.lock'; Save-Before $path; Write-Text $path 'x' }
    # What a person played.
    Refuse 'a play step on another build' 'played on another build' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.dllSha256 = $b64 }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    Refuse 'a play step without a guarded session' 'names no guarded session' { param($b) (Get-Case $b 'manual/M3').attempts[0].guard = $null }
    Refuse 'a play step whose session did not put the saves back' 'differ from those before the run' { param($b) Edit-Receipt $b (Get-RunName 'manual/M3') { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'a play record outside the lab' 'play record is missing' { param($b) (Get-Case $b 'manual/M2').attempts[0].record = '..\record.json' }
    # The start without the mod, seen by the removal observer alone.
    $seen = Get-RunName 'cavalier-removal-absent'
    Refuse 'another observer result behind the composed record' 'was not composed from the observer''s two files beside it' { param($b) Edit-Run $b $seen 'observer-result.json' { param($j) $j.kmcAssemblyLoaded = $true } }
    Refuse 'an observer that saw the mod loaded, with the record''s hash made to follow' 'own reader refuses its evidence: The stand-in observer reader refuses the observer' { param($b) Edit-Json (Get-RunPath $seen 'observer-result.json') { param($j) $j.kmcAssemblyLoaded = $true }; $hash = Get-KmcVerdictSha256 (Get-RunPath $seen 'observer-result.json'); Edit-Run $b $seen 'runtime-game-result.json' { param($j) $j.observerResultSha256 = $hash } }
    Refuse 'a record that says more than the observer' 'own reader refuses its evidence: the observer''s files give another record' { param($b) Edit-Run $b $seen 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.steps = @('one','two','three') } }
    Refuse 'a removal without its observer' 'a pass needs its observer-result\.json' { param($b) $path = Get-RunPath $seen 'observer-result.json'; Save-Before $path; [IO.File]::Delete($path); Set-Sealed $b $seen }
    Refuse 'a stray file of the observer in an ordinary run' 'holds a file of the removal observer, which did not watch this run' { param($b) $path = Get-RunPath $run 'observer-result.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }); Set-Sealed $b $run }
    Refuse 'the same with another process in the game record' 'holds a file of the removal observer' { param($b) $path = Get-RunPath $run 'observer-result.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }); Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.processId = 8 } }
    Refuse 'another process in an ordinary game record' 'own reader refuses its evidence: The stand-in reader of the game record' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.processId = 8 } }
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($again.label -ceq $complete.label) 'every corruption was undone: the complete set passes again'
} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT REFUSALS PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules and synthetic records only, no native qualification')
if ($script:fail -ne 0) { exit 1 }
