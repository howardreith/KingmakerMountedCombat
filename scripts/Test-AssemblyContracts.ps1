[CmdletBinding()]
param([ValidateSet('Both','Kingmaker','Wrath')][string]$Target='Both',
    # The reviewed loader profile (planning/UMM-LOADER-PROFILES.json) the installed UnityModManager must be. Default:
    # UnityModManagerProfile of LocalGamePaths.props, else the reviewed profile the installed loader identifies as.
    [string]$UmmProfile='',
    # The product build whose loader member references are bound (bin\<Configuration>); no other build is used.
    [ValidateSet('Debug','Release')][string]$Configuration='Release')

$ErrorActionPreference='Stop'; Set-StrictMode -Version Latest
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); $labRoot=[IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$intake=Get-Content -Raw -LiteralPath (Join-Path $labRoot 'environment-intake.json')|ConvertFrom-Json
if($Target -eq 'Both'){
    $totalPass=0
    foreach($childTarget in @('Kingmaker','Wrath')){
        $childArguments=@('-NoLogo','-NoProfile','-ExecutionPolicy','Bypass','-File',$PSCommandPath,'-Target',$childTarget,'-Configuration',$Configuration);if($childTarget-eq'Kingmaker'-and$UmmProfile){$childArguments+=@('-UmmProfile',$UmmProfile)}
        $output=@(& powershell.exe @childArguments)
        if($LASTEXITCODE-ne0){$output|ForEach-Object{Write-Host $_};throw "$childTarget assembly-contract child failed."}
        $output|ForEach-Object{Write-Host $_}
        $line=@($output|Where-Object{$_ -match '^TOTAL PASS=(\d+) FAIL=0$'}|Select-Object -Last 1)
        if($line.Count-ne1){throw "$childTarget child did not return exact totals."}
        $totalPass += [int]([regex]::Match([string]$line[0],'^TOTAL PASS=(\d+)').Groups[1].Value)
    }
    Write-Host "ASSEMBLY-BACKED TOTAL PASS=$totalPass FAIL=0"
    return
}
if($Target-eq'Wrath'-and[string]::IsNullOrWhiteSpace([string]$intake.requestedLayout.wrathInstallDir)){
    throw 'Wrath is not configured here: wrathInstallDir in environment-intake.json is empty, so no Wrath contract was checked. Use -Target Kingmaker on this machine.'
}
$managed=if($Target-eq'Kingmaker'){Join-Path ([string]$intake.requestedLayout.kingmakerInstallDir) 'Kingmaker_Data\Managed'}else{Join-Path ([string]$intake.requestedLayout.wrathInstallDir) 'Wrath_Data\Managed'}
$assemblyPath=Join-Path $managed 'Assembly-CSharp.dll'; $passes=0; $failures=New-Object 'System.Collections.Generic.List[string]'
[AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve({param($sender,$eventArgs)$name=($eventArgs.Name-split',')[0]+'.dll';$path=Join-Path $managed $name;if(Test-Path -LiteralPath $path){return [Reflection.Assembly]::ReflectionOnlyLoadFrom($path)};return $null})
$assembly=[Reflection.Assembly]::ReflectionOnlyLoadFrom($assemblyPath)
function Assert-Contract([bool]$Condition,[string]$Message){if($Condition){$script:passes++;Write-Host "PASS $Target $Message"}else{$script:failures.Add($Message);Write-Host "FAIL $Target $Message"}}
function Find-Token([string]$TypeName,[int]$Token){$type=$assembly.GetType($TypeName,$false);if($null-eq$type){return $null};return @($type.GetMembers([Reflection.BindingFlags]'Public,NonPublic,Instance,Static')|Where-Object MetadataToken -eq $Token|Select-Object -First 1)}
function Test-MethodIlContainsToken([Reflection.MethodBase]$Method,[int]$Token){
    if($null-eq$Method){return $false};$body=$Method.GetMethodBody();if($null-eq$body){return $false}
    [byte[]]$il=$body.GetILAsByteArray();[byte[]]$needle=[BitConverter]::GetBytes($Token)
    for($index=0;$index-le$il.Length-$needle.Length;$index++){
        if($il[$index]-eq$needle[0]-and$il[$index+1]-eq$needle[1]-and$il[$index+2]-eq$needle[2]-and$il[$index+3]-eq$needle[3]){return $true}
    }
    return $false
}
if($Target-eq'Kingmaker'){
    $modeEnabled=@(Find-Token 'TurnBased.Controllers.CombatController' 0x04000649)
    Assert-Contract ($modeEnabled.Count-eq1-and$modeEnabled[0].Name-ceq'm_Enabled'-and$modeEnabled[0].FieldType.FullName-ceq'System.Boolean') 'mode refresh reads exact native enabled state'
    foreach($boundary in @(@(0x06000BE9,0x2C,'Enable'),@(0x06000BEA,0x2D,'Disable'))){
        $body=$assembly.ManifestModule.ResolveMethod($boundary[0]).GetMethodBody().GetILAsByteArray()
        $expected=[byte[]]@(0x02,0x7B,0x49,0x06,0x00,0x04,$boundary[1],0x01,0x2A)
        Assert-Contract (($body[0..8]-join',')-ceq($expected-join',')) ('native '+$boundary[2]+' returns unchanged before any mode mutation')
    }
    $activate=$assembly.ManifestModule.ResolveMethod(0x06000BD4)
    Assert-Contract (Test-MethodIlContainsToken $activate 0x06000BF5) 'native controller activation refreshes current mode without a setting transition'
    $manualGet=$assembly.ManifestModule.ResolveMethod(0x06009381).GetMethodBody().GetILAsByteArray()
    $manualSet=$assembly.ManifestModule.ResolveMethod(0x06009382).GetMethodBody().GetILAsByteArray()
    Assert-Contract (($manualGet-join',')-ceq'2,123,160,94,0,4,42'-and($manualSet-join',')-ceq'2,3,125,160,94,0,4,42') 'manual attack target is exact native intent storage with no resource or turn side effects'
    $immunity=$assembly.GetType('Kingmaker.UnitLogic.FactLogic.SpecificBuffImmunity',$true)
    Assert-Contract ($immunity.GetField('Buff').MetadataToken-eq0x04001A01-and
        $immunity.GetField('Buff').FieldType.FullName-ceq'Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff'-and
        @($immunity.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,DeclaredOnly')|Where-Object Name -in @('OnTurnOn','OnTurnOff','OnFactActivate','OnFactDeactivate')).Count-eq0-and
        $immunity.GetMethod('OnEventAboutToTrigger').MetadataToken-eq0x060025F9) 'view fixture immunity components are native rule listeners without an independent activation mutation'
    foreach($expected in @(
        @(0x06000BF5,'HandleTurnBasedModeStateChanged','System.Boolean',$true),
        @(0x06000BED,'HandlePartyCombatStateChanged','System.Boolean',$true),
        @(0x06000BE6,'RemoveUnit','Kingmaker.EntitySystem.Entities.UnitEntityData',$false),
        @(0x06000BD1,'Tick','',$true), @(0x06000BD6,'TickTime','',$true)
    )){
        $method=@(Find-Token 'TurnBased.Controllers.CombatController' $expected[0])
        $signature=$method.Count-eq1-and$method[0].Name-ceq$expected[1]-and-not$method[0].IsStatic-and
            $method[0].ReturnType.FullName-ceq'System.Void'-and$method[0].IsPublic-eq$expected[3]
        if($signature){$parameters=@($method[0].GetParameters());$signature=if($expected[2]-ceq''){$parameters.Count-eq0}else{$parameters.Count-eq1-and$parameters[0].ParameterType.FullName-ceq$expected[2]}}
        Assert-Contract $signature ('charge lifecycle exact native boundary '+$expected[1])
    }
    $processes=@(Find-Token 'Kingmaker.Controllers.AbilityExecutionController' 0x04005D50)
    Assert-Contract ($processes.Count-eq1-and$processes[0]-is[Reflection.FieldInfo]-and$processes[0].Name-ceq'm_Abilities'-and
        $processes[0].FieldType.IsGenericType-and$processes[0].FieldType.GetGenericArguments()[0].FullName-ceq'Kingmaker.Controllers.AbilityExecutionProcess') 'no-DLL observer reads the exact native ability process collection'
    $nativeAction=$assembly.ManifestModule.ResolveMethod(0x06002737)
    $nativeCommandTick=$assembly.ManifestModule.ResolveMethod(0x060027A7)
    Assert-Contract (@($nativeAction.GetMethodBody().ExceptionHandlingClauses|Where-Object Flags -NE ([Reflection.ExceptionHandlingClauseOptions]::Finally)).Count-eq0-and
        (Test-MethodIlContainsToken $nativeAction 0x2B0004A1)-and(Test-MethodIlContainsToken $nativeAction 0x06002715)) 'native action has only finally handlers and assigns its process after the exact RuleCastSpell trigger'
    $tickBytes=$nativeCommandTick.GetMethodBody().GetILAsByteArray()
    Assert-Contract (($tickBytes[0x173..0x185]-join',')-ceq'2,2,111,177,39,0,6,40,91,39,0,6,2,23,40,100,39,0,6') 'native commitment follows OnAction return; exceptions before return cannot synthesize IsActed'
    $executeBytes=$assembly.ManifestModule.ResolveMethod(0x06008FCA).GetMethodBody().GetILAsByteArray()
    Assert-Contract (($executeBytes-join',')-ceq'3,115,213,143,0,6,10,2,123,80,93,0,4,6,111,121,51,0,10,6,42') 'native Execute publishes one new process and returns without ticking it or invoking callbacks after registration'
    foreach($expected in @(@(0x06007431,0x04004C01),@(0x06008FD1,0x04005D52),@(0x06008FD3,0x04005D53))){
        $getter=$assembly.ManifestModule.ResolveMethod($expected[0]);$body=$getter.GetMethodBody().GetILAsByteArray()
        Assert-Contract ($body.Length-eq7-and$body[0]-eq2-and$body[1]-eq123-and[BitConverter]::ToInt32($body,2)-eq$expected[1]-and$body[6]-eq42) ('charge process observation is pure exact storage '+$getter.Name)
    }
    # Charge buff custody is captured before native insertion/activation. Its residue
    # proof covers the actual pinned AddStatBonus, AddCondition and AoO listener.
    foreach($expected in @(
        @('Kingmaker.UnitLogic.Buffs.BuffCollection',0x060029F9,'CreateFact'),
        @('Kingmaker.UnitLogic.Buffs.BuffCollection',0x060029F5,'AddBuff'),
        @('Kingmaker.UnitLogic.Buffs.BuffCollection',0x060029F7,'AddBuffInternal'),
        @('Kingmaker.UnitLogic.Buffs.Buff',0x060029E4,'StoreFact'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantmentCollection',0x060099B7,'CreateFact'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantmentCollection',0x060099B8,'AddEnchantment'),
        @('Kingmaker.Blueprints.FactCollection',0x06009698,'RemoveFact'),
        @('Kingmaker.UnitLogic.Mechanics.Actions.ContextActionRemoveBuff',0x06002394,'RunAction'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment',0x060099AB,'RespawnFx'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment',0x060099AF,'DestroyFx'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment',0x060099B1,'Dispose'),
        @('Kingmaker.Visual.Particles.GameObjectsPool',0x060010BD,'Claim'),
        @('Kingmaker.Visual.Particles.GameObjectsPool',0x060010BE,'Release'),
        @('Kingmaker.Visual.Particles.PooledGameObject',0x06001109,'CreateInstance'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x0600111A,'Init'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x06001117,'OnDisable'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x060021CC,'CloneFor'),
        @('Kingmaker.UnitLogic.FactLogic.AddStatBonus',0x0600254F,'OnTurnOff'),
        @('Kingmaker.UnitLogic.FactLogic.AddCondition',0x0600244A,'OnEntityCreated'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FB7,'AddCondition'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FB9,'RemoveCondition'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FBF,'UpdateStatusEffect'),
        @('Kingmaker.RuleSystem.Rulebook',0x060070D0,'get_Context'),
        @('Kingmaker.RuleSystem.RulebookEventContext',0x060070E1,'get_EventStack'),
        @('Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus',0x060086B9,'OnEventAboutToTrigger'),
        @('Kingmaker.EntitySystem.Stats.CharacterStats',0x06007EDC,'GetList'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue',0x06007EE7,'get_Modifiers'),
        @('Kingmaker.Blueprints.GameLogicComponent',0x060096B4,'get_IsListeningEvents')
    )){
        $method=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($method.Count-eq1-and$method[0].Name-ceq$expected[2]) ('charge ownership native signature '+$expected[0]+'.'+$expected[2])
    }
    foreach($expected in @(
        @('Kingmaker.UnitLogic.Buffs.Buff',0x04001B6D,'m_StoredMods'),
        @('Kingmaker.UnitLogic.Buffs.Buff',0x04001B6E,'m_StoredFacts'),
        @('Kingmaker.Blueprints.Facts.Fact',0x0400695A,'m_Components'),
        @('Kingmaker.Blueprints.Facts.Fact',0x0400695B,'m_ComponentsData'),
        @('Kingmaker.Blueprints.Facts.Fact',0x04006962,'m_Activating'),
        @('Kingmaker.Blueprints.Facts.Fact',0x04006963,'m_Deactivating'),
        @('Kingmaker.Blueprints.Facts.Fact',0x04006964,'m_Recalculating'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment',0x040068FE,'m_ParentContext'),
        @('Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment',0x040068FF,'m_CurrentContext'),
        @('Kingmaker.Visual.Particles.GameObjectsPool',0x04000AA3,'s_PoolRoot'),
        @('Kingmaker.Visual.Particles.GameObjectsPool',0x04000AA4,'s_Instances'),
        @('Kingmaker.Visual.Particles.PooledGameObject',0x04000AE3,'Prefab'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x04000B01,'m_RotatableCopy'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x04000B02,'m_IsRotatableCopy'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x04000B12,'s_AllSnapControllers'),
        @('Kingmaker.Visual.Particles.SnapControllerBase',0x04000AFE,'m_RotationRoot'),
        @('Kingmaker.Visual.Particles.WeaponParticlesSnapController',0x04000B35,'m_WeaponMap'),
        @('Kingmaker.Visual.Particles.SnapToLocator',0x04000B2D,'m_Locator'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier',0x04008C66,'AppliedTo'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier',0x04008C6A,'Source'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x04001707,'ParentContext'),
        @('Kingmaker.UnitLogic.UnitState',0x040015F9,'m_Conditions'),
        @('Kingmaker.UnitLogic.FactLogic.AddCondition',0x04001908,'Condition')
    )){
        $field=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($field.Count-eq1-and$field[0]-is[Reflection.FieldInfo]-and$field[0].Name-ceq$expected[2]) ('charge ownership residue field '+$expected[0]+'.'+$expected[2])
    }
    $creation=@(Find-Token 'Kingmaker.UnitLogic.Buffs.BuffCollection' 0x060029F9)
    $conditionCounter=@(Find-Token 'Kingmaker.UnitLogic.UnitState' 0x040015F9)
    Assert-Contract ($conditionCounter[0].FieldType.FullName-ceq'System.SByte[]') 'native condition ownership uses a shared signed-byte counter, never a source ledger'
    foreach($token in @(0x06002448,0x0600244A)){
        Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod($token) 0x06001FB7) ('native condition addition call site '+$token.ToString('X8'))
    }
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06002449) 0x06001FB9) 'native condition removal uses the single-contribution overload'
    Assert-Contract ($creation[0].ReturnType.FullName-ceq'Kingmaker.Blueprints.Facts.Fact') 'charge buff creation observer matches exact native return type'
    foreach($expected in @(
        @('Kingmaker.View.ObstacleAnalyzer',0x060017B4,'GetNearestNode'),
        @('Kingmaker.View.ObstacleAnalyzer',0x060017AD,'TraceAlongNavmesh'),
        @('Kingmaker.Controllers.Combat.UnitCombatCooldownsController',0x0600934A,'TickOnUnit'),
        @('Kingmaker.Controllers.Combat.UnitCombatCooldownsController',0x06009349,'TickOnUnitTurnBased'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x06009378,'set_AttackOfOpportunityCount'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x06009379,'get_Initiative'),
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3B4,'get_Initiative'),
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3BD,'set_AttackOfOpportunity')
    )){
        $method=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($method.Count -eq 1 -and $method[0].Name -ceq $expected[2]) ('reaction resource signature '+$expected[0]+'.'+$expected[2])
    }
    # Chunk 6A eligibility invalidation uses one owned Frightened Fact and only observes the native fear controller.
    foreach($expected in @(
        @('Kingmaker.UnitLogic.FactLogic.AddCondition',0x06002448,'OnTurnOn'),
        @('Kingmaker.UnitLogic.FactLogic.AddCondition',0x06002449,'OnTurnOff'),
        @('Kingmaker.Controllers.Units.UnitFearController',0x06009138,'TickOnUnit')
    )){
        $method=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($method.Count -eq 1 -and $method[0].Name -ceq $expected[2]) ('eligibility native signature '+$expected[0]+'.'+$expected[2])
    }
    # Read-only steering observations for the mounted/unmounted arrival comparison.
    foreach($expected in @(
        @('Kingmaker.View.UnitMovementAgent',0x04001193,'m_NextPointIndex','System.Int32',$false),
        @('Kingmaker.View.UnitMovementAgent',0x04001196,'m_NextWaypoint','UnityEngine.Vector2',$false),
        @('Kingmaker.View.UnitMovementAgent',0x040011AD,'m_FirstTick','System.Boolean',$false),
        @('Kingmaker.View.UnitMovementAgent',0x04001192,'m_Roaming','System.Boolean',$false),
        @('Kingmaker.View.UnitMovementAgent',0x040011B7,'m_NextVelocity','UnityEngine.Vector3',$false),
        @('Kingmaker.View.UnitMovementAgent',0x040011A1,'m_StuckTimeStop','System.Single',$false),
        @('Kingmaker.View.ObstacleAnalyzer',0x040010ED,'HasNavmeshObstacles','System.Boolean',$true),
        @('Kingmaker.View.ObstacleAnalyzer',0x040010EB,'MainDirectionBlockedByStatic','System.Boolean',$true)
    )){
        $field=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($field.Count -eq 1 -and $field[0] -is [Reflection.FieldInfo] -and
            $field[0].Name -ceq $expected[2] -and $field[0].FieldType.FullName -ceq $expected[3] -and
            $field[0].IsStatic -eq $expected[4]) ('ground arrival observation '+$expected[2])
    }
    # New native incoming/life observations. Token/hash contracts are not native execution proof.
    foreach($expected in @(
        @('Kingmaker.UnitLogic.Commands.UnitUseAbility',0x06002714,'get_ExecutionProcess'),
        @('Kingmaker.Controllers.AbilityExecutionProcess',0x06008FD1,'get_IsEnded'),
        @('Kingmaker.Controllers.AbilityExecutionProcess',0x06008FD3,'get_Context'),
        @('Kingmaker.Controllers.AbilityExecutionProcess',0x06008FD4,'get_IsEngageUnit'),
        @('Kingmaker.Controllers.AbilityExecutionProcess',0x06008FD6,'Tick'),
        @('Kingmaker.UnitLogic.Abilities.AbilityExecutionContext',0x04001C65,'Ability'),
        @('Kingmaker.UnitLogic.Abilities.AbilityExecutionContext',0x06002B6D,'get_AbilityBlueprint'),
        @('Kingmaker.UnitLogic.Abilities.AbilityExecutionContext',0x06002B80,'get_Caster'),
        @('Kingmaker.UnitLogic.Abilities.AbilityExecutionContext',0x06002B6F,'get_MainTarget'),
        @('Kingmaker.GameDifficulty',0x06000CF9,'get_TrueDeath'),
        @('Kingmaker.GameDifficulty',0x06000CF8,'get_DeathDoorCondition'),
        @('Kingmaker.UI.SettingsUI.SettingsRoot+SettingsListScreen',0x04007CB5,'DeadCompanionsRiseAfterCombat'),
        @('Kingmaker.UI.SettingsUI.SettingsRoot+SettingsListScreen',0x04007CB4,'DeathDoor'),
        @('Kingmaker.Controllers.Units.UnitReturnToConsciousController',0x0600918E,'Tick'),
        @('Kingmaker.Controllers.Units.UnitReturnToConsciousController',0x06009191,'MakeUnitConscious'),
        @('Kingmaker.Controllers.Units.UnitLifeController',0x06009163,'ForceUnitConscious'),
        @('Kingmaker.Controllers.Units.UnitLifeController',0x06009164,'SetLifeState'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCD,'OnUnitEnter'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCE,'OnUnitExit'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCF,'OnUnitMove'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CD0,'OnRound'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D53,'UnitEnter'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D54,'UnitExit'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D55,'UnitMove'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D56,'Round'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AreaEffectContextData',0x04001D52,'Entity'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082B9,'Tick'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BB,'CreateExecutionProcess'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BC,'UpdateUnits'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BD,'UpdateSingleUnit'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData+<get_UnitsInside>d__23',0x0600C067,'MoveNext'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData+<CreateExecutionProcess>d__43',0x0600C070,'MoveNext'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D07,'HandleRound'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D08,'HandleTick'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D04,'HandleUnitEnter'),
        @('Kingmaker.RuleSystem.RulebookEvent',0x060070D9,'get_Reason'),
        @('Kingmaker.RuleSystem.RuleReason',0x060070F8,'get_Context'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x060021B3,'get_MaybeCaster'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x060021B6,'get_SourceAbility'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x04001706,'AssociatedBlueprint'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002679,'Init'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002784,'get_IsUnitEnoughClose'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600276C,'get_NeedLoS'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002781,'get_ApproachPoint'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A9,'GetTargetLOSObjectId'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027AC,'Interrupt'),
        @('Kingmaker.Visual.FogOfWar.LineOfSightGeometry',0x04000C43,'Instance'),
        @('Kingmaker.Visual.FogOfWar.LineOfSightGeometry',0x0600121A,'HasObstacle'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008302,'get_EyePosition'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600834F,'HasLOS'),
        @('Kingmaker.UI.ServiceWindow.CharacterScreen.CharacterScreenController',0x04003140,'m_CurrentCharacter'),
        @('Kingmaker.UI.ServiceWindow.ServiceWindowController',0x06004768,'OnHotKeyShowChracterScreen'),
        @('Kingmaker.UI.ServiceWindow.ServiceWindowTabs',0x0600477A,'Hide'),
        @('Kingmaker.UI.ServiceWindow.FullScreenTabsWindow',0x060046DD,'OnButtonClose'),
        @('Kingmaker.UI.ServiceWindow.FullScreenTabsWindow',0x060046E0,'OnHotKeyEscPressed'),
        @('Kingmaker.UI.ServiceWindow.UIWindow',0x060048A2,'Show'),
        @('Kingmaker.UI.ServiceWindow.FullScreenTabsWindow',0x060046D0,'get_ScreenIndex'),
        @('Kingmaker.UI.Group.GroupController',0x06003F29,'SelectUnit'),
        @('Kingmaker.UI.Group.GroupController',0x06003F22,'GetCurrentCharacter'),
        @('Kingmaker.Controllers.Units.UnitLifeController',0x06009162,'TickOnUnit'),
        @('Kingmaker.Controllers.Units.UnitLifeController',0x06009168,'OnUnitDeath'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleHealDamage',0x0600740B,'OnTrigger'),
        @('Kingmaker.RuleSystem.Rules.RuleSavingThrow',0x0600731C,'OnTrigger'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackWithWeaponResolve',0x060071A4,'OnTrigger'),
        @('Kingmaker.UnitLogic.UnitDescriptor',0x06001EE2,'get_Spellbooks'),
        @('Kingmaker.UnitLogic.Spellbook',0x06001E79,'GetAllMemorizedSpells'),
        @('Kingmaker.UnitLogic.SpellSlot',0x04001544,'Spell'),
        @('Kingmaker.UnitLogic.SpellSlot',0x04001545,'Available'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityEffectStickyTouch',0x04001CE4,'TouchDeliveryAbility'),
        @('Kingmaker.UnitLogic.Mechanics.Actions.ContextActionSpawnAreaEffect',0x040018B9,'AreaEffect'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082AB,'get_Blueprint'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082AC,'get_UnitsInside'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082AE,'get_Context'),
        @('Kingmaker.EntitySystem.PersistentState',0x04005339,'AreaEffects'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002680,'OnTick'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002682,'TryStartNextAttack'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002683,'UpdateTarget')
    )) {
        $member=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($member.Count-eq1 -and $member[0].Name-ceq$expected[2]) ('Chunk 4 native boundary '+$expected[0]+'.'+$expected[2])
    }
    $nativeInspectionClose=@(Find-Token 'Kingmaker.UI.ServiceWindow.FullScreenTabsWindow' 0x060046DD)[0]
    $nativeInspectionEscape=@(Find-Token 'Kingmaker.UI.ServiceWindow.FullScreenTabsWindow' 0x060046E0)[0]
    Assert-Contract (Test-MethodIlContainsToken $nativeInspectionClose 0x060046E0) 'native character close button delegates to Escape handler'
    Assert-Contract (Test-MethodIlContainsToken $nativeInspectionEscape 0x060048A2) 'native character Escape handler delegates to window Show'
    $nativeEnough=@(Find-Token 'Kingmaker.UnitLogic.Commands.Base.UnitCommand' 0x06002784)[0]
    foreach($dependency in @(0x0600276C,0x06002781,0x060027A9,0x06008302,0x0600121A)){
        Assert-Contract (Test-MethodIlContainsToken $nativeEnough $dependency) ('native command visibility dependency '+$dependency.ToString('X8'))
    }
    $nativeInterrupt=@(Find-Token 'Kingmaker.UnitLogic.Commands.Base.UnitCommand' 0x060027AC)[0]
    Assert-Contract (Test-MethodIlContainsToken $nativeInterrupt 0x060027B2) 'native Interrupt synchronously calls OnEnded'
    # Read-only Chunk 4 resource observations; these checks do not qualify cleanup.
    $eventBusType=$assembly.GetType('Kingmaker.PubSubSystem.EventBus',$true)
    $globalSubscribers=$eventBusType.GetField('GlobalSubscribers',[Reflection.BindingFlags]'Public,NonPublic,Static')
    Assert-Contract ($globalSubscribers.MetadataToken -eq 0x04004C2F) 'resource snapshot exact global subscriber field'
    $listenerField=$globalSubscribers.FieldType.GetField('m_Listeners',[Reflection.BindingFlags]'Public,NonPublic,Instance')
    Assert-Contract ($listenerField.MetadataToken -eq 0x04004C39) 'resource snapshot exact pooled listener field'
    $dictionaryField=$listenerField.FieldType.GetField('m_Dictionary',[Reflection.BindingFlags]'Public,NonPublic,Instance')
    Assert-Contract ($dictionaryField.MetadataToken -eq 0x04004C34 -and
        @($dictionaryField.FieldType.GetInterfaces()|Where-Object FullName -ceq 'System.Collections.IDictionary').Count -eq 1) 'resource snapshot exact backing dictionary enumeration surface'
    $subscriberListType=$listenerField.FieldType.GetGenericArguments()[1]
    foreach($expected in @(@('Executing',0x04004C3B),@('List',0x04004C3C))) {
        $field=$subscriberListType.GetField($expected[0],[Reflection.BindingFlags]'Public,NonPublic,Instance')
        Assert-Contract ($field.MetadataToken -eq $expected[1]) ('resource snapshot exact list field '+$expected[0])
    }
    Assert-Contract ((Get-FileHash -Algorithm SHA256 -LiteralPath $assemblyPath).Hash.ToLowerInvariant()-ceq'3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb') 'Assembly-CSharp SHA-256'
    Assert-Contract ($assembly.ManifestModule.ModuleVersionId.ToString()-ceq'07fa1e4d-8618-41b3-9b8d-faa17d3b26f7') 'Assembly-CSharp MVID'
    $firstpassPath=Join-Path $managed 'Assembly-CSharp-firstpass.dll'
    $firstpass=[Reflection.Assembly]::ReflectionOnlyLoadFrom($firstpassPath)
    Assert-Contract ((Get-FileHash -Algorithm SHA256 -LiteralPath $firstpassPath).Hash.ToLowerInvariant()-ceq'069a7362ce5e3ccd597206174aec13743c2db5a1bfbc2a42f15a5fbd1ea30d30') 'Assembly-CSharp-firstpass SHA-256'
    Assert-Contract ($firstpass.ManifestModule.ModuleVersionId.ToString()-ceq'57f03756-55de-42f5-8bb3-e983306082b2') 'Assembly-CSharp-firstpass MVID'
    # Owner-seed load observer hooks are resolved by pinned token: name-and-parameter
    # lookup is ambiguous for TryGetBlueprint (TryGetBlueprint<T>(string) also matches).
    $newtonsoft=[Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $managed 'Newtonsoft.Json.dll'))
    foreach($hook in @(@($assembly,'Kingmaker.Blueprints.ResourcesLibrary',0x06009708,'TryGetBlueprint','Kingmaker.Blueprints.BlueprintScriptableObject','System.String'),
        @($newtonsoft,'Newtonsoft.Json.Serialization.DefaultSerializationBinder',0x060004C8,'BindToType','System.Type','System.String,System.String'),
        @($firstpass,'UberDebug',0x06000664,'LogException','System.Void','System.Exception,UnityEngine.Object'),
        @($firstpass,'UberDebug',0x06000665,'LogExceptionChannel','System.Void','System.String,System.Exception,UnityEngine.Object'))){
        $hookMethod=$hook[0].ManifestModule.ResolveMethod($hook[2])
        Assert-Contract ($hookMethod.DeclaringType.FullName-ceq$hook[1]-and$hookMethod.Name-ceq$hook[3]-and-not$hookMethod.IsGenericMethodDefinition-and
            $hookMethod.ReturnType.FullName-ceq$hook[4]-and((@($hookMethod.GetParameters()|ForEach-Object{$_.ParameterType.FullName})-join',')-ceq$hook[5])) ('owner-seed observer hook token '+$hook[2].ToString('X8')+' is exactly '+$hook[1]+'.'+$hook[3])
    }
    $blueprintLookup=$assembly.GetType('Kingmaker.Blueprints.ResourcesLibrary',$true)
    Assert-Contract (@($blueprintLookup.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Static')|Where-Object{$_.Name-ceq'TryGetBlueprint'-and@($_.GetParameters()).Count-eq1-and$_.GetParameters()[0].ParameterType.FullName-ceq'System.String'}).Count-eq2) 'TryGetBlueprint(string) has a generic twin, so the owner-seed observer must resolve it by token'
    $featureParam=$assembly.GetType('Kingmaker.Blueprints.Classes.Selection.IFeatureSelectionItem',$true).GetProperty('Param').PropertyType
    Assert-Contract ($featureParam.FullName-ceq'Kingmaker.Blueprints.Classes.Selection.FeatureParam'-and$featureParam.IsClass) 'IFeatureSelectionItem.Param is the reference type FeatureParam, so the ordinary build driver must treat a null Param as ordinary'
    Assert-Contract ($null-ne$firstpass.GetType('RootMotion.FinalIK.FullBodyBipedIK',$false) -and $null-ne$firstpass.GetType('RootMotion.SolverManager',$false)) 'native FullBodyBipedIK and post-animator solver surfaces present'
    $unityCorePath=Join-Path $managed 'UnityEngine.CoreModule.dll'
    $unityCore=[Reflection.Assembly]::ReflectionOnlyLoadFrom($unityCorePath)
    Assert-Contract ((Get-FileHash -Algorithm SHA256 -LiteralPath $unityCorePath).Hash.ToLowerInvariant()-ceq'3a76df7f709d465e3273502e08edbffb536b1c2f78c3a132b8668e59fddd2803') 'UnityEngine.CoreModule SHA-256'
    Assert-Contract ($unityCore.ManifestModule.ModuleVersionId.ToString()-ceq'bd5ffe06-494e-4588-a068-c8443cc48c47') 'UnityEngine.CoreModule MVID'
    $unityUi=[Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $managed 'UnityEngine.UI.dll'))
    $toggleGroup=$unityUi.GetType('UnityEngine.UI.ToggleGroup',$false)
    Assert-Contract ($toggleGroup.GetMethod('AnyTogglesOn',[Type[]]@()).MetadataToken-eq0x060004F8-and$toggleGroup.GetMethod('SetAllTogglesOff',[Type[]]@()).MetadataToken-eq0x060004FA) 'native ToggleGroup members reached by the feat row clear'
    $imageConversionPath=Join-Path $managed 'UnityEngine.ImageConversionModule.dll'
    $imageConversion=[Reflection.Assembly]::ReflectionOnlyLoadFrom($imageConversionPath)
    Assert-Contract ((Get-FileHash -Algorithm SHA256 -LiteralPath $imageConversionPath).Hash.ToLowerInvariant()-ceq'1b30743ab1830b9b45e79f88c1acefd7517eafcef4fd1a7a3eb853a07ca5bb17') 'UnityEngine.ImageConversionModule SHA-256'
    Assert-Contract ($imageConversion.ManifestModule.ModuleVersionId.ToString()-ceq'05cb8ac7-57d6-45bb-99c6-b21b00a9ccd7') 'UnityEngine.ImageConversionModule MVID'
    $loadImageMethods=@($imageConversion.GetType('UnityEngine.ImageConversion',$false).GetMethods([Reflection.BindingFlags]'Public,Static')|Where-Object Name -eq 'LoadImage')
    Assert-Contract ($loadImageMethods.Count-ge1 -and @($loadImageMethods|Where-Object {
        $_.ReturnType.FullName-ceq'System.Boolean' -and $_.GetParameters().Count-ge2 -and
        $_.GetParameters()[0].ParameterType.FullName-ceq'UnityEngine.Texture2D' -and
        $_.GetParameters()[1].ParameterType.FullName-ceq'System.Byte[]'
    }).Count-ge1) 'ImageConversion.LoadImage exact embedded-texture seam'
    # Unity Mod Manager. Identity (one selected reviewed profile, exact version, SHA-256 and MVID) and API (the
    # reference itself, by name and signature) are separate results; see UmmLoaderContracts.ps1. An identity
    # mismatch is not an API failure, and a passing API never hides one.
    . (Join-Path $PSScriptRoot 'UmmLoaderContracts.ps1')
    $ummPath=Join-Path $managed 'UnityModManager\UnityModManager.dll'
    $ummAssembly=[Reflection.Assembly]::ReflectionOnlyLoadFrom($ummPath)
    Register-KmcUmmReferenceResolver $ummAssembly
    $ummIdentity=Get-KmcUmmReferenceIdentity $ummPath $ummAssembly
    $ummSelected=Resolve-KmcUmmLoaderProfile (Get-KmcUmmLoaderProfiles $repoRoot) $ummIdentity $UmmProfile (Get-KmcUmmLocalSetting $repoRoot 'UnityModManagerProfile')
    $ummIdentityOk=Invoke-KmcUmmLoaderIdentityChecks $ummAssembly $ummIdentity $ummSelected ${function:Assert-Contract}
    $ummFailuresBeforeApi=$failures.Count
    Invoke-KmcUmmLoaderApiChecks $ummAssembly ${function:Assert-Contract}
    # Every loader member the compiled product references, when a build exists. No build: reported, never passed.
    $ummProduct=Get-KmcUmmProductAssembly $repoRoot $Configuration;$ummReader=Get-KmcUmmMetadataReaderPath $managed;$ummSweepRan=$null-ne$ummProduct-and[bool]$ummReader
    # The build that was read is named, so a run can be seen to have inspected the configuration it was given.
    if($ummSweepRan){[void](Invoke-KmcUmmProductBindingChecks $ummProduct $ummReader ${function:Assert-Contract});Write-Host ("INFO $Target UMM API product binding sweep read the $Configuration build "+$ummProduct.Location+' MVID '+$ummProduct.ManifestModule.ModuleVersionId)}else{Write-Host "UNASSESSED $Target UMM API product binding sweep: no $Configuration build of the product, or no metadata reader"}
    $ummApiOk=$failures.Count-eq$ummFailuresBeforeApi
    foreach($name in @('Kingmaker.UnitLogic.Parts.UnitPartRider','Kingmaker.UnitLogic.Parts.UnitPartSaddled','Kingmaker.Controllers.Units.SaddledUnitController')){Assert-Contract ($null-eq$assembly.GetType($name,$false)) "mounted type absent: $name"}
    $gameVersionType=$assembly.GetType('Kingmaker.GameVersion',$false)
    $gameVersionMethod=if($null-eq$gameVersionType){$null}else{$gameVersionType.GetMethod('GetVersion',[Reflection.BindingFlags]'Public,Static')}
    Assert-Contract ($null-ne$gameVersionMethod -and $gameVersionMethod.ReturnType.FullName -ceq 'System.String' -and $gameVersionMethod.GetParameters().Count -eq 0) 'GameVersion.GetVersion exact runtime version seam'
    $checks=@(
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3BE,'Clear'),
        @('Kingmaker.UnitLogic.CombatAiData',0x06001E0B,'TickRound'),
        @('Kingmaker.UnitLogic.Buffs.Components.AddEffectFastHealing',0x06002A23,'OnNewRound'),
        @('Kingmaker.UnitLogic.Buffs.BuffCollection',0x060029F4,'AddBuff'),
        @('Kingmaker.UnitLogic.Buffs.Buff',0x060029E9,'Remove'),
        @('Kingmaker.RuleSystem.Rules.RuleApplyBuff',0x06007119,'OnTrigger'),
        @('Kingmaker.UnitLogic.Mechanics.Components.AddFactContextActions',0x060021F5,'OnNewRound'),
        @('Kingmaker.UnitLogic.Mechanics.Actions.ContextActionHealTarget',0x06002361,'RunAction'),
        @('Kingmaker.Blueprints.FactCollection',0x06009694,'AddFact'),
        @('Kingmaker.Blueprints.FactCollection',0x06009699,'RemoveFact'),
        @('Kingmaker.View.UnitMovementAgent',0x04001191,'m_WarmupTime'),
        @('Kingmaker.View.UnitMovementAgent',0x040011AC,'m_SlowDownTime'),
        @('Kingmaker.View.UnitMovementAgent',0x040011AE,'m_IsInForceMode'),
        @('Kingmaker.View.UnitMovementAgent',0x040011B6,'m_SavedMinSpeed'),
        @('Kingmaker.View.UnitMovementAgent',0x040011CB,'m_MinSpeed'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600838F,'UpdateCooldowns'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x0600939D,'OnNewRound'),
        @('TurnBased.Controllers.TurnController',0x06000C7F,'<Prepare>b__114_0'),
        @('TurnBased.Controllers.TurnController',0x06000C80,'<Prepare>b__114_2'),
        @('TurnBased.Controllers.TurnController+<>c',0x0600A2D2,'<Prepare>b__114_1'),
        @('TurnBased.Controllers.TurnController',0x06000C46,'End'),
        @('Kingmaker.Game',0x06000CB7,'PauseBind'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler',0x060093DC,'RunCommand'),@('Kingmaker.UI.Selection.SelectionManager',0x060034F0,'SelectUnit'),
        @('Kingmaker.UI.ActionBar.AiSwitchButton',0x06004546,'OnClick'),@('Kingmaker.UI.ActionBar.AiSwitchButton',0x06004547,'InState'),
        @('Kingmaker.UI.CursorController',0x06002D80,'SetUnitCursor'),@('Kingmaker.UI.CursorController',0x06002D7F,'SetCursor'),
        @('Kingmaker.UI.ActionBar.QuickBarButton+<>c__DisplayClass25_0',0x0600B22A,'<InitAIToggle>b__0'),
        @('Kingmaker.UI.ActionBar.QuickBarButton+<>c__DisplayClass25_0',0x0600B22B,'<InitAIToggle>b__1'),
        @('Kingmaker.UI.ActionBar.QuickBarButton+<>c__DisplayClass25_0',0x0400813A,'selectedUnits'),
        @('Kingmaker.Game',0x06000C86,'get_IsControllerMouse'),@('Kingmaker.Game',0x06000C98,'get_CurrentlyLoadedArea'),
        @('Kingmaker.Game',0x040006C6,'UI'),@('Kingmaker.UI.UIAccess',0x04001E96,'MainMenu'),
        @('Kingmaker.MainMenu',0x06000D91,'LoadGame'),@('Kingmaker.UI.LoadingScreen.LoadingScreen',0x04002652,'Instance'),
        @('Kingmaker.EntitySystem.Persistence.LoadingProcess',0x06007FB6,'get_Instance'),@('Kingmaker.SceneName',0x06000E0C,'get_MainMenu'),
        @('Kingmaker.UI.Selection.SelectionManager',0x060034F5,'MultiSelect'),@('SelectionManagerBase',0x060000B9,'Stop'),
        @('SelectionManagerBase',0x060000BA,'Hold'),@('Kingmaker.UnitLogic.Commands.UnitMoveContiniously',0x060026F0,'Init'),
        @('Kingmaker.UnitLogic.Commands.UnitMoveContiniously',0x060026F2,'OnEnded'),
        @('Kingmaker.EntitySystem.Persistence.SaveManager',0x06008012,'LoadZipSave'),@('Kingmaker.EntitySystem.Persistence.SaveManager',0x06008029,'SaveRoutine'),
        @('Kingmaker.EntitySystem.Persistence.SaveManager',0x0600802C,'LoadRoutine'),@('Kingmaker.EntitySystem.Persistence.SaveManager',0x06008030,'AddCallbackAfterLoad'),
        @('Kingmaker.Game',0x06000CE0,'LoadGame'),@('Kingmaker.Blueprints.BlueprintScriptableObject',0x06009637,'get_AssetGuidThreadSafe'),
        @('Kingmaker.Blueprints.BlueprintScriptableObject',0x06009632,'get_ComponentsArray'),
        @('Kingmaker.Blueprints.BlueprintScriptableObject',0x06009633,'set_ComponentsArray'),
        @('Kingmaker.Blueprints.BlueprintScriptableObject',0x06009636,'set_AssetGuid'),
        @('Kingmaker.Blueprints.ResourcesLibrary',0x060096FE,'get_LibraryObject'),
        @('Kingmaker.Blueprints.LibraryScriptableObject',0x060096CA,'get_BlueprintsByAssetId'),
        @('Kingmaker.Blueprints.LibraryScriptableObject',0x060096D1,'GetAllBlueprints'),
        @('Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection',0x04006AE8,'Features'),
        @('Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection',0x04006AE9,'AllFeatures'),
        @('Kingmaker.Blueprints.Classes.BlueprintFeature',0x04006A1D,'DlcType'),
        @('Kingmaker.Blueprints.BlueprintUnit',0x04005FFD,'m_Portrait'),
        @('Kingmaker.Blueprints.Facts.BlueprintUnitFact',0x04006955,'m_DisplayName'),
        @('Kingmaker.Blueprints.Facts.BlueprintUnitFact',0x04006956,'m_Description'),
        @('Kingmaker.Blueprints.Facts.BlueprintUnitFact',0x04006957,'m_Icon'),
        @('Kingmaker.Localization.LocalizedString',0x04004C56,'m_Key'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x0400197B,'Pet'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x0400197C,'LevelRank'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x0400197D,'UpgradeFeature'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x0400197E,'UpgradeLevel'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x0600250B,'get_SpawnedPet'),
        @('Kingmaker.UnitLogic.FactLogic.AddPet',0x06002510,'TryUpdatePet'),
        @('Kingmaker.UnitLogic.FactLogic.AllowDyingCondition',0x06002562,'OnEntityCreated'),
        @('Kingmaker.UnitLogic.FactLogic.AllowDyingCondition',0x06002563,'OnEntityRemoved'),
        @('Kingmaker.UnitLogic.UnitState',0x04001600,'AllowDyingCondition'),
        @('Kingmaker.Blueprints.Classes.AddClassLevels',0x040069CE,'CharacterClass'),
        @('Kingmaker.Blueprints.Classes.AddClassLevels',0x040069D0,'Levels'),
        @('Kingmaker.Blueprints.Classes.AddClassLevels',0x06009B1B,'LevelUp'),
        @('Kingmaker.Blueprints.Classes.AddClassLevels',0x06009B1C,'LevelUp'),
        @('Kingmaker.Blueprints.Root.ProgressionRoot',0x0400621C,'XPTable'),
        @('Kingmaker.Blueprints.Classes.BlueprintStatProgression',0x06009B59,'GetBonus'),
        @('Kingmaker.UnitLogic.UnitProgressionData',0x06001F61,'get_CharacterLevel'),
        @('Kingmaker.UnitLogic.UnitProgressionData',0x06001F64,'get_Experience'),
        @('Kingmaker.UnitLogic.UnitProgressionData',0x06001F70,'AddSelection'),
        @('Kingmaker.UnitLogic.Feature',0x04001521,'<Source>k__BackingField'),
        @('Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature',0x060028E4,'Apply'),
        @('Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer',0x06009F79,'FillFeatureDataLight'),
        @('Kingmaker.Assets.UI.LevelUp.CharBuildSelectorItem',0x06009FA8,'ReInit'),
        @('Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer',0x04006D56,'ToggleGroup'),@('Kingmaker.Assets.UI.LevelUp.CharBSelectorLayer',0x04006D65,'IgnoreAction'),
        @('Kingmaker.ElementsSystem.ElementsContext',0x060083E5,'GetData'),
        @('Kingmaker.UnitLogic.UnitDescriptor',0x06001F17,'SetMaster'),
        @('Kingmaker.UnitLogic.UnitDescriptor',0x06001F16,'RemoveMaster'),
        @('Kingmaker.UnitLogic.UnitDescriptor',0x06001F12,'ResurrectAndFullRestore'),
        @('Kingmaker.UnitLogic.Feature',0x06001E30,'SetRankForce'),
        @('Kingmaker.UnitLogic.FeatureCollection',0x06001E3C,'AddFeature'),
        @('Kingmaker.UnitLogic.FeatureCollection',0x06001E3E,'RemoveFact'),
        @('Kingmaker.ResourceLinks.WeakResourceLink`1',0x06007478,'Load'),
        @('Kingmaker.Controllers.Units.UnitMoveController',0x06009183,'Tick'),@('Kingmaker.View.UnitEntityView',0x0600184D,'MoveTo'),
        @('Kingmaker.View.UnitEntityView',0x06001848,'ForcePlaceAboveGround'),
        @('Kingmaker.View.UnitEntityView',0x06001851,'StopMoving'),
        @('Kingmaker.View.UnitMovementAgent',0x060018B0,'CompleteMovement'),@('Kingmaker.View.UnitMovementAgent',0x060018BE,'get_WantsToMove'),@('Kingmaker.View.UnitMovementAgent',0x060018C0,'get_IsReallyMoving'),
        @('Kingmaker.View.UnitMovementAgent',0x060018C2,'Stop'),@('Kingmaker.View.UnitMovementAgentBase',0x060018E2,'get_Velocity'),
        @('Kingmaker.View.UnitMovementAgentBase',0x060018E6,'get_Speed'),@('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008345,'Translocate'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler',0x060093DA,'MoveSelectedUnitsToPoint'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler',0x060093E2,'OnClick'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler',0x060093E4,'Interact'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler',0x060093E5,'TryInteract'),
        @('Kingmaker.UnitLogic.Commands.UnitInteractWithObject',0x060026D6,'.ctor'),
        @('Kingmaker.UnitLogic.Commands.UnitInteractWithObject',0x060026DE,'OnAction'),
        @('Kingmaker.View.MapObjects.StandardDoor',0x060019ED,'Interact'),
        @('Kingmaker.View.MapObjects.StandardDoor',0x060019F0,'CanInteract'),
        @('Kingmaker.View.MapObjects.StandardDoor',0x06001AA5,'OnInteract'),
        @('Kingmaker.View.MapObjects.StandardDoor',0x06001AA7,'GetState'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x0600269F,'get_Move'),@('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026A9,'GetCommand'),
        @('Kingmaker.UnitLogic.Commands.UnitUseAbility',0x06002728,'Init'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600275E,'get_IsFinished'),@('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027AC,'Interrupt'),@('Kingmaker.UnitLogic.Commands.UnitMoveTo',0x060026F4,'get_Target'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600276D,'set_NeedLoS'),
        @('Kingmaker.View.UnitMovementAgent',0x060018A3,'PathTo'),@('Kingmaker.View.UnitMovementAgent',0x060018A8,'FindPath'),@('Kingmaker.UI.Selection.SelectionManager',0x060034E2,'get_Instance'),
        @('Kingmaker.UI.Selection.SelectionManager',0x060034E4,'get_SelectedUnits'),@('Kingmaker.Game',0x06000C9A,'get_IsPaused'),
        @('Kingmaker.Game',0x06000C9B,'set_IsPaused'),@('Kingmaker.Game',0x06000CD6,'ReloadArea'),
        @('Kingmaker.Game',0x06000CC9,'LoadArea'),@('Kingmaker.Game',0x06000CD5,'LoadArea'),
        @('Kingmaker.Game',0x06000CCB,'Teleport'),@('Kingmaker.PubSubSystem.ITeleportHandler',0x06007512,'HandlePartyTeleport'),
        @('Kingmaker.Game',0x06000CD4,'ReloadAreaMechanic'),@('Kingmaker.PubSubSystem.ISceneHandler',0x060074E2,'OnAreaBeginUnloading'),
        @('Kingmaker.UnitLogic.Commands.AreaTransitionGroupCommand',0x0600263E,'ExecuteTransition'),
        @('Kingmaker.UnitLogic.Commands.UnitAreaTransition',0x0600264D,'.ctor'),
        @('Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint',0x06009C5E,'get_Area'),
        @('Kingmaker.EntitySystem.Persistence.AutoSaveMode',0x04005417,'None'),
        @('Kingmaker.Game',0x06000CE4,'SaveGame'),@('Kingmaker.Game',0x06000CE9,'GetCamera'),
        @('Kingmaker.View.UnitEntityView',0x06001826,'get_Animator'),
        @('Kingmaker.View.UnitEntityView',0x06001828,'get_CharacterAvatar'),
        @('Kingmaker.View.UnitEntityView',0x06001839,'get_IkController'),
        @('Kingmaker.Visual.Animation.IKController',0x06001565,'get_BipedIk'),
        @('Kingmaker.Visual.Animation.IKController',0x06001567,'get_GrounderIk'),
        @('Kingmaker.Visual.Animation.IKController',0x0600156C,'SetupIkSystem'),
        @('Kingmaker.Visual.Animation.IKController',0x0600156D,'SetupFbbik'),
        @('Kingmaker.Visual.Animation.Kingmaker.UnitAnimationManager',0x06001605,'Tick'),
        @('Kingmaker.UnitLogic.Commands.AttackHandInfo',0x0600265A,'CreateAnimationHandleForAttack'),
        @('Kingmaker.UI.ServiceWindow.DollRoom',0x06004683,'get_Unit'),
        @('Kingmaker.UI.ServiceWindow.DollRoom',0x06004684,'get_IsVisible'),
        @('Kingmaker.UI.ServiceWindow.DollRoom',0x06004688,'Show'),
        @('Kingmaker.UI.ServiceWindow.DollRoom',0x06004690,'SetupInfo'),
        @('Kingmaker.UI.ServiceWindow.DollRoom',0x04002F58,'m_SimpleAvatar'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F4,'GetPriority'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F5,'GetTarget'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F6,'OnClick'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F8,'SetAbility'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F9,'DropAbility'),
        @('Kingmaker.Visual.CharacterSystem.Character',0x0600140B,'OnAnimatorUpdated'),
        @('Kingmaker.Visual.CharacterSystem.Character',0x0600140C,'LateUpdate'),
        @('Kingmaker.UI.ActionBar.ActionBarManager',0x04002E23,'m_Selected'),
        @('Kingmaker.UI.ActionBar.ActionBarManager',0x04002E2F,'Active'),
        @('Kingmaker.UI.ActionBar.ActionBarManager',0x04002E30,'CanUseAbilities'),
        @('Kingmaker.UI.Group.GroupCharacterPortraitController',0x04002AF6,'m_Unit'),
        @('Kingmaker.UI.Group.GroupCharacterPortraitController',0x04002AEB,'m_SelectionSprite'),
        @('Kingmaker.UI.Group.GroupCharacterPortraitController',0x04002AEA,'Frame'),
        @('Kingmaker.UI.Selection.UIDecalBase',0x06003527,'get_Unit'),
        @('Kingmaker.UI.Selection.CharacterUIDecal',0x04002366,'Select'),
        @('Kingmaker.Controllers.Rest.CameraController+CameraUnitFollower',0x0400908A,'m_IsOn'),
        @('Kingmaker.Controllers.Rest.CameraController+CameraUnitFollower',0x0400908B,'m_Unit'),
        @('Kingmaker.Controllers.Rest.CameraController+CameraUnitFollower',0x0600C2FB,'Follow'),
        @('Kingmaker.View.CameraRig',0x0600173B,'GetPosition'),
        @('Kingmaker.View.CameraRig',0x0600172E,'ScrollTo'),
        @('Kingmaker.View.CameraRig',0x0600173D,'SetRotation'),
        @('Kingmaker.Items.UnitBody',0x06007C07,'get_CurrentHandEquipmentSetIndex'),
        @('Kingmaker.Items.UnitBody',0x06007C08,'set_CurrentHandEquipmentSetIndex'),
        @('Kingmaker.Items.UnitBody',0x06007C09,'get_HandsEquipmentSets'),
        @('Kingmaker.View.UnitMovementAgentBase',0x060018E3,'get_MaxSpeedOverride'),
        @('Kingmaker.View.UnitMovementAgentBase',0x060018E4,'set_MaxSpeedOverride'),
        @('Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler',0x060093ED,'OnClick'),
        @('TurnBased.Controllers.TurnController',0x06000C6E,'UpdateActionPredictions'),
        @('TurnBased.Controllers.TurnController',0x06000C75,'UpdatePredictionsOnCursorMoved'),
        @('TurnBased.Controllers.TurnController',0x06000C3F,'SetAttackMode'),
        @('Kingmaker.Controllers.Clicks.PointerController',0x060093C7,'SimulateClick'),
        @('Kingmaker.Controllers.Clicks.PointerController',0x060093B2,'set_PointerOn'),
        @('Kingmaker.Controllers.Clicks.PointerController',0x060093B4,'set_WorldPosition'),
        @('Kingmaker.Controllers.Clicks.PointerController',0x060093C8,'UpdateSelectedClickHandler'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600267C,'InitAttacks'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600268A,'CreateFullAttack'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600267E,'OnStart'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002681,'OnAction'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027B2,'OnEnded'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue',0x06007EEB,'set_BaseValue'),
        @('Kingmaker.UnitLogic.Buffs.BuffCollection',0x060029F4,'AddBuff'),
        @('Kingmaker.UnitLogic.Buffs.Buff',0x060029E9,'Remove'),
        @('Kingmaker.Designers.Mechanics.Buffs.BuffExtraAttack',0x040059DB,'Number'),
        @('Kingmaker.Designers.Mechanics.Buffs.BuffExtraAttack',0x040059DC,'Haste'),
        @('Kingmaker.Designers.Mechanics.Buffs.BuffExtraAttack',0x06008A47,'OnEventAboutToTrigger'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FB7,'AddCondition'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FB9,'RemoveCondition'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x06007135,'get_AttackBonus'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x0600711D,'get_AttackBonusPenalty'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x060071DC,'get_BonusSources'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x04004AC0,'m_InnerRule'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x04004AC3,'ConcealmentBonus'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x04004AC4,'FlankingBonus'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x060071D5,'get_Result'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget',0x060071CE,'get_Result'),
        @('Kingmaker.View.UnitMovementAgent',0x060018A9,'CanMoveInTurnBased'),
        @('Kingmaker.Game',0x040006C2,'TurnBasedCombatController'),
        @('Kingmaker.Game',0x06000C9E,'get_CurrentMode'),
        @('TurnBased.Controllers.CombatController',0x06000BC4,'get_Initialized'),
        @('TurnBased.Controllers.CombatController',0x06000BC7,'get_SortedUnits'),
        @('TurnBased.Controllers.CombatController',0x06000BC8,'get_RoundNumber'),
        @('TurnBased.Controllers.CombatController',0x06000BDA,'StartTurn'),
        @('TurnBased.Controllers.CombatController',0x06000BBE,'get_CurrentTurn'),
        @('TurnBased.Controllers.CombatController',0x06000BFF,'get_WaitingForUI'),
        @('TurnBased.Controllers.CombatController',0x04000652,'m_NextUnit'),
        # Chunk 6A mid-encounter adoption reads these roster observables only.
        @('TurnBased.Controllers.CombatController',0x06000BBB,'FindUnitInfo'),
        @('TurnBased.Controllers.CombatController',0x06000BD2,'ChooseNextUnit'),
        @('TurnBased.Controllers.CombatController',0x06000BD3,'StartRound'),
        @('TurnBased.Controllers.CombatController',0x06000BE2,'HandleCombatStart'),
        @('TurnBased.Controllers.CombatController+TBUnitInfo',0x04007069,'Surprised'),
        @('TurnBased.Controllers.CombatController+TBUnitInfo',0x0400706F,'ActingInSurpriseRound'),
        @('TurnBased.Controllers.CombatController+TBUnitInfo',0x04007067,'Unit'),
        # Chunk 6A cost-ownership contract: these are the exact commitment seams.
        @('Kingmaker.Controllers.Units.UnitActionController',0x0600911E,'TickCommand'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x06009120,'UpdateCooldowns'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600838F,'UpdateCooldowns'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600837F,'HasMoveAction'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008382,'UsedOneMoveAction'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008383,'UsedTwoMoveAction'),
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3BE,'Clear'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002763,'get_IsActed'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A6,'TickApproaching'),
        # The exact Deliver-ownership seam. OnAction sets ExecutionProcess from
        # RuleCastSpell and then returns a TERMINAL result unless
        # AbilityExecutionProcess.IsEngageUnit, so a relationship command completes and
        # leaves the Move slot while its process delivers on later frames. That is why
        # the shell is bound to the exact execution context at this boundary instead of
        # being rediscovered through the caster's current Move slot at Deliver.
        # get_ExecutionProcess, get_Context and get_IsEngageUnit are pinned above.
        @('Kingmaker.UnitLogic.Commands.UnitUseAbility',0x06002737,'OnAction'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B48,'get_IsAvailable'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B49,'get_IsAvailableForCast'),
        @('TurnBased.Controllers.CombatController',0x06000BF6,'IsInTurnBasedCombat'),
        @('TurnBased.Controllers.CombatController',0x06000BEA,'Disable'),
        @('TurnBased.Controllers.CombatController',0x06000BE3,'HandleCombatEnd'),
        @('TurnBased.Controllers.TurnController',0x04000669,'Unit'),
        @('TurnBased.Controllers.TurnController',0x06000C24,'get_IsActing'),
        @('TurnBased.Controllers.TurnController',0x06000C25,'get_IsEnding'),
        @('TurnBased.Controllers.TurnController',0x06000C0E,'get_Status'),
        @('TurnBased.Controllers.TurnController',0x06000C47,'ForceToEnd'),
        @('TurnBased.Controllers.TurnController',0x06000C3A,'Start'),
        @('Kingmaker.Controllers.Rest.CameraController+CameraUnitFollower',0x0600C2FD,'Release'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002678,'.ctor'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600265D,'set_IsSingleAttack'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002666,'get_LastAttackRule'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600266F,'get_AllAttacks'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002670,'get_PlannedAttack'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002675,'GetAttackIndex'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002680,'OnTick'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026B2,'Run'),
        @('TurnBased.Controllers.CombatController',0x06000BE3,'HandleCombatEnd'),
        @('Kingmaker.UnitLogic.Commands.UnitUseAbility',0x06002725,'CreateCastCommand'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x04001A72,'CreatedByPlayer'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002775,'get_AiAction'),
        @('Kingmaker.UnitLogic.Buffs.Polymorph',0x06002A08,'TryReplaceView'),
        @('Kingmaker.UnitLogic.Buffs.Polymorph',0x06002A09,'RestoreView'),
        @('Kingmaker.EntitySystem.EntityDataBase',0x06007E9D,'AttachToViewOnLoad'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600835C,'OnViewAttached'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027BA,'IgnoreCooldown'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600838F,'UpdateCooldowns'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x06009390,'get_CanAttackOfOpportunity'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x0600939B,'Disengage'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x060093A1,'AttackOfOpportunity'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x060093A2,'ShouldAttackOnDisengage'),
        @('Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity',0x06002696,'.ctor'),
        @('Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity',0x06002699,'OnAction'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',0x06002BB6,'Deliver'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',0x06002BB7,'TurnBasesRoutine'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',0x06002BB8,'RuntimeRoutine'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',0x06002BB9,'Cleanup'),
        @('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',0x06002BBD,'CanTarget'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002663,'set_IsCharge'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon',0x06007186,'set_IsCharge'),
        @('Kingmaker.Controllers.EntityCreationController',0x0600901F,'SpawnUnit'),
        @('Kingmaker.EntitySystem.EntityDataBase',0x06007EA6,'Destroy'),
        @('Kingmaker.EntitySystem.EntityDataBase',0x06007E97,'get_IsVisibleForPlayer'),
        @('Kingmaker.EntitySystem.EntityDataBase',0x06007E98,'get_IsInFogOfWar'),
        @('Kingmaker.EntitySystem.EntityDataBase',0x06007E99,'set_IsInFogOfWar'),
        @('Kingmaker.View.EntityViewBase',0x0600175D,'get_IsVisible'),
        @('Kingmaker.View.EntityViewBase',0x06001770,'SetVisible'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008338,'get_GiveExperienceOnDeath'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008339,'set_GiveExperienceOnDeath'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x040054BA,'m_AiEnabled'),
        @('Kingmaker.UnitLogic.UnitDescriptor',0x06001EFE,'SwitchFactions'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082F6,'set_GroupId'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082F7,'get_Group'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600831D,'get_Inventory'),
        @('Kingmaker.Controllers.Units.UnitGroupsController',0x04005D8A,'Groups'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x040018E6,'Id'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x040018EB,'IsPlayerParty'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x06002412,'get_Count'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x06002413,'get_Item'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x06002416,'Empty'),
        @('Kingmaker.UnitLogic.Groups.UnitGroup',0x06002422,'Dispose'),
        @('Kingmaker.Items.ItemsCollection',0x06007BC8,'get_HasLoot'),
        @('Kingmaker.Items.UnitBody',0x06007BFD,'get_HandsAreEnabled'),
        @('Kingmaker.Items.UnitBody',0x06007C05,'get_EmptyHandWeapon'),
        @('Kingmaker.Items.UnitBody',0x06007C0C,'get_AdditionalLimbs'),
        @('Kingmaker.Items.UnitBody',0x06007C0D,'get_PrimaryHand'),
        @('Kingmaker.Items.UnitBody',0x06007C0E,'get_SecondaryHand'),
        @('Kingmaker.Items.Slots.WeaponSlot',0x06007C8B,'get_HasWeapon'),
        @('Kingmaker.Items.Slots.WeaponSlot',0x06007C8D,'get_MaybeWeapon'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount',0x04004AC6,'PrimaryHand'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount',0x04004AC7,'SecondaryHand'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount',0x060071E4,'.ctor'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount',0x060071E5,'OnTrigger'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttacksCount+AttacksCount',0x0600BA93,'get_MainAttacks'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x0600268C,'CreateSingleAttack'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002685,'GetApproachRadius'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002683,'UpdateTarget'),
        @('Kingmaker.UnitLogic.Commands.AttackHandInfo',0x04001A32,'WeaponRange'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCD,'OnUnitEnter'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCE,'OnUnitExit'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CCF,'OnUnitMove'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x06002CD0,'OnRound'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D53,'UnitEnter'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D54,'UnitExit'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D55,'UnitMove'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectRunAction',0x04001D56,'Round'),
        @('Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AreaEffectContextData',0x04001D52,'Entity'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082B9,'Tick'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BB,'CreateExecutionProcess'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BC,'UpdateUnits'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData',0x060082BD,'UpdateSingleUnit'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData+<get_UnitsInside>d__23',0x0600C067,'MoveNext'),
        @('Kingmaker.EntitySystem.Entities.AreaEffectEntityData+<CreateExecutionProcess>d__43',0x0600C070,'MoveNext'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D07,'HandleRound'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D08,'HandleTick'),
        @('Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect',0x06002D04,'HandleUnitEnter'),
        @('Kingmaker.RuleSystem.RulebookEvent',0x060070D9,'get_Reason'),
        @('Kingmaker.RuleSystem.RuleReason',0x060070F8,'get_Context'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x060021B3,'get_MaybeCaster'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x060021B6,'get_SourceAbility'),
        @('Kingmaker.UnitLogic.Mechanics.MechanicsContext',0x04001706,'AssociatedBlueprint'),
        @('Kingmaker.UnitLogic.Commands.UnitAttack',0x06002679,'Init'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002784,'get_IsUnitEnoughClose'),
        @('Kingmaker.Visual.FogOfWar.LineOfSightGeometry',0x0600121A,'HasObstacle'),
        @('Kingmaker.Visual.FogOfWar.LineOfSightGeometry',0x04000C43,'Instance'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008302,'get_EyePosition'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002767,'set_ApproachRadius'),
        @('Kingmaker.Utility.GeometryUtils',0x06001C68,'MechanicsDistance'),
        @('Kingmaker.Controllers.Units.BaseUnitController',0x0600910B,'Tick'),
        @('TurnBased.Controllers.TurnController',0x06000C34,'Tick'),
        @('TurnBased.Controllers.TurnController',0x06000C3C,'Prepare'),
        @('TurnBased.Controllers.TurnController',0x06000C5E,'HandleUnitCommandDidEnd'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A6,'TickApproaching'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026BF,'InterruptAndRemoveCommand'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B30,'get_IsSuitableForAutoUse'),
        @('TurnBased.Controllers.TurnController',0x06000C3D,'ContinueActing'),
        @('TurnBased.Controllers.TurnController',0x06000C37,'TickMovement'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600838E,'IsCurrentUnit'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x0600911C,'TickOnUnit'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x0600911D,'TickCommandTurnBased'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x0600911F,'ShouldStartCommand'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x0600911E,'TickCommand'),
        @('Kingmaker.Controllers.Units.UnitActionController',0x06009120,'UpdateCooldowns'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A7,'Tick'),
        @('Kingmaker.PubSubSystem.EventBus',0x060074BB,'Subscribe'),
        @('Kingmaker.PubSubSystem.RulebookEventBus',0x06007540,'Subscribe'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon',0x04004A8F,'Weapon'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon',0x06007181,'get_IsAttackOfOpportunity'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon',0x06007185,'get_IsCharge'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x06007131,'get_Result'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x0600716B,'get_IsHit'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073DD,'get_MinHPAfterDamage'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073DE,'set_MinHPAfterDamage'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073FE,'OnTrigger'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073D5,'get_AttackRoll'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073E5,'get_Damage'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073ED,'get_IsFake'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073EF,'get_IsDot'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073F9,'get_SourceAbility'),
        @('Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage',0x060073FB,'get_SourceArea'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValueArmorClass',0x06007F2D,'SelectMissReason'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue',0x06007F08,'AddModifier'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier',0x0600BE68,'Remove'),
        @('Kingmaker.EntitySystem.Stats.ModifiableValueTemporaryHitPoints',0x06007F74,'HandleDamage'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008330,'get_AreHandsBusyWithAnimation'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600834E,'CanAttack'),
        @('Kingmaker.Controllers.Units.UnitHandEquipmentController',0x06009154,'IsUpdateScheduledFor'),
        @('Kingmaker.Controllers.Combat.UnitCombatState',0x0600938F,'get_CanActInCombat'),
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3B4,'get_Initiative'),
        @('Kingmaker.Controllers.Combat.UnitCombatState+Cooldowns',0x0600C3B5,'set_Initiative'),
        @('Kingmaker.Game',0x040006BE,'UnitMemoryController'),
        @('Kingmaker.Controllers.Units.UnitMemoryController',0x0600916F,'AddToMemory'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082F8,'get_Memory'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082F9,'get_IsAwake'),
        @('Kingmaker.Utility.CountingGuard',0x06001C13,'get_Value'),
        @('Kingmaker.Utility.CountingGuard',0x06001C15,'get_GuardCount'),
        @('Kingmaker.View.UnitEntityView',0x0600183B,'get_IsGetUp'),
        @('Kingmaker.Visual.CharactersRigidbody.RigidbodyCreatureController',0x060014B0,'get_IsControllingRigidbody'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FBB,'HasCondition'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B49,'get_IsAvailableForCast'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008328,'get_IsDirectlyControllable'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008329,'get_IsAIEnabled'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600832A,'set_IsAIEnabled'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x06008319,'get_IsBrainActive'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600831A,'set_IsBrainActive'),
        @('Kingmaker.Controllers.Brain.AiBrainController',0x0600940A,'TickBrain'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026A6,'get_Empty'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026BD,'RemoveFinishedAndUpdateQueue'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600836C,'Wake'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x040054C8,'Sleepless'),
        @('Kingmaker.Controllers.SleepingUnitsController',0x060090B1,'Tick'),
        @('Kingmaker.Controllers.SleepingUnitsController',0x060090B2,'ShouldBeSleeping'),
        @('Kingmaker.Controllers.Combat.UnitCombatJoinController',0x06009360,'Tick'),
        @('Kingmaker.Controllers.Combat.UnitCombatJoinController',0x06009361,'TickUnit'),
        @('Kingmaker.Controllers.Combat.UnitCombatJoinController',0x06009362,'ShouldEngageEnemy'),
        @('Kingmaker.UnitLogic.UnitGroupMemory',0x06001F2B,'get_Enemies'),
        @('Kingmaker.UnitLogic.UnitState',0x04001604,'IsIgnoredByCombat'),
        @('Kingmaker.UnitLogic.UnitState',0x06001F95,'get_LifeState'),
        @('Kingmaker.UnitLogic.UnitState',0x06001F9B,'get_IsFinallyDead'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FA1,'get_MarkedForDeath'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FA3,'get_ForceKill'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FA7,'get_IsConscious'),
        @('Kingmaker.UnitLogic.UnitState',0x06001FA9,'get_IsDead'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082E6,'get_Damage'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082E7,'set_Damage'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082E8,'get_DamageNonLethal'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x060082EC,'get_Stats'),
        @('Kingmaker.PubSubSystem.IUnitLifeStateChanged',0x06007620,'HandleUnitLifeStateChanged'),
        @('Kingmaker.Controllers.Units.UnitLifeController',0x06009162,'TickOnUnit'),
        @('Kingmaker.UnitLogic.UnitGroupMemory',0x06001F2C,'Add'),
        @('Kingmaker.UnitLogic.UnitGroupMemory',0x06001F2D,'Remove'),
        @('Kingmaker.UnitLogic.UnitGroupMemory',0x06001F31,'Contains'),
        @('Kingmaker.Controllers.Combat.UnitCombatPrepareController',0x0600936F,'Tick'),
        @('Kingmaker.Controllers.Combat.UnitCombatCooldownsController',0x0600934A,'TickOnUnit'),
        @('Kingmaker.Controllers.Combat.UnitCombatLeaveController',0x06009368,'TickGroup'),
        @('Kingmaker.UI.SettingsUI.SettingsEntityBool',0x04002275,'m_Cached'),
        @('Kingmaker.UI.SettingsUI.SettingsEntityBase',0x04002269,'OnOptionUpdatedCallback'),
        @('Kingmaker.UI.SettingsUI.SettingsEntityBase',0x06003359,'OnInvokeUpdateCallback'),
        @('Kingmaker.UI.SettingsUI.SettingsEntityBase',0x0600335C,'GetSavedValueString'),
        @('Kingmaker.UI.SettingsUI.SettingsRoot+SettingsListScreen',0x04007C9F,'EnableTurnBasedMode'),
        @('Kingmaker.UI.SettingsUI.SettingsRoot+SettingsListScreen',0x04007CBC,'OnlyOneSave'),
        @('Kingmaker.EntitySystem.Persistence.LoadingProcess',0x06007FBC,'get_IsLoadingInProcess'),
        @('Kingmaker.Utility.Screenshot',0x06001D41,'CapturePNG'),@('Kingmaker.View.MapObjects.StandardDoor',0x06001AA0,'get_IsOpen'))
    foreach($check in $checks){$member=@(Find-Token $check[0] $check[1]);$matches=$member.Count -eq 1;if($matches){$matches=[string]$member[0].Name -ceq [string]$check[2]};Assert-Contract $matches "token $($check[1].ToString('X8')) $($check[0]).$($check[2])"}
    $weakResourceLoad=@(Find-Token 'Kingmaker.ResourceLinks.WeakResourceLink`1' 0x06007478)
    $weakResourceLoadParameters=@()
    if($weakResourceLoad.Count-eq1){$weakResourceLoadParameters=@($weakResourceLoad[0].GetParameters())}
    Assert-Contract ($weakResourceLoad.Count-eq1 -and $weakResourceLoad[0].IsPublic -and -not $weakResourceLoad[0].IsStatic -and
        $weakResourceLoadParameters.Count-eq1 -and $weakResourceLoadParameters[0].ParameterType.FullName-ceq'System.Boolean' -and
        $weakResourceLoadParameters[0].IsOptional -and $weakResourceLoadParameters[0].DefaultValue-eq$false) `
        'native WeakResourceLink<T>.Load(Boolean ignorePreloadWarning=false) view-observation seam'
    $allBlueprintsMethod=@(Find-Token 'Kingmaker.Blueprints.LibraryScriptableObject' 0x060096D1)
    $selectionFeaturesField=@(Find-Token 'Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection' 0x04006AE8)
    $selectionAllFeaturesField=@(Find-Token 'Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection' 0x04006AE9)
    $dlcTypeField=@(Find-Token 'Kingmaker.Blueprints.Classes.BlueprintFeature' 0x04006A1D)
    Assert-Contract ($allBlueprintsMethod.Count-eq1 -and $allBlueprintsMethod[0].IsPublic -and
        -not $allBlueprintsMethod[0].IsStatic -and $allBlueprintsMethod[0].GetParameters().Count-eq0 -and
        $allBlueprintsMethod[0].ReturnType.FullName-ceq'System.Collections.Generic.List`1[[Kingmaker.Blueprints.BlueprintScriptableObject, Assembly-CSharp, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null]]' -and
        $selectionFeaturesField.Count-eq1 -and $selectionFeaturesField[0].IsPublic -and
        $selectionFeaturesField[0].FieldType.FullName-ceq'Kingmaker.Blueprints.Classes.BlueprintFeature[]' -and
        $selectionAllFeaturesField.Count-eq1 -and $selectionAllFeaturesField[0].IsPublic -and
        $selectionAllFeaturesField[0].FieldType.FullName-ceq'Kingmaker.Blueprints.Classes.BlueprintFeature[]' -and
        $dlcTypeField.Count-eq1 -and $dlcTypeField[0].IsPublic -and
        $dlcTypeField[0].FieldType.FullName-ceq'Kingmaker.Blueprints.Root.DlcType') `
        'native canonical blueprint list dual Ranger selection arrays and DLC entitlement surface'
    $selectFeatureApply=@(Find-Token 'Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature' 0x060028E4)
    Assert-Contract ($selectFeatureApply.Count-eq1 -and $selectFeatureApply[0].IsPublic -and
        -not $selectFeatureApply[0].IsStatic -and $selectFeatureApply[0].ReturnType.FullName-ceq'System.Void' -and
        $selectFeatureApply[0].GetParameters().Count-eq2 -and
        (Test-MethodIlContainsToken $selectFeatureApply[0] 0x06001F70) -and
        (Test-MethodIlContainsToken $selectFeatureApply[0] 0x06001E20)) `
        'native SelectFeature commit records progression-level selection and assigns feature source'
    $addPetUpdate=@(Find-Token 'Kingmaker.UnitLogic.FactLogic.AddPet' 0x06002510)
    $addPetDeactivate=@(Find-Token 'Kingmaker.UnitLogic.FactLogic.AddPet' 0x0600250D)
    $addPetLevel=@(Find-Token 'Kingmaker.UnitLogic.FactLogic.AddPet' 0x06002512)
    Assert-Contract ($addPetUpdate.Count-eq1 -and $addPetUpdate[0] -is [Reflection.MethodInfo] -and
        $addPetUpdate[0].IsPublic -and -not $addPetUpdate[0].IsStatic -and
        $addPetUpdate[0].ReturnType.FullName-ceq'System.Void' -and $addPetUpdate[0].GetParameters().Count-eq0 -and
        (Test-MethodIlContainsToken $addPetUpdate[0] 0x0600901F) -and
        (Test-MethodIlContainsToken $addPetUpdate[0] 0x06001F17) -and
        $addPetDeactivate.Count-eq1 -and (Test-MethodIlContainsToken $addPetDeactivate[0] 0x06001F16) -and
        $addPetLevel.Count-eq1 -and (Test-MethodIlContainsToken $addPetLevel[0] 0x06009B1B)) `
        'native AddPet owns spawn SetMaster level progression upgrade and RemoveMaster lifecycle'
    $allowDyingCreated=@(Find-Token 'Kingmaker.UnitLogic.FactLogic.AllowDyingCondition' 0x06002562)
    $allowDyingField=@(Find-Token 'Kingmaker.UnitLogic.UnitState' 0x04001600)
    Assert-Contract ($allowDyingCreated.Count-eq1 -and $allowDyingCreated[0] -is [Reflection.MethodInfo] -and
        $allowDyingCreated[0].IsPublic -and -not $allowDyingCreated[0].IsStatic -and
        $allowDyingCreated[0].ReturnType.FullName-ceq'System.Void' -and
        $allowDyingCreated[0].GetParameters().Count-eq1 -and
        $allowDyingCreated[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $allowDyingField.Count-eq1 -and $allowDyingField[0] -is [Reflection.FieldInfo] -and
        $allowDyingField[0].IsPublic -and $allowDyingField[0].IsInitOnly -and
        $allowDyingField[0].FieldType.FullName-ceq'Kingmaker.Utility.CountableFlag' -and
        (Test-MethodIlContainsToken $allowDyingCreated[0] 0x060082DB) -and
        (Test-MethodIlContainsToken $allowDyingCreated[0] 0x04001564) -and
        (Test-MethodIlContainsToken $allowDyingCreated[0] 0x04001600) -and
        (Test-MethodIlContainsToken $allowDyingCreated[0] 0x06001C0C)) `
        'native dying-condition component retains the exact UnitState CountableFlag on entity creation'
    $addClassLevelsPublic=@(Find-Token 'Kingmaker.Blueprints.Classes.AddClassLevels' 0x06009B1B)
    $addClassLevelsPrivate=@(Find-Token 'Kingmaker.Blueprints.Classes.AddClassLevels' 0x06009B1C)
    $defaultBuildData=$assembly.GetType('Kingmaker.Assets.UI.LevelUp.DefaultBuildData',$false)
    $elementsContextGetData=@(Find-Token 'Kingmaker.ElementsSystem.ElementsContext' 0x060083E5)
    Assert-Contract ($addClassLevelsPublic.Count-eq1 -and $addClassLevelsPublic[0].IsPublic -and
        -not $addClassLevelsPublic[0].IsStatic -and $addClassLevelsPublic[0].GetParameters().Count-eq2 -and
        $addClassLevelsPrivate.Count-eq1 -and $addClassLevelsPrivate[0].IsPrivate -and
        $addClassLevelsPrivate[0].GetParameters().Count-eq3 -and
        $null-ne$defaultBuildData -and $defaultBuildData.MetadataToken-eq0x02001761 -and
        $elementsContextGetData.Count-eq1 -and $elementsContextGetData[0].IsPublic -and
        $elementsContextGetData[0].IsStatic -and $elementsContextGetData[0].IsGenericMethodDefinition) `
        'native AddClassLevels public level update and DefaultBuildData context boundary'
    $xpTableField=@(Find-Token 'Kingmaker.Blueprints.Root.ProgressionRoot' 0x0400621C)
    $xpGetBonus=@(Find-Token 'Kingmaker.Blueprints.Classes.BlueprintStatProgression' 0x06009B59)
    $progressionCharacterLevel=@(Find-Token 'Kingmaker.UnitLogic.UnitProgressionData' 0x06001F61)
    $progressionExperience=@(Find-Token 'Kingmaker.UnitLogic.UnitProgressionData' 0x06001F64)
    Assert-Contract ($xpTableField.Count-eq1 -and $xpTableField[0] -is [Reflection.FieldInfo] -and
        $xpTableField[0].IsPublic -and $xpTableField[0].FieldType.FullName-ceq'Kingmaker.Blueprints.Classes.BlueprintStatProgression' -and
        $xpGetBonus.Count-eq1 -and $xpGetBonus[0].IsPublic -and -not $xpGetBonus[0].IsStatic -and
        $xpGetBonus[0].ReturnType.FullName-ceq'System.Int32' -and $xpGetBonus[0].GetParameters().Count-eq1 -and
        $xpGetBonus[0].GetParameters()[0].ParameterType.FullName-ceq'System.Int32' -and
        $progressionCharacterLevel.Count-eq1 -and $progressionCharacterLevel[0].IsPublic -and
        $progressionCharacterLevel[0].ReturnType.FullName-ceq'System.Int32' -and
        $progressionExperience.Count-eq1 -and $progressionExperience[0].IsPublic -and
        $progressionExperience[0].ReturnType.FullName-ceq'System.Int32') `
        'native companion class-level or exact XP progression settlement observation surface'
    $globalRulebookHandler=$assembly.GetType('Kingmaker.PubSubSystem.IGlobalRulebookHandler`1',$false)
    $globalRulebookSubscriber=$assembly.GetType('Kingmaker.PubSubSystem.IGlobalRulebookSubscriber',$false)
    Assert-Contract ($null-ne$globalRulebookHandler -and $globalRulebookHandler.MetadataToken-eq0x02000DC3 -and
        $null-ne$globalRulebookSubscriber -and $globalRulebookSubscriber.MetadataToken-eq0x02000DFA -and
        @($globalRulebookHandler.GetInterfaces()|Where-Object MetadataToken -eq 0x02000DC2).Count-eq1 -and
        @($globalRulebookHandler.GetInterfaces()|Where-Object MetadataToken -eq 0x02000DFA).Count-eq1) `
        'global Rulebook handler exact subscription-marker inheritance'
    $ruleAttackRollIsHit=@(Find-Token 'Kingmaker.RuleSystem.Rules.RuleAttackRoll' 0x0600716B)
    Assert-Contract ($ruleAttackRollIsHit.Count-eq1 -and $ruleAttackRollIsHit[0] -is [Reflection.MethodInfo] -and
        $ruleAttackRollIsHit[0].IsPublic -and -not $ruleAttackRollIsHit[0].IsStatic -and
        $ruleAttackRollIsHit[0].ReturnType.FullName-ceq'System.Boolean' -and $ruleAttackRollIsHit[0].GetParameters().Count-eq0) `
        'RuleAttackRoll.IsHit exact public instance Boolean signature'
    $nativeAbilityClick=@(Find-Token 'Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler' 0x060093F6)
    $chargeHookSignatures=@(
        @('Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler',0x060093F6,'OnClick','System.Boolean','UnityEngine.GameObject,UnityEngine.Vector3,System.Int32,System.Boolean,System.Boolean','gameObject,worldPosition,button,simulate,muteEvents'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B49,'get_IsAvailableForCast','System.Boolean','',''),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B63,'CanTarget','System.Boolean','Kingmaker.Utility.TargetWrapper','target'),
        @('Kingmaker.UnitLogic.Abilities.AbilityData',0x06002B66,'GetUnavailableReason','System.String','',''),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026B3,'Run','System.Void','Kingmaker.UnitLogic.Commands.Base.UnitCommand,System.Boolean,System.Boolean','cmd,fromQueue,doNotClearQueue'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x060026B8,'AddToQueueInternal','System.Void','Kingmaker.UnitLogic.Commands.Base.UnitCommand,System.Boolean','cmd,first'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A5,'Start','System.Void','',''),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A6,'TickApproaching','System.Void','',''),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x060027A7,'Tick','System.Void','',''),
        # Harmony binds these parameters by name when it builds the replacement.
        @('Kingmaker.UI.UnitSettings.MechanicActionBarSlot',0x06002F3C,'CanUseByActionType','System.Boolean','System.Boolean,Kingmaker.UnitLogic.Commands.Base.UnitCommand+CommandType','requiredFullRound,actionType'),
        @('Kingmaker.UI.MapObjectOvertip.InteractiveObjectOvertipController',0x06003795,'OnClick','System.Void','',''),
        @('Kingmaker.UI._ConsoleUI.Overtips.EntityOvertipVM',0x0600551A,'Interact','System.Void','Kingmaker.View.MapObjects.InteractionComponent','interactionComponent'),
        @('Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer',0x06005D11,'OnInteract','System.Void','','')
    )
    foreach($signature in $chargeHookSignatures) {
        $members=@(Find-Token $signature[0] $signature[1]); $matches=$members.Count-eq1
        if($matches) {
            $method=$members[0]; $parameters=@($method.GetParameters())
            $matches=$method.Name-ceq$signature[2] -and $method.ReturnType.FullName-ceq$signature[3] -and
                (($parameters|ForEach-Object {$_.ParameterType.FullName}) -join ',')-ceq$signature[4] -and
                (($parameters|ForEach-Object {$_.Name}) -join ',')-ceq$signature[5]
        }
        Assert-Contract $matches ('Charge safety exact signature {0}.{1} {2:X8}' -f $signature[0],$signature[2],$signature[1])
    }
    $tryInteract=@(Find-Token 'Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler' 0x060093E5)
    $tryInteractParameters=@(if($tryInteract.Count-eq1){$tryInteract[0].GetParameters()})
    Assert-Contract ($tryInteract.Count-eq1 -and $tryInteract[0].Name-ceq'TryInteract' -and $tryInteract[0].IsStatic -and
        $tryInteract[0].ReturnType.FullName-ceq'System.Boolean' -and
        (($tryInteractParameters|ForEach-Object {$_.ParameterType.ToString()}) -join ',')-ceq'Kingmaker.View.MapObjects.InteractionComponent,System.Collections.Generic.List`1[Kingmaker.EntitySystem.Entities.UnitEntityData],System.Boolean' -and
        (($tryInteractParameters|ForEach-Object {$_.Name}) -join ',')-ceq'interaction,users,muteEvents') `
        'ClickMapObjectHandler.TryInteract exact static signature with the names its patch binds'
    $iconComponent=@($assembly.GetType('Kingmaker.UI.MapObjectOvertip.InteractiveObjectOvertipController',$true).GetFields([Reflection.BindingFlags]'Instance,Public,NonPublic,DeclaredOnly')|Where-Object Name -CEQ 'm_InteractionComponent')
    Assert-Contract ($iconComponent.Count-eq1 -and $iconComponent[0].FieldType.FullName-ceq'Kingmaker.View.MapObjects.InteractionComponent') `
        'InteractiveObjectOvertipController.m_InteractionComponent exact instance field its patch binds'
    $createCastCommand=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitUseAbility' 0x06002725)
    $runCommand=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitCommands' 0x060026B2)
    $unitCommandConstructor=@(Find-Token 'Kingmaker.UnitLogic.Commands.Base.UnitCommand' 0x06002799)
    Assert-Contract ($nativeAbilityClick.Count-eq1 -and $nativeAbilityClick[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $nativeAbilityClick[0] 0x06002725) -and
        (Test-MethodIlContainsToken $nativeAbilityClick[0] 0x060026B2) -and
        -not (Test-MethodIlContainsToken $nativeAbilityClick[0] 0x04001A72) -and
        $createCastCommand.Count-eq1 -and $createCastCommand[0] -is [Reflection.MethodInfo] -and
        $createCastCommand[0].IsPublic -and $createCastCommand[0].IsStatic -and
        $createCastCommand[0].ReturnType.FullName-ceq'Kingmaker.UnitLogic.Commands.Base.UnitCommand' -and
        -not (Test-MethodIlContainsToken $createCastCommand[0] 0x04001A72) -and
        $runCommand.Count-eq1 -and $runCommand[0] -is [Reflection.MethodInfo] -and
        -not (Test-MethodIlContainsToken $runCommand[0] 0x04001A72) -and
        $unitCommandConstructor.Count-eq1 -and $unitCommandConstructor[0] -is [Reflection.ConstructorInfo] -and
        -not (Test-MethodIlContainsToken $unitCommandConstructor[0] 0x04001A72)) `
        'native ability click admits a stock command without assigning the CreatedByPlayer field'
    $attackOfOpportunity=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatState' 0x060093A1)
    Assert-Contract ($attackOfOpportunity.Count-eq1 -and $attackOfOpportunity[0] -is [Reflection.MethodInfo] -and
        $attackOfOpportunity[0].IsPublic -and -not $attackOfOpportunity[0].IsStatic -and
        $attackOfOpportunity[0].ReturnType.FullName-ceq'System.Boolean' -and
        $attackOfOpportunity[0].GetParameters().Count-eq2 -and
        $attackOfOpportunity[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $attackOfOpportunity[0].GetParameters()[1].ParameterType.FullName-ceq'System.Boolean') `
        'UnitCombatState.AttackOfOpportunity exact public instance Boolean signature'
    $rangedOpportunityQueue=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatEngagementController' 0x06009352)
    $provokeOpportunity=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatEngagementController' 0x06009353)
    $engagementTick=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatEngagementController' 0x0600934C)
    Assert-Contract ($rangedOpportunityQueue.Count-eq1 -and $rangedOpportunityQueue[0] -is [Reflection.MethodInfo] -and
        $rangedOpportunityQueue[0].GetParameters().Count-eq1 -and
        $rangedOpportunityQueue[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.RuleSystem.Rules.RuleAttackRoll' -and
        $provokeOpportunity.Count-eq1 -and $provokeOpportunity[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $rangedOpportunityQueue[0] 0x06009353) -and
        $engagementTick.Count-eq1 -and $engagementTick[0] -is [Reflection.MethodInfo] -and
        $engagementTick[0].ReturnType.FullName-ceq'System.Void' -and
        $engagementTick[0].GetParameters().Count-eq0) `
        'native ranged attack roll queues opportunity provocation for later engagement tick delivery'
    $combatCooldownTick=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatCooldownsController' 0x0600934A)
    $combatCooldownTurnBasedGate=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatCooldownsController' 0x06009349)
    Assert-Contract ($combatCooldownTick.Count-eq1 -and $combatCooldownTick[0] -is [Reflection.MethodInfo] -and
        -not $combatCooldownTick[0].IsStatic -and $combatCooldownTick[0].ReturnType.FullName-ceq'System.Void' -and
        $combatCooldownTick[0].GetParameters().Count-eq1 -and
        $combatCooldownTick[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData') `
        'UnitCombatCooldownsController.TickOnUnit exact instance Void(UnitEntityData) signature'
    Assert-Contract ($combatCooldownTurnBasedGate.Count-eq1 -and
        $combatCooldownTurnBasedGate[0] -is [Reflection.MethodInfo] -and
        -not $combatCooldownTurnBasedGate[0].IsStatic -and
        $combatCooldownTurnBasedGate[0].ReturnType.FullName-ceq'System.Boolean' -and
        $combatCooldownTurnBasedGate[0].GetParameters().Count-eq1 -and
        $combatCooldownTurnBasedGate[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        (Test-MethodIlContainsToken $combatCooldownTurnBasedGate[0] 0x06000BF6) -and
        (Test-MethodIlContainsToken $combatCooldownTick[0] 0x06009349) -and
        (Test-MethodIlContainsToken $combatCooldownTick[0] 0x0600938E)) `
        'combat cooldown exact turn-based early-return gate precedes native initiative decrement'
    $waitingInitiative=$assembly.ManifestModule.ResolveMethod(0x0600938E)
    $waitingPrefix=$waitingInitiative.GetMethodBody().GetILAsByteArray()[0..17]
    Assert-Contract ($waitingInitiative.Name-ceq'get_IsWaitingInitiative' -and
        $waitingInitiative.ReturnType.FullName-ceq'System.Boolean' -and
        ($waitingPrefix-join',')-ceq'2,123,150,94,0,4,111,180,195,0,6,34,0,0,0,0,48,31' -and
        (Test-MethodIlContainsToken $waitingInitiative 0x06000BF6)) `
        'native waiting initiative first tests positive Initiative; its remaining special case is turn-based only'
    $nativeTrace=$assembly.ManifestModule.ResolveMethod(0x060017AD)
    $nativeInside=$assembly.ManifestModule.ResolveMethod(0x060017AC)
    Assert-Contract ($nativeTrace.IsStatic -and $nativeTrace.ReturnType.FullName-ceq'UnityEngine.Vector3' -and
        (($nativeTrace.GetParameters()|ForEach-Object {$_.ParameterType.FullName})-join',')-ceq'UnityEngine.Vector3,UnityEngine.Vector3' -and
        (Test-MethodIlContainsToken $nativeTrace 0x0A000E0D) -and
        (Test-MethodIlContainsToken $nativeTrace 0x060017B4) -and
        (Test-MethodIlContainsToken $nativeInside 0x060017B4)) `
        'native route trace quantizes Vector3 endpoints through Int3 and shares the native nearest-node origin query'
    $disengage=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatState' 0x0600939B)
    $shouldAttackOnDisengage=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatState' 0x060093A2)
    $opportunityAction=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity' 0x06002699)
    Assert-Contract ($disengage.Count-eq1 -and $disengage[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $disengage[0] 0x060093A2) -and
        (Test-MethodIlContainsToken $disengage[0] 0x060093A1) -and
        $shouldAttackOnDisengage.Count-eq1 -and $shouldAttackOnDisengage[0] -is [Reflection.MethodInfo] -and
        $shouldAttackOnDisengage[0].IsPublic -and -not $shouldAttackOnDisengage[0].IsStatic -and
        $shouldAttackOnDisengage[0].ReturnType.FullName-ceq'System.Boolean' -and
        $shouldAttackOnDisengage[0].GetParameters().Count-eq2 -and
        $shouldAttackOnDisengage[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $shouldAttackOnDisengage[0].GetParameters()[1].ParameterType.FullName-ceq'System.Boolean' -and
        (Test-MethodIlContainsToken $attackOfOpportunity[0] 0x06002696) -and
        (Test-MethodIlContainsToken $attackOfOpportunity[0] 0x060026B2) -and
        $opportunityAction.Count-eq1 -and $opportunityAction[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $opportunityAction[0] 0x0600719C) -and
        (Test-MethodIlContainsToken $opportunityAction[0] 0x06007182)) `
        'stock disengage synchronously owns one per-unit opportunity command and marks its independent weapon rule'
    $chargeType=$assembly.GetType('Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge',$false)
    $chargeDeliverState=if($null-eq$chargeType){$null}else{$chargeType.GetNestedType('<Deliver>d__2',[Reflection.BindingFlags]'NonPublic')}
    $chargeTurnState=if($null-eq$chargeType){$null}else{$chargeType.GetNestedType('<TurnBasesRoutine>d__3',[Reflection.BindingFlags]'NonPublic')}
    $chargeRuntimeState=if($null-eq$chargeType){$null}else{$chargeType.GetNestedType('<RuntimeRoutine>d__4',[Reflection.BindingFlags]'NonPublic')}
    $chargeDeliverMove=if($null-eq$chargeDeliverState){$null}else{@($chargeDeliverState.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance')|Where-Object MetadataToken -eq 0x0600AB09|Select-Object -First 1)}
    $chargeTurnMove=if($null-eq$chargeTurnState){$null}else{@($chargeTurnState.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance')|Where-Object MetadataToken -eq 0x0600AB0F|Select-Object -First 1)}
    $chargeRuntimeMove=if($null-eq$chargeRuntimeState){$null}else{@($chargeRuntimeState.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance')|Where-Object MetadataToken -eq 0x0600AB15|Select-Object -First 1)}
    $chargeCleanup=@(Find-Token 'Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge' 0x06002BB9)
    $chargeCanTarget=@(Find-Token 'Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge' 0x06002BBD)
    Assert-Contract ($null-ne$chargeDeliverMove -and (Test-MethodIlContainsToken $chargeDeliverMove 0x06002678) -and
        (Test-MethodIlContainsToken $chargeDeliverMove 0x0600189E) -and
        (Test-MethodIlContainsToken $chargeDeliverMove 0x06001FA0) -and
        $null-ne$chargeTurnMove -and (Test-MethodIlContainsToken $chargeTurnMove 0x06002663) -and
        (Test-MethodIlContainsToken $chargeTurnMove 0x060026BB) -and
        (Test-MethodIlContainsToken $chargeTurnMove 0x060018E4) -and
        $null-ne$chargeRuntimeMove -and (Test-MethodIlContainsToken $chargeRuntimeMove 0x06002663) -and
        (Test-MethodIlContainsToken $chargeRuntimeMove 0x060026BB) -and
        (Test-MethodIlContainsToken $chargeRuntimeMove 0x060017AD) -and
        (Test-MethodIlContainsToken $chargeRuntimeMove 0x060018E4) -and
        $chargeCleanup.Count-eq1 -and (Test-MethodIlContainsToken $chargeCleanup[0] 0x0600189E) -and
        (Test-MethodIlContainsToken $chargeCleanup[0] 0x060018E4) -and
        (Test-MethodIlContainsToken $chargeCleanup[0] 0x06001FA0) -and
        $chargeCanTarget.Count-eq1 -and (Test-MethodIlContainsToken $chargeCanTarget[0] 0x060017AD)) `
        'stock charge owns caster movement speed state path tracing charge state and a caster-owned queued attack in both modes'
    $selectMissReason=@(Find-Token 'Kingmaker.EntitySystem.Stats.ModifiableValueArmorClass' 0x06007F2D)
    Assert-Contract ($selectMissReason.Count-eq1 -and $selectMissReason[0] -is [Reflection.MethodInfo] -and
        $selectMissReason[0].IsPublic -and -not $selectMissReason[0].IsStatic -and
        $selectMissReason[0].ReturnType.FullName-ceq'Kingmaker.RuleSystem.Rules.AttackResult' -and
        $selectMissReason[0].GetParameters().Count-eq2 -and
        @($selectMissReason[0].GetParameters()|Where-Object{$_.ParameterType.FullName-ceq'System.Boolean'}).Count-eq2) `
        'ModifiableValueArmorClass.SelectMissReason exact public instance signature'
    $addModifier=@(Find-Token 'Kingmaker.EntitySystem.Stats.ModifiableValue' 0x06007F08)
    $removeModifier=@(Find-Token 'Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier' 0x0600BE68)
    $handleTemporaryHitPointDamage=@(Find-Token 'Kingmaker.EntitySystem.Stats.ModifiableValueTemporaryHitPoints' 0x06007F74)
    Assert-Contract ($addModifier.Count-eq1 -and $addModifier[0] -is [Reflection.MethodInfo] -and
        $addModifier[0].IsPublic -and -not $addModifier[0].IsStatic -and
        $addModifier[0].ReturnType.FullName-ceq'Kingmaker.EntitySystem.Stats.ModifiableValue+Modifier' -and
        $addModifier[0].GetParameters().Count-eq4 -and
        $addModifier[0].GetParameters()[0].ParameterType.FullName-ceq'System.Int32' -and
        $addModifier[0].GetParameters()[1].ParameterType.FullName-ceq'Kingmaker.Blueprints.Facts.Fact' -and
        $addModifier[0].GetParameters()[2].ParameterType.FullName-ceq'System.String' -and
        $addModifier[0].GetParameters()[3].ParameterType.FullName-ceq'Kingmaker.Enums.ModifierDescriptor' -and
        $removeModifier.Count-eq1 -and $removeModifier[0] -is [Reflection.MethodInfo] -and
        $removeModifier[0].IsPublic -and -not $removeModifier[0].IsStatic -and
        $removeModifier[0].ReturnType.FullName-ceq'System.Boolean' -and
        $removeModifier[0].GetParameters().Count-eq0 -and
        $handleTemporaryHitPointDamage.Count-eq1 -and $handleTemporaryHitPointDamage[0] -is [Reflection.MethodInfo] -and
        $handleTemporaryHitPointDamage[0].IsPublic -and -not $handleTemporaryHitPointDamage[0].IsStatic -and
        $handleTemporaryHitPointDamage[0].ReturnType.FullName-ceq'System.Int32' -and
        $handleTemporaryHitPointDamage[0].GetParameters().Count-eq1 -and
        $handleTemporaryHitPointDamage[0].GetParameters()[0].ParameterType.FullName-ceq'System.Int32') `
        'diagnostic target temporary-hit-point modifier acquire, damage absorption, and removal signatures'
    $sleepless=@(Find-Token 'Kingmaker.EntitySystem.Entities.UnitEntityData' 0x040054C8)
    $shouldBeSleeping=@(Find-Token 'Kingmaker.Controllers.SleepingUnitsController' 0x060090B2)
    Assert-Contract ($sleepless.Count-eq1 -and $sleepless[0] -is [Reflection.FieldInfo] -and
        $sleepless[0].IsPublic -and -not $sleepless[0].IsStatic -and -not $sleepless[0].IsInitOnly -and
        $sleepless[0].FieldType.FullName-ceq'System.Boolean' -and
        $shouldBeSleeping.Count-eq1 -and $shouldBeSleeping[0] -is [Reflection.MethodInfo] -and
        $shouldBeSleeping[0].IsPrivate -and $shouldBeSleeping[0].IsStatic -and
        $shouldBeSleeping[0].ReturnType.FullName-ceq'System.Boolean' -and
        $shouldBeSleeping[0].GetParameters().Count-eq1 -and
        $shouldBeSleeping[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData') `
        'SleepingUnitsController exact per-unit sleepless gate signature'
    $brainActiveGet=@(Find-Token 'Kingmaker.EntitySystem.Entities.UnitEntityData' 0x06008319)
    $brainActiveSet=@(Find-Token 'Kingmaker.EntitySystem.Entities.UnitEntityData' 0x0600831A)
    $tickBrain=@(Find-Token 'Kingmaker.Controllers.Brain.AiBrainController' 0x0600940A)
    Assert-Contract ($brainActiveGet.Count-eq1 -and $brainActiveGet[0] -is [Reflection.MethodInfo] -and
        $brainActiveGet[0].IsPublic -and -not $brainActiveGet[0].IsStatic -and
        $brainActiveGet[0].ReturnType.FullName-ceq'System.Boolean' -and $brainActiveGet[0].GetParameters().Count-eq0 -and
        $brainActiveSet.Count-eq1 -and $brainActiveSet[0] -is [Reflection.MethodInfo] -and
        $brainActiveSet[0].IsPublic -and -not $brainActiveSet[0].IsStatic -and
        $brainActiveSet[0].ReturnType.FullName-ceq'System.Void' -and $brainActiveSet[0].GetParameters().Count-eq1 -and
        $brainActiveSet[0].GetParameters()[0].ParameterType.FullName-ceq'System.Boolean' -and
        $tickBrain.Count-eq1 -and $tickBrain[0] -is [Reflection.MethodInfo] -and
        $tickBrain[0].IsPrivate -and $tickBrain[0].IsStatic -and
        $tickBrain[0].ReturnType.FullName-ceq'System.Void' -and $tickBrain[0].GetParameters().Count-eq1 -and
        $tickBrain[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        (Test-MethodIlContainsToken $tickBrain[0] 0x06008319) -and
        -not (Test-MethodIlContainsToken $tickBrain[0] 0x06008329)) `
        'AiBrainController exact per-target IsBrainActive command-selection gate signatures'
    $combatPrepareTick=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatPrepareController' 0x0600936F)
    $combatCanAct=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatState' 0x0600938F)
    Assert-Contract ($combatPrepareTick.Count-eq1 -and $combatPrepareTick[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $combatPrepareTick[0] 0x0600C3B5) -and
        $combatCanAct.Count-eq1 -and $combatCanAct[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $combatCanAct[0] 0x0600938E)) `
        'combat preparation writes per-unit initiative and actor readiness consumes its own waiting state'
    $unitActionTick=@(Find-Token 'Kingmaker.Controllers.Units.UnitActionController' 0x0600911C)
    Assert-Contract ($unitActionTick.Count-eq1 -and $unitActionTick[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $unitActionTick[0] 0x060026A6) -and
        (Test-MethodIlContainsToken $unitActionTick[0] 0x06001851)) `
        'UnitActionController exact empty-command container stops stock unit movement'
    $filteredMoveGetter=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitCommands' 0x0600269F)
    Assert-Contract ($filteredMoveGetter.Count-eq1 -and $filteredMoveGetter[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $filteredMoveGetter[0] 0x0600275E)) `
        'UnitCommands.Move filters a finished raw Move slot and cannot prove exact lifecycle ownership'
    $mountInterrupted=@(Find-Token 'Kingmaker.View.UnitEntityView' 0x0600184F)
    $nativeInterrupt=@(Find-Token 'Kingmaker.UnitLogic.Commands.Base.UnitCommand' 0x060027AC)
    Assert-Contract ($mountInterrupted.Count-eq1 -and $mountInterrupted[0].Name-ceq'OnMovementInterrupted' -and
        $mountInterrupted[0].ReturnType.FullName-ceq'System.Void' -and $mountInterrupted[0].GetParameters().Count-eq1 -and
        $mountInterrupted[0].GetParameters()[0].ParameterType.FullName-ceq'UnityEngine.Vector3' -and
        (Test-MethodIlContainsToken $mountInterrupted[0] 0x0600269F) -and
        (Test-MethodIlContainsToken $mountInterrupted[0] 0x060027AC) -and
        $filteredMoveGetter[0].ReturnType.FullName-ceq'Kingmaker.UnitLogic.Commands.UnitMoveTo') `
        'native movement interruption addresses only UnitMoveTo and misses a Move-slot UnitUseAbility'
    Assert-Contract ($nativeInterrupt.Count-eq1 -and
        (Test-MethodIlContainsToken $nativeInterrupt[0] 0x060027B2) -and
        -not (Test-MethodIlContainsToken $nativeInterrupt[0] 0x06009120) -and
        -not (Test-MethodIlContainsToken $nativeInterrupt[0] 0x0600838F)) `
        'native Interrupt owns the synchronous terminal callback without native action-cost calls'
    $combatJoinTickUnit=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatJoinController' 0x06009361)
    $combatShouldEngage=@(Find-Token 'Kingmaker.Controllers.Combat.UnitCombatJoinController' 0x06009362)
    Assert-Contract ($combatJoinTickUnit.Count-eq1 -and $combatJoinTickUnit[0] -is [Reflection.MethodInfo] -and
        $combatJoinTickUnit[0].IsPrivate -and $combatJoinTickUnit[0].IsStatic -and
        $combatJoinTickUnit[0].ReturnType.FullName-ceq'System.Void' -and
        $combatJoinTickUnit[0].GetParameters().Count-eq1 -and
        $combatJoinTickUnit[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $combatShouldEngage.Count-eq1 -and $combatShouldEngage[0] -is [Reflection.MethodInfo] -and
        $combatShouldEngage[0].IsPrivate -and $combatShouldEngage[0].IsStatic -and
        $combatShouldEngage[0].ReturnType.FullName-ceq'System.Boolean' -and
        $combatShouldEngage[0].GetParameters().Count-eq2 -and
        @($combatShouldEngage[0].GetParameters()|Where-Object{$_.ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData'}).Count-eq2) `
        'UnitCombatJoinController exact per-unit and enemy-gate signatures'
    $forcePlaceAboveGround=@(Find-Token 'Kingmaker.View.UnitEntityView' 0x06001848)
    Assert-Contract ($forcePlaceAboveGround.Count-eq1 -and $forcePlaceAboveGround[0] -is [Reflection.MethodInfo] -and
        $forcePlaceAboveGround[0].IsPublic -and -not $forcePlaceAboveGround[0].IsStatic -and
        $forcePlaceAboveGround[0].ReturnType.FullName-ceq'System.Void' -and $forcePlaceAboveGround[0].GetParameters().Count-eq0) `
        'UnitEntityView.ForcePlaceAboveGround exact public instance void signature'
    $createSingleAttack=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitAttack' 0x0600268C)
    Assert-Contract ($createSingleAttack.Count-eq1 -and $createSingleAttack[0] -is [Reflection.MethodInfo] -and
        $createSingleAttack[0].IsPublic -and -not $createSingleAttack[0].IsStatic -and
        $createSingleAttack[0].GetParameters().Count-eq0 -and $createSingleAttack[0].ReturnType.IsGenericType -and
        $createSingleAttack[0].ReturnType.GetGenericTypeDefinition().FullName-ceq'System.Collections.Generic.List`1' -and
        @($createSingleAttack[0].ReturnType.GetGenericArguments()).Count-eq1 -and
        @($createSingleAttack[0].ReturnType.GetGenericArguments())[0].FullName-ceq'Kingmaker.UnitLogic.Commands.AttackHandInfo') `
        'UnitAttack.CreateSingleAttack exact public instance native-order signature'
    $gameModeType=$assembly.GetType('Kingmaker.GameModes.GameModeType',$false)
    $polymorphReplace=@(Find-Token 'Kingmaker.UnitLogic.Buffs.Polymorph' 0x06002A08)
    $polymorphRestore=@(Find-Token 'Kingmaker.UnitLogic.Buffs.Polymorph' 0x06002A09)
    $attachView=@(Find-Token 'Kingmaker.EntitySystem.EntityDataBase' 0x06007E9D)
    Assert-Contract ($null-ne$gameModeType -and $gameModeType.IsEnum -and
        [int]$gameModeType.GetField('Default').GetRawConstantValue()-eq1 -and
        [int]$gameModeType.GetField('Pause').GetRawConstantValue()-eq4 -and
        [int]$gameModeType.GetField('FullScreenUi').GetRawConstantValue()-eq5 -and
        [int]$gameModeType.GetField('EscMode').GetRawConstantValue()-eq6 -and
        [int]$gameModeType.GetField('Cutscene').GetRawConstantValue()-eq7) `
        'GameModeType exact world non-world-UI and cutscene identities'
    $turnDisable=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BEA)
    $turnCombatEnd=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BE3)
    $nativeTurnStart=@(Find-Token 'TurnBased.Controllers.TurnController' 0x06000C3A)
    Assert-Contract ($turnDisable.Count-eq1 -and $turnDisable[0] -is [Reflection.MethodInfo] -and
        $turnDisable[0].IsPrivate -and $turnDisable[0].GetParameters().Count-eq0 -and
        (Test-MethodIlContainsToken $turnDisable[0] 0x06000C9A) -and
        (Test-MethodIlContainsToken $turnDisable[0] 0x06000C9B) -and
        $turnCombatEnd.Count-eq1 -and $turnCombatEnd[0] -is [Reflection.MethodInfo] -and
        $turnCombatEnd[0].IsPrivate -and $turnCombatEnd[0].GetParameters().Count-eq0 -and
        (Test-MethodIlContainsToken $turnCombatEnd[0] 0x06000BDC) -and
        (Test-MethodIlContainsToken $turnCombatEnd[0] 0x0600832A) -and
        $nativeTurnStart.Count-eq1 -and $nativeTurnStart[0] -is [Reflection.MethodInfo] -and
        $nativeTurnStart[0].IsPublic -and $nativeTurnStart[0].GetParameters().Count-eq1 -and
        (Test-MethodIlContainsToken $nativeTurnStart[0] 0x0600C2FD)) `
        'native TB disable owns the combat Pause boundary its combat-end reset writes controllable AI and native turn start releases the camera follower'
    Assert-Contract ($polymorphReplace.Count-eq1 -and $polymorphReplace[0] -is [Reflection.MethodInfo] -and
        $polymorphReplace[0].IsPrivate -and $polymorphReplace[0].GetParameters().Count-eq1 -and
        $polymorphReplace[0].GetParameters()[0].ParameterType.FullName-ceq'System.Boolean' -and
        $polymorphRestore.Count-eq1 -and $polymorphRestore[0] -is [Reflection.MethodInfo] -and
        $polymorphRestore[0].IsPrivate -and $polymorphRestore[0].GetParameters().Count-eq0 -and
        $attachView.Count-eq1 -and $attachView[0] -is [Reflection.MethodInfo] -and
        (Test-MethodIlContainsToken $polymorphReplace[0] 0x06007E9D) -and
        (Test-MethodIlContainsToken $polymorphRestore[0] 0x06007E9D)) `
        'Polymorph exact replacement and restoration paths attach stock views through EntityDataBase'
    Assert-Contract ($attachView[0].ReturnType.FullName-ceq'System.Void' -and
        -not $attachView[0].IsStatic -and $attachView[0].GetParameters().Count-eq1 -and
        $attachView[0].GetParameters()[0].Name-ceq'view' -and
        $attachView[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.View.EntityViewBase') `
        'view attachment observer binds the exact native instance Void(EntityViewBase view) argument'
    $restoreViewIl=$polymorphRestore[0].GetMethodBody().GetILAsByteArray()
    $attachViewIl=$attachView[0].GetMethodBody().GetILAsByteArray()
    Assert-Contract (($restoreViewIl[0x5e..0x63]-join',')-ceq'20,111,157,126,0,6') `
        'native Polymorph restoration passes literal null to AttachToViewOnLoad'
    Assert-Contract (($attachViewIl[0x1d..0x28]-join',')-ceq'2,2,111,158,126,0,6,40,144,126,0,6') `
        'native null attachment creates and assigns its own view before binding Data'
    foreach($shape in @(@(0x04005014,'m_PolymoprphHandsEquipmentSet'),@(0x04005015,'m_PolymorphAdditionalLimbs'),
        @(0x040016D6,'SourceBone'),@(0x040016D7,'BoneReplaced'),@(0x040016D8,'BoneDefault'),
        @(0x0400156F,'OverrideAsks'),@(0x04001B7C,'Prefab'),@(0x04004C18,'AssetId'))){
        $field=$assembly.ManifestModule.ResolveField([int]$shape[0])
        Assert-Contract ($null-ne$field-and$field.Name-ceq$shape[1]) ('charge native view residue field '+$shape[1])
    }
    Assert-Contract ((Test-MethodIlContainsToken ($assembly.ManifestModule.ResolveMethod(0x06002A06)) 0x06002A08)-and
        (Test-MethodIlContainsToken ($assembly.ManifestModule.ResolveMethod(0x06002A07)) 0x06002A09)-and
        (Test-MethodIlContainsToken ($assembly.ManifestModule.ResolveMethod(0x06002A07)) 0x06007C27)) `
        'native polymorph fact activation and removal own replacement restoration and body cancellation'
    $turnBasedCombatType=$assembly.GetType('TurnBased.Controllers.CombatController',$false)
    $turnControllerType=$assembly.GetType('TurnBased.Controllers.TurnController',$false)
    $gameTurnController=@(Find-Token 'Kingmaker.Game' 0x040006C2)
    $turnInitialized=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BC4)
    $turnSortedUnits=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BC7)
    $turnRoundNumber=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BC8)
    $turnStart=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BDA)
    $turnCurrent=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BBE)
    $turnMode=@(Find-Token 'TurnBased.Controllers.CombatController' 0x06000BF6)
    $initiativeOverrideResult=@(Find-Token 'Kingmaker.RuleSystem.Rules.RuleInitiativeRoll' 0x04004B5B)
    $turnUnit=@(Find-Token 'TurnBased.Controllers.TurnController' 0x04000669)
    $turnActing=@(Find-Token 'TurnBased.Controllers.TurnController' 0x06000C24)
    $turnStatus=@(Find-Token 'TurnBased.Controllers.TurnController' 0x06000C0E)
    Assert-Contract ($null-ne$turnBasedCombatType -and $null-ne$turnControllerType -and
        $gameTurnController.Count-eq1 -and $gameTurnController[0] -is [Reflection.FieldInfo] -and
        $gameTurnController[0].IsPublic -and -not $gameTurnController[0].IsStatic -and
        $gameTurnController[0].FieldType.FullName-ceq'TurnBased.Controllers.CombatController' -and
        $turnInitialized.Count-eq1 -and $turnInitialized[0] -is [Reflection.MethodInfo] -and
        $turnInitialized[0].IsPublic -and -not $turnInitialized[0].IsStatic -and
        $turnInitialized[0].ReturnType.FullName-ceq'System.Boolean' -and $turnInitialized[0].GetParameters().Count-eq0 -and
        $turnSortedUnits.Count-eq1 -and $turnSortedUnits[0] -is [Reflection.MethodInfo] -and
        $turnSortedUnits[0].IsPublic -and -not $turnSortedUnits[0].IsStatic -and
        $turnSortedUnits[0].ReturnType.IsGenericType -and
        $turnSortedUnits[0].ReturnType.GetGenericTypeDefinition().FullName-ceq'System.Collections.Generic.IEnumerable`1' -and
        @($turnSortedUnits[0].ReturnType.GetGenericArguments()).Count-eq1 -and
        @($turnSortedUnits[0].ReturnType.GetGenericArguments())[0].FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $turnRoundNumber.Count-eq1 -and $turnRoundNumber[0].ReturnType.FullName-ceq'System.Int32' -and
        $turnRoundNumber[0].GetParameters().Count-eq0 -and
        $turnStart.Count-eq1 -and $turnStart[0].IsPublic -and -not $turnStart[0].IsStatic -and
        $turnStart[0].ReturnType.FullName-ceq'System.Void' -and $turnStart[0].GetParameters().Count-eq1 -and
        $turnStart[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $turnCurrent.Count-eq1 -and $turnCurrent[0].ReturnType.FullName-ceq'TurnBased.Controllers.TurnController' -and
        $turnMode.Count-eq1 -and $turnMode[0].IsPublic -and $turnMode[0].IsStatic -and
        $turnMode[0].ReturnType.FullName-ceq'System.Boolean' -and $turnMode[0].GetParameters().Count-eq0 -and
        $turnUnit.Count-eq1 -and $turnUnit[0] -is [Reflection.FieldInfo] -and $turnUnit[0].IsPublic -and
        $turnUnit[0].FieldType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $turnActing.Count-eq1 -and $turnActing[0].IsPublic -and -not $turnActing[0].IsStatic -and
        $turnActing[0].ReturnType.FullName-ceq'System.Boolean' -and $turnActing[0].GetParameters().Count-eq0 -and
        $turnStatus.Count-eq1 -and $turnStatus[0].IsPublic -and -not $turnStatus[0].IsStatic -and
        $turnStatus[0].ReturnType.FullName-ceq'TurnBased.Controllers.TurnController+TurnStatus' -and
        $turnStatus[0].GetParameters().Count-eq0 -and
        [int]$turnStatus[0].ReturnType.GetField('Preparing').GetRawConstantValue()-eq2 -and
        [int]$turnStatus[0].ReturnType.GetField('Acting').GetRawConstantValue()-eq3 -and
        $initiativeOverrideResult.Count-eq1 -and
        $initiativeOverrideResult[0] -is [Reflection.FieldInfo] -and
        $initiativeOverrideResult[0].IsPrivate -and -not $initiativeOverrideResult[0].IsStatic -and
        $initiativeOverrideResult[0].FieldType.IsGenericType -and
        $initiativeOverrideResult[0].FieldType.GetGenericTypeDefinition().FullName-ceq'System.Nullable`1' -and
        @($initiativeOverrideResult[0].FieldType.GetGenericArguments()).Count-eq1 -and
        @($initiativeOverrideResult[0].FieldType.GetGenericArguments())[0].FullName-ceq'System.Int32') `
        'native turn-based controller roster, rider-turn, and mode signatures'
    $trackerType=$assembly.GetType('Kingmaker.UI._ConsoleUI.TurnBasedMode.InitiativeTrackerVM',$false)
    $trackerConstructor=if($null-eq$trackerType){$null}else{@($trackerType.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')|Where-Object MetadataToken -eq 0x06004F00|Select-Object -First 1)}
    $trackerUpdate=@(Find-Token 'Kingmaker.UI._ConsoleUI.TurnBasedMode.InitiativeTrackerVM' 0x06004F0E)
    Assert-Contract ($null-ne$trackerType -and $null-ne$trackerConstructor -and @($trackerConstructor).Count-eq1 -and
        @($trackerConstructor)[0].IsPublic -and @($trackerConstructor)[0].GetParameters().Count-eq0 -and
        $trackerUpdate.Count-eq1 -and $trackerUpdate[0] -is [Reflection.MethodInfo] -and
        $trackerUpdate[0].IsPrivate -and -not $trackerUpdate[0].IsStatic -and
        $trackerUpdate[0].ReturnType.FullName-ceq'System.Void' -and $trackerUpdate[0].GetParameters().Count-eq0 -and
        (Test-MethodIlContainsToken $trackerUpdate[0] 0x06000BBE) -and
        (Test-MethodIlContainsToken $trackerUpdate[0] 0x06000BC7)) `
        'native tracker constructor and UpdateUnits current-turn then sorted-roster projection seams'
    $clickMapObject=@(Find-Token 'Kingmaker.Controllers.Clicks.Handlers.ClickMapObjectHandler' 0x060093E2)
    $interactCtor=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitInteractWithObject' 0x060026D6)
    $interactAction=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitInteractWithObject' 0x060026DE)
    $doorInteract=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x060019ED)
    $doorCanInteract=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x060019F0)
    $doorState=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x06001AA7)
    $doorPlayable=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x040012CE)
    $doorGraph=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x040012CD)
    $doorClip=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x040012CF)
    $doorOpen=@(Find-Token 'Kingmaker.View.MapObjects.StandardDoor' 0x06001AA6)
    Assert-Contract ($doorPlayable.Count-eq1 -and $doorPlayable[0].IsPrivate -and
        $doorPlayable[0].Name-ceq'm_Playable' -and $doorPlayable[0].FieldType.FullName-ceq'UnityEngine.Animations.AnimationClipPlayable' -and
        $doorGraph.Count-eq1 -and $doorGraph[0].IsPrivate -and $doorGraph[0].Name-ceq'm_Graph' -and
        $doorGraph[0].FieldType.FullName-ceq'UnityEngine.Playables.PlayableGraph' -and
        $doorClip.Count-eq1 -and $doorClip[0].IsPublic -and $doorClip[0].Name-ceq'ObstacleAnimation' -and
        $doorClip[0].FieldType.FullName-ceq'UnityEngine.AnimationClip') 'native door closing playback observation fields'
    Assert-Contract ($doorOpen.Count-eq1 -and $doorOpen[0].Name-ceq'Open' -and
        (Test-MethodIlContainsToken $doorOpen[0] 0x2B00023C) -and
        (Test-MethodIlContainsToken $doorOpen[0] 0x2B000222) -and
        (Test-MethodIlContainsToken $doorOpen[0] 0x2B00023B) -and
        (Test-MethodIlContainsToken $doorOpen[0] 0x04007545)) 'native door toggles state alongside backward playable speed/time control'
    $navmeshCutType=$firstpass.GetType('Pathfinding.NavmeshCut',$false)
    $navmeshCutRequiresUpdate=if($null-eq$navmeshCutType){$null}else{$navmeshCutType.GetMethod('RequiresUpdate',[Reflection.BindingFlags]'Public,Instance')}
    $tileHandlerHelperType=$firstpass.GetType('Pathfinding.TileHandlerHelper',$false)
    $tileHandlerUpdate=if($null-eq$tileHandlerHelperType){$null}else{$tileHandlerHelperType.GetMethod('ForceUpdate',[Reflection.BindingFlags]'Public,Instance')}
    $tileHandlerType=$firstpass.GetType('Pathfinding.Util.TileHandler',$false)
    $tileHandlerLastUpdateFrame=if($null-eq$tileHandlerType){$null}else{$tileHandlerType.GetProperty('LastUpdateFrame',[Reflection.BindingFlags]'Public,Static')}
    $unitMovementPathTo=@(Find-Token 'Kingmaker.View.UnitMovementAgent' 0x060018A3)
    $astarPathType=$firstpass.GetType('AstarPath',$false)
    $astarPathActive=if($null-eq$astarPathType){$null}else{$astarPathType.GetField('active',[Reflection.BindingFlags]'Public,Static')}
    $astarGraphUpdatesQueued=if($null-eq$astarPathType){$null}else{$astarPathType.GetProperty('IsAnyGraphUpdatesQueued',[Reflection.BindingFlags]'Public,Instance')}
    $slopeNearest=@($astarPathType.GetMethods([Reflection.BindingFlags]'Public,Instance')|Where-Object MetadataToken -eq 0x0600054E)
    $slopeNearestType=$firstpass.GetType('Pathfinding.NNInfo',$true)
    $slopeNode=$slopeNearestType.GetField('node',[Reflection.BindingFlags]'Public,Instance')
    $slopeClamped=$slopeNearestType.GetField('clampedPosition',[Reflection.BindingFlags]'Public,Instance')
    $slopeWalkable=$firstpass.GetType('Pathfinding.GraphNode',$true).GetProperty('Walkable',[Reflection.BindingFlags]'Public,Instance')
    Assert-Contract ($slopeNearest.Count-eq1 -and $slopeNearest[0].Name-ceq'GetNearest' -and
        $slopeNearest[0].GetParameters().Count-eq1 -and $slopeNearest[0].GetParameters()[0].ParameterType.FullName-ceq'UnityEngine.Vector3' -and
        $slopeNearest[0].ReturnType.FullName-ceq'Pathfinding.NNInfo' -and
        $slopeNode.MetadataToken-eq0x040025B9 -and $slopeNode.FieldType.FullName-ceq'Pathfinding.GraphNode' -and
        $slopeClamped.MetadataToken-eq0x040025BB -and $slopeClamped.FieldType.FullName-ceq'UnityEngine.Vector3' -and
        $slopeWalkable.MetadataToken-eq0x170005A3 -and $slopeWalkable.PropertyType.FullName-ceq'System.Boolean') 'native slope surface observation contracts'
    $slopeGround=@(Find-Token 'Kingmaker.View.UnitMovementAgentBase' 0x060018DD)
    Assert-Contract ($slopeGround.Count-eq1 -and $slopeGround[0].IsPublic -and $slopeGround[0].IsStatic -and
        $slopeGround[0].Name-ceq'Move' -and $slopeGround[0].ReturnType.FullName-ceq'UnityEngine.Vector3' -and
        (($slopeGround[0].GetParameters()|ForEach-Object {$_.ParameterType.FullName}) -join ',') -ceq 'UnityEngine.Vector3,UnityEngine.Vector3,System.Single' -and
        (Test-MethodIlContainsToken $slopeGround[0] 0x0A000E07) -and (Test-MethodIlContainsToken $slopeGround[0] 0x0A000EBC) -and
        !(Test-MethodIlContainsToken $slopeGround[0] 0x0A0001BA)) 'native static ground projection returns physics-derived height without applying a transform'
    Assert-Contract ($clickMapObject.Count-eq1 -and $clickMapObject[0] -is [Reflection.MethodInfo] -and
        $clickMapObject[0].IsPublic -and -not $clickMapObject[0].IsStatic -and
        $clickMapObject[0].ReturnType.FullName-ceq'System.Boolean' -and
        $clickMapObject[0].GetParameters().Count-eq5 -and
        $clickMapObject[0].GetParameters()[0].ParameterType.FullName-ceq'UnityEngine.GameObject' -and
        $interactCtor.Count-eq1 -and $interactCtor[0] -is [Reflection.ConstructorInfo] -and
        $interactCtor[0].IsPublic -and $interactCtor[0].GetParameters().Count-eq1 -and
        $interactCtor[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.View.MapObjects.InteractionComponent' -and
        $interactAction.Count-eq1 -and $interactAction[0] -is [Reflection.MethodInfo] -and
        $interactAction[0].IsFamily -and $interactAction[0].GetParameters().Count-eq0 -and
        $interactAction[0].ReturnType.FullName-ceq'Kingmaker.UnitLogic.Commands.Base.UnitCommand+ResultType' -and
        $doorInteract.Count-eq1 -and $doorInteract[0].IsPublic -and -not $doorInteract[0].IsStatic -and
        $doorInteract[0].GetParameters().Count-eq1 -and
        $doorInteract[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData' -and
        $doorCanInteract.Count-eq1 -and $doorCanInteract[0].IsPublic -and
        $doorCanInteract[0].ReturnType.FullName-ceq'System.Boolean' -and
        $doorState.Count-eq1 -and $doorState[0].IsPublic -and
        $doorState[0].ReturnType.FullName-ceq'System.Boolean' -and
        $null-ne$navmeshCutRequiresUpdate -and $navmeshCutRequiresUpdate.ReturnType.FullName-ceq'System.Boolean' -and
        $navmeshCutRequiresUpdate.GetParameters().Count-eq0 -and
        $null-ne$tileHandlerUpdate -and $tileHandlerUpdate.ReturnType.FullName-ceq'System.Void' -and
        $tileHandlerUpdate.GetParameters().Count-eq0) `
        'native map-object input, StandardDoor, and deferred navmesh-cut update seams'
    Assert-Contract ($null-ne$astarPathType -and $null-ne$astarPathActive -and
        $astarPathActive.FieldType.FullName-ceq'AstarPath' -and
        $null-ne$astarGraphUpdatesQueued -and
        $astarGraphUpdatesQueued.PropertyType.FullName-ceq'System.Boolean' -and
        $null-ne$astarGraphUpdatesQueued.GetGetMethod() -and
        $astarGraphUpdatesQueued.GetGetMethod().IsPublic -and
        -not $astarGraphUpdatesQueued.GetGetMethod().IsStatic -and
        $astarGraphUpdatesQueued.GetGetMethod().GetParameters().Count-eq0) `
        'native AstarPath graph-update queue observation seams'
    Assert-Contract ($null-ne$tileHandlerType -and $tileHandlerType.MetadataToken-eq0x020006C4 -and
        $null-ne$tileHandlerLastUpdateFrame -and $tileHandlerLastUpdateFrame.MetadataToken-eq0x170005E6 -and
        $tileHandlerLastUpdateFrame.PropertyType.FullName-ceq'System.Int32' -and
        $null-ne$tileHandlerLastUpdateFrame.GetGetMethod() -and
        $tileHandlerLastUpdateFrame.GetGetMethod().MetadataToken-eq0x060036E8 -and
        $tileHandlerLastUpdateFrame.GetGetMethod().IsPublic -and
        $tileHandlerLastUpdateFrame.GetGetMethod().IsStatic -and
        $unitMovementPathTo.Count-eq1 -and $unitMovementPathTo[0] -is [Reflection.MethodInfo] -and
        $unitMovementPathTo[0].IsPublic -and -not $unitMovementPathTo[0].IsStatic -and
        $unitMovementPathTo[0].ReturnType.FullName-ceq'System.Void' -and
        $unitMovementPathTo[0].GetParameters().Count-eq5 -and
        $unitMovementPathTo[0].GetParameters()[0].ParameterType.FullName-ceq'Kingmaker.UnitLogic.Commands.Base.UnitCommand' -and
        $unitMovementPathTo[0].GetParameters()[1].ParameterType.FullName-ceq'UnityEngine.Vector3' -and
        $unitMovementPathTo[0].GetParameters()[2].ParameterType.FullName-ceq'System.Single' -and
        $unitMovementPathTo[0].GetParameters()[3].ParameterType.FullName-ceq'System.Single' -and
        $unitMovementPathTo[0].GetParameters()[4].ParameterType.FullName-ceq'Kingmaker.View.UnitMovementAgentBase') `
        'native UnitMovementAgent.PathTo and TileHandler frame-suppression observation seams'
    $unityChecks=@(
        @('UnityEngine.SceneManagement.SceneManager',0x060019D5,'GetSceneByName'),
        @('UnityEngine.SceneManagement.Scene',0x060019C4,'get_isLoaded'))
    foreach($check in $unityChecks){$type=$unityCore.GetType($check[0],$false);$member=if($null-eq$type){$null}else{@($type.GetMembers([Reflection.BindingFlags]'Public,NonPublic,Instance,Static')|Where-Object MetadataToken -eq $check[1]|Select-Object -First 1)};$matches=$null-ne$member -and @($member).Count-eq1;if($matches){$matches=[string]@($member)[0].Name -ceq [string]$check[2]};Assert-Contract $matches "Unity token $($check[1].ToString('X8')) $($check[0]).$($check[2])"}
    # The loader's UI capture host is checked with the loader above: its API by name and signature, its tokens under the identity profile.
    $monoBehaviour=$unityCore.GetType('UnityEngine.MonoBehaviour',$false)
    $waitForEndOfFrame=$unityCore.GetType('UnityEngine.WaitForEndOfFrame',$false)
    $defaultExecutionOrder=$unityCore.GetType('UnityEngine.DefaultExecutionOrder',$false)
    $startCoroutine=if($null-eq$monoBehaviour){$null}else{@($monoBehaviour.GetMethods([Reflection.BindingFlags]'Public,Instance')|Where-Object MetadataToken -eq 0x06000E39|Select-Object -First 1)}
    $stopCoroutine=if($null-eq$monoBehaviour){$null}else{@($monoBehaviour.GetMethods([Reflection.BindingFlags]'Public,Instance')|Where-Object MetadataToken -eq 0x06000E3C|Select-Object -First 1)}
    $waitConstructor=if($null-eq$waitForEndOfFrame){$null}else{@($waitForEndOfFrame.GetConstructors([Reflection.BindingFlags]'Public,Instance')|Where-Object MetadataToken -eq 0x0600156D|Select-Object -First 1)}
    $executionOrderConstructor=if($null-eq$defaultExecutionOrder){$null}else{@($defaultExecutionOrder.GetConstructors([Reflection.BindingFlags]'Public,Instance')|Where-Object MetadataToken -eq 0x060001F4|Select-Object -First 1)}
    Assert-Contract ($null-ne$startCoroutine -and @($startCoroutine).Count-eq1 -and @($startCoroutine)[0].GetParameters().Count-eq1 -and @($startCoroutine)[0].GetParameters()[0].ParameterType.FullName-ceq'System.Collections.IEnumerator' -and @($startCoroutine)[0].ReturnType.FullName-ceq'UnityEngine.Coroutine') 'Unity token 06000E39 MonoBehaviour.StartCoroutine(IEnumerator)'
    Assert-Contract ($null-ne$stopCoroutine -and @($stopCoroutine).Count-eq1 -and @($stopCoroutine)[0].GetParameters().Count-eq1 -and @($stopCoroutine)[0].GetParameters()[0].ParameterType.FullName-ceq'UnityEngine.Coroutine' -and @($stopCoroutine)[0].ReturnType.FullName-ceq'System.Void') 'Unity token 06000E3C MonoBehaviour.StopCoroutine(Coroutine)'
    Assert-Contract ($null-ne$waitConstructor -and @($waitConstructor).Count-eq1 -and @($waitConstructor)[0].GetParameters().Count-eq0) 'Unity token 0600156D WaitForEndOfFrame constructor'
    Assert-Contract ($null-ne$executionOrderConstructor -and @($executionOrderConstructor).Count-eq1 -and @($executionOrderConstructor)[0].GetParameters().Count-eq1 -and @($executionOrderConstructor)[0].GetParameters()[0].ParameterType.FullName-ceq'System.Int32') 'Unity token 060001F4 DefaultExecutionOrder(Int32) constructor'
    # Chunk 7 cutscene-embedded COMMON dialog continue: a sole DialogRoot system answer renders on the separate
    # DialogueSystemButton (never a TempOptionUI row, because Fill skips IsSystem answers). Advancing it through the
    # button's real OnClick reproduces the exact player continue via the same DialogController.SelectAnswer.
    foreach($expected in @(
        @('Kingmaker.Blueprints.Root.DialogExtensions',0x0600977A,'IsSystem'),
        @('Kingmaker.UI.Dialog.DialogCurrentPart',0x060045FF,'Fill'),
        @('Kingmaker.UI.Dialog.DialogController',0x060045EF,'HandleOnCueShow'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x0600460B,'Show'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x0600460C,'Hide'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x0600460D,'OnClick'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x06004608,'get_IsEnable'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x06004609,'set_IsEnable'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x06009314,'get_Answers'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x06009325,'SelectAnswer'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x06009326,'SelectNextCue'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x06009321,'ScheduleCue'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x06009324,'StopDialog'),
        @('Kingmaker.UI.Dialog.TempOptionUI',0x06004616,'OnClick')
    )){
        $member=@(Find-Token $expected[0] $expected[1])
        Assert-Contract ($member.Count-eq1 -and $member[0].Name-ceq$expected[2]) ('dialog continue native method '+$expected[0]+'.'+$expected[2])
    }
    foreach($expected in @(
        @('Kingmaker.UI.Dialog.DialogController',0x04002EC0,'SystemButton','Kingmaker.UI.Dialog.DialogueSystemButton'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x04002EDA,'m_IsEnable','System.Boolean'),
        @('Kingmaker.UI.Dialog.DialogueSystemButton',0x04002EDC,'m_Answer','Kingmaker.DialogSystem.Blueprints.BlueprintAnswer'),
        @('Kingmaker.Controllers.Dialog.DialogController',0x04005E68,'m_ContinueCue','Kingmaker.DialogSystem.Blueprints.BlueprintCueBase'),
        @('Kingmaker.Blueprints.Root.BlueprintRoot',0x040060F5,'Dialog','Kingmaker.Blueprints.Root.DialogRoot'),
        @('Kingmaker.Blueprints.Root.DialogRoot',0x0400618E,'ContinueAnswer','Kingmaker.DialogSystem.Blueprints.BlueprintAnswer'),
        @('Kingmaker.Blueprints.Root.DialogRoot',0x0400618D,'ExitAnswer','Kingmaker.DialogSystem.Blueprints.BlueprintAnswer'),
        @('Kingmaker.Blueprints.Root.DialogRoot',0x04006190,'InterchapterContinueAnswer','Kingmaker.DialogSystem.Blueprints.BlueprintAnswer'),
        @('Kingmaker.Blueprints.Root.DialogRoot',0x0400618F,'InterchapterExitAnswer','Kingmaker.DialogSystem.Blueprints.BlueprintAnswer'),
        @('Kingmaker.UI.Dialog.DialogCurrentPart',0x04002ED8,'m_AnswersList',$null)
    )){
        $field=@(Find-Token $expected[0] $expected[1])
        $shape=$field.Count-eq1 -and $field[0]-is[Reflection.FieldInfo] -and $field[0].Name-ceq$expected[2]
        if($shape -and $null-ne$expected[3]){$shape=$field[0].FieldType.FullName-ceq$expected[3]}
        Assert-Contract $shape ('dialog continue native field '+$expected[0]+'.'+$expected[2])
    }
    $dialogIsSystem=$assembly.ManifestModule.ResolveMethod(0x0600977A)
    Assert-Contract ($dialogIsSystem.IsStatic -and (Test-MethodIlContainsToken $dialogIsSystem 0x0400618E) -and (Test-MethodIlContainsToken $dialogIsSystem 0x0400618D) -and (Test-MethodIlContainsToken $dialogIsSystem 0x04006190) -and (Test-MethodIlContainsToken $dialogIsSystem 0x0400618F)) 'DialogExtensions.IsSystem compares exactly the four DialogRoot system answers'
    $dialogFill=$assembly.ManifestModule.ResolveMethod(0x060045FF)
    Assert-Contract ((Test-MethodIlContainsToken $dialogFill 0x0600977A) -and (Test-MethodIlContainsToken $dialogFill 0x04002ED8)) 'DialogCurrentPart.Fill consults IsSystem and builds TempOptionUI rows into m_AnswersList (system answers excluded)'
    $dialogHandle=$assembly.ManifestModule.ResolveMethod(0x060045EF)
    Assert-Contract ((Test-MethodIlContainsToken $dialogHandle 0x06009314) -and (Test-MethodIlContainsToken $dialogHandle 0x0600977A) -and (Test-MethodIlContainsToken $dialogHandle 0x04002EC0) -and (Test-MethodIlContainsToken $dialogHandle 0x0600460B) -and (Test-MethodIlContainsToken $dialogHandle 0x0600460C) -and (Test-MethodIlContainsToken $dialogHandle 0x060045FF)) 'HandleOnCueShow routes a system first answer to the DialogueSystemButton Show/Hide and otherwise Fills rows'
    $dialogShow=$assembly.ManifestModule.ResolveMethod(0x0600460B)
    Assert-Contract ((Test-MethodIlContainsToken $dialogShow 0x04002EDC) -and (Test-MethodIlContainsToken $dialogShow 0x06004609)) 'DialogueSystemButton.Show binds m_Answer and enables the button'
    $dialogSystemClick=$assembly.ManifestModule.ResolveMethod(0x0600460D)
    Assert-Contract ((Test-MethodIlContainsToken $dialogSystemClick 0x06004608) -and (Test-MethodIlContainsToken $dialogSystemClick 0x06009325)) 'DialogueSystemButton.OnClick selects its bound answer through DialogController.SelectAnswer when enabled'
    $dialogRowClick=$assembly.ManifestModule.ResolveMethod(0x06004616)
    Assert-Contract (Test-MethodIlContainsToken $dialogRowClick 0x06009325) 'TempOptionUI.OnClick selects its answer through the same DialogController.SelectAnswer'
    $dialogSelect=$assembly.ManifestModule.ResolveMethod(0x06009325)
    Assert-Contract ((Test-MethodIlContainsToken $dialogSelect 0x0600977A) -and (Test-MethodIlContainsToken $dialogSelect 0x04005E67) -and (Test-MethodIlContainsToken $dialogSelect 0x04005621) -and (Test-MethodIlContainsToken $dialogSelect 0x06009326) -and (Test-MethodIlContainsToken $dialogSelect 0x06009324) -and (Test-MethodIlContainsToken $dialogSelect 0x06009321)) 'SelectAnswer consults IsSystem against the m_Answers Contains check, runs the answer OnSelect, and schedules the next cue or stops the dialog'
    Assert-Contract ($assembly.ManifestModule.ModuleVersionId.ToString()-ceq'07fa1e4d-8618-41b3-9b8d-faa17d3b26f7') 'dialog continue contract pinned to the diagnosed Assembly-CSharp MVID'
    # Horse speed repair: the native accelerated group move that the mount's routed order must receive.
    foreach($member in @(@(0x060027B4,'AccelerateIfPathIsLong','System.Void','Pathfinding.Path'),@(0x060027B5,'Accelerate','System.Void',''),
        @(0x060027B7,'CanAccelerate','System.Boolean',''),@(0x06002798,'get_IsAccelerated','System.Boolean',''))){
        $found=@(Find-Token 'Kingmaker.UnitLogic.Commands.Base.UnitCommand' $member[0])
        Assert-Contract ($found.Count-eq1-and$found[0].Name-ceq$member[1]-and$found[0].ReturnType.FullName-ceq$member[2]-and
            ((@($found[0].GetParameters())|ForEach-Object{$_.ParameterType.FullName})-join',')-ceq$member[3]) ('native group pace member '+$member[1])
    }
    $accelerateIfLong=$assembly.ManifestModule.ResolveMethod(0x060027B4)
    Assert-Contract ((Test-MethodIlContainsToken $accelerateIfLong 0x060027B7)-and(Test-MethodIlContainsToken $accelerateIfLong 0x060027B5)) 'AccelerateIfPathIsLong accelerates its own command through CanAccelerate'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060027B5) 0x060027B7) 'native Accelerate re-applies CanAccelerate for every offered command'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060027B7) 0x0600830E) 'native CanAccelerate refuses a speed-affected executor'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060018B9) 0x060027B4) 'UnitMovementAgent.OnPathComplete offers long-path acceleration'
    # Known issues sprint 3: the two native read sites answered by the pair's physical mover, and the pointer
    # placement a carried rider skips (their instruction shape is checked by Test-PhysicalMoverPaceContracts.ps1).
    $stickLayer=@(Find-Token 'Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer.InGameInputLayer' 0x06005D0C)
    Assert-Contract ($stickLayer.Count-eq1-and$stickLayer[0].Name-ceq'UpdateMovement'-and$stickLayer[0].ReturnType.FullName-ceq'System.Void'-and
        @($stickLayer[0].GetParameters()).Count-eq0) 'native gamepad stick member UpdateMovement'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06005D0C) 0x060027B5) 'the gamepad stick layer offers native Accelerate'
    $groupMove=@(Find-Token 'Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler' 0x060093DB)
    Assert-Contract ($groupMove.Count-eq1-and$groupMove[0].Name-ceq'MoveSelectedUnitsToPoint'-and@($groupMove[0].GetParameters()).Count-eq7) 'native group move member MoveSelectedUnitsToPoint (speed limit site)'
    $movementStarted=@(Find-Token 'Kingmaker.View.UnitEntityView' 0x0600184E)
    Assert-Contract ($movementStarted.Count-eq1-and$movementStarted[0].Name-ceq'OnMovementStarted'-and$movementStarted[0].ReturnType.FullName-ceq'System.Void'-and
        ((@($movementStarted[0].GetParameters())|ForEach-Object{$_.ParameterType.FullName})-join',')-ceq'UnityEngine.Vector3,System.Boolean') 'native destination pointer placement member OnMovementStarted'
    # Cutscene continuity repair: the native scene boundaries the pair's preserved attachment and staging handoff rely on.
    foreach($member in @(
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x06002779,'get_Cutscene','System.Boolean',''),
        @('Kingmaker.Game',0x06000CB0,'get_CutsceneLock','System.Boolean',''),
        @('Kingmaker.Game',0x06000CE6,'SetCutsceneLock','System.Void','System.Boolean'),
        @('Kingmaker.Game',0x06000C9F,'IsModeActive','System.Boolean','Kingmaker.GameModes.GameModeType'),
        @('Kingmaker.AreaLogic.Cutscenes.CutsceneControlledUnit',0x06009D6E,'GetControllingPlayer','Kingmaker.AreaLogic.Cutscenes.CutscenePlayerView','Kingmaker.EntitySystem.Entities.UnitEntityData'),
        @('Kingmaker.AreaLogic.Cutscenes.CutscenePlayerView',0x06009DAE,'get_PlayerData','Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData',''),
        @('Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData',0x06009D84,'get_IsFinished','System.Boolean',''),
        @('Kingmaker.UnitLogic.Commands.UnitMoveTo',0x060026FF,'.ctor','','UnityEngine.Vector3,System.Single'),
        @('Kingmaker.PubSubSystem.IInGameHandler',0x060074CE,'HandleObjectInGameChaged','System.Void','Kingmaker.EntitySystem.EntityDataBase'))){
        $found=@(Find-Token $member[0] $member[1])
        $returns=if($found.Count-eq1-and$found[0]-is[Reflection.MethodInfo]){$found[0].ReturnType.FullName}else{''}
        Assert-Contract ($found.Count-eq1-and$found[0].Name-ceq$member[2]-and$returns-ceq$member[3]-and
            ((@($found[0].GetParameters())|ForEach-Object{$_.ParameterType.FullName})-join',')-ceq$member[4]) ('native scene member '+$member[0]+'.'+$member[2])
    }
    $containsPredicate=@(Find-Token 'Kingmaker.UnitLogic.Commands.UnitCommands' 0x060026AB)
    Assert-Contract ($containsPredicate.Count-eq1-and$containsPredicate[0].Name-ceq'Contains'-and$containsPredicate[0].GetParameters().Count-eq1-and
        $containsPredicate[0].GetParameters()[0].ParameterType.Name-ceq'Func`2') 'native UnitCommands.Contains(Func<UnitCommand,bool>) reads the command slots'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06002799) 0x04001A84) 'every UnitCommand constructor records the native Cutscene flag'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06000CE6) 0x06000CBD) 'SetCutsceneLock starts the Cutscene mode through StartMode (an input lock, not a unit operation)'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06009E23) 0x06000CE6) 'CommandLockControls locks controls through SetCutsceneLock'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06009E4D) 0x060026B2) 'CommandMoveUnit stages its unit through UnitCommands.Run'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06009E46) 0x060026B2) 'CommandMoveParty stages each party member through UnitCommands.Run'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06009D6E) 0x04006C29) 'GetControllingPlayer reads the unit''s active cutscene entry'
    # Bald Hilltop Mount lockout repair: the actor-control holder is lazily created, never cleared and never saved, so its
    # presence is not current control.
    $holder=@(Find-Token 'Kingmaker.EntitySystem.Entities.UnitEntityData' 0x040054D7)
    Assert-Contract ($holder.Count-eq1-and$holder[0].Name-ceq'CutceneControlledUnit'-and$holder[0].FieldType.FullName-ceq'Kingmaker.AreaLogic.Cutscenes.CutsceneControlledUnit'-and
        @($holder[0].GetCustomAttributesData()|Where-Object{$_.AttributeType.Name-like'JsonProperty*'}).Count-eq0) 'UnitEntityData.CutceneControlledUnit is a transient, unsaved holder'
    # Every method definition token is scanned for `stfld 0x040054D7`. Reflection-only loading cannot read the bodies of a
    # few methods (types with security-transparency load errors); their number is frozen for this MVID-pinned assembly so
    # a changed assembly fails here. The full ILSpy IL listing of this assembly (recorded in the cutscene handoff) has the
    # same single store, which covers those bodies.
    $holderWriters=New-Object 'System.Collections.Generic.List[string]'; $unreadMethods=0; $readMethods=0; $methodToken=0x06000001
    for(;;$methodToken++){
        $method=$null
        try{$method=$assembly.ManifestModule.ResolveMethod($methodToken)}catch{
            $inner=$_.Exception; while($null-ne$inner.InnerException){$inner=$inner.InnerException}
            if($inner-is[ArgumentOutOfRangeException]){break}; $unreadMethods++; continue}
        $body=$null; try{$body=$method.GetMethodBody()}catch{$unreadMethods++; continue}
        $readMethods++; if($null-eq$body){continue}
        [byte[]]$il=$body.GetILAsByteArray()
        for($index=0;$index-le$il.Length-5;$index++){
            if($il[$index]-eq0x7D-and$il[$index+1]-eq0xD7-and$il[$index+2]-eq0x54-and$il[$index+3]-eq0x00-and$il[$index+4]-eq0x04){$holderWriters.Add($method.DeclaringType.FullName+'.'+$method.Name);break}
        }
    }
    Assert-Contract ($holderWriters.Count-eq1-and$holderWriters[0]-ceq'Kingmaker.AreaLogic.Cutscenes.CutsceneControlledUnit.MarkUnit'-and$unreadMethods-le159-and$readMethods-ge51000) ('only CutsceneControlledUnit.MarkUnit ever stores UnitEntityData.CutceneControlledUnit (never cleared): '+($holderWriters-join',')+'; read='+$readMethods+'; unread='+$unreadMethods)
    $hideActivate=$assembly.ManifestModule.ResolveMethod(0x06009013)
    Assert-Contract ($hideActivate.DeclaringType.FullName-ceq'Kingmaker.Controllers.CutsceneUIHideController'-and(Test-MethodIlContainsToken $hideActivate 0x06000CB0)-and(Test-MethodIlContainsToken $hideActivate 0x06000CBE)) 'CutsceneUIHideController stops the Cutscene mode only while the cutscene lock is clear'
    # Mounted Archery: the attack-roll seam of MountedRangedMovementService and the movement-time facts of
    # MountedRangedMovementPolicy (one roll, one attack-bonus rule; TB ticks capped at 3/12 s; NearTheEnd borrowed time).
    foreach($member in @(
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',0x060071DF,'AddBonus','System.Void','System.Int32,Kingmaker.Blueprints.Facts.Fact'),
        @('Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget',0x060071D2,'AddBonus','System.Void','System.Int32,Kingmaker.Blueprints.Facts.Fact'),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x0600711F,'get_RuleAttackWithWeapon','Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon',''),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x06007159,'get_AttackBonusRule','Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonus',''),
        @('Kingmaker.RuleSystem.Rules.RuleAttackRoll',0x0600715B,'get_ACRule','Kingmaker.RuleSystem.Rules.RuleCalculateAC',''),
        @('Kingmaker.RuleSystem.RulebookEventContext',0x060070E4,'get_PreviousEvent','Kingmaker.RuleSystem.RulebookEvent',''),
        @('Kingmaker.RuleSystem.Rulebook',0x060070D1,'get_CurrentContext','Kingmaker.RuleSystem.RulebookEventContext',''),
        @('Kingmaker.Blueprints.Facts.Fact',0x06009A4C,'.ctor','','Kingmaker.Blueprints.Facts.BlueprintFact,Kingmaker.Blueprints.Facts.Fact'),
        @('Kingmaker.Items.ItemEntity',0x06007B24,'get_Wielder','Kingmaker.UnitLogic.UnitDescriptor',''))){
        $found=@(Find-Token $member[0] $member[1])
        $returns=if($found.Count-eq1-and$found[0]-is[Reflection.MethodInfo]){$found[0].ReturnType.FullName}else{''}
        Assert-Contract ($found.Count-eq1-and$found[0].Name-ceq$member[2]-and$returns-ceq$member[3]-and
            ((@($found[0].GetParameters())|ForEach-Object{$_.ParameterType.FullName})-join',')-ceq$member[4]) ('native mounted ranged member '+$member[0]+'.'+$member[2])
    }
    function Get-IlTokenOffset([Reflection.MethodBase]$Method,[int]$Token){
        [byte[]]$il=$Method.GetMethodBody().GetILAsByteArray();[byte[]]$needle=[BitConverter]::GetBytes($Token)
        for($index=0;$index-le$il.Length-4;$index++){if($il[$index]-eq$needle[0]-and$il[$index+1]-eq$needle[1]-and$il[$index+2]-eq$needle[2]-and$il[$index+3]-eq$needle[3]){return $index}}
        return -1
    }
    $attackRollTrigger=$assembly.ManifestModule.ResolveMethod(0x06007173)
    $setAc=Get-IlTokenOffset $attackRollTrigger 0x0600715C; $newBonus=Get-IlTokenOffset $attackRollTrigger 0x060071DD; $setBonus=Get-IlTokenOffset $attackRollTrigger 0x0600715A
    Assert-Contract ($setAc-ge0-and$newBonus-gt$setAc-and$setBonus-gt$newBonus) 'RuleAttackRoll.OnTrigger stores its AC rule, then triggers one new RuleCalculateAttackBonus, then stores it'
    # RuleCalculateAttackBonus.OnTrigger's body cannot be read reflection-only (security-transparency load error); its
    # inner trigger is in the ILSpy listing. The constructor that builds the inner rule is readable.
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060071DD) 0x04004AC0) 'RuleCalculateAttackBonus builds its inner target-free rule at construction'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060071DF) 0x060071D2) 'RuleCalculateAttackBonus.AddBonus adds to the inner rule'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x060071D2) 0x04004ABF) 'the inner AddBonus records a BonusSource for the combat log'
    Assert-Contract (Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x0600719D) 0x06007120) 'RuleAttackWithWeapon.OnTrigger links its attack roll to the weapon attack'
    # A physical weapon is one its attacker wields: Wielder is set on equip and cleared on unequip; spell proxies are never equipped.
    Assert-Contract ((Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06007B64) 0x06007B25)-and(Test-MethodIlContainsToken $assembly.ManifestModule.ResolveMethod(0x06007B65) 0x06007B25)) 'ItemEntity sets Wielder on equip and clears it on unequip'
    $tickMovement=$assembly.ManifestModule.ResolveMethod(0x06000C37)
    Assert-Contract ((Test-MethodIlContainsToken $tickMovement 0x060018BD)-and(Test-MethodIlContainsToken $tickMovement 0x06000C5A)) 'TurnController.TickMovement clamps to the remaining allowance except within NearTheEnd'
    [byte[]]$timeTick=$assembly.ManifestModule.ResolveMethod(0x060090CF).GetMethodBody().GetILAsByteArray(); $timeIl=($timeTick|ForEach-Object{$_.ToString('X2')})-join''
    Assert-Contract ($timeIl.Contains('2200004040')-and$timeIl.Contains('2200004041')) 'TimeController.Tick clamps the TB time scale to 3 and the tick to scale/12'
    # City companion roster: the capital's full-screen Inventory/Character/Spellbook roster is GroupController ->
    # UIUtility.GetGroup(withRemote, withPet), whose pets come from Player.ControllableCharacters only. KMC postfixes
    # that exact GetGroup (CityCompanionRosterAdapter).
    $cityFlags=[Reflection.BindingFlags]'Public,NonPublic,Static,Instance,DeclaredOnly'
    $uiUtility=$assembly.GetType('Kingmaker.UI.Common.UIUtility',$false)
    $getGroup=if($null-eq$uiUtility){$null}else{$uiUtility.GetMethod('GetGroup',$cityFlags,$null,[Type[]]@([bool],[bool]),$null)}
    $getGroupToken=if($null-eq$getGroup){0}else{$getGroup.MetadataToken}
    $getGroupReturn=if($null-eq$getGroup){$null}else{$getGroup.ReturnType}
    Assert-Contract ($null-ne$getGroup-and$getGroup.IsStatic-and$getGroupToken-eq0x06004281-and$getGroupReturn.IsGenericType-and
        $getGroupReturn.GetGenericTypeDefinition().FullName-ceq'System.Collections.Generic.List`1'-and
        $getGroupReturn.GetGenericArguments()[0].FullName-ceq'Kingmaker.EntitySystem.Entities.UnitEntityData') `
        ('city roster: UIUtility.GetGroup(bool withRemote, bool withPet) is static, returns List<UnitEntityData>, token '+$getGroupToken.ToString('X8'))
    $groupController=$assembly.GetType('Kingmaker.UI.Group.GroupController',$false)
    $setGroup=if($null-eq$groupController){$null}else{$groupController.GetMethod('SetGroup',$cityFlags,$null,[Type[]]@(),$null)}
    $controllable=$assembly.GetType('Kingmaker.Player',$false).GetMethod('get_ControllableCharacters',$cityFlags)
    Assert-Contract ($getGroupToken-ne0-and(Test-MethodIlContainsToken $setGroup $getGroupToken)) 'city roster: GroupController.SetGroup builds its portraits from UIUtility.GetGroup'
    Assert-Contract ($null-ne$controllable-and(Test-MethodIlContainsToken $getGroup $controllable.MetadataToken)) 'city roster: GetGroup takes pets from Player.ControllableCharacters'
    # Toolbar persistence: native UnitUISettings.GetSlot and CleanupBadSlots empty an ability slot that IsBad reports
    # (its fact removed or inactive), which is why the chosen slot of a temporarily absent control is kept by KMC.
    $uiSettings=$assembly.GetType('Kingmaker.UI.UnitSettings.UnitUISettings',$false)
    $abilitySlotIsBad=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility',$false).GetMethod('IsBad',$cityFlags)
    $baseSlotIsBad=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlot',$false).GetMethod('IsBad',$cityFlags)
    $getSlot=$uiSettings.GetMethod('GetSlot',$cityFlags)
    $cleanupBad=$uiSettings.GetMethod('CleanupBadSlots',$cityFlags)
    Assert-Contract ($null-ne$abilitySlotIsBad-and$null-ne$baseSlotIsBad-and(Test-MethodIlContainsToken $getSlot $baseSlotIsBad.MetadataToken)-and
        (Test-MethodIlContainsToken $cleanupBad $baseSlotIsBad.MetadataToken)) 'toolbar: UnitUISettings.GetSlot and CleanupBadSlots replace slots that IsBad reports'
    # The exact override that decision runs through (KMC brackets the two native operations below rather than IsBad itself).
    $abilityIsBadToken=if($null-eq$abilitySlotIsBad){0}else{$abilitySlotIsBad.MetadataToken}
    Assert-Contract ($null-ne$abilitySlotIsBad-and-not$abilitySlotIsBad.IsStatic-and$abilitySlotIsBad.ReturnType.FullName-ceq'System.Boolean'-and
        $abilitySlotIsBad.GetParameters().Count-eq0-and$abilitySlotIsBad.DeclaringType.FullName-ceq'Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility'-and
        $abilityIsBadToken-eq0x06002F6E) ('toolbar: MechanicActionBarSlotAbility.IsBad is an instance bool override, token '+$abilityIsBadToken.ToString('X8'))
    # KMC brackets the exact CleanupBadSlots (MountedPatchController.NativeCleanupBadSlotsToken): the public slots noted
    # before it and changed after it, other than a rebind to a live fact of the same blueprint, were emptied by native
    # (MountedToolbarLifecycle.BeginNativeSlotOperation / EndNativeSlotOperation).
    $cleanupBadToken=if($null-eq$cleanupBad){0}else{$cleanupBad.MetadataToken}
    Assert-Contract ($null-ne$cleanupBad-and-not$cleanupBad.IsStatic-and$cleanupBad.ReturnType.FullName-ceq'System.Void'-and
        $cleanupBad.GetParameters().Count-eq0-and$cleanupBadToken-eq0x06003004) ('toolbar: UnitUISettings.CleanupBadSlots is an instance void method, token '+$cleanupBadToken.ToString('X8'))
    # KMC also brackets the exact GetSlot(int, UnitEntityData) (MountedPatchController.NativeGetSlotToken), that one slot
    # only; a standalone validity query outside these two operations records nothing.
    $getSlotExact=$uiSettings.GetMethod('GetSlot',$cityFlags,$null,[Type[]]@([int],$assembly.GetType('Kingmaker.EntitySystem.Entities.UnitEntityData',$false)),$null)
    $getSlotToken=if($null-eq$getSlotExact){0}else{$getSlotExact.MetadataToken}
    $emptyCtorForGetSlot=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlotEmpty',$false).GetConstructor([Type[]]@())
    Assert-Contract ($null-ne$getSlotExact-and-not$getSlotExact.IsStatic-and$getSlotExact.ReturnType.FullName-ceq'Kingmaker.UI.UnitSettings.MechanicActionBarSlot'-and
        $getSlotToken-eq0x06002FFE-and$getSlotExact.GetParameters()[0].Name-ceq'index'-and(Test-MethodIlContainsToken $getSlotExact $emptyCtorForGetSlot.MetadataToken)) ('toolbar: UnitUISettings.GetSlot(int index, UnitEntityData) replaces a bad slot with a new empty slot, token '+$getSlotToken.ToString('X8'))
    # What a successful rebind writes (the lifecycle reads a slot that still holds a public binding after the operation as a
    # rebind, never as an emptying): CleanupBadSlots constructs one new MechanicActionBarSlotAbility, stores the fact's data in
    # its Ability field and passes it to SetSlot; its other outcome constructs a MechanicActionBarSlotEmpty for SetSlot.
    function Find-IlTokenPositions([byte[]]$Il,[int]$Opcode,[int]$Token){
        $positions=@();[byte[]]$needle=[BitConverter]::GetBytes($Token)
        for($index=1;$index-le$Il.Length-4;$index++){
            if(($Opcode-lt0-or$Il[$index-1]-eq$Opcode)-and$Il[$index]-eq$needle[0]-and$Il[$index+1]-eq$needle[1]-and$Il[$index+2]-eq$needle[2]-and$Il[$index+3]-eq$needle[3]){$positions+=$index}
        }
        return ,$positions
    }
    $abilitySlotType=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility',$false)
    $abilitySlotCtor=if($null-eq$abilitySlotType){$null}else{$abilitySlotType.GetConstructor([Type[]]@())}
    $abilitySlotField=if($null-eq$abilitySlotType){$null}else{$abilitySlotType.GetField('Ability',$cityFlags)}
    $emptySlotType=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlotEmpty',$false)
    $emptySlotCtor=if($null-eq$emptySlotType){$null}else{$emptySlotType.GetConstructor([Type[]]@())}
    $setSlotMethod=$uiSettings.GetMethod('SetSlot',$cityFlags)
    $cleanupIl=if($null-eq$cleanupBad){[byte[]]@()}else{$cleanupBad.GetMethodBody().GetILAsByteArray()}
    $rebindNew=if($null-eq$abilitySlotCtor){@()}else{Find-IlTokenPositions $cleanupIl 0x73 $abilitySlotCtor.MetadataToken}
    $rebindStore=if($null-eq$abilitySlotField){@()}else{Find-IlTokenPositions $cleanupIl 0x7D $abilitySlotField.MetadataToken}
    $setSlotCalls=if($null-eq$setSlotMethod){@()}else{Find-IlTokenPositions $cleanupIl -1 $setSlotMethod.MetadataToken}
    $emptyNew=if($null-eq$emptySlotCtor){@()}else{Find-IlTokenPositions $cleanupIl 0x73 $emptySlotCtor.MetadataToken}
    $rebindShape=$rebindNew.Count-eq1-and$rebindStore.Count-eq1-and$rebindNew[0]-lt$rebindStore[0]-and
        @($setSlotCalls|Where-Object{$_-gt$rebindStore[0]}).Count-ge1-and$emptyNew.Count-ge1-and$abilitySlotField.FieldType.FullName-ceq'Kingmaker.UnitLogic.Abilities.AbilityData'
    Assert-Contract $rebindShape ('toolbar: CleanupBadSlots rebinds a bad ability slot with a new slot object (newobj MechanicActionBarSlotAbility x'+$rebindNew.Count+
        ', stfld Ability x'+$rebindStore.Count+', SetSlot calls '+$setSlotCalls.Count+', empty-slot newobj x'+$emptyNew.Count+')')
    # What native writes when it empties a slot (MountedToolbarLifecycle counts the outcome of an operation that threw only
    # when the slot holds native's own write, IMountedToolbarHost.IsNativeEmptySlot): GetSlot and CleanupBadSlots bind
    # every empty slot they construct to the unit (stfld MechanicActionBarSlot.Unit within the object initializer that
    # follows the newobj: dup, the unit argument or this.Owner.Unit, stfld).
    $slotUnitField=$assembly.GetType('Kingmaker.UI.UnitSettings.MechanicActionBarSlot',$false).GetField('Unit',$cityFlags)
    function Test-EmptySlotsBoundToUnit($Method){
        if($null-eq$Method-or$null-eq$emptySlotCtor-or$null-eq$slotUnitField){return $false}
        [byte[]]$il=$Method.GetMethodBody().GetILAsByteArray()
        $news=Find-IlTokenPositions $il 0x73 $emptySlotCtor.MetadataToken
        $stores=Find-IlTokenPositions $il 0x7D $slotUnitField.MetadataToken
        if($news.Count-lt1){return $false}
        foreach($at in $news){if(@($stores|Where-Object{$_-gt$at-and$_-lt($at+24)}).Count-lt1){return $false}}
        return $true
    }
    Assert-Contract ((Test-EmptySlotsBoundToUnit $getSlotExact)-and(Test-EmptySlotsBoundToUnit $cleanupBad)) 'toolbar: GetSlot and CleanupBadSlots bind every empty slot they write to the unit'
    # The player's drag-off removal on the action bar writes null, not such an empty slot: ActionBarIndexSlot.EndDrag passes
    # null to TryToSet, which calls UnitUISettings.SetSlot and only then Set, whose GetSlot (a new bracketed native scope,
    # closing any earlier one first) creates the empty slot.
    $indexSlotType=$assembly.GetType('Kingmaker.UI.ActionBar.ActionBarIndexSlot',$false)
    $unitEntityType=$assembly.GetType('Kingmaker.EntitySystem.Entities.UnitEntityData',$false)
    $endDrag=if($null-eq$indexSlotType){$null}else{$indexSlotType.GetMethod('EndDrag',$cityFlags)}
    $tryToSet=if($null-eq$indexSlotType){$null}else{$indexSlotType.GetMethod('TryToSet',$cityFlags)}
    $indexSet=if($null-eq$indexSlotType){$null}else{$indexSlotType.GetMethod('Set',$cityFlags,$null,[Type[]]@($unitEntityType),$null)}
    $removalShape=$false
    if($null-ne$endDrag-and$null-ne$tryToSet-and$null-ne$indexSet-and$null-ne$setSlotMethod-and$null-ne$getSlotExact){
        [byte[]]$endDragIl=$endDrag.GetMethodBody().GetILAsByteArray()
        $tryToSetCalls=Find-IlTokenPositions $endDragIl -1 $tryToSet.MetadataToken
        $nullRemovals=@($tryToSetCalls|Where-Object{[int]$_-ge2-and$endDragIl[[int]$_-2]-eq0x14})
        [byte[]]$tryToSetIl=$tryToSet.GetMethodBody().GetILAsByteArray()
        $setSlotAt=Find-IlTokenPositions $tryToSetIl -1 $setSlotMethod.MetadataToken
        $setAt=Find-IlTokenPositions $tryToSetIl -1 $indexSet.MetadataToken
        $removalShape=$nullRemovals.Count-ge1-and$setSlotAt.Count-eq1-and$setAt.Count-eq1-and$setSlotAt[0]-lt$setAt[0]-and
            (Test-MethodIlContainsToken $indexSet $getSlotExact.MetadataToken)
    }
    Assert-Contract $removalShape 'toolbar: the action bar drag-off removal writes null through SetSlot before GetSlot rebuilds the slot'
    # Round-3 native-operation evidence (MountedToolbarLifecycle.ApplyNativeOperation, NativeMountedControlService
    # .ResolveBarUnit): the bar's owner is UnitUISettings.Owner, the descriptor CleanupBadSlots binds its writes to; the two
    # bracketed methods never nest (CleanupBadSlots does not call GetSlot), so a prefix whose postfix never ran threw;
    # GetSlot can only empty a slot (it constructs no ability slot), so a thrown GetSlot is never credited with a rebind;
    # and GetSlot's unit argument is named 'unit', which the Harmony prefix binds by name.
    $ownerGetter=$uiSettings.GetMethod('get_Owner',$cityFlags)
    $ownerToken=if($null-eq$ownerGetter){0}else{$ownerGetter.MetadataToken}
    Assert-Contract ($null-ne$ownerGetter-and-not$ownerGetter.IsStatic-and$ownerGetter.ReturnType.FullName-ceq'Kingmaker.UnitLogic.UnitDescriptor'-and
        $ownerToken-eq0x06002FE9-and$null-ne$assembly.GetType('Kingmaker.UnitLogic.UnitDescriptor',$false).GetMethod('get_Unit',$cityFlags)) ('toolbar: UnitUISettings.Owner is the bar owner''s UnitDescriptor (with Unit), token '+$ownerToken.ToString('X8'))
    Assert-Contract ($ownerToken-ne0-and(Test-MethodIlContainsToken $cleanupBad $ownerToken)-and-not(Test-MethodIlContainsToken $cleanupBad $getSlotToken)) 'toolbar: CleanupBadSlots binds through UnitUISettings.Owner and never calls GetSlot (the bracketed operations do not nest)'
    Assert-Contract ($null-ne$abilitySlotCtor-and-not(Test-MethodIlContainsToken $getSlotExact $abilitySlotCtor.MetadataToken)) 'toolbar: GetSlot constructs no MechanicActionBarSlotAbility (it can only empty a bad slot)'
    # CleanupBadSlots writes only through its own calls of the non-virtual UnitUISettings.SetSlot, exactly three, each a
    # plain call (MountedPatchController.NativeCleanupSetSlotCalls): KMC's transpiler redirects those call sites to record
    # each write as it completes, the evidence a cleanup that throws is settled from.
    $setSlotPlainCalls=if($null-eq$setSlotMethod){@()}else{Find-IlTokenPositions $cleanupIl 0x28 $setSlotMethod.MetadataToken}
    Assert-Contract ($null-ne$setSlotMethod-and-not$setSlotMethod.IsVirtual-and-not$setSlotMethod.IsStatic-and$setSlotPlainCalls.Count-eq3-and$setSlotCalls.Count-eq3) ('toolbar: CleanupBadSlots writes through exactly 3 plain calls of the non-virtual SetSlot (call x'+$setSlotPlainCalls.Count+', any x'+$setSlotCalls.Count+')')
    # KMC's SetSlot prefix (MountedPatchController.NativeSetSlotToken) observes every bar write before it lands: the exact
    # instance SetSlot(MechanicActionBarSlot slot, int index) the action bar UI's TryToSet and CleanupBadSlots write through.
    $setSlotShape=if($null-eq$setSlotMethod){'(missing)'}else{(@($setSlotMethod.GetParameters()|ForEach-Object{$_.ParameterType.FullName+' '+$_.Name})-join', ')}
    Assert-Contract ($null-ne$setSlotMethod-and$setSlotMethod.MetadataToken-eq0x06002FFF-and$setSlotMethod.ReturnType.FullName-ceq'System.Void'-and
        $setSlotShape-ceq'Kingmaker.UI.UnitSettings.MechanicActionBarSlot slot, System.Int32 index'-and(Test-MethodIlContainsToken $tryToSet $setSlotMethod.MetadataToken)) ('toolbar: UnitUISettings.SetSlot('+$setSlotShape+') token 06002FFF is the write TryToSet uses')
    $getSlotParameters=if($null-eq$getSlotExact){@()}else{@($getSlotExact.GetParameters())}
    Assert-Contract ($getSlotParameters.Count-eq2-and$getSlotParameters[0].Name-ceq'index'-and$getSlotParameters[1].Name-ceq'unit') 'toolbar: GetSlot''s parameters are named index and unit'
    # The product's Harmony forwarders (MountedPatchController.PatchMethods), read from the built product: Harmony 1.2 binds
    # prefix parameters by the native names, and each prefix hands its own operation to its own postfix through __state.
    if($null-ne$ummProduct){
        $patchMethods=$ummProduct.GetType('KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods',$false)
        function Get-ForwarderShape([string]$Name){
            $method=if($null-eq$patchMethods){$null}else{$patchMethods.GetMethod($Name,[Reflection.BindingFlags]'NonPublic,Public,Static')}
            if($null-eq$method){return '(missing)'}
            return (@($method.GetParameters()|ForEach-Object{$_.ParameterType.FullName+' '+$_.Name+$(if($_.IsOut){' out'}else{''})})-join', ')
        }
        $slotRead=Get-ForwarderShape 'SlotReadPrefix'; $cleanupPrefix=Get-ForwarderShape 'BadSlotCleanupPrefix'; $postfix=Get-ForwarderShape 'BadSlotCleanupPostfix'
        Assert-Contract ($slotRead-ceq'Kingmaker.UI.UnitSettings.UnitUISettings __instance, System.Int32 index, Kingmaker.EntitySystem.Entities.UnitEntityData unit, System.Object& __state out') ('toolbar: the GetSlot prefix binds __instance, index, unit and out __state: '+$slotRead)
        Assert-Contract ($cleanupPrefix-ceq'Kingmaker.UI.UnitSettings.UnitUISettings __instance, System.Object& __state out') ('toolbar: the CleanupBadSlots prefix binds __instance and out __state: '+$cleanupPrefix)
        Assert-Contract ($postfix-ceq'System.Object __state') ('toolbar: the shared postfix receives only its own prefix''s __state: '+$postfix)
        $writePrefix=Get-ForwarderShape 'SlotWritePrefix'
        Assert-Contract ($writePrefix-ceq'Kingmaker.UI.UnitSettings.UnitUISettings __instance') ('toolbar: the SetSlot prefix binds only __instance: '+$writePrefix)
        $cleanupHook=Get-ForwarderShape 'NativeCleanupSetSlot'
        Assert-Contract ($cleanupHook-ceq'Kingmaker.UI.UnitSettings.UnitUISettings settings, Kingmaker.UI.UnitSettings.MechanicActionBarSlot slot, System.Int32 index') ('toolbar: the redirected cleanup write takes SetSlot''s instance and arguments in stack order: '+$cleanupHook)
        # Its Harmony12 types resolve against the installed loader's 0Harmony12 (preloaded reflection-only once).
        if(-not@([AppDomain]::CurrentDomain.ReflectionOnlyGetAssemblies()|Where-Object{$_.GetName().Name-ceq'0Harmony12'}).Count){
            [void][Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $managed 'UnityModManager\0Harmony12.dll'))
        }
        $cleanupTranspiler=if($null-eq$patchMethods){$null}else{$patchMethods.GetMethod('BadSlotCleanupWritesTranspiler',[Reflection.BindingFlags]'NonPublic,Public,Static')}
        $transpilerShape=if($null-eq$cleanupTranspiler){'(missing)'}else{$cleanupTranspiler.ReturnType.Name+' ('+(@($cleanupTranspiler.GetParameters()|ForEach-Object{$_.ParameterType.Name+'['+$_.ParameterType.GetGenericArguments()[0].FullName+'] '+$_.Name})-join', ')+')'}
        Assert-Contract ($transpilerShape-ceq'IEnumerable`1 (IEnumerable`1[Harmony12.CodeInstruction] instructions)') ('toolbar: the product''s CleanupBadSlots write transpiler maps the Harmony12 instruction stream: '+$transpilerShape)
    }else{Write-Host "UNASSESSED $Target toolbar Harmony forwarder shapes: no $Configuration build of the product"}
}else{
    Assert-Contract ((Get-FileHash -Algorithm SHA256 -LiteralPath $assemblyPath).Hash.ToLowerInvariant()-ceq'2cb7160b7154d4ffacc77b9c51b1eb26199e1294300f04fdfc073367b2ef8953') 'Assembly-CSharp SHA-256'
    Assert-Contract ($assembly.ManifestModule.ModuleVersionId.ToString()-ceq'90a9869c-2792-4c7b-bfb7-5a8b33da7c82') 'Assembly-CSharp MVID'
    foreach($name in @('Kingmaker.UnitLogic.Parts.UnitPartRider','Kingmaker.UnitLogic.Parts.UnitPartSaddled','Kingmaker.Controllers.Units.SaddledUnitController')){Assert-Contract ($null-ne$assembly.GetType($name,$false)) "mounted type present: $name"}
    $checks=@(

        @('Kingmaker.UnitLogic.Parts.UnitPartRider',0x0600C263,'Mount'),@('Kingmaker.UnitLogic.Parts.UnitPartRider',0x0600C264,'Dismount'),
        @('TurnBased.Controllers.CombatController',0x06000E88,'ChooseNextUnit'),@('TurnBased.Controllers.CombatController',0x06000E91,'StartTurn'),
        @('TurnBased.Controllers.TurnController',0x06000F08,'Start'),@('TurnBased.Controllers.TurnController',0x06000F22,'IsAllActed'),
        @('TurnBased.Controllers.TurnController',0x06000F33,'HandleUnitCommandDidStart'),@('TurnBased.Controllers.TurnController',0x06000F34,'HandleUnitCommandDidEnd'),
        @('Kingmaker.Controllers.Units.SaddledUnitController',0x0600AB05,'TickDelegateMountToRider'),@('Kingmaker.Controllers.Units.SaddledUnitController',0x0600AB06,'TickDelegateRiderToMount'),
        @('Kingmaker.Controllers.Units.UnitMoveController',0x0600ABAA,'TickUnit'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600CA6B,'AddRiderCommand'),@('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600CA6C,'AddMountCommand'),
        @('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600CA7E,'TickApproaching'),@('Kingmaker.UnitLogic.Commands.Base.UnitCommand',0x0600CA86,'Interrupt'),
        @('Kingmaker.UnitLogic.Commands.UnitCommands',0x0600C935,'FixTargetIfTargetOnMount'),
        @('Kingmaker.EntitySystem.Entities.UnitEntityData',0x0600A123,'IsCurrentUnit'),
        @('Kingmaker.UI.MVVM._VM.ActionBar.ActionBarVM',0x06005ADD,'UpdateSelection'))
    foreach($check in $checks){$member=@(Find-Token $check[0] $check[1]);$matches=$member.Count -eq 1;if($matches){$matches=[string]$member[0].Name -ceq [string]$check[2]};Assert-Contract $matches "token $($check[1].ToString('X8')) $($check[0]).$($check[2])"}
    $turnType=$assembly.GetType('TurnBased.Controllers.TurnController',$false)
    $turnFields=if($null-eq$turnType){@()}else{@($turnType.GetFields([Reflection.BindingFlags]'Public,NonPublic,Instance,DeclaredOnly'))}
    Assert-Contract (@('m_Rider','m_Mount','m_RiderCommands','m_MountCommands','m_RiderCombatState','m_MountCombatState','m_RiderCooldown','m_MountCooldown','m_RiderMovementStats','m_MountMovementStats','m_RiderActionState','m_MountActionState' | Where-Object {$name=$_;@($turnFields|Where-Object Name -ceq $name).Count-ne1}).Count-eq0) `
        'TurnController retains distinct rider and mount command combat cooldown movement and action ledgers'
}
if($Target-eq'Kingmaker'){
    # Four separate statements about the loader. None stands in for another.
    Write-Host ('UMM DECLARED MINIMUM '+(Get-KmcUmmDeclaredMinimum $repoRoot)+' (Info.json ManagerVersion; a support declaration, not assessed by inspecting another version)')
    Write-Host ('UMM REFERENCE '+$ummIdentity.path+' version '+$ummIdentity.version)
    Write-Host ('UMM IDENTITY '+$(if($ummIdentityOk){'PASS'}else{'FAIL'})+' profile '+$(if($null-eq$ummSelected.profile){'<none matches>'}else{$ummSelected.profile.id})+' ('+$ummSelected.selection+')')
    Write-Host ('UMM API '+$(if($ummApiOk){'PASS'}else{'FAIL'})+' reference '+$ummIdentity.version+$(if(-not$ummSweepRan){' for the explicit binding surface only; the compiled product''s own references are UNASSESSED'}else{''}))
    Write-Host 'UMM NATIVE EXECUTION not run by this check'
}
Write-Host "TOTAL PASS=$passes FAIL=$($failures.Count)"
if($failures.Count-ne0){exit 1}
