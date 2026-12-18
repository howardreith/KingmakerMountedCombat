[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=Split-Path -Parent $PSScriptRoot
$dll=Join-Path $root "bin/$Configuration/KingmakerMountedCombat.dll"
$layout=(Get-Content -LiteralPath (Join-Path $root '../../environment-intake.json') -Raw|ConvertFrom-Json).requestedLayout
$managed=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$checks=Join-Path $PSScriptRoot 'cavalier'
& "$checks/Test-CavalierStrikeContractMap.ps1" -Managed $managed -ReferenceDll $dll
& "$PSScriptRoot/Test-ChargeBuffSurface.ps1" -Configuration $Configuration
$kmc=[dnlib.DotNet.ModuleDefMD]::Load($dll,[dnlib.DotNet.ModuleCreationOptions]$null)
try {
    $type=$kmc.Find('KingmakerMountedCombat.Integration.CavalierChargeEffects',$false)
    $contribute=@($type.Methods|Where-Object { $_.Name.String -ceq 'Contribute' })
    if ($contribute.Count -ne 1) {throw 'Missing or ambiguous rider contribution.'}
    $body=$contribute[0].Body.Instructions
    $calls=@($body|Where-Object {$_.OpCode.Name -in 'call','callvirt','newobj'}|ForEach-Object { $_.Operand.DeclaringType.Name.String+'.'+$_.Operand.Name.String })
    if (@($calls|Where-Object {$_ -ceq 'RuleCalculateAttackBonus.AddBonus'}).Count -ne 1 -or
        @($calls|Where-Object {$_ -ceq 'CavalierStrike.Take'}).Count -ne 1 -or
        [array]::IndexOf($calls,'CavalierStrike.Take') -ge [array]::IndexOf($calls,'RuleCalculateAttackBonus.AddBonus') -or
        @($calls|Where-Object {$_ -cnotin 'Nullable`1..ctor','Nullable`1.GetValueOrDefault','CavalierChargeEffects.Current','CavalierStrike.Take','RuleCalculateAttackBonus.AddBonus','CavalierChargeEffects.Qualify' -and $_ -notmatch '\.get_\w+$'}).Count -or
        @($calls|Where-Object {$_ -ceq 'CavalierChargeEffects.Qualify'}).Count -ne 1 -or [array]::IndexOf($calls,'CavalierChargeEffects.Qualify') -ne $calls.Count-1 -or
        @($body|Where-Object {$_.OpCode.Name -in 'stfld','stsfld'}).Count){throw 'Unexpected effect in Cavalier strike hook.'}
    # Sprint 04A: marking the qualifying strike changes only the native doubled-interval flag of that attack's own weapon statistics.
    $marks=@($type.Methods|Where-Object { $_.Name.String -ceq 'Qualify' })
    if ($marks.Count -ne 1) {throw 'Missing or ambiguous qualifying strike.'}
    $setters=@($marks[0].Body.Instructions|Where-Object {$_.OpCode.Name -in 'call','callvirt'}|ForEach-Object { $_.Operand.DeclaringType.Name.String+'.'+$_.Operand.Name.String }|Where-Object {$_ -match '\.set_|\.Add'})
    if (($setters -join ',') -cne 'ConditionalWeakTable`2.Add,RuleCalculateWeaponStats.set_DoubleCriticalEdge') {throw ('Unexpected effect on the qualifying strike: '+($setters -join ','))}
} finally { $kmc.Dispose() }
Add-Type -Path "$checks/CavalierStrikeHooks.cs" -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
[CavalierStrikeHooks]::Run($dll)
Add-Type -Path "$checks/CavalierStrikeProbe.cs"
$probe=[CavalierStrikeProbe]::new($dll,[ChargeBuffSurfaceProbe]::Stock($false),[ChargeBuffSurfaceProbe]::Stock($true))
$probe.Additional()
& "$checks/Test-CavalierStrikeAdapter.ps1" -CheckReader
& "$checks/Test-CavalierStrikeAdapter.ps1" -ObserveStrike {
    param($r)
    $probe.Observe($r.key,$r.mode,$r.shape,$r.level,$r.mounted,$r.paidChallenge,$r.outcome)
} -ObserveSequence {param($key) $probe.Sequence($key)}
