# Offline cases for the Test-CavalierStrike.ps1 adapter. Each step is an operation
# to drive against real product code. Values are the expected *Cavalier* contributions only.
# Stock attack/AC, Challenge and extended effects must be measured separately.
function Get-CavalierStrikeCases {
    $modes=@('real-time','turn-rider-first','turn-mount-first')
    foreach ($mode in $modes) {
        foreach ($shape in @('native-base','native-cotw-1.14.4c-2.1')) {
            foreach ($row in @(
                @('level-2',2,$true,$false,0,-2), @('level-3',3,$true,$false,2,0),
                @('marked',3,$true,$true,2,0), @('ordinary',0,$true,$false,0,-2),
                @('on-foot',3,$false,$false,0,-2), @('marked-L12',12,$true,$true,2,0)
            )) {
                $id,$level,$mounted,$marked,$extra,$ac=$row
                foreach ($outcome in @('hit','miss','confirmed-critical','failed-confirmation')) {
                    [pscustomobject]@{
                        key="$mode/$shape/$id/$outcome";mode=$mode;shape=$shape;level=$level;mounted=$mounted
                        paidChallenge=$marked;outcome=$outcome;stockAttack=2;extraAttack=$extra;chargeAc=$ac
                        extraConfirmation=0;extraDamage=0;extraMultiplier=0
                        challengeAcFromMark=0;challengeAcFromBystander=$(if ($marked) {-2} else {0})
                        chargeAcAfterExpiry=0;extraAfterStrike=0
                    }
                }
            }
        }
    }
}
function Get-CavalierStrikeOrderCases {
    # Four numbers are Cavalier attack deltas on an unrelated intervening event,
    # the first matching strike, a later attack, and the next independent valid charge.
    foreach ($interloper in @('preview','nested-preview','unrelated-actor','opportunity','horse','unrelated-command')) {
        [pscustomobject]@{key=$interloper;expected=@(0,2,0,2);survives=$true}
    }
    foreach ($terminal in @('before-admission-refusal','after-enqueue-fault','scheduler-refusal','cancel',
        'blocked-approach','invalid-target','target-switch','pair-replaced','generation-changed',
        'command-replaced','forced-dismount','death','load','mode-interruption','feature-lost','disabled')) {
        [pscustomobject]@{key=$terminal;expected=@(0,0,0,2);survives=$false}
    }
    # Pounce follow-up, repeated inspection of one resolved roll and second attack
    # after successful buff handoff must all show only one distinct contribution.
    foreach ($delivered in @('hit','miss','pounce','duplicate-query','rejected-handoff','active-buff-after-command')) {
        [pscustomobject]@{key=$delivered;expected=@(0,2,0,2);survives=$false}
    }
}
