param($Run)
# Sprint 07A at level 5 in real time, on foot (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): which kill gives the offer.
$offer = 'CavalierFlameOfferBuff'; $mark = 'CavalierChallengeBuff'
function Given([string]$Step) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${offer}:*" }) }
function Offers([string]$Step, [string]$Unit = 'rider') { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit) $offer).Count }
function Marks([string]$Step, [string]$Unit, [string]$By, [switch]$Before) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $mark $By).Count }
# The blow of one unit that took a foe from positive hit points to 0 or fewer, and the foe's fall at a later tick of the engine.
function Felled([string]$Step, [string]$By = 'rider') {
    $s = Get-KmcPlanStrike $Run $Step -By $By -Charge $false; $fall = @($Run.events | Where-Object { $_.k -ceq 'life' -and $_.unit -ceq $s.attack.to })
    if ($null -eq $s.deal -or [int]$s.deal.hp -gt 0 -or [int]$s.deal.hp + [int]$s.deal.damage -le 0 -or $fall.Count -eq 0 -or $fall[0].state -ceq 'Conscious' -or $fall[0].n -lt $s.deal.n) { throw "$Step did not bring down $($s.attack.to)." }; return $s
}
# Who else stood there for an owner of an offer, fit for it and within 15 feet, or fit and too far.
function Beside($Strike, [string]$Foe, [string]$Owner = 'rider', [bool]$Near = $true) { $all = @(Get-KmcPlanFoes $Run $Strike $Owner 15); $own = @($all | Where-Object { $_.name -ceq $Foe }); Assert-KmcPlanTrue ($all.Count -eq 1 -and $own.Count -eq 1 -and $own[0].fit) "$Foe was not fit to be offered to $Owner."; Assert-KmcPlanEqual $own[0].near $Near "$Foe within 15 feet of $Owner ($([Math]::Round($own[0].edge, 2)) m)" }
function None([string]$Kill, [string]$Seen) { Assert-KmcPlanEqual @(Given $Kill).Count 0 "offers of $Kill"; Assert-KmcPlanEqual (Offers $Seen) 0 "the offer after $Kill" }
Case 'C07A-3 on a mark two cavaliers of the order share only the one who brought it down is offered the next foe, which both could have been' {
    $s = Felled 'kill-f'; foreach ($by in 'rider','second') { Assert-KmcPlanEqual (Marks 'kill-f' 't-f' $by -Before) 1 "the mark of $by"; Beside $s 't-g' $by; Assert-KmcPlanEqual (@($Run.actors.$by.sheet.orders) -join ',') 'Flame' "the order of $by" }
    $given = @(Given 'kill-f'); if ($given.Count -ne 1 -or $given[0].unit -cne 'rider') { throw "The kill gave $($given.Count) offers." }; Assert-KmcPlanEqual (Offers 'seen-offer') 1 'his offer'; Assert-KmcPlanEqual ((Get-KmcPlanTakes $Run 'seen-offer') -join ',') 't-g' 'whom he could take after the kill'; Assert-KmcPlanEqual (Offers 'seen-offer' 'second') 0 'the other cavalier''s offer'
}
Case 'C07A-1 an offer he does not use runs out after six seconds of game time, a pause costs it nothing, and the ability is refused then' {
    $row = Get-KmcPlanRow $Run 'pause'; $paused = @($row.result.paused); Assert-KmcPlanEqual $paused[2] $true 'paused'; Assert-KmcPlanEqual $paused[1] $paused[0] 'the pause let time pass: the game time after it'; Assert-KmcPlanTrue ([int]$row.done.f - [int]$row.f -ge 90) 'The pause was shorter than 90 frames.'; $given = @(Given 'kill-f')[0]; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'seen-paused' 'rider') $given 'The offer after the pause'; Assert-KmcPlanEqual ((Get-KmcPlanTakes $Run 'seen-paused') -join ',') 't-g' 'whom he could take after the pause'
    Assert-KmcPlanEnded $Run $given 6 'The unused offer'; $late = (Get-KmcPlanRow $Run 'glorious-late').result; if ($late.held -ne $true -or $late.available -ne $false -or $late.acted -ne $false -or $null -ne (Get-KmcPlanField $late 'command')) { throw 'The late continuation is not the refusal of a held ability.' }
}
Case 'C07A-3 a kill of his mark by an ally or by his own mount offers nothing, though another foe could have been offered' { foreach ($row in @('ally-g','main','seen-ally','t-h'), @('mount-i','riderMount','seen-mount','t-k')) { $s = Felled $row[0] $row[1]; Assert-KmcPlanEqual (Marks $row[0] $s.attack.to 'rider' -Before) 1 "the mark of $($row[0])"; Beside $s $row[3]; None $row[0] $row[2] } }
Case 'C07A-3 his kill of another foe offers nothing and leaves the mark, the only foe that could have been offered' { $s = Felled 'kill-j'; Assert-KmcPlanEqual (Marks 'kill-j' 't-j' 'rider' -Before) 0 'marks of the other foe'; Beside $s 't-i'; None 'kill-j' 'seen-unrelated'; Assert-KmcPlanEqual (Marks 'seen-unrelated' 't-i' 'rider') 1 'the mark afterwards' }
Case 'C07A-1 when the only other foe is fit in everything but the 15 feet, nothing is offered' { $s = Felled 'kill-k'; Assert-KmcPlanEqual (Marks 'kill-k' 't-k' 'rider' -Before) 1 'the mark'; Beside $s 't-far' 'rider' $false; None 'kill-k' 'seen-alone' }
