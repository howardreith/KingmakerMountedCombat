# Real admission, promotion, iterator and teardown members with controllable engine callbacks.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$integration=Join-Path $root 'src/KingmakerMountedCombat/Integration'
$domain=Join-Path $root 'src/KingmakerMountedCombat/Domain'
function Segment([string]$Text,[string]$From,[string]$To) {
    $a=$Text.IndexOf($From,[StringComparison]::Ordinal)
    if ($a -lt 0) { throw "Missing $From" }
    $b=$Text.IndexOf($To,$a+$From.Length,[StringComparison]::Ordinal)
    if ($b -lt 0) { throw "Missing $To" }
    return $Text.Substring($a,$b-$a)
}
function IntegrationSource($Name) { [IO.File]::ReadAllText((Join-Path $integration ($Name+'.cs'))) }
$cleanup=IntegrationSource 'MountedCombatController.ChargeCleanup'
$entry=IntegrationSource 'MountedCombatController.ChargeBoundaries'
$charge=IntegrationSource 'MountedCombatController.Charge'
$deliver=IntegrationSource 'MountedChargeAbilityLogic'
$owner=(Segment $cleanup 'private sealed class ChargeOwner' 'internal JObject LastDrainedChargeOwnership')+
    (Segment $cleanup 'private static bool IsMountedChargeShell' "`n    }")+
    (Segment $entry 'private bool SettleCombatStart' 'private bool replayingChargeBoundary')+
    (Segment $charge 'private void ReleaseReplaceablePairCommands' 'private static bool OpeningPairReady')
$iterator=Segment $deliver 'public override IEnumerator<AbilityDeliveryTarget> Deliver' 'public override void Cleanup'
$test=[IO.File]::ReadAllText((Join-Path $root 'tests/Chunk7Diagnostics/OpeningChargeCallbacks.cs'))
$test=$test.Replace('/*OWNER*/',$owner).Replace('/*DELIVERY*/',$iterator)
# What the player reads about a refused delivery is production code too: the refusal itself and the service that shows it.
$refusal=Segment $charge 'LastMountedChargeRefusalShown = false;' 'if (HasStockAttackIntent)'
$refuse=Segment $charge 'private MountedCombatClickResult RefuseMountedCharge' "`n    }"
$reject=Segment (IntegrationSource 'NativeMountedControlService') 'private void RejectDispatch(' 'internal IEnumerator<object> WrapSaveRoutine'
$held=Segment (IntegrationSource 'MountedWorldService') 'internal bool HoldsOpeningShell' 'internal bool DrainChargeOwnership'
$test=$test.Replace('/*REFUSAL*/',$refusal).Replace('/*REFUSE*/',$refuse).Replace('/*REJECT*/',$reject.Replace('MountedCombatController ','Controller ')).Replace('/*HELD*/',$held)
$handoff=Segment $charge 'queuedContainer.AddToQueueFirst(command);' 'queuedOnRider = true;'
$test=$test.Replace('/*HANDOFF*/',$handoff)
# The request's own answers about an opener, and the hook that keeps its turn open.
$facts=Segment $charge 'var openingDelivery = delivering' 'var request = new MountedChargeRequest'
$asked=(Segment $charge 'InCombat = rider != null && rider.IsInCombat,' 'Surprising = turnBased')
$extend=(Segment (IntegrationSource 'UnifiedMountedTurnCoordinator') 'if (!result && turn != null && turn.IsActing && (PartnerHasAction(turn)' 'return;')
$test=$test.Replace('/*OPENING_FACTS*/',$facts).Replace('/*OPENING_REQUEST*/',$asked).Replace('/*EXTEND*/',$extend)
$prefix=Segment (IntegrationSource 'MountedPatchController') 'internal static bool AttackOfOpportunityPrefix(' '// Mounted ranged provocation: the helpers'
$stock=Segment (IntegrationSource 'MountedCombatController') 'public bool ShouldSuppressStockOpportunityAttack(' 'public bool TryOverrideMountTurnMovement('
$policy=Segment ([IO.File]::ReadAllText((Join-Path $domain 'MountedCombatAction.cs'))) 'public static class MountedOpportunityIsolationPolicy' 'public sealed class NativeSingleAttackSlotDecision'
$test=$test.Replace('/*OPPORTUNITY*/',$prefix+$stock+$policy)
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$dir=Join-Path $root ('obj/OpeningCharge/'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Type Directory -Path $dir)
[IO.File]::WriteAllText("$dir/probe.cs",$test)
$files=@('MountedChargePolicy','MountedChargeSafetyPolicy','MountedChargeFollowThrough','MountedChargeRequestPolicy','MountedChargeOwnership','MountedChargeCompensation') |
    ForEach-Object { Join-Path $domain ($_+'.cs') }
& $compiler /nologo /langversion:7.3 /warn:0 /target:exe "/out:$dir/probe.exe" "$dir/probe.cs" @files
if ($LASTEXITCODE) { throw 'Opening callback harness compilation failed' }
& "$dir/probe.exe"
if ($LASTEXITCODE) { throw 'Opening callback regression' }
