# The Riding Dog's saddle as drawn (RuntimeAutomationHost.PlanDrawnDogSaddle), one rule for every reader. Measured in the dog's own back frame, divided by its scale: the
# Horse's saddle at 0.50 of its size, its seat 0.05 of that, 0.025 m, over the place it was made for, for the dog's riders keep their older seat close over the coat.
function Assert-DogSaddle($Drawn, [string]$Step) {
    foreach ($field in 'length','seatHeight','askewDegrees','coat','blanket','mountScale') { if ($null -eq $Drawn -or $null -eq $Drawn.PSObject.Properties[$field] -or $null -eq $Drawn.$field) { throw "$Step dog's saddle was not measured ($field)." } }
    $k = [double]$Drawn.mountScale; if (-not ($k -gt 0)) { throw "$Step dog's saddle was not measured (scale $k)." }
    $length = [double]$Drawn.length / $k; $seat = [double]$Drawn.seatHeight / $k; $over = $seat - [double]$Drawn.coat / $k; $blanket = [double]$Drawn.blanket / $k
    if ([Math]::Abs($length - 0.403) -gt 0.02 -or $seat -lt 0.015 -or $seat -gt 0.04 -or [Math]::Abs([double]$Drawn.askewDegrees) -gt 2) { throw "$Step dog's saddle is $length m long, its seat $seat m up and $($Drawn.askewDegrees) degrees askew." }
    if ([Math]::Abs($blanket + 0.04) -gt 0.02) { throw "$Step dog's saddle lies back to front (its blanket's middle $blanket m ahead of the seat)." }
    if ($over -le 0 -or $over -gt 0.08) { throw "$Step dog's saddle has its seat $over m over the live coat." }
}
