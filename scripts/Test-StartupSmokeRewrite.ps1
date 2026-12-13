[CmdletBinding()]
param([string]$PackagePath)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')

function Require([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
function ExpectProofFailure([scriptblock]$Check, [string]$Message) {
    try { & $Check | Out-Null } catch { return }
    throw $Message
}

$root = Join-Path ([IO.Path]::GetTempPath()) ('kmc-startup-rewrite-' + [guid]::NewGuid().ToString('N'))
$staging = Join-Path $root 'staging'
$live = Join-Path $root 'Mods'
$saves = Join-Path $root 'saves'
$run = 'smoke-rewrite'
$quarantine = Join-Path (Join-Path $staging $run) 'Mods-staged-after'
$relative = 'ZFavoredClass/loaded_blueprints.txt'
$original = Join-Path $live $relative
$preserved = Join-Path $quarantine $relative
try {
    foreach ($dir in @((Split-Path $original), (Split-Path $preserved), $saves)) { [void][IO.Directory]::CreateDirectory($dir) }
    [IO.File]::WriteAllText($original, 'blueprints before launch')
    $sentinel = [ordered]@{schemaVersion=1; runId=$run; token=('a'*64); packageSha256=('b'*64)}
    Write-KmcJsonAtomic (Join-Path $quarantine '.kmc-runtime-sentinel.json') $sentinel
    $before = Get-KmcDirectoryManifest $live
    # Take the actual staged snapshot before simulating the dependency's rewrite.
    [IO.File]::Copy($original, $preserved, $true)
    $staged = Get-KmcDirectoryManifest $quarantine
    [IO.File]::WriteAllText($preserved, 'blueprints after launch')
    $state = [pscustomobject]@{startupSmokeScenario='mod-load-smoke'; mode='no-save-v1'; runId=$run; token=$sentinel.token
        liveModsRoot=$live; modsDigestBefore=$before.digest; saveInventoryDigestBefore=(Get-KmcSaveMetadataInventory $saves).digest}

    function Read-TestManifest {
        $delta = Get-KmcModsRuntimeWriteClassification -StagedEntries $staged.entries -RuntimeManifest (Get-KmcDirectoryManifest $quarantine)
        Add-KmcModsRuntimeWriteFindings (Get-KmcDirectoryManifest $live) ([pscustomobject]@{stagingMode='live-clone-plus-kmc-overlay'; runtimeWritesClassified=$true; runtimeUnexpectedWrites=$delta.unexpected}) $quarantine
    }
    $mods = Read-TestManifest
    $receipt = Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true
    Require ($null -ne $receipt -and $receipt.quarantinedFile -ceq $preserved -and $receipt.runId -ceq $run -and
        $receipt.restoredSha256 -ceq (Get-KmcSha256 $original) -and $receipt.quarantinedSha256 -ceq (Get-KmcSha256 $preserved)) 'Exact rewrite missing from receipt.'
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $false)) 'Save drift allowed.'
    $state.startupSmokeScenario = 'other'
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true)) 'Unrelated scenario allowed.'
    # The Cavalier's lab-only publication runs are no-save main-menu startups too: the same known rewrite is preserved.
    foreach ($cavalierScenario in @('cavalier-private-publication','cavalier-private-publication-hold')) {
        $state.startupSmokeScenario = $cavalierScenario
        Require ($null -ne (Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true)) "The no-save Cavalier run $cavalierScenario lost the startup receipt."
    }
    $state.startupSmokeScenario = 'mod-load-smoke'
    $state.mode = 'save-backed-v3-suite'
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true)) 'Save-backed operation allowed.'
    $state.mode = 'no-save-v1'
    $mods.classifiedStagingMode = 'base-game-only-kmc'
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true)) 'Isolated staging mode allowed.'
    $mods.classifiedStagingMode = 'live-clone-plus-kmc-overlay'
    [IO.File]::WriteAllText($original, 'original changed externally')
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state (Read-TestManifest) $staging $true)) 'Mods drift allowed.'
    [IO.File]::WriteAllText($original, 'blueprints before launch')

    $extra = Join-Path $quarantine 'ZFavoredClass/extra.txt'
    [IO.File]::WriteAllText($extra,'different foreign write')
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state (Read-TestManifest) $staging $true)) 'Mixed writes allowed.'
    [IO.File]::Copy($original, $preserved, $true)
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state (Read-TestManifest) $staging $true)) 'Other path alone allowed.'
    [IO.File]::Delete($extra)
    [IO.File]::Delete($preserved)
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state (Read-TestManifest) $staging $true)) 'File removal allowed.'
    ExpectProofFailure { Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true } 'Missing quarantine proof allowed.'
    $stagedWithoutFile = Get-KmcDirectoryManifest $quarantine
    [IO.File]::WriteAllText($preserved, 'quarantine tampered')
    $added = Get-KmcModsRuntimeWriteClassification $stagedWithoutFile.entries (Get-KmcDirectoryManifest $quarantine)
    $addedMods = Add-KmcModsRuntimeWriteFindings $before ([pscustomobject]@{stagingMode='live-clone-plus-kmc-overlay'; runtimeWritesClassified=$true; runtimeUnexpectedWrites=$added.unexpected}) $quarantine
    Require ($null -eq (Get-KmcStartupSmokeRewriteReceipt $state $addedMods $staging $true)) 'File creation allowed.'
    ExpectProofFailure { Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true } 'Tampered quarantine bytes allowed.'
    [IO.File]::WriteAllText($preserved, 'blueprints after launch')
    $sentinel.runId = 'other'
    Write-KmcJsonAtomic (Join-Path $quarantine '.kmc-runtime-sentinel.json') $sentinel
    ExpectProofFailure { Get-KmcStartupSmokeRewriteReceipt $state $mods $staging $true } 'Foreign quarantine allowed.'

    # Candidate passes its ordinary fixture package to exercise the complete guarded
    # transaction, including recovery/replay. All trees and the lock are test-owned.
    if ($PackagePath) {
        $stateRoot = Join-Path $root 'state'
        $backup = Join-Path $root 'backup'
        foreach ($dir in @($stateRoot, $backup)) { [void][IO.Directory]::CreateDirectory($dir) }
        foreach ($case in @('rewrite', 'mixed', 'other-scenario', 'save-changed')) {
            $lock = Open-KmcRuntimeLock -StateRoot $stateRoot -RunId $case
            $argsForRestore = @{Lock=$lock; StateRoot=$stateRoot; BackupRoot=$backup; StagingRoot=$staging}
            try {
                $combined = New-KmcRunTransactionState -Lock $lock -Mode no-save-v1 -LiveModsRoot $live -SaveRoot $saves -StateRoot $stateRoot -ModsBefore (Get-KmcDirectoryManifest $live) -SavesBefore (Get-KmcSaveMetadataInventory $saves) -StartupSmoke:($case -ne 'other-scenario')
                [void](Enter-KmcModsTransaction @argsForRestore -LiveModsRoot $live -PackagePath $PackagePath)
                [IO.File]::WriteAllText($original, 'generated at startup')
                if ($case -eq 'mixed') { [IO.File]::WriteAllText((Join-Path $live 'foreign.bin'), 'other writer') }
                if ($case -eq 'save-changed') { [IO.File]::WriteAllText((Join-Path $saves 'Manual_1.zks'), 'unexpected save') }
                foreach ($attempt in 1..2) {
                    $result = Restore-KmcRuntimeTransactions @argsForRestore -CombinedStatePath $combined
                    Require ((Get-KmcSha256 $original) -ceq $receipt.restoredSha256) 'Original file was not restored.'
                    if ($case -eq 'rewrite') {
                        Require ($result.modsRestored -and $result.saveProtectionPassed -and $result.errors.Count -eq 0 -and
                            (Get-KmcSha256 $result.startupSmokeRewrite.quarantinedFile) -ceq $result.startupSmokeRewrite.quarantinedSha256) 'Verified rewrite failed to restore or replay.'
                        $durable = Read-KmcRunTransactionState $combined $lock
                        Require ($durable.startupSmokeRewrite.quarantinedSha256 -ceq $result.startupSmokeRewrite.quarantinedSha256) 'Durable recovery state lacks the receipt.'
                    } else {
                        Require ($result.errors.Count -gt 0 -and -not $result.modsRestored -and $null -eq $result.startupSmokeRewrite) "Unproven rewrite passed on $case."
                    }
                }
                if ($case -eq 'rewrite') {
                    [IO.File]::WriteAllText($result.startupSmokeRewrite.quarantinedFile, 'altered after restoration')
                    $replay = Restore-KmcRuntimeTransactions @argsForRestore -CombinedStatePath $combined
                    $durable = Read-KmcRunTransactionState $combined $lock
                    Require ($replay.errors.Count -gt 0 -and -not $replay.modsRestored -and $null -eq $durable.PSObject.Properties['startupSmokeRewrite']) 'Failed replay retained an obsolete receipt.'
                }
            } finally { Close-KmcRuntimeLock $lock }
        }
    }
    Write-Host 'PASS startup smoke quarantined rewrite checks'
} finally { if ([IO.Directory]::Exists($root)) { [IO.Directory]::Delete($root, $true) } }
