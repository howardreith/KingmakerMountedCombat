# Dot-sourced by a Cavalier gate before its first check, and by Load-CavalierProbe.ps1 for a gate that does not.
# The probes replace small native getters that an optimizing JIT compiles into their callers, where no replacement is reached: which caller was
# compiled first varied from run to run (6 of 42 runs failed under load, 0 of 90 without optimization). The setting is read when a process
# starts, so a gate that is its process's own script runs once more in a child that has it, with the arguments it was given, and that run is the
# whole result: its output and its exit code. (A dot-sourced 'exit' would only leave this file; an interactive session is left alone.)
if ($env:COMPLUS_JITMinOpts -cne '1') {
    $started = @(Get-PSCallStack | Where-Object { $frame = $_; $frame.ScriptName -and @([Environment]::GetCommandLineArgs() | Where-Object { $_.EndsWith((Split-Path -Leaf $frame.ScriptName), [StringComparison]::OrdinalIgnoreCase) }).Count }) | Select-Object -Last 1
    if ($null -ne $started) {
        $given = @(foreach ($pair in $started.InvocationInfo.BoundParameters.GetEnumerator()) {
            if ($pair.Value -is [Management.Automation.SwitchParameter]) { if ($pair.Value.IsPresent) { '-' + $pair.Key } }
            elseif ($pair.Value -is [array]) { throw ('The gate cannot pass its list ' + $pair.Key + ' on to its own restart.') }
            else { '-' + $pair.Key; [string]$pair.Value } })
        $env:COMPLUS_JITMinOpts = '1'
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $started.ScriptName @given
        [Environment]::Exit($LASTEXITCODE)
    }
}
