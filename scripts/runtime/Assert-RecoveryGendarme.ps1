param($Run, [bool]$Died)
# A level 3 Cavalier retrained to Gendarme by the game's own service, beside one who was a Gendarme from the first level: the owner's companion rank
# (AnimalCompanionRank) and what it made of the Horse. The retraining sends the old Horse away and grants a new one, so every look before it is held
# against the Horse the rider had then, and every look after it against the one it names. Nothing here says anything about a recovery.
$gendarme = '25d03c8015ffc2c5485ec5a7251a176b'
function Assert-RecoveryClass($Sheet, [string]$Want, [string]$What) {
    # Read as a member: a function's return would unroll the list, and an empty list and no list must not look alike.
    if ($Sheet -isnot [pscustomobject] -or $null -eq $Sheet.PSObject.Properties['archetypes'] -or $Sheet.archetypes -isnot [array]) { throw "$What does not say which archetype it has." }
    $is = @($Sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ','; if ($is -cne $Want) { throw "$What is $(if ($is) { "of the archetype $is" } else { 'of no archetype' }), not $(if ($Want) { 'a Gendarme' } else { 'a plain Cavalier' })." }
}
function Assert-RecoveryGrown($Of, [string]$Look, [string]$Rider) {
    $owner = Get-RecoverySeen $Of $Look $Rider; $pet = Get-RecoverySeen $Of $Look ($Rider + 'Mount')
    # The look 'retrained' comes in the frame that ends the retraining; 'settled', seven seconds later, asks for the rider's new Horse awake.
    Assert-RecoveryAlive $Of $pet ($Rider + 'Mount') "The Horse of $Rider ($Look)" -New:($Look -ceq 'retrained' -and $Rider -ceq 'rider')
    $rank = @($owner.features | Where-Object { [string]$_ -clike '1670990255e4fe948a863bafd5dbda5d:*' } | ForEach-Object { ([string]$_).Split(':')[1] }) -join '+'
    $is = "owner level $($owner.level), rank $rank, Horse level $($pet.level) with $($pet.experience) experience"
    if ($is -cne 'owner level 3, rank 3, Horse level 3 with 5000 experience') { throw "$Rider in ${Look}: $is." }
    Assert-KmcPlanEqual $pet.blueprint '4016c7db400ab721ff125aef9e65e202' "the Horse of $Rider ($Look)"
}
if ($Died) { Case 'the Horse dies for good' {
    $then = Get-RecoveryBefore $Run 'gendarme'; Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryDeath $then 'dies' 'riderMount' ''
    $lies = Get-RecoverySeen $then 'lying' 'riderMount'; Assert-RecoveryLying $lies 'The Horse before the retraining'; Assert-KmcPlanEqual $lies.id $then.units.riderMount.id 'the Horse that lies dead'
} }
Case 'both begin with rank 3 and a level 3 Horse of 5,000 experience' {
    $then = Get-RecoveryBefore $Run 'gendarme'; foreach ($one in 'rider','second') { Assert-RecoveryGrown $then 'alive' $one }
    Assert-RecoveryClass (Get-KmcPlanField (Get-KmcPlanRow $Run 'gendarme').result 'before') '' 'The rider before the retraining'; Assert-RecoveryClass (Get-KmcPlanField $Run.actors.second 'sheet') $gendarme 'The Gendarme from the first level'
    foreach ($one in 'rider','second') { Assert-RecoveryLevels $then $one ([string]$then.units."${one}Mount".id) }
}
Case 'the retrained Gendarme has one living Horse of the same rank, level and experience' {
    [void](Get-RecoveryBefore $Run 'gendarme'); foreach ($one in 'rider','second') { Assert-RecoveryGrown $Run 'retrained' $one }
    Assert-RecoveryClass (Get-KmcPlanField (Get-KmcPlanRow $Run 'gendarme').result 'sheet') $gendarme 'The rider after the retraining'
    Assert-RecoveryRetrained $Run (Get-KmcPlanRow $Run 'gendarme').result 'rider' 'The retraining'
}
Case 'nothing changes with time or in another area' { foreach ($look in 'retrained','settled','end') { Assert-RecoverySettled (Get-KmcPlanRow $Run 'gendarme').result.rankAfter (Get-RecoverySeen $Run $look 'riderMount') "The new Horse ($look)" }; foreach ($look in 'settled','end') { foreach ($one in 'rider','second') { Assert-RecoveryGrown $Run $look $one } } }
