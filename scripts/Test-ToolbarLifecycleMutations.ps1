[CmdletBinding()]
param()
# Production mutation check of the toolbar lifecycle and its adapter wiring
# (docs/MOUNTED-COMBAT-CITY-AND-PRONE-MISSION-WITH-TOOLBAR-REPAIR-ADDENDUM.md section E; review R1-F14). Two campaigns, each
# copied into a fresh temp directory and compiled there (the worktree is never written):
# - lifecycle: the production component (src/.../Domain/MountedToolbarLifecycle.cs, MountedControlPlacementIntent.cs) with
#   its behavioural tests (tests/MountedControlPlacementIntentTests.cs, tests/TestRunner.cs) and a generated entry point;
# - wiring: the actual adapter file src/.../Integration/NativeMountedControlService.Toolbar.cs with the same component and
#   tests/Chunk7Diagnostics/ToolbarAdapterWiringFixture.cs (labeled Kingmaker facades and the service's main-file members),
#   driving the service's own entry points.
# Each unmutated copy must pass every check. Each mutation then edits ONE production line in the temp copy, recompiles,
# reruns and must make every named check fail. Classes: pre-cleanup observation skipped; a required actor omitted from a
# sanitation or observation sweep; outgoing-world lifetime mishandled (abandon, replacement, unfenced disposal, a missing
# player during a load); a player edit confused with native invalidation; a disconnected adapter boundary or roster input.
# Round 3 (review of 6251885) adds one mutation per repaired boundary: capture authority and preparation (M5, W6), the
# public-binding predicate (W7), per-invocation native operations and their method-specific evidence (M6), deferred
# archive selection and alias provenance (M7), retirement of an unreadable bar (M8), and the bar owner (W8, W9). The
# Pro review of 74fa9931 adds recorded native cleanup writes (M6e, W10), the observed fallback against an occupied
# archived slot (M7c) and the provenance of an unread retirement (M8b, M8c). The second Pro review adds the pin before a
# write reaches a never-read bar (M8d, W11), the retirement carried through a native replacement (M8e) and the chosen
# identity after a native rebind (M8f). The third Pro review adds the pin's authority (M8g).
# Not native evidence.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
$framework='C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.7'
$lifecycle='src/KingmakerMountedCombat/Domain/MountedToolbarLifecycle.cs'
$intent='src/KingmakerMountedCombat/Domain/MountedControlPlacementIntent.cs'
$adapter='src/KingmakerMountedCombat/Integration/NativeMountedControlService.Toolbar.cs'
$domain=@($lifecycle,$intent,'src/KingmakerMountedCombat/Domain/MountedControlSlotPolicy.cs','src/KingmakerMountedCombat/Domain/NativeMountedControl.cs')
$all=@($domain+@($adapter,'src/KingmakerMountedCombat/Domain/CleanupTrigger.cs','tests/MountedControlPlacementIntentTests.cs','tests/TestRunner.cs',
    'tests/Chunk7Diagnostics/ToolbarAdapterWiringFixture.cs'))
$root=Join-Path ([IO.Path]::GetTempPath()) ('kmc-toolbar-mutations-'+[Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
$original=@{}
foreach($path in $all){
    $full=Join-Path $repo $path
    if(-not(Test-Path -LiteralPath $full -PathType Leaf)){throw "Mutation input is missing: $path"}
    $original[$path]=[IO.File]::ReadAllText($full).Replace("`r`n","`n")
    Write-Output ('INPUT '+$path+' sha256='+(Get-FileHash -Algorithm SHA256 -LiteralPath $full).Hash.ToLowerInvariant())
}
$main=@'
namespace KingmakerMountedCombat.Tests
{
    internal static class ToolbarMutationMain
    {
        public static int Main()
        {
            var runner = new TestRunner();
            MountedControlPlacementIntentTests.Register(runner);
            return runner.Complete();
        }
    }
}
'@
$campaigns=@(
    @{Name='lifecycle';Prefix='FAIL toolbar: ';Minimum=30;Entry=$main
      Sources=@($domain+@('tests/MountedControlPlacementIntentTests.cs','tests/TestRunner.cs'))},
    @{Name='wiring';Prefix='FAIL wiring: ';Minimum=5;Entry=$null
      Sources=@($domain+@($adapter,'src/KingmakerMountedCombat/Domain/CleanupTrigger.cs','tests/Chunk7Diagnostics/ToolbarAdapterWiringFixture.cs'))}
)

# Every variant has its own directory, compiler process and test process and shares nothing with another, so several run at
# the same time; the verdicts below are read in the declared order.
$variant={
    param([hashtable]$Campaign,[string]$Label,[hashtable]$Texts,[string]$root,[string]$compiler,[string]$framework)
    $ErrorActionPreference='Stop'
    Set-StrictMode -Version Latest
    $dir=Join-Path $root ($Campaign.Name+'-'+$Label);[void][IO.Directory]::CreateDirectory($dir)
    $files=@()
    foreach($path in $Campaign.Sources){$target=Join-Path $dir ([IO.Path]::GetFileName($path));[IO.File]::WriteAllText($target,$Texts[$path],[Text.UTF8Encoding]::new($false));$files+=$target}
    if($null-ne$Campaign.Entry){$entry=Join-Path $dir 'ToolbarMutationMain.cs';[IO.File]::WriteAllText($entry,$Campaign.Entry,[Text.UTF8Encoding]::new($false));$files+=$entry}
    $exe=Join-Path $dir 'ToolbarMutation.exe'
    $references=@('mscorlib.dll','System.dll','System.Core.dll'|ForEach-Object{'/reference:'+(Join-Path $framework $_)})
    $compile=@(& $compiler /noconfig /nologo /target:exe /langversion:7.3 /nostdlib+ /warnaserror+ ('/out:'+$exe) @references @files 2>&1)
    if($LASTEXITCODE-ne0){throw ($Campaign.Name+' '+$Label+' did not compile: '+($compile-join' | '))}
    $output=@(& $exe 2>&1);$exit=$LASTEXITCODE
    $failed=@($output|ForEach-Object{[string]$_}|Where-Object{$_-cmatch'^FAIL '})
    $passed=@($output|ForEach-Object{[string]$_}|Where-Object{$_-cmatch'^PASS '})
    [pscustomobject]@{Exit=$exit;Failed=$failed;Passed=$passed.Count;Output=$output}
}
$pool=[RunspaceFactory]::CreateRunspacePool(1,[Math]::Max(1,[Math]::Min(8,[int][Math]::Floor([Environment]::ProcessorCount/2))));$pool.Open()
$shells=New-Object 'System.Collections.Generic.List[object]'
function Start-Variant([hashtable]$Campaign,[string]$Label,[hashtable]$Texts){
    $shell=[PowerShell]::Create();$shell.RunspacePool=$pool;$shells.Add($shell)
    [void]$shell.AddScript($variant).AddArgument($Campaign).AddArgument($Label).AddArgument($Texts).AddArgument($root).AddArgument($compiler).AddArgument($framework)
    [pscustomobject]@{Shell=$shell;Pending=$shell.BeginInvoke()}
}
function Complete-Variant($Started){
    $result=@($Started.Shell.EndInvoke($Started.Pending))
    if($result.Count-ne1){throw 'A variant returned no single result.'}
    $result[0]
}

# Campaign; name; file; exact production text (must occur once); its replacement; checks that must fail.
$mutations=@(
    @{Campaign='lifecycle';Name='M1a pre-cleanup observation skipped at a sweep boundary (area unload, save scope)';File=$lifecycle
      Needle="            foreach (var unit in owners) Observe(unit);`n";Replace="            // mutation: no observation before the sweep`n"
      Expect=@('D1 a move or removal right before')},
    @{Campaign='lifecycle';Name='M1b pre-cleanup observation skipped before a native write is applied';File=$lifecycle
      Needle="            Observe(unit, operation.View);`n"
      Replace="            // mutation: no observation before the native write`n"
      Expect=@('D6 native invalidation returns the control once','AC-R22-F3')},
    @{Campaign='lifecycle';Name='M2a persistent pets omitted from the sanitation sweep';File=$lifecycle
      Needle="            foreach (var owner in result.ToArray()) AddUnique(result, host.PersistentPet(owner));`n";Replace="            // mutation: pets omitted`n"
      Expect=@('AC-R26-F4','review R1-F5')},
    @{Campaign='lifecycle';Name='M2b reserve owners omitted from the observation (placement) sweep';File=$lifecycle
      Needle="            foreach (var unit in reserve) AddUnique(result, unit);`n            return result;`n        }`n`n        // Sanitation coverage"
      Replace="            return result;`n        }`n`n        // Sanitation coverage"
      Expect=@('reserve bars of older saves','AC-R22-F3')},
    @{Campaign='lifecycle';Name='M3a an abandoned load releases the outgoing world''s records';File=$lifecycle
      Needle="            loadOwner = null;`n            SyncWorld();`n";Replace="            loadOwner = null;`n            records = null;`n            SyncWorld();`n"
      Expect=@('D4/D5 an abandoned load','AC-R26-F1','AC-R26-F2')},
    @{Campaign='lifecycle';Name='M3b a replaced world keeps the outgoing world''s records';File=$lifecycle
      Needle="            if (records != null && records.BelongsTo(world)) return;`n";Replace="            if (records != null) return;`n"
      Expect=@('AC-R26-F2')},
    @{Campaign='lifecycle';Name='M3c an unfenced disposal (main menu) keeps the records';File=$lifecycle
      Needle="                if (loadOwner == null) ReleaseRecords();`n";Replace="                // mutation: nothing released without a world`n"
      Expect=@('AC-R26-F2','disable, disabled saves and world changes')},
    @{Campaign='lifecycle';Name='M3d a missing player during an open load is treated as disposal';File=$lifecycle
      Needle="            if (host.CurrentWorld == null && loadOwner != null) return;`n";Replace="            // mutation: no hold while the load is open`n"
      Expect=@('review R1-F2')},
    @{Campaign='lifecycle';Name='M3e a thrown native write is dropped at a missing player during an open load';File=$lifecycle
      Needle="            if (host.CurrentWorld == null && loadOwner != null) return;  // held through the open load's missing player`n";Replace="            // mutation: no hold for the open load`n"
      Expect=@('review R2-F4')},
    @{Campaign='lifecycle';Name='M2c a former instance in pair custody authors its actor''s arrangement';File=$lifecycle
      Needle="            if (!Authors(unit, riders, reserve))`n";Replace="            if (!Authors(unit, riders, reserve) && unit == null)`n"
      Expect=@('review R1-F10')},
    @{Campaign='lifecycle';Name='M4a a player removal after an aborted native operation is read as native emptying';File=$lifecycle
      Needle="                else if (operation.SingleSlot) { if (!bound && host.IsNativeEmptySlot(unit, entry.Index)) emptied.Add(entry.Index); }`n"
      Replace="                else if (operation.SingleSlot) { if (!bound) emptied.Add(entry.Index); }`n"
      Expect=@('D6 native operations that throw')},
    @{Campaign='lifecycle';Name='M4b a native emptying is read as the player''s removal (no pending slot)';File=$lifecycle
      Needle="                    else if (!arrangement.Pending) { arrangement.Pending = true; NativeInvalidationCount++; }`n"
      Replace="                    else if (!arrangement.Pending) { NativeInvalidationCount++; }`n"
      Expect=@('D6 native invalidation returns the control once','AC-R22-F3','a save header during an interruption')},
    @{Campaign='lifecycle';Name='M4c a player removal is kept as if native had emptied the slot';File=$intent
      Needle="            else if (!arrangement.Pending) arrangement.Slot = OffBar;`n";Replace="            else if (!arrangement.Pending) arrangement.Pending = true;`n"
      Expect=@('a deliberate removal survives','D6 native invalidation returns the control once')},
    @{Campaign='wiring';Name='W1 the service stops forwarding the save scope to the lifecycle';File=$adapter
      Needle="            toolbar.BeginSave();`n";Replace="            // mutation: save scope not forwarded`n"
      Expect=@('a remote owner in pair custody')},
    @{Campaign='wiring';Name='W2 the roster adapter omits the detached roster';File=$adapter
      Needle="                ReadList(read, current?.DetachedPartyCharacters);`n";Replace="                ReadList(read, null);`n"
      Expect=@('a remote owner in pair custody')},
    @{Campaign='wiring';Name='W3 the native slot prefix stops forwarding to the lifecycle';File=$adapter
      Needle="            return toolbar.BeginNativeSlotOperation(owner, slotIndex);`n";Replace="            return null; // mutation: native prefix not forwarded`n"
      Expect=@('native GetSlot through the service brackets')},
    @{Campaign='wiring';Name='W4 the host returns no persistent pet';File=$adapter
      Needle="                return pet?.Descriptor != null && pet.Descriptor.IsPet && ReferenceEquals(pet.Descriptor.Master.Value, owner) ? pet : null;`n"
      Replace="                return pet?.Descriptor != null && pet.Descriptor.IsPet && pet.Descriptor.Master.Value == null ? pet : null;`n"
      Expect=@('a remote owner in pair custody')},
    @{Campaign='wiring';Name='W5 the host reports no reserve or detached owners';File=$adapter
      Needle="public IList<UnitEntityData> ReserveOwners() => service.toolbarRoster.Reserve;"
      Replace="public IList<UnitEntityData> ReserveOwners() => new List<UnitEntityData>();"
      Expect=@('a remote owner in pair custody')},
    # Round-3 repairs (review of 6251885): each mutation disconnects one repaired boundary.
    @{Campaign='lifecycle';Name='M5a an in-world capture takes rows from a non-authoring former instance (R1-F10)';File=$lifecycle
      Needle="                    if (unit != null && !host.IsPet(unit) && Authors(unit, riders, reserve)) CaptureLiveRows(unit, rows, written);`n"
      Replace="                    if (unit != null && !host.IsPet(unit)) CaptureLiveRows(unit, rows, written);`n"
      Expect=@('review R1-F10 (round 3)')},
    @{Campaign='lifecycle';Name='M5b a capture writes rows from cached arrangements without preparing (R1-F10, R3-F1)';File=$lifecycle
      Needle="            if (prepared)`n                foreach (var unit in PlacementUnits(riders)) Observe(unit);`n";Replace="            // mutation: no capture preparation`n"
      Expect=@('review R1-F10 (round 3)')},
    @{Campaign='lifecycle';Name='M6a a postfix that opened nothing consumes the held thrown write (R2-F4)';File=$lifecycle
      Needle="            if (operation == null || !ReferenceEquals(operation, openOperation)) return;`n"
      Replace="            if (operation == null || !ReferenceEquals(operation, openOperation)) { thrownOperations.Clear(); return; }`n"
      Expect=@('review R2-F4 (round 3)')},
    @{Campaign='lifecycle';Name='M6b a thrown GetSlot is credited with a rebind it cannot write (R2-F5)';File=$lifecycle
      Needle="                else if (operation.SingleSlot) { if (!bound && host.IsNativeEmptySlot(unit, entry.Index)) emptied.Add(entry.Index); }`n"
      Replace="                else if (operation.SingleSlot) { if (bound) rebound[entry.Index] = identity; else if (host.IsNativeEmptySlot(unit, entry.Index)) emptied.Add(entry.Index); }`n"
      Expect=@('review R2-F5 (round 3)')},
    @{Campaign='lifecycle';Name='M6c a thrown cleanup is settled from slot contents, not from its recorded writes (R2-F5)';File=$lifecycle
      Needle="                else if (operation.Writes.TryGetValue(entry.Index, out written) && ReferenceEquals(written, identity))`n"
      Replace="                else if (!operation.Writes.TryGetValue(-1, out written) && (bound ? host.HoldsLiveBinding(unit, entry.Index) : host.IsNativeEmptySlot(unit, entry.Index)))`n"
      Expect=@('review R2-F5 (round 3)')},
    @{Campaign='lifecycle';Name='M6d a thrown operation is read against the occupancy at settlement (R2-F5)';File=$lifecycle
      Needle="            return view.Occupied.Contains(index) ? MountedToolbarSlot.Ordinary : MountedToolbarSlot.Empty;`n"
      Replace="            return IsPublic(host.ReadSlot(unit, index)) ? MountedToolbarSlot.Empty : host.ReadSlot(unit, index);`n"
      Expect=@('review R2-F5 (round 3)')},
    @{Campaign='lifecycle';Name='M7a a fresh load chooses among its rows while the bar is unreadable (R2-F1)';File=$lifecycle
      Needle="                var unreadable = loadedWorld && publicRows.Count > 1 && (unit == null || host.SlotCount(unit) == 0);`n"
      Replace="                var unreadable = loadedWorld && publicRows.Count > 1 && unit == null;`n"
      Expect=@('review R2-F1 (round 3)')},
    @{Campaign='lifecycle';Name='M7b a leftover alias read before seeding overrides the archive (R2-F2)';File=$lifecycle
      Needle="                    if (loadedWorld && existing.ObservedBeforeRows && existing.ChoiceIsAlias)`n"
      Replace="                    if (loadedWorld && existing.ObservedBeforeRows && existing.ChoiceIsAlias && unit == null)`n"
      Expect=@('review R2-F2 (round 3)')},
    @{Campaign='lifecycle';Name='M8a a bar unreadable at retirement is not sanitized when it returns (R2-F3)';File=$lifecycle
      Needle="            if (retiredUnread) ClearPredating(unit, predating);`n";Replace="            // mutation: no sanitation of a bar retired unread`n"
      Expect=@('review R2-F3 (round 3)')},
    # Pro review of 74fa9931.
    @{Campaign='lifecycle';Name='M6e a cleanup''s own writes are not recorded (R2-F5)';File=$lifecycle
      Needle="            operation.Writes[index] = host.SlotIdentity(unit, index);`n";Replace="            // mutation: native writes not recorded`n"
      Expect=@('review R2-F5 (round 3)')},
    @{Campaign='lifecycle';Name='M7c an occupied archived slot displaces the fallback a native read established (R2-F2)';File=$lifecycle
      Needle="            if (slot >= 0 && alias >= 0 && !Restorable(unit, null, slot)) return;`n";Replace="            // mutation: the archive always displaces the observed fallback`n"
      Expect=@('review R2-F2 (round 3)')},
    @{Campaign='lifecycle';Name='M8b a native view of a bar retired unread is read as a placement (R2-F3)';File=$lifecycle
      Needle="                    if (retiredUnread && MountedControlPlacementIntent.Predates(predating, index, binding.Identity)) continue;`n";Replace="                    // mutation: predating bindings read`n"
      Expect=@('review R2-F3 (round 3)')},
    @{Campaign='lifecycle';Name='M8c an unread retirement treats every later binding as predating it (R2-F3)';File=$lifecycle
      Needle="                    records.MarkRetiredUnread(id, known != null && known.Observed ? known.KnownBindings() : null);`n"
      Replace="                    records.MarkRetiredUnread(id, null);`n"
      Expect=@('review R2-F3 (round 3)')},
    # Second Pro review (of 203a1377).
    @{Campaign='lifecycle';Name='M8d a write reaching a never-read retired bar is not preceded by pinning what predates it (R2-F3)';File=$lifecycle
      Needle="            if (!Enabled || records == null || unit == null || !records.BelongsTo(host.CurrentWorld)) return;`n            PinUnreadRetirement(unit);`n"
      Replace="            if (!Enabled || records == null || unit == null || !records.BelongsTo(host.CurrentWorld)) return;`n            // mutation: no pin before the write`n"
      Expect=@('review R2-F3 (round 3)')},
    @{Campaign='lifecycle';Name='M8e a native replacement of a predating binding does not inherit the retirement (R2-F3)';File=$lifecycle
      Needle="                if (rebound.TryGetValue(entry.Index, out replaced)) records.CarryRetiredUnread(actor, entry.Index, entry.Identity, replaced);`n"
      Replace="                if (rebound.TryGetValue(entry.Index, out replaced) && replaced == null) records.CarryRetiredUnread(actor, entry.Index, entry.Identity, replaced);`n"
      Expect=@('review R2-F3 (round 3)')},
    @{Campaign='lifecycle';Name='M8f a native rebind of the chosen binding leaves its identity stale (R2-F3)';File=$lifecycle
      Needle="                    if (wasRebound) { arrangement.Pending = false; arrangement.RecordChoice(replacement); }`n"
      Replace="                    if (wasRebound) { arrangement.Pending = false; }`n"
      Expect=@('review R2-F3 (round 3)')},
    # Third Pro review (of 241eb24d).
    @{Campaign='lifecycle';Name='M8g a former instance may pin the current rider''s unread retirement (R6-F1)';File=$lifecycle
      Needle="            if (records == null || !records.RetiredUnreadUnknown(id) || !PinAuthority(unit)) return;`n"
      Replace="            if (records == null || !records.RetiredUnreadUnknown(id)) return;`n"
      Expect=@('review R6-F1')},
    @{Campaign='wiring';Name='W11 the SetSlot prefix''s observation is not forwarded to the lifecycle (R2-F3)';File=$adapter
      Needle="            toolbar.BeforeSlotWrite(ResolveBarUnit(settings, null));`n";Replace="            // mutation: SetSlot observation not forwarded`n"
      Expect=@('review R2-F3 (second Pro review)')},
    @{Campaign='wiring';Name='W10 a cleanup write reported by the redirected SetSlot call site is not forwarded (R2-F5)';File=$adapter
      Needle="            toolbar.RecordNativeSlotWrite(owner, index);`n";Replace="            // mutation: native cleanup write not forwarded`n"
      Expect=@('review R2-F5 (Pro review')},
    @{Campaign='wiring';Name='W6 other managed rows come from every candidate, not the authoring units (R1-F10)';File=$adapter
      Needle="            CaptureOtherLiveSlots(result, legacySchema, authors);`n";Replace="            CaptureOtherLiveSlots(result, legacySchema, CollectCurrentCandidateUnits());`n"
      Expect=@('review R1-F10 a former rider object')},
    @{Campaign='wiring';Name='W7 the host''s public-binding predicate accepts any callable KMC command (R3-F1)';File=$adapter
      Needle="                return MountedControlSlotPolicy.IsPublicControlKind(kind) && service.IsCallableLiveBinding(unit, slot, kind);`n"
      Replace="                return service.IsCallableLiveBinding(unit, slot, kind);`n"
      Expect=@('review R3-F1')},
    @{Campaign='wiring';Name='W8 the bar owner is derived from a slot''s contents (R3-F2)';File=$adapter
      Needle="            var owner = settings.Owner?.Unit;`n"
      Replace="            var owner = settings.Slots.OfType<MechanicActionBarSlotAbility>().FirstOrDefault(slot => slot.Ability != null)?.Unit;`n"
      Expect=@('review R3-F2')},
    @{Campaign='wiring';Name='W9 native GetSlot''s unit argument is ignored (R3-F2)';File=$adapter
      Needle="            if (unit != null && ReferenceEquals(unit.UISettings, settings)) return unit;`n";Replace="            // mutation: unit argument ignored`n"
      Expect=@('review R3-F2')},
    # Lower overhead: what a settled update no longer rebuilds must still notice every change of the same size.
    @{Campaign='lifecycle';Name='M9a a copy replaced by another slot object at the same index passes as settled';File=$lifecycle
      Needle="                if (!arrangement.IsCopyObject(index, host.SlotIdentity(unit, index))) return false;`n"
      Replace="                if (!arrangement.Copies.ContainsKey(index)) return false;`n"
      Expect=@('a settled bar keeps its records')},
    @{Campaign='lifecycle';Name='M9b a replaced slot object at the chosen slot passes as settled';File=$lifecycle
      Needle="                    arrangement.IsChoiceObject(host.SlotIdentity(unit, arrangement.Slot));`n"
      Replace="                    arrangement.ChoiceIdentity != null;`n"
      Expect=@('a settled bar keeps its records')},
    @{Campaign='lifecycle';Name='M9c a filled pending slot passes as settled';File=$lifecycle
      Needle="                (arrangement.Pending ? arrangement.Slot >= 0 && choice == MountedToolbarSlot.Empty : "
      Replace="                (arrangement.Pending ? arrangement.Slot >= 0 : "
      Expect=@('a settled pending slot')},
    @{Campaign='lifecycle';Name='M9d a recorded reference is pointed at the new slot object';File=$intent
      Needle="                else if (!IsChoiceObject(identity)) ChoiceIdentity = new WeakReference(identity);`n"
      Replace="                else if (ChoiceIdentity == null) ChoiceIdentity = new WeakReference(identity); else ChoiceIdentity.Target = identity;`n"
      Expect=@('a settled bar keeps its records')},
    @{Campaign='wiring';Name='W12 the roster view compares only how many references it read';File=$adapter
      Needle="                    if (!ReferenceEquals(one[index], other[index])) return false;`n";Replace="                    if (ReferenceEquals(one[index], Separator) != ReferenceEquals(other[index], Separator)) return false;`n"
      Expect=@('the roster view equals a fresh reading')},
    @{Campaign='wiring';Name='W13 a duplicate or inactive control fact passes as settled';File=$adapter
      Needle="                    if ((present & bit) != 0 || !fact.Active) return false;`n";Replace="                    // mutation: any fact will do`n"
      Expect=@('a duplicate, inactive, missing or unwanted control fact')},
    @{Campaign='wiring';Name='W14 a missing control fact passes as settled';File=$adapter
      Needle="ShouldLease(unit, ResolveKind(control)) != ((present & (1 << at)) != 0)";Replace="!ShouldLease(unit, ResolveKind(control)) && (present & (1 << at)) != 0"
      Expect=@('a duplicate, inactive, missing or unwanted control fact')},
    @{Campaign='wiring';Name='W16 the roster view is kept while the service is off';File=$adapter
      Needle="                service.enabled && !service.disposed && !service.areaSuspended;`n";Replace="                true;`n"
      Expect=@('a save while the service is off')},
    @{Campaign='wiring';Name='W18 the roster view of a player that left meanwhile is kept';File=$adapter
      Needle="player != null && ReferenceEquals(player, Game.Instance?.Player) &&`n";Replace="player != null &&`n"
      Expect=@('a roster asked for while it is being read')},
    @{Campaign='wiring';Name='W17 the roster view is kept without a player';File=$adapter
      Needle="private bool Keeps => player != null && ";Replace="private bool Keeps => "
      Expect=@('no unit is kept without a player')},
    @{Campaign='wiring';Name='W20 the reserve is kept when the roster view is released';File=$adapter
      Needle="                reserve = null;`n";Replace=""
      Expect=@('a save while the service is off')},
    @{Campaign='wiring';Name='W21 a save sweeps nothing while the service is off or its area gone';File=$adapter
      Needle="            toolbar.BeginSave();`n";Replace="            if (enabled && !areaSuspended) toolbar.BeginSave();`n"
      Expect=@('a save while the service is off')},
    @{Campaign='lifecycle';Name='M10a a rider that leaves during the update is not finished in it';File=$lifecycle
      Needle="ReconcileRider(riders[index], riders, reserve);`n";Replace="if (host.CurrentRiders().Contains(riders[index])) ReconcileRider(riders[index], riders, reserve);`n"
      Expect=@('a roster changed during a rider')},
    @{Campaign='lifecycle';Name='M10b a rider that leaves during the update is swept in it';File=$lifecycle
      Needle="            ProcessDepartures(riders);`n            SweepReserve(riders);`n";Replace="            riders = host.CurrentRiders() ?? new List<TUnit>();`n            ProcessDepartures(riders);`n            SweepReserve(riders);`n"
      Expect=@('a roster changed during a rider')},
    @{Campaign='wiring';Name='W22 a duplicate or inactive control fact stays beside the new one';File=$adapter
      Needle="                foreach (var fact in facts) unit.Descriptor.Abilities.RemoveFact(fact);`n";Replace="                if (!desired) foreach (var fact in facts) unit.Descriptor.Abilities.RemoveFact(fact);`n"
      Expect=@('a duplicate, inactive, missing or unwanted control fact')},
    @{Campaign='wiring';Name='W19 a former companion counts as reserve';File=$adapter
      Needle="if (read.FindIndex(gone, former => ReferenceEquals(former, unit)) < 0) others.Add(unit);";Replace="others.Add(unit);"
      Expect=@('the roster view equals a fresh reading')},
    @{Campaign='lifecycle';Name='M9e the companion is not asked for again after a settled bar was read';File=$lifecycle
      Needle="                if (CompanionLost(unit, known)) RetireAndClear(unit); else records.MarkPlaced(id);`n";Replace="                records.MarkPlaced(id);`n"
      Expect=@('a settled pending slot')},
    @{Campaign='wiring';Name='W15 the roster view outlives its player';File=$adapter
      Needle="                if (player != null && !ReferenceEquals(player, current)) Release();`n";Replace="                // mutation: nothing released with the player`n"
      Expect=@('the roster view equals a fresh reading')}
)

$problems=New-Object 'System.Collections.Generic.List[string]'
$baselines=@{}
try{
foreach($campaign in $campaigns){$campaign.Started=Start-Variant $campaign 'baseline' $original}
foreach($campaign in $campaigns){
    $result=Complete-Variant $campaign.Started
    $baselines[$campaign.Name]=$result.Passed
    Write-Output ('BASELINE '+$campaign.Name+' exit='+$result.Exit+' pass='+$result.Passed+' fail='+$result.Failed.Count)
    $result.Failed|ForEach-Object{Write-Output ('  '+$_)}
    if($result.Exit-ne0-or$result.Failed.Count-ne0-or$result.Passed-lt$campaign.Minimum){$problems.Add('the unmutated '+$campaign.Name+' copy does not pass every check')}
}
$index=0
foreach($mutation in $mutations){
    $index++
    $mutation.Started=$null
    $campaign=$campaigns|Where-Object{$_.Name-ceq$mutation.Campaign}
    $text=$original[$mutation.File]
    $first=$text.IndexOf($mutation.Needle,[StringComparison]::Ordinal)
    if($first-lt0-or$first-ne$text.LastIndexOf($mutation.Needle,[StringComparison]::Ordinal)){$problems.Add($mutation.Name+': production text absent or not unique');Write-Output ('MUTATION '+$mutation.Name+' NOT APPLIED (text absent or not unique)');continue}
    $texts=@{};foreach($path in $all){$texts[$path]=$original[$path]}
    $texts[$mutation.File]=$text.Substring(0,$first)+$mutation.Replace+$text.Substring($first+$mutation.Needle.Length)
    $mutation.Started=Start-Variant $campaign ('m'+$index) $texts
}
foreach($mutation in $mutations){
    if($null-eq$mutation.Started){continue}
    $campaign=$campaigns|Where-Object{$_.Name-ceq$mutation.Campaign}
    $result=Complete-Variant $mutation.Started
    $missing=@($mutation.Expect|Where-Object{$expected=$_;-not($result.Failed|Where-Object{$_-clike($campaign.Prefix+$expected+'*')})})
    $verdict=if($result.Exit-ne0-and$missing.Count-eq0){'KILLED'}else{'SURVIVED'}
    Write-Output ('MUTATION '+$mutation.Name+' -> '+$verdict+' (exit='+$result.Exit+', failing checks='+$result.Failed.Count+')')
    $result.Failed|ForEach-Object{Write-Output ('  '+($_ -replace '^(FAIL [^:]+:[^:]+):.*$','$1'))}
    if($verdict-ne'KILLED'){$problems.Add($mutation.Name+': expected failures missing: '+($missing-join'; '))}
}
}finally{
    # Also when one variant could not be judged: no other keeps running.
    foreach($shell in $shells){try{$shell.Stop()}catch{};$shell.Dispose()}
    $pool.Close();$pool.Dispose()
}
# The worktree's production files are unchanged (the mutations lived in the temp copies only).
foreach($path in $all){
    if([IO.File]::ReadAllText((Join-Path $repo $path)).Replace("`r`n","`n")-cne$original[$path]){$problems.Add('worktree source changed during the run: '+$path)}
}
Remove-Item -LiteralPath $root -Recurse -Force
if($problems.Count-ne0){$problems|ForEach-Object{Write-Output ('PROBLEM '+$_)};Write-Output 'TOOLBAR MUTATIONS FAIL';exit 1}
Write-Output ('TOOLBAR MUTATIONS PASS: baselines lifecycle '+$baselines['lifecycle']+' and wiring '+$baselines['wiring']+' checks pass; '+$mutations.Count+
    ' production mutations each killed by their named checks; worktree sources unchanged; not native evidence')
