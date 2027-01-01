# The production rider full-attack hooks inside a model of native's hover loop (tests/Chunk7Diagnostics/RiderFullAttackCursor.cs).
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$integration=Join-Path $root 'src/KingmakerMountedCombat/Integration'
# The harness cannot run these three places of the product, so their text is checked.
function Source([string]$Name){[IO.File]::ReadAllText((Join-Path $integration ($Name+'.cs')))}
function Need([bool]$Value,[string]$Label){if(-not$Value){throw "Rider full attack wiring: $Label"};Write-Host "PASS wiring: $Label"}
$adapter=Source 'MountedMovementStateAdapter'
$tick=$adapter.Substring($adapter.IndexOf('internal string TickDelegated('))
$settle=$tick.IndexOf('allocation.MoveTravel.Settle(mount.Position);');$advance=$tick.IndexOf('allocation.Movement.Advance(deltaTime')
$begin=$tick.IndexOf('if (!forced && !stepMode) allocation.MoveTravel.Begin(mount.Position, deltaTime, physicalSpeed);')
Need ($settle -ge 0 -and $advance -gt $settle -and $begin -gt $advance) 'each delegated tick settles the previous one, advances, and records its own ordinary travel'
$patches=Source 'MountedPatchController'
Need ($patches -match '(?s)PatchExact\(typeof\(UnitCombatState\), "get_IsFullAttackRestrictedBecauseOfMoveAction", 0x06009391,\s*Type\.EmptyTypes, null, nameof\(PatchMethods\.RiderFullAttackRestrictionPostfix\)') 'the movement question is patched'
Need ($patches -match '(?s)PatchExact\(typeof\(TurnController\), "UpdateSmartCursorVariants", 0x06000C2E, new\[\] \{ typeof\(float\?\), typeof\(bool\) \},\s*nameof\(PatchMethods\.RiderCursorPathPrefix\), nameof\(PatchMethods\.RiderCursorPathPostfix\)\);') 'the cursor update is patched'
Need ($patches -match '(?s)void RiderCursorPathPostfix\(.{0,420}ResolveRiderManualMode\(__instance, pathLength\).{0,220}ResolveRiderStep\(__instance\)') 'the step is resolved after native and the player''s choice'
Need ($patches -match 'PatchExact\(typeof\(TurnController\), "Tick", 0x06000C34, Type\.EmptyTypes, nameof\(PatchMethods\.PairedTickPrefix\), nameof\(PatchMethods\.PairedTickPostfix\)' -and
    $patches -match 'void PairedTickPostfix\(TurnController __instance\) => PatchBridge\.UnifiedTurn\?\.MarkSeatAfterStep\(__instance\);') 'the rider keeps the step''s mark for the seat''s last tick'
Need ((Source 'UnifiedMountedTurnCoordinator') -match 'CopyGrantedMovementToContext\(partnerContext\);\s*MarkCarriedStep\(turn\);') 'every tick of the mount''s step marks the rider''s turn'
$controller=Source 'MountedCombatController'
Need ($controller -match '(?s)"; childAttacks=" \+ outcome\.ChildAttackStartCount \+\s*"; attacks=" \+ outcome\.NativeCompletedAttackCount \+ "/" \+ outcome\.NativePlannedAttackCount \+\s*"; fullAttack=" \+ outcome\.NativeFullAttack \+ "; singleAttackOrder=" \+ outcome\.SingleAttackMode') 'the terminal line names delivered and planned attacks'
$controls=Source 'PairedActivationControls'
$context=$controls.Substring($controls.IndexOf('internal TurnController PairedMovementContext('));$context=$context.Substring(0,$context.IndexOf('return partnerContext;'))
Need ($context -match '(?s)var attackStep = IsRiderAttackStep\(input\);\s*var choice = !attackStep && PredictedStandard\(input\) == null && .*attackStep \? TurnController\.MovementLimit\.FiveFootStep : limit\);\s*NativeSelectMovementLimit') 'the mount takes the step limit, and no ground choice is made from it'
Need ($controls -match '(?s)result = false;\s*AdmittedAttackClickCount\+\+;[^}]*try \{ ApplyAdmittedRiderMode\(context, predicted\); \}\s*catch \(Exception exception\)') 'an accepted click gets the default attack'
Need ($patches -match '(?s)PairedPathStatesTranspiler\([^)]*\)[^;]*PairedActivationControlTranspilers\.PathUseReads\([^;]*Hook\(nameof\(RiderPathUse\)\)\);') 'the path costs pass through the hook'
$test=[IO.File]::ReadAllText((Join-Path $root 'tests/Chunk7Diagnostics/RiderFullAttackCursor.cs'))
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$dir=Join-Path $root ('obj/RiderFullAttack/'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Type Directory -Path $dir)
[IO.File]::WriteAllText("$dir/probe.cs",$test)
$sources=@('Integration/PairedRiderFullAttack','Integration/MountedMovementStateAdapter.MountMetres','Domain/MountedRiderFullAttackPolicy','Domain/MountedCombatSpatialPolicy','Domain/MountedMovementState','Domain/MountedRangedMovementPolicy',
    'Domain/PairedActivation','Domain/PairedActivationSnapshot','Domain/MidEncounterAdoptionPolicy')|
    ForEach-Object{Join-Path $root "src/KingmakerMountedCombat/$_.cs"}
& $compiler /nologo /langversion:7.3 /warn:0 /target:exe "/out:$dir/probe.exe" "$dir/probe.cs" @sources
if ($LASTEXITCODE) { throw 'Rider full-attack harness compilation failed' }
& "$dir/probe.exe"
if ($LASTEXITCODE) { throw 'Rider full-attack regression' }
