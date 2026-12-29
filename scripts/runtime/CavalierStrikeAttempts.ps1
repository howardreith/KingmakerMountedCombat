. (Join-Path $PSScriptRoot 'OrdinaryAttackFoundation.ps1')
. (Join-Path $PSScriptRoot 'CavalierPublic.ps1')
# Explicit, case-sensitive attempt sets. Old evidence shapes stay tied to their original IDs.
function Get-KmcStrikeAttempts([string]$Kind) {
    $ranger=@('cav02-strike-ranger-01','cav02-strike-ranger-02','cav02-strike-ranger-03','cav02-strike-ranger-04','cav02-strike-ranger-05','cav02-strike-ranger-06','cav02-strike-ranger-07','cav02-strike-ranger-08','cav08-strike-ranger-01')
    $save=@('cav02-strike-save-01','cav02-strike-save-02','cav02-strike-save-03','cav02-strike-save-04','cav02-strike-save-05','cav02-strike-save-06')
    $cold=@('cav02-strike-cold-01','cav02-strike-cold-02','cav02-strike-cold-03','cav02-strike-cold-04','cav02-strike-cold-05','cav02-strike-cold-06')
    $low=@('cav08-strike-low-01','cav08-strike-low-02')
    $stop=@('cav08-strike-stop-01','cav08-strike-stop-02')
    switch -CaseSensitive ($Kind) {
        Low {return @('cav02-strike-low-01')+$low}
        Stop {return @('cav02-strike-stop-01')+$stop}
        Ranger {return $ranger}
        Registered {return $ranger[1..($ranger.Count-1)]}
        Modern {return $low+$stop+$save+$ranger[2..($ranger.Count-1)]+@('cav02-strike-company-01','cav02-strike-miss-01','cav03-banner-charge-01','cav03-banner-charge-02')}
        Equipment {return $ranger[3..($ranger.Count-1)]+@('cav02-strike-company-01')}
        Corridor {return $ranger[4..($ranger.Count-1)]}
        Ground {return $ranger[5..($ranger.Count-1)]}
        Flanks {return $ranger[6..($ranger.Count-1)]}
        Origin {return $cold[4..5]}
        Stamped {return $save[4..5]}
        Stable {return $ranger[5..($ranger.Count-1)]+$save[3..5]+$cold[3..5]+$low+$stop}
        Save {return $save}
        Cold {return $cold}
        Unpaused {return $cold[1..($cold.Count-1)]}
        Clock {return $cold[2..($cold.Count-1)]}
        default {throw 'Unrecognized Charge attempt group.'}
    }
}

# Cavalier Sprint 03: every declared live run carries the session identity stamp (no minimum session age since 17 December 2026; owner instruction of
# 17 December 2026). Explicit, case-sensitive IDs; an undeclared or renamed run is never admitted by RuntimeProtocol.
function Get-KmcSprint03StableAttempts {
    return @('cav03-tactician-share-01','cav03-tactician-share-02','cav03-tactician-share-03','cav03-tactician-share-04','cav03-tactician-swift-01','cav03-tactician-swift-02','cav03-tactician-life-01','cav03-tactician-life-02','cav08-tactician-life-01','cav08-tactician-life-02','cav08-tactician-life-03','cav08-tactician-life-04','cav03-tactician-combat-01','cav03-tactician-combat-02','cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03','cav03-banner-charge-01','cav03-banner-charge-02','cav03-party-save-01','cav03-party-save-02','cav03-party-cold-01','cav03-party-cold-02','cav03-party-cold-03','cav03-party-cold-04')
}

# Cavalier Sprint 03 combined party and persistence: each cold run consumes the Manual of exactly its one declared save run. The
# real-time pair (cold-01, cold-02) and the turn-based pair (cold-03, cold-04) each read save-01 then save-02.
function Get-KmcPartyColdAttempts { return @('cav03-party-cold-01','cav03-party-cold-02','cav03-party-cold-03','cav03-party-cold-04') }
function Test-KmcPartyPair([string]$Consumer,[string]$Producer) {
    $index=[array]::IndexOf(@(Get-KmcPartyColdAttempts),$Consumer)
    return $index -ge 0 -and $Producer -ceq @('cav03-party-save-01','cav03-party-save-02','cav03-party-save-01','cav03-party-save-02')[$index]
}

# The cold runs whose producer's exact package, candidate, transaction and settlement are checked before staging, again under the
# lock and in the final reader.
function Test-KmcBoundProducerRun([string]$RunId) { return $RunId -cin @(Get-KmcStrikeAttempts Clock) -or $RunId -cin @(Get-KmcPartyColdAttempts) -or $RunId -cin @(Get-KmcOwnColdAttempts) }

# One isolated Manual per guarded writer. The two OWN profiles have separate
# real-time and turn-based consumers. The Lion reload uses neither OWN writer.
$script:KmcOwnLeaf = 'Manual_2_KMC_CAV_OWN.zks'
# Keep the historical ordering used by reader fixtures. Attempts 11-18
# belonged to other diagnostics. New consumers have one declared producer.
$script:KmcOwnRoutes = [ordered]@{
    'cav08-own-cold-01' = 'cav08-plan-own-save-01'
    'cav08-own-cold-02' = 'cav08-plan-own-save-02'
    'cav08-own-cold-03' = 'cav08-plan-own-save-01'
    'cav08-own-cold-04' = 'cav08-plan-own-save-02'
    'cav08-own-cold-05' = 'cav08-plan-own-save-03'
    'cav08-own-cold-06' = 'cav08-plan-own-save-03'
    'cav08-own-cold-07' = 'cav08-plan-own-save-04'
    'cav08-own-cold-08' = 'cav08-plan-own-save-04'
    'cav08-own-cold-09' = 'cav08-plan-own-save-05'
    'cav08-own-cold-10' = 'cav08-plan-own-save-05'
    'cav08-lion-cold-01' = 'cav08-plan-lion-keep-01'
    'cav08-lion-cold-03' = 'cav08-plan-lion-keep-03'
    'cav08-own-cold-19' = 'cav08-plan-own-save-10'
    'cav08-own-cold-20' = 'cav08-plan-own-save-10'
    'cav08-own-cold-21' = 'cav08-plan-own-save-11'
    'cav08-own-cold-22' = 'cav08-plan-own-save-11'
    'cav08-lion-cold-04' = 'cav08-plan-lion-keep-04'
    'cav08-lion-cold-05' = 'cav08-plan-lion-keep-05'
    'cav08-own-cold-23' = 'cav08-plan-own-save-12'
    'cav08-own-cold-24' = 'cav08-plan-own-save-12'
    'cav08-own-cold-25' = 'cav08-plan-own-save-13'
    'cav08-own-cold-26' = 'cav08-plan-own-save-13'
    'cav08-lion-cold-06' = 'cav08-plan-lion-keep-06'
    'cav08-lion-cold-07' = 'cav08-plan-lion-keep-07'
    'cav08-mark-cold-01' = 'cav08-plan-mark-save-01'
    'cav08-mark-cold-02' = 'cav08-plan-mark-save-02'
    'cav08-mark-cold-03' = 'cav08-plan-mark-save-03'
    'cav08-mark-cold-04' = 'cav08-plan-mark-save-04'
    'cav08-peace-cold-01' = 'cav08-plan-peace-mark-01'
    'cav08-peace-cold-02' = 'cav08-plan-peace-mark-02'
    'cav08-lion-cold-08' = 'cav08-plan-lion-keep-08'
    'cav08-lion-cold-09' = 'cav08-plan-lion-keep-09'
    'cav08-lion-cold-10' = 'cav08-plan-lion-keep-10'
    'cav08-lion-cold-11' = 'cav08-plan-lion-keep-11'
    'cav08-own-cold-27' = 'cav08-plan-own-save-14'
    'cav08-own-cold-28' = 'cav08-plan-own-save-14'
    'cav08-own-cold-29' = 'cav08-plan-own-save-15'
    'cav08-own-cold-30' = 'cav08-plan-own-save-15'
    'cav08-own-cold-31' = 'cav08-plan-own-save-16'
    'cav08-own-cold-32' = 'cav08-plan-own-save-16'
    'cav08-own-cold-33' = 'cav08-plan-own-save-17'
    'cav08-own-cold-34' = 'cav08-plan-own-save-17'
    'cav08-transfer-cold-01' = 'cav08-plan-own-save-15'
    'cav08-transfer-cold-02' = 'cav08-plan-own-save-17'
}
function Get-KmcCavalierPassage([string]$RunId) {
    if ($RunId -cnotin $script:KmcOwnRoutes.Keys) { return }
    if ($RunId.StartsWith('cav08-transfer-cold-', [StringComparison]::Ordinal)) { return 'transfer' }
}
function Test-KmcMarkWriter([string]$RunId) { return ($RunId -clike 'cav08-plan-mark-save-*' -or $RunId -clike 'cav08-plan-peace-mark-*') -and $RunId -cin $script:KmcOwnRoutes.Values }
function Test-KmcMarkReload([string]$RunId) { return ($RunId -clike 'cav08-mark-cold-*' -or $RunId -clike 'cav08-peace-cold-*') -and $RunId -cin $script:KmcOwnRoutes.Keys }
# Of the two, the pair that pays, saves and loads at peace. Its fight starts after the load.
function Test-KmcQuietMark([string]$RunId) { return ($RunId -clike 'cav08-plan-peace-mark-*' -and (Test-KmcMarkWriter $RunId)) -or ($RunId -clike 'cav08-peace-cold-*' -and (Test-KmcMarkReload $RunId)) }
function Test-KmcLionReload([string]$RunId) { return $RunId -clike 'cav08-lion-cold-*' -and $RunId -cin $script:KmcOwnRoutes.Keys }

# Cold Lion commands, the paid-mark expiry stimulus and the Q11 area transfer need a live launch phase.
# Do not publish the class, replace an earlier file or adopt a stale authorization.
function New-KmcLionLaunchPhase([string]$State, [string]$Scenario, [string]$RunId) {
    if ($Scenario -cne 'cavalier-own-cold' -or !(Test-KmcLionReload $RunId)) { throw 'Not an admitted Lion reload.' }
    return New-KmcActiveColdPhase $State $Scenario $RunId
}
function New-KmcActiveColdPhase([string]$State, [string]$Scenario, [string]$RunId) {
    # A recovery load goes on to travel, rest, ride and fight: it is held, and can be stopped, like the other loads that play on.
    $recovers = $Scenario -ceq 'bearboar-cold' -and $RunId -clike 'cav08-recovery-cold-*' -and (Test-KmcRecoverySave $RunId)
    if (!$recovers -and ($Scenario -cne 'cavalier-own-cold' -or (!(Test-KmcLionReload $RunId) -and !(Test-KmcMarkReload $RunId) -and !(Get-KmcCavalierPassage $RunId)))) { throw 'Not an admitted active reload.' }
    if (Test-Path -LiteralPath (Join-Path $State 'cavalier-publication-authorization.json') -ErrorAction Stop) { throw 'Unexpected publication authorization on active reload.' }
    $path = Join-Path $State 'cavalier-publication-live.lock'
    return [IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::ReadWrite,[IO.FileShare]::Read)
}
function Test-KmcLionWriter([string]$RunId) { return $RunId -clike 'cav08-plan-lion-keep-*' -and (Test-KmcOwnWriter $RunId) }
function Test-KmcOwnWriter([string]$RunId) { return $RunId -cin $script:KmcOwnRoutes.Values }
function Get-KmcOwnColdAttempts { return @($script:KmcOwnRoutes.Keys) }
function Test-KmcOwnTurns([string]$RunId) { return $RunId -cin @('cav08-own-cold-03','cav08-own-cold-04','cav08-own-cold-06','cav08-own-cold-08','cav08-own-cold-10','cav08-own-cold-20','cav08-own-cold-22','cav08-own-cold-24','cav08-own-cold-26','cav08-own-cold-28','cav08-own-cold-30','cav08-own-cold-32','cav08-own-cold-34') }
function Test-KmcCleanWriter([string]$RunId) { return $RunId -cin 'cav08-plan-own-save-03','cav08-plan-own-save-05','cav08-plan-own-save-10','cav08-plan-lion-keep-01','cav08-plan-lion-keep-04','cav08-plan-own-save-12','cav08-plan-lion-keep-06',
    'cav08-plan-lion-keep-08','cav08-plan-lion-keep-10','cav08-plan-own-save-14','cav08-plan-own-save-16' }
function Test-KmcOwnMinimal([string]$RunId) {
    if ($RunId -cin $script:KmcOwnRoutes.Keys) { return Test-KmcCleanWriter $script:KmcOwnRoutes[$RunId] }
    return Test-KmcCleanWriter $RunId
}
function Test-KmcOwnProfile([string]$Scenario,[string]$Id,[bool]$Base,[bool]$Retained) {
    if (!(Test-KmcOwnMinimal $Id)) { return $false }
    $expected = if (Test-KmcOwnWriter $Id) { 'cavalier-plan' } else { 'cavalier-own-cold' }
    if ($Scenario -cne $expected -or !$Base -or $Retained) { throw 'Minimal OWN requires its declared scenario and base-only KMC without retained dependencies.' }
    return $true
}
function Test-KmcPlanFoundation([string]$RunId,[string]$Producer,[string]$Sha) {
    if (Test-KmcOrdinaryRun $RunId) { return Test-KmcAttackFoundation $RunId $Producer $Sha }
    if (Test-KmcCleanWriter $RunId) {
        return $Producer -ceq 'cav08-minimal-horse-02' -and $Sha -ceq '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'
    }
    return $Producer -ceq 'cav02-foundation-horse-01' -and $Sha -ceq 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
}
function Test-KmcOwnPair([string]$Consumer,[string]$Producer) {
    return $Consumer -cin $script:KmcOwnRoutes.Keys -and $Producer -ceq $script:KmcOwnRoutes[$Consumer]
}

function Test-KmcStrikePair([string]$Consumer,[string]$Producer) {
    $index=[array]::IndexOf(@(Get-KmcStrikeAttempts Cold),$Consumer)
    return $index -ge 0 -and $Producer -ceq @(Get-KmcStrikeAttempts Save)[$index]
}
