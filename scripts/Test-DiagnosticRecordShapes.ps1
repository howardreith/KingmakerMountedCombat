param([ValidateSet('Debug','Release')][string]$Configuration='Release')
# Cavalier Sprint 03 capacity reduction (owner-authorized, independently reviewed). Two diagnostic JSON records were anonymous
# types with 222 and 212 members; each is now a named class of public object fields in the original order. This gate checks
# the compiled product (not source text):
#   1. each class has exactly the original member names in the original order: the SHA-256 of the comma-joined names equals the
#      value measured from the anonymous types of the integrated product fe2da726 (main 7ae2de1e), and every member is a public
#      instance field of type object, with nothing else serializable;
#   2. with the exact serializer settings both writers use (camel-case resolver, no type names, no converters), the installed
#      Newtonsoft.Json writes object-typed fields byte-for-byte like typed anonymous properties holding the same runtime values,
#      including null nullables, enums, floats, longs, nested objects and arrays.
# A second step named four more serialized anonymous records the same way: the movement evidence records door-traversal-readiness
# (16 members), navigation-path-replacement (15) and path-probe (6), and the host's manual-visual-review-failure record (9). Their
# member names and order are pinned to the anonymous types of c26f4d08 (03B head), no anonymous type with those member lists
# remains, and each compiled record class, filled with the same runtime values, serializes byte-for-byte like a typed anonymous
# object with the original member types (from the c26f4d08 IL) under the product's own settings objects read from the product:
# RuntimeMovementScenarioEngine.EvidenceJsonSettings through JObject.FromObject (WriteEvidence) and RuntimeAutomationHost.JsonSettings
# through JsonConvert.SerializeObject (WriteJsonAtomic, indented).
# Offline only. It proves the serialized record contract; it does not run either scenario.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$paths = [xml](Get-Content -Raw (Join-Path $repo 'LocalGamePaths.props'))
$managed = Join-Path $paths.Project.PropertyGroup.KingmakerInstallDir 'Kingmaker_Data/Managed'
$json = Join-Path $managed 'Newtonsoft.Json.dll'
$dll = Join-Path $repo ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "The built product is missing: $dll" }
[Reflection.Assembly]::LoadFrom($json) | Out-Null
# The product's game references resolve from the installed Managed folder (and UMM's), as in the other assembly gates.
[AppDomain]::CurrentDomain.add_AssemblyResolve([ResolveEventHandler]{ param($sender, $e)
    $file = (New-Object Reflection.AssemblyName($e.Name)).Name + '.dll'
    foreach ($folder in @($managed, (Join-Path $managed 'UnityModManager'))) { $candidate = Join-Path $folder $file; if (Test-Path -LiteralPath $candidate) { return [Reflection.Assembly]::LoadFrom($candidate) } }
    return $null })
$product = [Reflection.Assembly]::LoadFile($dll)
function Get-LoadableTypes($Assembly) { try { return $Assembly.GetTypes() } catch [Reflection.ReflectionTypeLoadException] { return @($_.Exception.Types | Where-Object { $null -ne $_ }) } }

$expected = [ordered]@{
    'KingmakerMountedCombat.Diagnostics.MovementTelemetryWriter+MovementTelemetryRecord' = @(222, '28376790DFED0C92BAE15D5FA12FC90AA2945A8C877F7F9CA1DDE51A97486FEC', 'fe2da726')
    'KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+MovementRowEvidenceRecord' = @(212, '77E94D57EA7844CF79701D203647B18D50F2DF49C77F853C00CD23C95BA5EDFB', 'fe2da726')
    'KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+DoorTraversalReadinessRecord' = @(16, 'C333BDF870EAC3639873A78BF4181B25D6EA6FCAD697AE174E6552A47FB91568', 'c26f4d08')
    'KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+NavigationPathReplacementRecord' = @(15, '74BDB74011484CD40307C18CD498990E2597CEB5029367A2DA01EAC68E50DFB9', 'c26f4d08')
    'KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+PathProbeRecord' = @(6, '5508FBB73B54C5739C42865A893AB2AAE0F87E82DCA409C0E57FD998D3616CEE', 'c26f4d08')
    'KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost+ManualVisualReviewFailureRecord' = @(9, '6F53914103CAF6835334E0695561633E97EC89EA7DBC6ABF05B12FEA3376BBA1', 'c26f4d08')
}
function Get-NameSha([string[]]$Names) { return [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes(($Names -join ',')))).Replace('-', '') }
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly'
foreach ($name in $expected.Keys) {
    $type = $product.GetType($name, $false)
    Check ($null -ne $type) ("$name is compiled into the product")
    if ($null -eq $type) { continue }
    $fields = @($type.GetFields($flags))
    $names = @($fields | ForEach-Object { $_.Name })
    $sha = Get-NameSha $names
    Check ($names.Count -eq $expected[$name][0] -and $sha -ceq $expected[$name][1]) ("$name keeps the original " + $expected[$name][0] + ' member names in the original order (' + $expected[$name][2] + ' anonymous type)')
    Check (@($fields | Where-Object { -not $_.IsPublic -or $_.IsStatic -or $_.FieldType -ne [object] -or $_.IsInitOnly }).Count -eq 0) ("$name members are public, writable instance fields of type object")
    Check (@($type.GetProperties($flags)).Count -eq 0 -and $type.IsSealed -and -not $type.IsPublic) ("$name has no properties and stays a private sealed nested type")
}
Check (@(Get-LoadableTypes $product | Where-Object { $_.Name -like '<>f__AnonymousType*' -and $_.GetGenericArguments().Count -ge 200 }).Count -eq 0) 'no anonymous type with 200 or more members remains in the product'
$namedShas = @($expected.Keys | Where-Object { $expected[$_][2] -eq 'c26f4d08' } | ForEach-Object { $expected[$_][1] })
$remaining = @(Get-LoadableTypes $product | Where-Object { $_.Name -like '<>f__AnonymousType*' } |
    Where-Object { $namedShas -contains (Get-NameSha @($_.GetConstructors()[0].GetParameters() | ForEach-Object { $_.Name })) })
Check ($remaining.Count -eq 0) 'no anonymous type with any of the four c26f4d08 member lists remains in the product'

Add-Type -ReferencedAssemblies @($json, 'System.Core', 'System.Runtime.Serialization') -TypeDefinition @"
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Newtonsoft.Json.Linq;
public static class DiagnosticRecordShapeProbe
{
    // The no-save JSON envelope from 5ab07fee. Retain all native field types
    // and all 32 combinations of the five optional sections.
    public sealed class OriginalNoSave
    {
        public object CavalierPublication { get; set; }
        public bool ShouldSerializeCavalierPublication() { return CavalierPublication != null; }
        public object CavalierIsolatedCreate { get; set; }
        public bool ShouldSerializeCavalierIsolatedCreate() { return CavalierIsolatedCreate != null; }
        public object CavalierIsolatedCold { get; set; }
        public bool ShouldSerializeCavalierIsolatedCold() { return CavalierIsolatedCold != null; }
        public object StartupTrace { get; set; }
        public bool ShouldSerializeStartupTrace() { return StartupTrace != null; }
        public object EngineLogTail { get; set; }
        public bool ShouldSerializeEngineLogTail() { return EngineLogTail != null; }
        public int SchemaVersion { get; set; }
        public string RunId { get; set; }
        public string Scenario { get; set; }
        public string Status { get; set; }
        public string Branch { get; set; }
        public string Commit { get; set; }
        public string ProductVersion { get; set; }
        public string DllSha256 { get; set; }
        public string DllMvid { get; set; }
        public string TransactionToken { get; set; }
        public string StartedAtUtc { get; set; }
        public string CompletedAtUtc { get; set; }
        public string LoadedModId { get; set; }
        public string GameVersion { get; set; }
        public string GameAssemblySha256 { get; set; }
        public string GameAssemblyMvid { get; set; }
        public string UmmVersion { get; set; }
        public string UmmSha256 { get; set; }
        public string Harmony12Version { get; set; }
        public string Harmony12Sha256 { get; set; }
        public string RelationshipState { get; set; }
        public bool MovementExperimentEnabled { get; set; }
        public string ExpectedModId { get; set; }
        public string ExpectedProductVersion { get; set; }
        public bool GamePresent { get; set; }
        public bool? ShippedMovementExperimentEnabled { get; set; }
        public bool? ShippedPairedActivationEnabled { get; set; }
        public bool? ShippedUnifiedMountedTurnEnabled { get; set; }
        public bool? ShippedPairedCommandSchedulerEnabled { get; set; }
        public bool? ShippedDiagnosticOverlayEnabled { get; set; }
        public bool SettingsMutatedByScenario { get; set; }
        public bool? RelationshipTransitionInFlight { get; set; }
        public long? RegisteredRelationshipShellCount { get; set; }
        public long? RelationshipProcessBindingCount { get; set; }
        public long? PoisonedExecutionContextCount { get; set; }
        public long? NativeCastRequestCount { get; set; }
        public long? DispatchAcceptedCount { get; set; }
        public long? DispatchRejectedCount { get; set; }
        public bool? PairedActivationPresent { get; set; }
        public bool? PairedPartnerContextPresent { get; set; }
        public long? ManagedControlFactCount { get; set; }
        public long? DuplicateControlFactCount { get; set; }
        public long? ManagedHotbarSlotCount { get; set; }
        public bool? OverlayObjectPresent { get; set; }
        public bool? ControlServiceSerializationSuspended { get; set; }
        public int ProcessId { get; set; }
        public string CurrentGameMode { get; set; }
        public bool LoadedAreaPresent { get; set; }
        public int SaveRequestCount { get; set; }
        public int LoadRequestCount { get; set; }
        public int FrameCount { get; set; }
        public double ElapsedSeconds { get; set; }
        public System.Collections.Generic.IReadOnlyList<string> Errors { get; set; }
    }

    public static bool SameNoSave(System.Type type)
    {
        var old = typeof(OriginalNoSave).GetProperties();
        var fields = type.GetFields();
        if (fields.Length != old.Length || type.GetProperties().Length != 0) return false;
        var settings = new JsonSerializerSettings {
            ContractResolver = new CamelCasePropertyNamesContractResolver(), Formatting = Formatting.Indented,
            MissingMemberHandling = MissingMemberHandling.Error, MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            PreserveReferencesHandling = PreserveReferencesHandling.None, ReferenceLoopHandling = ReferenceLoopHandling.Error,
            TypeNameHandling = TypeNameHandling.None
        };
        for (int mask = -1; mask < 32; mask++)
        {
            var before = new OriginalNoSave();
            var after = System.Activator.CreateInstance(type, true);
            for (int i = 0; i < fields.Length; i++)
            {
                var f = fields[i];
                if (f.Name != old[i].Name || f.FieldType != old[i].PropertyType || f.IsStatic) return false;
                if (mask < 0 || (i < 5 && (mask & (1 << i)) == 0)) continue;
                var t = System.Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType;
                object value;
                if (t == typeof(string)) value = f.Name;
                else if (t == typeof(object)) value = new JObject { { "name", f.Name }, { "n", i } };
                else if (t == typeof(bool)) value = true;
                else if (t == typeof(long)) value = 3000000000L + i;
                else if (t == typeof(int)) value = i;
                else if (t == typeof(double)) value = 0.125;
                else if (t == typeof(System.Collections.Generic.IReadOnlyList<string>)) value = new[] { "a", "b" };
                else return false;
                old[i].SetValue(before, value, null);
                f.SetValue(after, value);
            }
            if (JsonConvert.SerializeObject(before, settings) != JsonConvert.SerializeObject(after, settings)) return false;
        }
        return true;
    }

    public enum Kind { First, Second }
    public sealed class Nested { public int Depth = 2; public string Label = "n"; }
    public sealed class Record { public object schemaVersion, scenario, sequence, residual, optionalResidual, missing, ratio, state, flags, nested, values, frame, utcTimestamp, flag; }
    static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(), Formatting = Formatting.None,
        MetadataPropertyHandling = MetadataPropertyHandling.Ignore, PreserveReferencesHandling = PreserveReferencesHandling.None,
        ReferenceLoopHandling = ReferenceLoopHandling.Error, TypeNameHandling = TypeNameHandling.None
    };
    static object Anonymous(long sequence)
    {
        double? present = 0.125; double? absent = null;
        return new { schemaVersion = 1, scenario = "row-a", sequence = sequence, residual = 1.0 / 3.0, optionalResidual = present, missing = absent,
            ratio = 0.1f, state = Kind.Second, flags = new[] { "x", null }, nested = new Nested(), values = new System.Collections.Generic.List<int> { 1, 2 },
            frame = (long)int.MaxValue + 7, utcTimestamp = "2026-12-17T00:00:00.0000000+00:00", flag = (bool?)true };
    }
    static object Named(long sequence)
    {
        double? present = 0.125; double? absent = null;
        return new Record { schemaVersion = 1, scenario = "row-a", sequence = sequence, residual = 1.0 / 3.0, optionalResidual = present, missing = absent,
            ratio = 0.1f, state = Kind.Second, flags = new[] { "x", null }, nested = new Nested(), values = new System.Collections.Generic.List<int> { 1, 2 },
            frame = (long)int.MaxValue + 7, utcTimestamp = "2026-12-17T00:00:00.0000000+00:00", flag = (bool?)true };
    }
    // The telemetry writer's path (JsonConvert.SerializeObject) and the evidence writer's path (JObject.FromObject with a serializer).
    public static string WriterAnonymous() { return JsonConvert.SerializeObject(Anonymous(9), Settings); }
    public static string WriterNamed() { return JsonConvert.SerializeObject(Named(9), Settings); }
    public static string EvidenceAnonymous() { return JObject.FromObject(Anonymous(9), JsonSerializer.Create(Settings)).ToString(Formatting.None); }
    public static string EvidenceNamed() { return JObject.FromObject(Named(9), JsonSerializer.Create(Settings)).ToString(Formatting.None); }
}
"@
$probe = [DiagnosticRecordShapeProbe]
Check ($probe::SameNoSave($product.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost+RuntimeGameResult', $true))) 'the no-save result keeps its field types, order and exact JSON at default and with all 32 combinations of optional sections'
Check ($probe::WriterNamed() -ceq $probe::WriterAnonymous()) 'JsonConvert with the telemetry settings writes object fields exactly as typed anonymous members'
Check ($probe::EvidenceNamed() -ceq $probe::EvidenceAnonymous()) 'JObject.FromObject with the evidence settings writes object fields exactly as typed anonymous members'
Check ($probe::WriterNamed().Contains('"missing":null') -and $probe::WriterNamed().Contains('"state":1') -and $probe::WriterNamed().StartsWith('{"schemaVersion":1,"scenario":"row-a"')) 'the comparison covers null nullables, enums as numbers and member order'

# The four c26f4d08 records: the original anonymous shapes are rebuilt here as generic anonymous types closed over the original
# member types, filled with the same runtime values as the compiled product's record class, and serialized with the product's
# own settings objects on each record's real path.
Add-Type -ReferencedAssemblies @($json, 'System.Core', 'System.Runtime.Serialization') -TypeDefinition @"
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
public static class DiagnosticRecordOriginalShapes
{
    public static object DoorTraversalReadiness<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(T1 kind, T2 door, T3 doorOpen,
        T4 disableNavmeshCutWhenOpen, T5 navmeshCutPresent, T6 navmeshCutEnabled, T7 initialNavmeshCutRequiresUpdate, T8 finalNavmeshCutRequiresUpdate,
        T9 astarPathPresent, T10 astarGraphUpdatesQueued, T11 unityFrameCount, T12 tileHandlerLastUpdateFrame, T13 unityFrameStrictlyAfterTileHandlerLastUpdate,
        T14 observationCount, T15 elapsedSeconds, T16 ready)
    {
        return new { kind, door, doorOpen, disableNavmeshCutWhenOpen, navmeshCutPresent, navmeshCutEnabled, initialNavmeshCutRequiresUpdate,
            finalNavmeshCutRequiresUpdate, astarPathPresent, astarGraphUpdatesQueued, unityFrameCount, tileHandlerLastUpdateFrame,
            unityFrameStrictlyAfterTileHandlerLastUpdate, observationCount, elapsedSeconds, ready };
    }
    public static object NavigationPathReplacement<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(T1 kind, T2 replacementIndex,
        T3 previousPathId, T4 newPathId, T5 previousPathFirstObservedFrame, T6 replacementObservedFrame, T7 tileHandlerLastUpdateFrame,
        T8 previousPathFirstObservedNotNewerThanTileUpdateFrame, T9 astarPathPresent, T10 astarGraphUpdatesQueued, T11 agentRepathNeeded, T12 pathFailed,
        T13 pathError, T14 commandReferenceRetained, T15 commandType)
    {
        return new { kind, replacementIndex, previousPathId, newPathId, previousPathFirstObservedFrame, replacementObservedFrame, tileHandlerLastUpdateFrame,
            previousPathFirstObservedNotNewerThanTileUpdateFrame, astarPathPresent, astarGraphUpdatesQueued, agentRepathNeeded, pathFailed, pathError,
            commandReferenceRetained, commandType };
    }
    public static object PathProbe<T1, T2, T3, T4, T5, T6>(T1 kind, T2 requested, T3 endpoint, T4 pathLength, T5 accepted, T6 strictDoor)
    {
        return new { kind, requested, endpoint, pathLength, accepted, strictDoor };
    }
    public static object ManualVisualReviewFailure<T1, T2, T3, T4, T5, T6, T7, T8, T9>(T1 schemaVersion, T2 evidenceKind, T3 runId, T4 scenario,
        T5 status, T6 transactionToken, T7 failedAtUtc, T8 processId, T9 reason)
    {
        return new { schemaVersion, evidenceKind, runId, scenario, status, transactionToken, failedAtUtc, processId, reason };
    }
    // RuntimeMovementScenarioEngine.WriteEvidence: JObject.FromObject with a serializer from EvidenceJsonSettings, written as ToString(None).
    public static string Evidence(object value, JsonSerializerSettings settings) { return JObject.FromObject(value, JsonSerializer.Create(settings)).ToString(Formatting.None); }
    // RuntimeAutomationHost.WriteJsonAtomic: JsonConvert.SerializeObject with JsonSettings.
    public static string Host(object value, JsonSerializerSettings settings) { return JsonConvert.SerializeObject(value, settings); }
}
"@
$engineType = $product.GetType('KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine', $true)
$hostType = $product.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost', $true)
$evidenceSettings = $engineType.GetField('EvidenceJsonSettings', $flags).GetValue($null)
$hostSettings = $hostType.GetField('JsonSettings', $flags).GetValue($null)
Check ($evidenceSettings -is [Newtonsoft.Json.JsonSerializerSettings] -and $hostSettings -is [Newtonsoft.Json.JsonSerializerSettings] -and
    $hostSettings.Formatting -eq [Newtonsoft.Json.Formatting]::Indented) 'the product evidence and host settings objects are read from the compiled product'
$positionType = $product.GetType('KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+PositionEvidence', $true)
function New-Position([float]$X, [float]$Y, [float]$Z) {
    $value = [Activator]::CreateInstance($positionType, $true)
    $positionType.GetProperty('X').SetValue($value, $X); $positionType.GetProperty('Y').SetValue($value, $Y); $positionType.GetProperty('Z').SetValue($value, $Z)
    return $value
}
# Original member types, read from the c26f4d08 IL (the closed anonymous constructor at each construction site).
$bool = [bool]; $nbool = [Nullable[bool]]; $int = [int]; $double = [double]; $string = [string]
$originals = @(
    @{ Record = 'DoorTraversalReadinessRecord'; Owner = $engineType; Factory = 'DoorTraversalReadiness'; Writer = 'Evidence'; Settings = $evidenceSettings
       Types = @($string, $string, $bool, $bool, $bool, $bool, $nbool, $bool, $bool, $nbool, $int, $int, $bool, $int, $double, $bool)
       Samples = @(
           ,@('door-traversal-readiness', 'Root/Doors/Door_01', $true, $true, $true, $false, $true, $false, $true, $false, [int]12345, [int]12344, $true, [int]3, [double](1.0 / 3.0), $true)
           ,@('door-traversal-readiness', $null, $false, $false, $false, $false, $null, $true, $false, $null, [int]0, [int]-1, $false, [int]2147483647, [double]1e-7, $true)) }
    @{ Record = 'NavigationPathReplacementRecord'; Owner = $engineType; Factory = 'NavigationPathReplacement'; Writer = 'Evidence'; Settings = $evidenceSettings
       Types = @($string, $int, [Nullable[uint32]], [uint16], $int, $int, $int, $bool, $bool, $nbool, $bool, $bool, $bool, $bool, $string)
       Samples = @(
           ,@('navigation-path-replacement', [int]2, $null, [uint16]65535, [int]-1, [int]900, [int]899, $false, $false, $null, $true, $false, $false, $true, $null)
           ,@('navigation-path-replacement', [int]1, [uint32]4294967295, [uint16]7, [int]10, [int]20, [int]15, $true, $true, $false, $false, $true, $true, $false, 'Kingmaker.UnitLogic.Commands.UnitMoveTo')) }
    @{ Record = 'PathProbeRecord'; Owner = $engineType; Factory = 'PathProbe'; Writer = 'Evidence'; Settings = $evidenceSettings
       Types = @($string, $positionType, $positionType, $double, $bool, $bool)
       Samples = @(
           ,@('path-probe', (New-Position 0.1 -2.5 1e6), (New-Position -0.0 3.4028235e38 1.17549435e-38), [double]12.345678901234567, $true, $false)
           ,@('path-probe', (New-Position 1 2 3), (New-Position 4.25 5.5 -6.75), [double]0, $true, $true)) }
    @{ Record = 'ManualVisualReviewFailureRecord'; Owner = $hostType; Factory = 'ManualVisualReviewFailure'; Writer = 'Host'; Settings = $hostSettings
       Types = @($int, $string, $string, $string, $string, $string, $string, $int, $string)
       Samples = @(
           ,@([int]1, 'manual-visual-review-failure', 'run-1', 'manual-review', 'FAIL', 'token', '2026-12-17T21:00:00.0000000+00:00', [int]4242, ('System.InvalidOperationException: "quoted" \ back' + [char]10 + 'line ' + [char]0xE9 + [char]0x2028))
           ,@([int]1, 'manual-visual-review-failure', $null, $null, 'FAIL', $null, '2026-12-17T21:00:00.0000000-05:00', [int]0, $null)) }
)
foreach ($original in $originals) {
    $recordType = $product.GetType($original.Owner.FullName + '+' + $original.Record, $false)
    if ($null -eq $recordType) { Check $false ($original.Record + ' is compiled into the product'); continue }
    $factory = [DiagnosticRecordOriginalShapes].GetMethod($original.Factory).MakeGenericMethod([Type[]]$original.Types)
    $fields = @($recordType.GetFields($flags))
    $sampleIndex = 0
    foreach ($sample in $original.Samples) {
        $sampleIndex++
        $anonymous = $factory.Invoke($null, [object[]]$sample)
        $anonymousNames = @($anonymous.GetType().GetConstructors()[0].GetParameters() | ForEach-Object { $_.Name })
        $record = [Activator]::CreateInstance($recordType, $true)
        for ($i = 0; $i -lt $fields.Count; $i++) { $fields[$i].SetValue($record, $sample[$i]) }
        $method = [DiagnosticRecordOriginalShapes].GetMethod($original.Writer)
        $named = $method.Invoke($null, @($record, $original.Settings))
        $former = $method.Invoke($null, @($anonymous, $original.Settings))
        Check ((Get-NameSha $anonymousNames) -ceq $expected[$recordType.FullName][1] -and $fields.Count -eq $sample.Count -and $named -ceq $former -and $named.Length -gt 20) (
            $original.Record + ' sample ' + $sampleIndex + ' serializes byte-for-byte like the original typed anonymous record through ' + $original.Writer + ' with the product settings')
    }
}
# A third step (Sprint 08 capacity) turned the automatic properties of plain evidence records into public fields. The member names,
# types and order of each record's serializer contract, and the JSON of one filled instance, are pinned by the SHA-256 that the
# property form of 66c45d6b gave through this same function (which fills properties and fields alike).
function Set-RecordMember($Record, [Type]$Type, [string]$Name, $Value) {
    $field = $Type.GetField($Name, $flags); if ($null -eq $field) { $field = $Type.GetField('<' + $Name + '>k__BackingField', $flags) }
    if ($null -ne $field) { $field.SetValue($Record, $Value) } # a computed member has no field; the contract still pins it
}
# With a member's name the sample holds another value for that one member. Filled names the fields that hold a value.
function Get-RecordImage([Type]$Type, [string]$Changed) {
    $settings = New-Object Newtonsoft.Json.JsonSerializerSettings
    $settings.ContractResolver = New-Object Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver
    $members = @($settings.ContractResolver.ResolveContract($Type).Properties)
    $record = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($Type); $index = 0; $sample = @{}
    foreach ($member in $members) {
        $index++; $kind = [Nullable]::GetUnderlyingType($member.PropertyType); if ($null -eq $kind) { $kind = $member.PropertyType }
        $value = if ($kind -eq [string]) { 'text-' + $index } elseif ($kind -eq [bool]) { $index % 3 -ne 0 } elseif ($kind -eq [string[]]) { ,[string[]]@('a', $null, ('b' + $index)) }
            elseif ($kind.IsEnum) { [Enum]::ToObject($kind, 1) } elseif ($kind.IsPrimitive) { [Convert]::ChangeType($index + 0.375, $kind) } else { $null }
        if ($null -ne $value -and $member.UnderlyingName -ceq $Changed) { $value = if ($kind -eq [bool]) { -not $value } elseif ($kind -eq [string]) { $value + 'x' } elseif ($kind -eq [string[]]) { ,[string[]]@('a') } elseif ($kind.IsEnum) { [Enum]::ToObject($kind, 2) } else { [Convert]::ChangeType($index + 1.375, $kind) } }
        if ($null -ne $value -and ($kind -eq $member.PropertyType -or $index % 4 -ne 0)) { $sample[$member.UnderlyingName] = $value; if (-not $Type.IsValueType) { Set-RecordMember $record $Type $member.UnderlyingName $value } }
    }
    # PowerShell hands a copy of a struct to the helper, so a struct is built by its own constructor, whose parameters carry the members' names.
    if ($Type.IsValueType) {
        $constructor = $Type.GetConstructors()[0]
        $record = $constructor.Invoke([object[]]@($constructor.GetParameters() | ForEach-Object { $sample[$_.Name] }))
    }
    $shape = @($members | ForEach-Object { $_.UnderlyingName + ':' + $_.PropertyType.ToString() }) -join ';'
    return [pscustomobject]@{ Count = $members.Count; Filled = @($sample.Keys | Where-Object { $null -ne $Type.GetField($_, $flags) }); Sha = Get-NameSha @($shape, [Newtonsoft.Json.JsonConvert]::SerializeObject($record, $Type, $settings)) }
}
$fieldRecords = [ordered]@{
    'RuntimeCombatControlScenarioEngine+ControlEvidenceRecord' = @(26, '611DA297C48DEB9301D436465A0879BA378807A72517AC83058563D3CA4791AC')
    'RuntimeCombatControlScenarioEngine+ControlObservations' = @(30, 'D82F74AEC630D7F38C1FBBF3DE0C641D6D9410777E747E042B7F6E187AD7D2CE')
    'RuntimeCombatControlScenarioEngine+ControlResourceEvidence' = @(8, '77D78ABA48E8A7C55C999C64504607D9CBCFC67874BDD148DE4907779D4CC6AF')
    'RuntimeCombatControlScenarioEngine+ControlCleanupEvidence' = @(7, '6C0971CA2140FFF750B1992F0EA68ED8505633F49B45FE71E9EED5940A899B5F')
    'RuntimeManualReviewSession+ManualReviewReadyEvidence' = @(42, 'C98F869921881264E8424C4CCB9B3FF4E93B5549339A263FCA47E47235983D99')
    'RuntimeManualReviewSession+ManualReviewFailureEvidence' = @(9, '6B17459127E369C28E60F7141E2F3591A8CAACB35D9D866392B03E1210A7DC61')
    'RuntimeMovementScenarioEngine+CleanupStateEvidence' = @(31, 'D7363D40BBF68A86996C18287A96AF11C153417344AC5CAE83CAF82FAE512EDE')
    'RuntimeMovementScenarioEngine+EquipmentSetEvidence' = @(12, '665D464B055BAA7B7B2CD5F3C796654CE3B79EFD68F04DB035B4C6B7B676259B')
    'RuntimeMovementScenarioEngine+UiOwnershipEvidence' = @(11, '1235EC2D9D323627B542EBAA5D193F453A0AE825698F7FAE5190FC4EF0CA1DA6')
    'RuntimeMovementScenarioEngine+ScreenshotEvidence' = @(4, '0D5420A5C63BB10D42616AB302E80151141915E4BE78609772124554B066EB78')
    'MovementTelemetryWriter+VectorEvidence' = @(3, 'C51268724109BEB467DC634C2EDEB8D2CC86CA0B172711E6677311335FC3BB7A')
    'NativeMountedAbilityActivationRecord' = @(33, '04ABF63CCBED1E7BC9B2CA522983746B91C7475160D662B2CD6DECD319BF1B36')
    'MountedCombatRuleProbeEvent' = @(23, 'A521FD84703A0895F21CF79C5EBCE5C8D5143A23EC684BA7FB0DC02A2B078E0B')
    'PresentationOverlayEvidence' = @(10, '75F61D239BE153B0CFEA179B40E9CC855011191844214D11C7250FB827169920')
    'RuntimeBoundaryScenarioEngine+FileIdentitySnapshot' = @(3, '067B15492C2BF9534479168CA2327261863300B756B4F3D17244F86310E33F87')
}
foreach ($name in $fieldRecords.Keys) {
    $type = $product.GetType('KingmakerMountedCombat.Diagnostics.' + $name, $false); $image = if ($null -ne $type) { Get-RecordImage $type }
    Check ($null -ne $image -and $image.Count -eq $fieldRecords[$name][0] -and $image.Sha -ceq $fieldRecords[$name][1]) ("$name writes the same " + $fieldRecords[$name][0] + ' members, types, order and JSON as its former property form')
    $silent = @(if ($null -ne $image) { $image.Filled | Where-Object { (Get-RecordImage $type $_).Sha -ceq $image.Sha } })
    Check ($null -ne $image -and $image.Filled.Count -gt 0 -and $silent.Count -eq 0) ("$name shows a change of each of its " + $(if ($null -ne $image) { $image.Filled.Count }) + ' filled values')
    Check ($null -ne $type -and @($type.GetFields($flags) | Where-Object { $_.Name -like '<*' }).Count -eq 0) ("$name keeps no automatic property")
}
# The authority counters that nine fixture scenarios write through one helper: the scenario's head, the ten counters, its tail.
$evidenceType = $product.GetType('KingmakerMountedCombat.Diagnostics.Chunk7ScenarioEvidence', $false)
$authorityMethod = if ($null -ne $evidenceType) { $evidenceType.GetMethod('Authority', $flags) }
$counted = @(foreach ($name in 'PersistenceSaveAuthorization', 'RuntimeSaveAuthorization') {
    $type = $product.GetType('KingmakerMountedCombat.Diagnostics.' + $name, $true); $value = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)
    foreach ($field in $type.GetFields($flags)) { if ($field.FieldType -eq [object] -and -not $field.IsStatic) { $field.SetValue($value, (New-Object object)) } }
    $value })
$head = [Newtonsoft.Json.Linq.JObject]::Parse('{"root":"r","generation":7}'); $tail = [Newtonsoft.Json.Linq.JObject]::Parse('{"manualNumber":3,"outputLeaf":null}')
$written = if ($null -ne $authorityMethod) { $authorityMethod.Invoke($null, @($head, $counted[0], $counted[1], $tail)).ToString([Newtonsoft.Json.Formatting]::None) }
Check ($written -ceq ('{"root":"r","generation":7,"maximumNativeLoads":null,"maximumNativeWrites":null,"admittedNativeLoads":0,"admittedNativeWrites":0,' +
    '"authorizedLoads":0,"authorizedWrites":0,"unauthorizedLoads":0,"unauthorizedWrites":0,"fatalViolations":0,"suppressedWrites":0,"manualNumber":3,"outputLeaf":null}')) 'the shared authority evidence keeps head, counter and tail order'
Write-Output ("  Diagnostic record shapes: PASS=$($script:pass) FAIL=$($script:fail); compiled shape and serializer equivalence, not scenario execution")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
