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
    'KingmakerMountedCombat.Diagnostics.MovementTelemetryWriter+MovementTelemetryRecord' = @(222, '28376790DFED0C92BAE15D5FA12FC90AA2945A8C877F7F9CA1DDE51A97486FEC')
    'KingmakerMountedCombat.Diagnostics.RuntimeMovementScenarioEngine+MovementRowEvidenceRecord' = @(212, '77E94D57EA7844CF79701D203647B18D50F2DF49C77F853C00CD23C95BA5EDFB')
}
$flags = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic,DeclaredOnly'
foreach ($name in $expected.Keys) {
    $type = $product.GetType($name, $false)
    Check ($null -ne $type) ("$name is compiled into the product")
    if ($null -eq $type) { continue }
    $fields = @($type.GetFields($flags))
    $names = @($fields | ForEach-Object { $_.Name })
    $sha = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes(($names -join ',')))).Replace('-', '')
    Check ($names.Count -eq $expected[$name][0] -and $sha -ceq $expected[$name][1]) ("$name keeps the original " + $expected[$name][0] + ' member names in the original order (fe2da726 anonymous type)')
    Check (@($fields | Where-Object { -not $_.IsPublic -or $_.IsStatic -or $_.FieldType -ne [object] -or $_.IsInitOnly }).Count -eq 0) ("$name members are public, writable instance fields of type object")
    Check (@($type.GetProperties($flags)).Count -eq 0 -and $type.IsSealed -and -not $type.IsPublic) ("$name has no properties and stays a private sealed nested type")
}
Check (@(Get-LoadableTypes $product | Where-Object { $_.Name -like '<>f__AnonymousType*' -and $_.GetGenericArguments().Count -ge 200 }).Count -eq 0) 'no anonymous type with 200 or more members remains in the product'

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
Write-Output ("  Diagnostic record shapes: PASS=$($script:pass) FAIL=$($script:fail); compiled shape and serializer equivalence, not scenario execution")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
