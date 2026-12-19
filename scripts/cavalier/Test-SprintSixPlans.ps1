# Dot-sourced by Test-CavalierPlan.ps1: the offline runs of the Sprint 06 plans, worlds with one deliberate defect each
# (CavalierOrderWorldSix.cs) and records altered in one way, each refused for the named reason.
$shroud = New-KmcPlanSample $kmc 'cav06-plan-shroud-l15-01'; $pawDay = New-KmcPlanSample $kmc 'cav06-plan-paw-l15-01'; $pawTurns = New-KmcPlanSample $kmc 'cav06-plan-paw-turns-01'; $pawBase = New-KmcPlanSample $kmc 'cav06-plan-paw-base-01'
Accept $shroud 'shroud-l15'; Accept $pawDay 'paw-l15'; Accept $pawTurns 'paw-turns'; Accept $pawBase 'paw-base'
function Six([string]$Plan, [string]$Fault, [string]$Why, [string]$Name) { Refused (Read-Sample (New-KmcPlanSample $kmc "cav06-plan-$Plan-01" $Fault) $null) $Why "a world where $Name" }
Six 'shroud-l15' 'wrath-forever' 'the attack bonus after the minute' 'the attack bonus does not end with the minute'
Six 'shroud-l15' 'wrath-all' 'the attack bonus against t-other' 'the attack bonus counts against every undead while one is marked'
Six 'shroud-l15' 'shield-all' 'strike-other armor class over his own' 'Spiritual Shield counts against everybody'
Six 'shroud-l15' 'shield-minute' 'strike-late armor class over his own' 'Spiritual Shield ends with the minute'
Six 'shroud-l15' 'reduction-others' 'attack-other reduction' 'he ignores the reduction of every undead'
Six 'shroud-l15' 'reduction-living' 'attack-living reduction' 'he ignores the reduction of a marked living foe'
Six 'shroud-l15' 'reduction-ally' 'The other fighter''s hit reduction' 'an ally ignores the reduction too'
Six 'shroud-l15' 'reduction-kept' 'attack-marked reduction' 'the marked undead keeps its reduction'
Six 'shroud-l15' 'stand-unpaid' 'opportunities after the answer' 'the answer costs no opportunity'
Six 'shroud-l15' 'stand-far' 'opportunities at the hit on the distant ally' 'a hit on a distant ally gives an attack'
Six 'shroud-l15' 'stand-plain' 'the attack bonus of the answer' 'the answer lists its bonus without effect'
Six 'shroud-l15' 'confirm-double' 'hit-rider confirmation armor class' 'the deflection counts twice on a confirmation'
Six 'shroud-l15' 'confirm-ally' 'hit-near confirmation armor class' 'an ally has it on a confirmation too'
Refuse $shroud 'is not the one answer of' 'an opportunity attack that another rule gave' { param($p) @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' })[0].source = $null }
Refuse $shroud 'did not lie on either side of the minute' 'a late attack inside the minute' { param($p) @($p.events | Where-Object { $_.step -ceq 'challenge' -and $_.k -ceq 'buff+' })[0].t += 40 }
Refuse $shroud 'lacks the reduction' 'a hostile without its declared reduction' { param($p) (Row $p 'spawn-marked').result.target.features = @() }
Six 'paw-l15' 'dodge-always' 'dog-far armor class over the dog''s own' 'the dog has its dodge bonus without threatening the mark'
Six 'paw-l15' 'dodge-mark-only' 'dog-near armor class over the dog''s own' 'the dodge bonus counts against the mark alone'
Six 'paw-l15' 'slayer-any' 'the damage over another large foe' 'Giant Slayer counts against every large foe'
Six 'paw-l15' 'slayer-medium' 'the damage over a Medium mark' 'Giant Slayer counts against a Medium mark'
Six 'paw-l15' 'ferocity-rider' 'has a bonus without a source' 'the rider''s own trip has a bonus as well'
Six 'paw-l15' 'reaction-free' 'cost no swift action' 'the reroll costs no action'
Six 'paw-l15' 'reaction-forgotten' 'cost no swift action' 'the reroll leaves no six seconds behind'
Six 'paw-l15' 'uses-kept' 'uses after' 'a ward costs no use'
Six 'paw-l15' 'rounds-doubled' 'is not running out its own time' 'a ward lasts longer than it was given for'
Refuse $pawDay 'did not take effect once' 'a spell that takes effect twice' { param($p) $e = @($p.events | Where-Object { $_.step -ceq 'flare-rider' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0]; $d = @($p.events | Where-Object { $_.step -ceq 'flare-rider' -and $_.k -ceq 'buff+' -and [string]$_.buff -clike 'DazzledBuff:*' })[0]; $e.k = 'buff+'; $e.unit = 'rider'; Put $e 'buff' $d.buff; Put $e 'caster' 't-two'; Put $e 'instance' 999999 }
Refuse $pawDay 'flare-rider dice' 'the better of the two dice kept' { param($p) (At $p 'flare-rider' 'save').d20 = @(5, 5, 2) }
Refuse $pawDay 'flare-main reroll' 'a reroll of something else' { param($p) (At $p 'flare-main' 'save').reroll = 'Another rule' }
Refuse $pawDay 'flare-main saving throw bonus' 'a reroll without its 4' { param($p) (At $p 'flare-main' 'save').stat -= 4 }
Refuse $pawDay 'did not fail against the difficulty class' 'a first die that had not failed' { param($p) (At $p 'litany-spent' 'save').dc = 5 }
Refuse $pawDay 'his reaction' 'a second failed save with the reaction turned off' { param($p) $s = @((Row $p 'litany-spent').before | Where-Object { $_.unit -ceq 'main' })[0]; $s.toggles = @() }
Refuse $pawDay 'agree-main before' 'a reaction that was on from the start' { param($p) (Row $p 'agree-main').result.was = $true }
Refuse $pawDay 'has not 4 of Canine Ferocity' 'a trip without Canine Ferocity' { param($p) (At $p 'trip' 'cmb').sources = @() }
Refuse $pawDay 'has not 0 of Canine Ferocity' 'the dog''s bonus on the rider''s trip' { param($p) (At $p 'charge' 'cmb').sources = @([pscustomobject]@{ v = 4; s = 'CavalierPawFerocityFeature:x' }) }
Refuse $pawDay 'the choice of level 8' 'another choice at level 8' { param($p) @($p.actors.rider.levels | Where-Object { $_.nextLevel -eq 8 })[0].choices = @('CavalierBonusMountedFeatSelection=WeaponFocus') }
Six 'paw-turns' 'debt-kept' 'was not paid at the start of its turn' 'the debt is never paid'
Six 'paw-turns' 'debt-twice' 'main-three swift action' 'the debt is paid twice'
Six 'paw-turns' 'reaction-forgotten' 'litany-owed rolled 2 dice' 'nothing is owed for a reroll'
Refuse $pawTurns 'the turn of the save' 'a save in the recipient''s own turn' { param($p) (At $p 'flare-main' 'save').turn[1] = 'main' }
Refuse $pawTurns 'main-six swift action' 'a swift action spent without a debt' { param($p) @((Row $p 'main-six').after | Where-Object { $_.unit -ceq 'main' })[0].actions[2] = 6 }
Six 'paw-base' 'grant-kept' 'The save of flare-old rolled 2 dice' 'the old grant survives the retraining'
Six 'paw-base' 'slayer-medium' 'the damage over a Medium mark' 'Giant Slayer counts against a Medium mark'
Refuse $pawBase 'archetypes afterwards' 'a retrained rider who is still a Gendarme' { param($p) (Row $p 'retrain').result.sheet.archetypes = @('CavalierGendarmeArchetype:x') }
Refuse $pawBase 'is not another one' 'the same dog after the retraining' { param($p) $r = (Row $p 'retrain').result; $r.mount[0] = $r.mount[1] }
Refuse $pawBase 'before he agreed again' 'a consent that outlived its grant' { param($p) (Row $p 'agree-new').result.was = $true }
# The vocabulary added for them.
$kept = $good; $good = (Get-KmcCavalierPlanSelection 'cav06-plan-shroud-l15-01').text
Broken { param($p) (Of $p 'main-near').PSObject.Properties.Remove('most') } 'a second band without its end'
Broken { param($p) (Of $p 'main-near').beside = 'nobody' } 'a second band around an unknown unit'
$good = (Get-KmcCavalierPlanSelection 'cav06-plan-paw-l15-01').text; Broken { param($p) $p.targets.foe.fit.by = 'main' } 'a hostile fitted to neither rider nor mount'
$good = (Get-KmcCavalierPlanSelection 'cav06-plan-paw-base-01').text; Broken { param($p) $p.actors.rider.order = 'Sword'; $p.actors.rider.PSObject.Properties.Remove('race') } 'a human retrained into the Paw'; $good = $kept
