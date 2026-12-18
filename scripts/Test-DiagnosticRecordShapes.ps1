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
Write-Output ("  Diagnostic record shapes: PASS=$($script:pass) FAIL=$($script:fail); compiled shape and serializer equivalence, not scenario execution")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
