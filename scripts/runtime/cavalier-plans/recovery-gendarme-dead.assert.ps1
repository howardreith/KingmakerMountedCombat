param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
# The owner's companion rank (AnimalCompanionRank), and what it made of the Horse.
function Assert-RecoveryGrown([string]$Look, [string]$Rider) {
    $owner = Get-RecoverySeen $Run $Look $Rider; $pet = Get-RecoverySeen $Run $Look ($Rider + 'Mount'); Assert-RecoveryAlive $Run $pet ($Rider + 'Mount') "The Horse of $Rider ($Look)"
    $rank = @($owner.features | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' } | ForEach-Object { ([string]$_).Split(':')[1] }) -join '+'
    $is = "owner level $($owner.level), rank $rank, Horse level $($pet.level) with $($pet.experience) experience"
    if ($is -cne 'owner level 3, rank 3, Horse level 3 with 5000 experience') { throw "$Rider in ${Look}: $is." }
    Assert-KmcPlanEqual $pet.blueprint '4016c7db400ab721ff125aef9e65e202' "the Horse of $Rider ($Look)"
}
Case 'the Horse dies for good' { Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryDeath $Run 'dies' 'riderMount' ''; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' 'riderMount') 'The Horse before the retraining' }
Case 'both begin with rank 3 and a level 3 Horse of 5,000 experience' { foreach ($one in 'rider','second') { Assert-RecoveryGrown 'alive' $one } }
Case 'the retrained Gendarme has one living Horse of the same rank, level and experience' {
    foreach ($one in 'rider','second') { Assert-RecoveryGrown 'retrained' $one }
    $ids = @((Get-KmcPlanRow $Run 'gendarme').result.mount); if ($ids.Count -ne 2 -or [string]$ids[1] -cne [string](Get-RecoverySeen $Run 'retrained' 'riderMount').id) { throw 'The retraining does not name the Horse the rider has now.' }
}
Case 'nothing changes with time or in another area' { foreach ($look in 'settled','end') { foreach ($one in 'rider','second') { Assert-RecoveryGrown $look $one } } }
